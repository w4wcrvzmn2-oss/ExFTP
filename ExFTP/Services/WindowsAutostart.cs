using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ExFTP.Services;

[SuppressMessage("Interoperability", "CA1416:Validate platform compatibility")]
public static class WindowsAutostart
{
    private const string RegistryValueName = "ExFTP";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public static bool IsWindows => RuntimeInformation.IsOSPlatform(OSPlatform.Windows);

    public static bool IsEnabled()
    {
        if (!IsWindows)
            return false;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var value = key?.GetValue(RegistryValueName) as string;
            return !string.IsNullOrEmpty(value);
        }
        catch
        {
            return false;
        }
    }

    public static void SetEnabled(bool enabled)
    {
        if (!IsWindows)
            return;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                             ?? Registry.CurrentUser.CreateSubKey(RunKeyPath);

            if (key is null)
                return;

            if (enabled)
            {
                var exe = GetExecutablePath();
                if (string.IsNullOrEmpty(exe))
                    return;

                var quoted = exe.Contains(' ', StringComparison.Ordinal) ? $"\"{exe}\"" : exe;
                key.SetValue(RegistryValueName, quoted);
            }
            else
            {
                try
                {
                    key.DeleteValue(RegistryValueName, throwOnMissingValue: false);
                }
                catch
                {
                    // ignore
                }
            }
        }
        catch
        {
            // ignore registry errors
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
