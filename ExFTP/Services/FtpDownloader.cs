using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using ExFTP.Models;
using FluentFTP;

namespace ExFTP.Services;

public sealed class FtpDownloader
{
    private readonly DownloadLog _log;

    public FtpDownloader(DownloadLog log) => _log = log;

    public async Task SyncAllAsync(FtpAppSettings settings, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(settings.FtpHost))
        {
            _log.Write("Ошибка: не указан FTP-хост.");
            return;
        }

        if (string.IsNullOrWhiteSpace(settings.LocalFolder))
        {
            _log.Write("Ошибка: не указана локальная папка.");
            return;
        }

        if (settings.Downloads.Count == 0)
        {
            _log.Write("Нет файлов в списке загрузки.");
            return;
        }

        Directory.CreateDirectory(settings.LocalFolder);
        var port = settings.FtpPort <= 0 ? 21 : settings.FtpPort;

        await using var client = new AsyncFtpClient(settings.FtpHost, settings.UserName, settings.Password, port);
        client.Config.EncryptionMode = MapEncryption(settings.Encryption);
        client.Config.ValidateAnyCertificate = settings.AcceptAnyCertificate;
        client.Config.DataConnectionType = settings.UsePassive
            ? FtpDataConnectionType.AutoPassive
            : FtpDataConnectionType.PORT;

        try
        {
            await client.Connect(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _log.Write($"Ошибка подключения FTP: {ex.Message}");
            return;
        }

        foreach (var item in settings.Downloads)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(item.RemotePath))
            {
                _log.Write("Пропуск: пустой удалённый путь.");
                continue;
            }

            var localRel = string.IsNullOrWhiteSpace(item.LocalRelativePath)
                ? Path.GetFileName(item.RemotePath.TrimEnd('/').Replace('\\', '/'))
                : item.LocalRelativePath.Replace('\\', Path.DirectorySeparatorChar);

            var localFull = Path.Combine(settings.LocalFolder, localRel);
            var localDir = Path.GetDirectoryName(localFull);
            if (!string.IsNullOrEmpty(localDir))
                Directory.CreateDirectory(localDir);

            var remote = NormalizeRemotePath(item.RemotePath);

            try
            {
                var status = await client.DownloadFile(
                        localFull,
                        remote,
                        FtpLocalExists.Overwrite,
                        FtpVerify.None,
                        progress: null,
                        token: cancellationToken)
                    .ConfigureAwait(false);
                if (status == FtpStatus.Success)
                    _log.Write($"OK: {remote} → {localFull}");
                else
                    _log.Write($"Ошибка {remote}: статус {status}");
            }
            catch (Exception ex)
            {
                _log.Write($"Ошибка {remote}: {ex.Message}");
            }
        }

        if (client.IsConnected)
            await client.Disconnect(cancellationToken).ConfigureAwait(false);
    }

    private static string NormalizeRemotePath(string remote)
    {
        var r = remote.Trim().Replace('\\', '/');
        return r.StartsWith('/') ? r : "/" + r;
    }

    private static FtpEncryptionMode MapEncryption(FtpEncryptionKind kind) =>
        kind switch
        {
            FtpEncryptionKind.None => FtpEncryptionMode.None,
            FtpEncryptionKind.Auto => FtpEncryptionMode.Auto,
            FtpEncryptionKind.Explicit => FtpEncryptionMode.Explicit,
            FtpEncryptionKind.Implicit => FtpEncryptionMode.Implicit,
            _ => FtpEncryptionMode.Auto,
        };
}
