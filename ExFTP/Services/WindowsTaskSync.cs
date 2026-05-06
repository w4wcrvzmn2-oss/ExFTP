using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.TaskScheduler;

namespace ExFTP.Services;

/// <summary>Регистрация задачи планировщика Windows: периодический запуск ExFTP.exe --sync.</summary>
[SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
public static class WindowsTaskSync
{
    public const string TaskName = "ExFTP-ScheduledSync";

    public static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public static bool IsRegistered()
    {
        if (!IsWindows)
            return false;

        try
        {
            using var ts = new TaskService();
            return ts.GetTask(TaskName) != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Включить или выключить задачу. Интервал — между запусками <c>--sync</c>.</summary>
    public static (bool ok, string? message) SetEnabled(bool enabled, int intervalMinutes)
    {
        if (!IsWindows)
            return (true, null);

        var exe = GetExecutablePath();
        if (string.IsNullOrEmpty(exe))
            return (false, "Не удалось определить путь к ExFTP.exe.");

        intervalMinutes = Math.Clamp(intervalMinutes <= 0 ? 30 : intervalMinutes, 1, 10080);
        var workDir = Path.GetDirectoryName(exe) ?? "";

        try
        {
            using var ts = new TaskService();

            if (ts.GetTask(TaskName) != null)
                ts.RootFolder.DeleteTask(TaskName, exceptionOnNotExists: false);

            if (!enabled)
                return (true, "Задача планировщика удалена.");

            var td = ts.NewTask();
            td.RegistrationInfo.Description = "ExFTP: загрузка файлов с FTP (--sync), работает при закрытом окне.";
            td.Settings.DisallowStartIfOnBatteries = false;
            td.Settings.StopIfGoingOnBatteries = false;
            td.Settings.ExecutionTimeLimit = TimeSpan.Zero;

            td.Principal.LogonType = TaskLogonType.InteractiveToken;

            var trigger = new LogonTrigger { Enabled = true };
            trigger.Repetition.Interval = TimeSpan.FromMinutes(intervalMinutes);
            trigger.Repetition.Duration = TimeSpan.FromDays(36525);
            trigger.Repetition.StopAtDurationEnd = false;
            td.Triggers.Add(trigger);

            td.Actions.Add(new ExecAction(exe, "--sync", workDir));

            ts.RootFolder.RegisterTaskDefinition(
                TaskName,
                td,
                TaskCreation.CreateOrUpdate,
                userId: null,
                password: null,
                logonType: TaskLogonType.InteractiveToken);

            return (true, $"Задача создана: каждые {intervalMinutes} мин после входа в Windows.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    private static string? GetExecutablePath()
    {
        var main = Process.GetCurrentProcess().MainModule?.FileName;
        if (!string.IsNullOrEmpty(main) && File.Exists(main))
            return main;

        return Environment.ProcessPath;
    }
}
