namespace ExFTP.Models;

/// <summary>Режим шифрования соединения (FTPS).</summary>
public enum FtpEncryptionKind
{
    /// <summary>Сервер сам объявляет поддержку TLS — типичный вариант (значение по умолчанию в JSON).</summary>
    Auto = 0,

    /// <summary>Обычный FTP без TLS.</summary>
    None = 1,

    /// <summary>Явный TLS: сначала FTP, затем AUTH TLS (часто порт 21).</summary>
    Explicit = 2,

    /// <summary>Неявный TLS с самого начала (часто порт 990).</summary>
    Implicit = 3,
}
