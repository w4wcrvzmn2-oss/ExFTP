using System;
using System.IO;

namespace ExFTP.Services;

public sealed class DownloadLog
{
    private readonly object _lock = new();

    public event Action<string>? LineAppended;

    public void Write(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}";
        lock (_lock)
        {
            try
            {
                AppPaths.EnsureDataDirectory();
                File.AppendAllText(AppPaths.LogPath, line + Environment.NewLine);
            }
            catch
            {
                // ignore disk errors for file log
            }
        }

        LineAppended?.Invoke(line);
    }
}
