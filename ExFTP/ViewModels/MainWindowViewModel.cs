using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExFTP.Models;
using ExFTP.Services;

namespace ExFTP.ViewModels;

public sealed partial class MainWindowViewModel : ViewModelBase
{
    private readonly DownloadLog _log = new();
    private readonly FtpDownloader _downloader;
    private readonly SemaphoreSlim _syncGate = new(1, 1);
    private DispatcherTimer? _timer;
    private readonly System.Text.StringBuilder _logBuffer = new(8000);

    [ObservableProperty] private string _ftpHost = "";
    [ObservableProperty] private int _ftpPort = 21;
    [ObservableProperty] private bool _usePassive = true;
    [ObservableProperty] private string _userName = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _localFolder = "";
    [ObservableProperty] private int _intervalMinutes = 30;
    [ObservableProperty] private bool _runAtWindowsStartup;
    [ObservableProperty] private bool _backgroundScheduledSync;
    [ObservableProperty] private bool _acceptAnyCertificate;
    [ObservableProperty] private FtpEncryptionOption? _selectedEncryptionOption;
    [ObservableProperty] private string _logText = "";
    [ObservableProperty] private string _statusText = "Готово";
    [ObservableProperty] private bool _isBusy;

    public ObservableCollection<DownloadItemViewModel> Downloads { get; } = new();

    public IReadOnlyList<FtpEncryptionOption> EncryptionOptions => FtpEncryptionOptionList.All;

    public bool ShowWindowsAutostart { get; } = WindowsAutostart.IsWindows;

    public bool ShowWindowsScheduler { get; } = WindowsTaskSync.IsWindows;

    public MainWindowViewModel()
    {
        _downloader = new FtpDownloader(_log);
        _log.LineAppended += OnLogLine;

        var cfg = ConfigStore.LoadOrDefault();
        ApplySettings(cfg);

        RunAtWindowsStartup = WindowsAutostart.IsWindows && cfg.RunAtWindowsStartup;
    }

    private void OnLogLine(string line)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (_logBuffer.Length > 0)
                _logBuffer.AppendLine();
            _logBuffer.Append(line);
            const int max = 12000;
            if (_logBuffer.Length > max)
            {
                var s = _logBuffer.ToString();
                _logBuffer.Clear();
                _logBuffer.Append(s.AsSpan(Math.Max(0, s.Length - max)));
            }

