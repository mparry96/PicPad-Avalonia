using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using AvaloniaWPF.Helper;
using AvaloniaWPF.Models;
using AvaloniaWPF.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Path = System.IO.Path;


namespace AvaloniaWPF.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    private static readonly TimeSpan MinimumLoadingScreenDuration = TimeSpan.FromMilliseconds(1000);

    [ObservableProperty] private double windowWidth = 980;

    [ObservableProperty] private double windowHeight = 800;

    [ObservableProperty] private ObservableCollection<UserControlBoxViewModel>? imageBoxUserControlList;

    [ObservableProperty] private ObservableCollection<ImageRowViewModel> imageRows = [];

    [ObservableProperty] private bool showIntroMessage = false;

    [ObservableProperty] private bool isLoadingImages;

    [ObservableProperty] private double imageLoadingProgress;

    [ObservableProperty] private string imageLoadingStatus = "Finding images...";

    [ObservableProperty] private bool leftButtonsEnabled = false;

    [ObservableProperty] private WorkSpaceComboBox? selectedWorkSpace;

    [ObservableProperty] private ObservableCollection<WorkSpaceComboBox>? workSpaceCombobox = new();

    [ObservableProperty] private int itemsPerRow = 2;
    
    [ObservableProperty] private int delayValue = 0;

    private readonly NewScreenshotWatcher? _screenshotWatcher; // keeps it alive at runtime

    private CancellationTokenSource? _saveCts;

    private int _workspaceLoadVersion;

    private static JsonConfig JsonConfigCached = new();


    public MainWindowViewModel()
    {
        // axaml preview actually runs the code, so this prevents funky behavior with Watcher and JSON config
        if (Design.IsDesignMode) return;

        LoggingWithSerilog.LoggingWithSerilogStart();

        // Load Config to the MainWindow visuals
        JsonConfigCached = LoadConfigForGui();

        if (JsonConfigCached.WorkSpaces is null or { Count: 0 })
        {
            ShowIntroMessage = true;
        }

        if (SelectedWorkSpace == null)
        {
            LeftButtonsEnabled = false;
        }


        _screenshotWatcher = new NewScreenshotWatcher(this);
        _screenshotWatcher.StartWatchingPictures();
    }

    #region Relay Commands

    [RelayCommand]
    private void OpenWorkspace()
    {
        string? configLocationFolder = SelectedWorkSpace?.DirectoryPath;

        if (!string.IsNullOrEmpty(configLocationFolder))
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = configLocationFolder,
                UseShellExecute = true
            });
        }
    }

    [RelayCommand]
    private async Task AddWorkspace()
    {
        var configWorkSpaceWindow = new WorkSpaceConfigWindow
        {
            DataContext =
                new WorkSpaceConfigWindowViewModel() { Title = "Add WorkSpace" },
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        if (owner != null)
            await configWorkSpaceWindow.ShowDialog(owner);

        if (SelectedWorkSpace != null)
            _ = LoadImagesFromPathAsync(SelectedWorkSpace.DirectoryPath);
        SaveConfigFromGui();
    }


    [RelayCommand]
    private async Task ConfigureWorkspace()
    {
        if (SelectedWorkSpace == null) return;

        var configWorkSpaceWindow = new WorkSpaceConfigWindow
        {
            DataContext =
                new WorkSpaceConfigWindowViewModel()
                {
                    WorkSpaceIdObservable = SelectedWorkSpace.WorkSpaceId,
                    DirectoryPathObservable = SelectedWorkSpace.DirectoryPath
                },
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        if (owner != null) await configWorkSpaceWindow.ShowDialog(owner);


        // The workspace being deleted also sets the Selected WorkSpace as null
        if (SelectedWorkSpace == null)
        {
            ImageBoxUserControlList = [];
        }
        else
        {
            _ = LoadImagesFromPathAsync(SelectedWorkSpace.DirectoryPath);
        }

        SaveConfigFromGui();
    }


    [RelayCommand]
    public async Task SnipCommand()
    {
        var desktop = (IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;

        bool alreadyMinimized = false || desktop.MainWindow?.WindowState == WindowState.Minimized;

        if (!alreadyMinimized)
        {
            desktop.MainWindow?.Hide();
            if (DelayValue < 1)
            {
                await Task.Delay(200); // Ensure window is actually hidden before taking screenshot
            }
        }
        
        await Task.Delay(DelayValue * 1000); 
        
        // No longer using ydotoold to simulate key presses, this is better
        Process.Start(new ProcessStartInfo
        {
            FileName = "gdbus",
            Arguments =
                "call --session " +
                "--dest org.freedesktop.portal.Desktop " +
                "--object-path /org/freedesktop/portal/desktop " +
                "--method org.freedesktop.portal.Screenshot.Screenshot " +
                "'' " +
                "\"{'interactive': <true>}\"",
            UseShellExecute = false
        });
        

        if (!alreadyMinimized) // Don't show the window if already hidden when snip is taken (via tray or keyboard shortcut)
        {
            desktop.MainWindow?.Show();
        }

        // FYI, this would be the propper way to get a full screenshot for wayland, which then needs cropping to size 
        // await ScreenCapture.FullyScrenShotCapture("/home/mparry/Active Code/FullScreenshot.png");
    }

    public async Task LoadImageToUi(string sourceImagePath)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            ImageBoxUserControlList ??= [];

            if (ImageBoxUserControlList.Any(image =>
                    PathsReferToSameFile(image.ImagePath, sourceImagePath)))
            {
                return;
            }

            var imgBoxUc = new UserControlBoxViewModel();
            imgBoxUc.LoadImageIntoUserControlBox(sourceImagePath);

            // Load the new image into the gui, newest at the top left
            ImageBoxUserControlList?.Insert(0, imgBoxUc);
        });
    }

    private static bool PathsReferToSameFile(string firstPath, string secondPath)
    {
        StringComparison comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        return string.Equals(
            Path.GetFullPath(firstPath),
            Path.GetFullPath(secondPath),
            comparison);
    }


    [RelayCommand]
    public async Task PasteCommand()
    {
        var desktop = (IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;
        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Wait);
        try
        {
            await Task.Delay(200);

            if (App.Clipboard != null)
            {
                Bitmap? bitmapFromClipboard = await App.Clipboard.TryGetBitmapAsync();
                string pastedImageName =
                    $"Pasted Image {DateTime.Now:yyyy-MM-dd HH-mm-ss-ff}.png";

                if (bitmapFromClipboard != null && SelectedWorkSpace != null)
                {
                    string path = Path.Combine(SelectedWorkSpace.DirectoryPath, pastedImageName);
                    await using (var stream = File.Create(path))
                    {
                        bitmapFromClipboard.Save(stream);
                    }

                    await LoadImageToUi(path);
                }
            }
        }
        finally
        {
            desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Arrow);
        }
    }

    #endregion


    #region OnChange Methods

    partial void OnItemsPerRowChanged(int value)
    {
        RebuildImageRows();
        ScheduleSave();
    }

    partial void OnWindowWidthChanged(double value)
    {
        ScheduleSave();
    }

    partial void OnWindowHeightChanged(double value)
    {
        ScheduleSave();
    }

    partial void OnSelectedWorkSpaceChanged(WorkSpaceComboBox? value)
    {
        SaveConfigFromGui();

        ShowIntroMessage = false;

        LeftButtonsEnabled = value != null;


        if (!string.IsNullOrEmpty(SelectedWorkSpace?.DirectoryPath))
        {
            _ = LoadImagesFromPathAsync(SelectedWorkSpace.DirectoryPath);
        }
        else
        {
            Interlocked.Increment(ref _workspaceLoadVersion);
            ImageBoxUserControlList = [];
            IsLoadingImages = false;
        }
    }

    public bool ImageListVisible => !IsLoadingImages;

    partial void OnIsLoadingImagesChanged(bool value)
    {
        OnPropertyChanged(nameof(ImageListVisible));
    }

    partial void OnImageBoxUserControlListChanged(
        ObservableCollection<UserControlBoxViewModel>? oldValue,
        ObservableCollection<UserControlBoxViewModel>? newValue)
    {
        if (oldValue != null)
            oldValue.CollectionChanged -= OnImageBoxUserControlListCollectionChanged;
        if (newValue != null)
            newValue.CollectionChanged += OnImageBoxUserControlListCollectionChanged;

        RebuildImageRows();
    }

    private void OnImageBoxUserControlListCollectionChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        RebuildImageRows();
    }

    private void RebuildImageRows()
    {
        var rows = new ObservableCollection<ImageRowViewModel>();
        if (ImageBoxUserControlList != null)
        {
            int columns = Math.Max(1, ItemsPerRow);
            for (int i = 0; i < ImageBoxUserControlList.Count; i += columns)
            {
                var rowImages = new ObservableCollection<UserControlBoxViewModel>();
                int rowEnd = Math.Min(i + columns, ImageBoxUserControlList.Count);
                for (int imageIndex = i; imageIndex < rowEnd; imageIndex++)
                    rowImages.Add(ImageBoxUserControlList[imageIndex]);
                rows.Add(new ImageRowViewModel(rowImages, columns));
            }
        }

        ImageRows = rows;
    }


    #endregion


    #region Private Methods

    private void SaveConfigFromGui()
    {
        // ensures JsonConfigCached is in sync with the UI observable object changes
        JsonConfigCached.WorkSpaces = WorkSpaceCombobox;
        JsonConfigCached.SelectedWorkSpace = SelectedWorkSpace;
        JsonConfigCached.ItemsPerRow = ItemsPerRow;

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;

        // WindowResolution will remain unchanged from the LoadConfig result unless the owner window exists
        if (owner != null)
        {
            JsonConfigCached.WindowResolution = new MainWindowResolution()
            {
                WindowWidth = owner.Width,
                WindowHeight = owner.Height
            };
        }

        ConfigManager.SaveConfig(JsonConfigCached);
    }

    private JsonConfig LoadConfigForGui()
    {
        JsonConfig jsonConfig = ConfigManager.LoadConfig();
        if (jsonConfig.WorkSpaces != null)
        {
            WorkSpaceCombobox = jsonConfig.WorkSpaces;
        }

        if (WorkSpaceCombobox != null && jsonConfig.SelectedWorkSpace != null)
        {
            foreach (WorkSpaceComboBox ws in WorkSpaceCombobox)
            {
                if (ws.WorkSpaceId == jsonConfig.SelectedWorkSpace.WorkSpaceId)
                {
                    SelectedWorkSpace = ws;
                }
            }
        }

        WindowWidth = jsonConfig.WindowResolution?.WindowWidth ?? 980;
        WindowHeight = jsonConfig.WindowResolution?.WindowHeight ?? 800;
        ItemsPerRow = jsonConfig.ItemsPerRow;

        return jsonConfig;
    }

    private async Task LoadImagesFromPathAsync(string path)
    {
        int loadVersion = Interlocked.Increment(ref _workspaceLoadVersion);
        var loadingStarted = Stopwatch.StartNew();

        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            if (loadVersion != _workspaceLoadVersion)
                return;

            ImageBoxUserControlList = [];
            ImageLoadingProgress = 0;
            ImageLoadingStatus = "Finding images...";
            IsLoadingImages = true;
        });

        if (loadVersion != Volatile.Read(ref _workspaceLoadVersion))
            return;

        try
        {
            List<UserControlBoxViewModel> images = await Task.Run(async () =>
            {
                var imageFiles = ImageLoader.GetImages(path)
                    .OrderByDescending(image => File.GetLastWriteTime(image.Value.FilePath))
                    .ToList();
                int totalImages = imageFiles.Count;

                await Dispatcher.UIThread.InvokeAsync(() =>
                {
                    if (loadVersion != _workspaceLoadVersion)
                        return;

                    ImageLoadingStatus = $"Preparing images: 0 / {totalImages}";
                });

                var loadedImages = new List<UserControlBoxViewModel>(totalImages);
                for (int i = 0; i < totalImages; i++)
                {
                    if (loadVersion != Volatile.Read(ref _workspaceLoadVersion))
                        break;

                    var image = imageFiles[i];
                    var imageBox = new UserControlBoxViewModel();
                    imageBox.LoadImageIntoUserControlBox(image.Value.FilePath);
                    loadedImages.Add(imageBox);

                    int completedImages = i + 1;
                    int progressInterval = Math.Max(1, totalImages / 100);
                    if (completedImages % progressInterval == 0 || completedImages == totalImages)
                    {
                        await Dispatcher.UIThread.InvokeAsync(() =>
                        {
                            if (loadVersion != _workspaceLoadVersion)
                                return;

                            ImageLoadingProgress = completedImages * 100d / totalImages;
                            ImageLoadingStatus = $"Preparing images: {completedImages} / {totalImages}";
                        });
                    }
                }

                return loadedImages;
            });

            await KeepLoadingScreenVisibleAsync(loadVersion, loadingStarted);

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (loadVersion == _workspaceLoadVersion)
                {
                    ImageBoxUserControlList = new ObservableCollection<UserControlBoxViewModel>(images);
                    IsLoadingImages = false;
                }
            });
        }
        catch (Exception ex)
        {
            LoggingWithSerilog.Logger($"Failed to load images from workspace: {path}", ex);
            await KeepLoadingScreenVisibleAsync(loadVersion, loadingStarted);
            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (loadVersion == _workspaceLoadVersion)
                    IsLoadingImages = false;
            });
        }
    }

    private async Task KeepLoadingScreenVisibleAsync(int loadVersion, Stopwatch loadingStarted)
    {
        if (loadVersion != Volatile.Read(ref _workspaceLoadVersion))
            return;

        TimeSpan remaining = MinimumLoadingScreenDuration - loadingStarted.Elapsed;
        if (remaining > TimeSpan.Zero)
            await Task.Delay(remaining);
    }


    private void ScheduleSave()
    {
        _saveCts?.Cancel();
        _saveCts = new CancellationTokenSource();

        _ = Task.Run(async () =>
        {
            await Task.Delay(500, _saveCts.Token);
            await Dispatcher.UIThread.InvokeAsync(SaveConfigFromGui);
        });
    }

    #endregion
}