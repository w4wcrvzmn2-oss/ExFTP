using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using ExFTP.Models;

namespace ExFTP.Services;

public static class ConfigStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) },
    };

    public static FtpAppSettings LoadOrDefault()
    {
        AppPaths.EnsureDataDirectory();
        if (!File.Exists(AppPaths.ConfigPath))
            return new FtpAppSettings();

        try
        {
            var json = File.ReadAllText(AppPaths.ConfigPath);
            var loaded = JsonSerializer.Deserialize<FtpAppSettings>(json, JsonOptions);
            return loaded ?? new FtpAppSettings();
        }
        catch
        {
            return new FtpAppSettings();
        }
    }

    public static void Save(FtpAppSettings settings)
    {
        AppPaths.EnsureDataDirectory();
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(AppPaths.ConfigPath, json);
    }
}
