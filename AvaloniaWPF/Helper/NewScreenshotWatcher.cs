using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Helper;

public sealed class NewScreenshotWatcher : IDisposable
{
    private readonly MainWindowViewModel _mainWindowViewModel;
    private FileSystemWatcher? _watcher;

    private const string ScreenshotsPath = "/home/mparry/Pictures/Screenshots/";

    public NewScreenshotWatcher(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;
    }

    public void StartWatchingPictures()
    {
        _watcher = new FileSystemWatcher(ScreenshotsPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.CreationTime | NotifyFilters.Size,
            Filter = "*.*"
        };

        _watcher.Created += OnFileCreated;
        _watcher.EnableRaisingEvents = true;
    }

    private async void OnFileCreated(object sender, FileSystemEventArgs e)
    {
        string ext = Path.GetExtension(e.FullPath).ToLowerInvariant();

        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            return;

        await WaitUntilFileIsReady(e.FullPath);

        string? destPath = await Dispatcher.UIThread.InvokeAsync(() =>
            _mainWindowViewModel.SelectedWorkSpace?.DirectoryPath);

        if (string.IsNullOrWhiteSpace(destPath))
            return;

        Directory.CreateDirectory(destPath);

        string newFileName = $"{Guid.NewGuid()}{ext}";
        string newFilePath = Path.Combine(destPath, newFileName);

        File.Move(e.FullPath, newFilePath);

        await Dispatcher.UIThread.InvokeAsync(() => { _mainWindowViewModel.LoadImageToUi(newFilePath); });
    }

    private static async Task WaitUntilFileIsReady(string path)
    {
        for (int i = 0; i < 50; i++)
        {
            try
            {
                await using FileStream stream = File.Open(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.None);

                if (stream.Length > 0)
                    return;
            }
            catch
            {
                await Task.Delay(100);
            }
        }
    }

    public void Dispose()
    {
        if (_watcher == null) return;
        
        _watcher.Created -= OnFileCreated;
        _watcher.Dispose();
    }
}