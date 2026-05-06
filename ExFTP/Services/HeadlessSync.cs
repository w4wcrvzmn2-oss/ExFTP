using System;
using System.Linq;
using System.Threading.Tasks;

namespace ExFTP.Services;

/// <summary>Однократная синхронизация без UI (аргумент командной строки <c>--sync</c>).</summary>
public static class HeadlessSync
{
    public static async Task<int> RunAsync()
    {
        try
        {
            AppPaths.EnsureDataDirectory();
            var log = new DownloadLog();
            log.Write("Режим --sync: старт.");
            var cfg = ConfigStore.LoadOrDefault();
            var downloader = new FtpDownloader(log);
            await downloader.SyncAllAsync(cfg).ConfigureAwait(false);
            log.Write("Режим --sync: готово.");
            return 0;
        }
        catch (Exception ex)
        {
            try
            {
                AppPaths.EnsureDataDirectory();
                await System.IO.File.AppendAllTextAsync(
                    AppPaths.LogPath,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  --sync фатальная ошибка: {ex}{Environment.NewLine}");
            }
            catch
            {
                // ignore
            }

            return 1;
        }
    }

    public static bool IsSyncArgument(string[] args) =>
        args.Any(a => string.Equals(a, "--sync", StringComparison.OrdinalIgnoreCase));
}
