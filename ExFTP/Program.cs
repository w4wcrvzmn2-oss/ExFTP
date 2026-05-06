using System;
using Avalonia;
using ExFTP.Services;

namespace ExFTP;

sealed class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (HeadlessSync.IsSyncArgument(args))
        {
            var code = HeadlessSync.RunAsync().GetAwaiter().GetResult();
            Environment.Exit(code);
            return;
        }

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