            LogText = _logBuffer.ToString();
        });
    }

    private void ApplySettings(FtpAppSettings cfg)
    {
        FtpHost = cfg.FtpHost;
        FtpPort = cfg.FtpPort;
        UsePassive = cfg.UsePassive;
        UserName = cfg.UserName;
        Password = cfg.Password;
        LocalFolder = cfg.LocalFolder;
        IntervalMinutes = cfg.IntervalMinutes <= 0 ? 30 : cfg.IntervalMinutes;
        AcceptAnyCertificate = cfg.AcceptAnyCertificate;
        BackgroundScheduledSync = cfg.BackgroundScheduledSync;

        SelectedEncryptionOption = FtpEncryptionOptionList.All.FirstOrDefault(o => o.Kind == cfg.Encryption)
                                   ?? FtpEncryptionOptionList.All[0];

        Downloads.Clear();
        foreach (var d in cfg.Downloads)
            Downloads.Add(DownloadItemViewModel.FromModel(d));

        if (Downloads.Count == 0)
            Downloads.Add(new DownloadItemViewModel());
    }

    private FtpAppSettings CollectSettings()
    {
        var s = new FtpAppSettings
        {
            FtpHost = FtpHost.Trim(),
            FtpPort = FtpPort,
            UsePassive = UsePassive,
            UserName = UserName.Trim(),
            Password = Password,
            LocalFolder = LocalFolder.Trim(),
            IntervalMinutes = IntervalMinutes,
            RunAtWindowsStartup = RunAtWindowsStartup,
            BackgroundScheduledSync = BackgroundScheduledSync,
            AcceptAnyCertificate = AcceptAnyCertificate,
            Encryption = SelectedEncryptionOption?.Kind ?? FtpEncryptionKind.Auto,
            Downloads = Downloads.Select(x => x.ToModel()).Where(x => !string.IsNullOrWhiteSpace(x.RemotePath)).ToList(),
        };
        return s;
    }

    public void OnViewAttached()
    {
        TryAppendExistingLogTail();
        _log.Write("Программа запущена.");
        if (WindowsTaskSync.IsWindows && BackgroundScheduledSync && !WindowsTaskSync.IsRegistered())
            _log.Write("В настройках включён фон по планировщику, но задача не найдена — нажмите «Сохранить настройки».");
        RestartTimer();
    }

    private void TryAppendExistingLogTail()
    {
        try
        {
            if (!System.IO.File.Exists(AppPaths.LogPath))
                return;

            var lines = System.IO.File.ReadAllLines(AppPaths.LogPath);
            var take = Math.Min(lines.Length, 80);
            var start = Math.Max(0, lines.Length - take);
            for (var i = start; i < lines.Length; i++)
                OnLogLine(lines[i]);
        }
        catch
        {
            // ignore
        }
    }

    public void OnViewDetached()
    {
        _timer?.Stop();
        _timer = null;
    }

    private void RestartTimer()
    {
        _timer?.Stop();
        var minutes = IntervalMinutes <= 0 ? 30 : IntervalMinutes;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(minutes) };
        _timer.Tick += async (_, _) =>
        {
            try
            {
                await RunSyncSafeAsync();
            }
            catch (Exception ex)
            {
                _log.Write($"Таймер: {ex.Message}");
            }
        };
        _timer.Start();
    }

    partial void OnIntervalMinutesChanged(int value) => RestartTimer();

    [RelayCommand]
    private void SaveConfig()
    {
        var s = CollectSettings();
        ConfigStore.Save(s);
        WindowsAutostart.SetEnabled(RunAtWindowsStartup && WindowsAutostart.IsWindows);

        if (WindowsTaskSync.IsWindows)
        {
            var (ok, msg) = WindowsTaskSync.SetEnabled(BackgroundScheduledSync, IntervalMinutes);
            if (!string.IsNullOrEmpty(msg))
                _log.Write(ok ? $"Планировщик: {msg}" : $"Планировщик: ошибка — {msg}");
        }

        _log.Write("Настройки сохранены.");
        StatusText = "Сохранено";
        RestartTimer();
    }

    [RelayCommand]
    private void AddDownloadRow() => Downloads.Add(new DownloadItemViewModel());

    [RelayCommand]
    private void RemoveDownloadRow(DownloadItemViewModel? row)
    {
        if (row is not null && Downloads.Contains(row))
            Downloads.Remove(row);
    }

    [RelayCommand]
    private async Task DownloadNowAsync() => await RunSyncSafeAsync();

    [RelayCommand]
    private async Task BrowseLocalFolderAsync()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop
            || desktop.MainWindow is null)
            return;

        var folders = await desktop.MainWindow.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions { Title = "Локальная папка для файлов", AllowMultiple = false });

        var first = folders.FirstOrDefault();
        if (first is null)
            return;

        if (first.TryGetLocalPath() is { } local)
            LocalFolder = local;
        else if (first.Path.IsAbsoluteUri)
            LocalFolder = first.Path.LocalPath;
    }

    private async Task RunSyncSafeAsync()
    {
        if (!await _syncGate.WaitAsync(0).ConfigureAwait(true))
        {
            _log.Write("Пропуск: предыдущая синхронизация ещё выполняется.");
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = "Загрузка…";
            var s = CollectSettings();
            await _downloader.SyncAllAsync(s);
            StatusText = "Готово";
        }
        finally
        {
            IsBusy = false;
            _syncGate.Release();
        }
    }
}
