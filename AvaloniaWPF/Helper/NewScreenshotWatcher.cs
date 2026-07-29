using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Helper;

public sealed class NewScreenshotWatcher : IDisposable
{
    public  MainWindowViewModel MainWindowViewModelInstance;
    private FileSystemWatcher? _watcher;
    

    private readonly ConcurrentDictionary<string, byte> _processing = new();

    private const string ScreenshotsPath = "/home/mparry/Pictures/Screenshots/";

    public NewScreenshotWatcher(MainWindowViewModel mainWindowViewModel)
    {
        MainWindowViewModelInstance = mainWindowViewModel;
    }

    public void StartWatchingPictures()
    {
        if (_watcher != null)
            return;

        _watcher = new FileSystemWatcher(ScreenshotsPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName |
                           NotifyFilters.CreationTime |
                           NotifyFilters.Size,
            Filter = "*.*",
            EnableRaisingEvents = false
        };

        _watcher.Created += OnFileCreated;

        _watcher.EnableRaisingEvents = true;
    }

    private async void OnFileCreated(object? sender, FileSystemEventArgs e)
    {
        string ext = Path.GetExtension(e.FullPath).ToLowerInvariant();

        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            return;

        // Prevent duplicate processing of the same file.
        if (!_processing.TryAdd(e.FullPath, 0))
            return;

        try
        {
            bool ready = await WaitUntilFileIsReady(e.FullPath);

            if (!ready)
                return;

            if (!File.Exists(e.FullPath))
                return;

            string? workspacePath = await Dispatcher.UIThread.InvokeAsync(() =>
                MainWindowViewModelInstance.SelectedWorkSpace?.DirectoryPath);

            if (string.IsNullOrWhiteSpace(workspacePath))
                return;

            Directory.CreateDirectory(workspacePath);

            string newFilePath = Path.Combine(
                workspacePath,
                $"{Guid.NewGuid()}{ext}");

            File.Move(e.FullPath, newFilePath);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                MainWindowViewModelInstance.LoadImageToUi(newFilePath);
            });
        }
        catch (FileNotFoundException)
        {
            // Another process already moved/deleted it.
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Screenshot watcher error: {ex}");
        }
        finally
        {
            _processing.TryRemove(e.FullPath, out _);
        }
    }

    private static async Task<bool> WaitUntilFileIsReady(string path)
    {
        for (int i = 0; i < 100; i++)
        {
            try
            {
                if (!File.Exists(path))
                    return false;

                await using FileStream stream = File.Open(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.None);

                if (stream.Length > 0)
                    return true;
            }
            catch
            {
                // Still being written to.
            }

            await Task.Delay(100);
        }

        return false;
    }

    public void Dispose()
    {
        if (_watcher == null)
            return;

        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnFileCreated;
        _watcher.Dispose();
        _watcher = null;
    }
}