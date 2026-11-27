using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    [ObservableProperty] private double windowWidth = 980;

    [ObservableProperty] private double windowHeight = 800;

    [ObservableProperty] private ObservableCollection<UserControlBoxViewModel>? imageBoxUserControlList;

    [ObservableProperty] private bool showIntroMessage = false;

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

        try
        {
            List<UserControlBoxViewModel> images = await Task.Run(() =>
                ImageLoader.GetImages(path)
                    .OrderByDescending(image => File.GetLastWriteTime(image.Value.FilePath))
                    .Select(image =>
                    {
                        var imageBox = new UserControlBoxViewModel();
                        imageBox.LoadImageIntoUserControlBox(image.Value.FilePath);
                        return imageBox;
                    })
                    .ToList());

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (loadVersion == _workspaceLoadVersion)
                    ImageBoxUserControlList = new ObservableCollection<UserControlBoxViewModel>(images);
            });
        }
        catch (Exception ex)
        {
            LoggingWithSerilog.Logger($"Failed to load images from workspace: {path}", ex);
        }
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