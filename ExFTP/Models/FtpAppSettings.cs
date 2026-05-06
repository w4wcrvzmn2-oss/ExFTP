using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ExFTP.Models;

public sealed class FtpAppSettings
{
    public string FtpHost { get; set; } = "";
    public int FtpPort { get; set; } = 21;

    /// <summary>Режим TLS для FTPS.</summary>
    public FtpEncryptionKind Encryption { get; set; }

    /// <summary>Не проверять сертификат TLS (только если доверяете серверу).</summary>
    public bool AcceptAnyCertificate { get; set; }

    public bool UsePassive { get; set; } = true;
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public string LocalFolder { get; set; } = "";

    /// <summary>Интервал для таймера в открытом окне и для задачи планировщика.</summary>
    public int IntervalMinutes { get; set; } = 30;

    public bool RunAtWindowsStartup { get; set; }

    /// <summary>Задача «Планировщика Windows» с аргументом --sync (работает при закрытом окне).</summary>
    public bool BackgroundScheduledSync { get; set; }

    public List<DownloadItem> Downloads { get; set; } = new();
}

public sealed class DownloadItem
{
    /// <summary>Полный путь на FTP, например /reports/2024/file.csv</summary>
    public string RemotePath { get; set; } = "";

    /// <summary>Относительный путь внутри локальной папки; пусто — только имя файла из RemotePath</summary>
    public string LocalRelativePath { get; set; } = "";
}
