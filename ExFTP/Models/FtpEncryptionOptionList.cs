using System.Collections.Generic;

namespace ExFTP.Models;

public static class FtpEncryptionOptionList
{
    public static IReadOnlyList<FtpEncryptionOption> All { get; } = new FtpEncryptionOption[]
    {
        new(FtpEncryptionKind.Auto, "Авто (TLS, если сервер поддерживает)"),
        new(FtpEncryptionKind.None, "Без TLS (классический FTP)"),
        new(FtpEncryptionKind.Explicit, "Явный TLS / FTPS (AUTH TLS), обычно порт 21"),
        new(FtpEncryptionKind.Implicit, "Implicit TLS (сразу TLS), обычно порт 990"),
    };
}

public sealed record FtpEncryptionOption(FtpEncryptionKind Kind, string Caption);
