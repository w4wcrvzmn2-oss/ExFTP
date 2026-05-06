using CommunityToolkit.Mvvm.ComponentModel;
using ExFTP.Models;

namespace ExFTP.ViewModels;

public sealed partial class DownloadItemViewModel : ObservableObject
{
    [ObservableProperty] private string _remotePath = "";
    [ObservableProperty] private string _localRelativePath = "";

    public DownloadItem ToModel() => new()
    {
        RemotePath = RemotePath.Trim(),
        LocalRelativePath = LocalRelativePath.Trim(),
    };

    public static DownloadItemViewModel FromModel(DownloadItem m) => new()
    {
        RemotePath = m.RemotePath,
        LocalRelativePath = m.LocalRelativePath,
    };
}
