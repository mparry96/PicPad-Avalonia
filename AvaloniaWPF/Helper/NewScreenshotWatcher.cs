using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Helper;

public sealed class NewScreenshotWatcher : IDisposable
{
    private readonly MainWindowViewModel _mainWindowViewModel;

    private FileSystemWatcher? _watcher;
    private readonly ConcurrentDictionary<string, byte> _processing = new();
    

    public NewScreenshotWatcher(MainWindowViewModel mainWindowViewModel)
    {
        _mainWindowViewModel = mainWindowViewModel;
    }

    public void StartWatchingPictures()
    {
        if (_watcher != null)
            return;
        
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string screenshotsPath = Path.Combine(home, "Pictures", "Screenshots");

        Directory.CreateDirectory(screenshotsPath);

        _watcher = new FileSystemWatcher(screenshotsPath)
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName |
                           NotifyFilters.CreationTime |
                           NotifyFilters.Size |
                           NotifyFilters.LastWrite,
            Filter = "*.*",
            EnableRaisingEvents = false
        };

        _watcher.Created += OnFileCreated;
        _watcher.Renamed += OnFileRenamed;

        _watcher.EnableRaisingEvents = true;
    }

    private void OnFileCreated(object? sender, FileSystemEventArgs e)
    {
        _ = ProcessScreenshotAsync(e.FullPath);
    }

    private void OnFileRenamed(object? sender, RenamedEventArgs e)
    {
        _ = ProcessScreenshotAsync(e.FullPath);
    }

    private async Task ProcessScreenshotAsync(string originalPath)
    {
        Console.WriteLine($"Processing screenshot: {originalPath}");
        
        string ext = Path.GetExtension(originalPath).ToLowerInvariant();

        if (ext is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            return;

        if (!_processing.TryAdd(originalPath, 0))
            return;

        try
        {
            bool originalReady = await WaitUntilFileIsStable(originalPath);

            if (!originalReady || !File.Exists(originalPath))
                return;

            string? workspacePath = await Dispatcher.UIThread.InvokeAsync(() =>
                _mainWindowViewModel.SelectedWorkSpace?.DirectoryPath);

            if (string.IsNullOrWhiteSpace(workspacePath))
                return;

            Directory.CreateDirectory(workspacePath);

            string newFilePath = originalPath;
            if (!PathsReferToSameDirectory(Path.GetDirectoryName(originalPath)!, workspacePath))
            {
                newFilePath = Path.Combine(
                    workspacePath,
                    $"SS {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff}{ext}");

                while (File.Exists(newFilePath))
                {
                    newFilePath = Path.Combine(
                        workspacePath,
                        $"SS {DateTime.Now:yyyy-MM-dd HH-mm-ss-fff}-{Guid.NewGuid():N}{ext}");
                }

                File.Move(originalPath, newFilePath);
            }

            bool imageReady = await WaitUntilFileIsStable(newFilePath);

            if (!imageReady || !File.Exists(newFilePath))
                return;
            
            await _mainWindowViewModel.LoadImageToUi(newFilePath);

            Console.WriteLine($"Loaded screenshot into UI: {newFilePath}");
        }
        catch (FileNotFoundException)
        {
            // Another process moved/deleted it first.
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Screenshot watcher error: {ex}");
        }
        finally
        {
            _processing.TryRemove(originalPath, out _);
        }
    }

    private static bool PathsReferToSameDirectory(string firstPath, string secondPath)
    {
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return string.Equals(
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(firstPath)),
            Path.TrimEndingDirectorySeparator(Path.GetFullPath(secondPath)),
            comparison);
    }

    private static async Task<bool> WaitUntilFileIsStable(string path)
    {
        long lastLength = -1;
        int stableCount = 0;

        for (int i = 0; i < 100; i++)
        {
            try
            {
                if (!File.Exists(path))
                    return false;

                FileInfo info = new(path);
                long currentLength = info.Length;

                await using FileStream stream = new(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);

                if (currentLength > 0 && currentLength == lastLength)
                {
                    stableCount++;

                    if (stableCount >= 3)
                        return true;
                }
                else
                {
                    stableCount = 0;
                    lastLength = currentLength;
                }
            }
            catch
            {
                stableCount = 0;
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
        _watcher.Renamed -= OnFileRenamed;
        _watcher.Dispose();
        _watcher = null;
    }
}