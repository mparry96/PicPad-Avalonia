using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
using MsBox.Avalonia;
using Path = System.IO.Path;


namespace AvaloniaWPF.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private double windowWidth = 980;

    [ObservableProperty] private double windowHeight = 800;

    [ObservableProperty] private ObservableCollection<UserControlBoxViewModel>? imageBoxUserControlList;


    [ObservableProperty] private WorkSpaceComboBox? selectedWorkSpace;

    [ObservableProperty] private ObservableCollection<WorkSpaceComboBox>? workSpaceCombobox;

    [ObservableProperty] private int itemsPerRow = 3;

    private readonly NewScreenshotWatcher? _screenshotWatcher; // keeps it alive at runtime


    public MainWindowViewModel()
    {
        LoggingWithSerilog.LoggingWithSerilogStart();

        // Load Config to the MainWindow visuals
        var conf = LoadConfigForGui();

        if (!string.IsNullOrEmpty(conf.SelectedWorkSpace?.DirectoryPath))
        {
            LoadImagesFromPath(conf.SelectedWorkSpace.DirectoryPath);
        }

        // IMPORTANT:
        // Do not run FileSystemWatcher inside Avalonia/Rider designer preview.
        // FYI the watcher is clever, so it won't copy pre-existing screenshots from the screenshots folder
        // It only moves new ones that are created whilest the application is open
        if (!Design.IsDesignMode)
        {
            _screenshotWatcher = new NewScreenshotWatcher(this);
            _screenshotWatcher.StartWatchingPictures();
        }
    }

    #region Relay Commands

    [RelayCommand]
    private async Task AddWorkspace()
    {
        var configWorkSpaceWindow = new WorkSpaceConfigWindow
        {
            DataContext =
                new WorkSpaceConfigWindowViewModel("Name Of WorkSpace", "Directory Containing Images"),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        if (owner != null)
            await configWorkSpaceWindow.ShowDialog(owner);


        if (SelectedWorkSpace != null)
            LoadImagesFromPath(SelectedWorkSpace.DirectoryPath); // Load images from the new path
        SaveConfigFromGui();

        // todo pass in workspace rather than the whole MainWindowViewModel,this is messy
        _screenshotWatcher?.MainWindowViewModelInstance = this; // to update the workspace selected here 
    }


    [RelayCommand]
    private async Task ConfigureWorkspace()
    {
        if (SelectedWorkSpace == null) return;

        var configWorkSpaceWindow = new WorkSpaceConfigWindow
        {
            DataContext =
                new WorkSpaceConfigWindowViewModel(SelectedWorkSpace.WorkSpaceId, SelectedWorkSpace.DirectoryPath),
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
            LoadImagesFromPath(SelectedWorkSpace.DirectoryPath); // Load images from the new path
        }
  
        SaveConfigFromGui();
    }


    [RelayCommand]
    public async Task SnipCommand()
    {
        // Quick botch for now, simualte printscreen button
        // The watcher picks up the new image
        await PressPrintScreenAsync();
        return;

        // FYI, this would be the propper way to get a full screenshot for wayland, which then needs cropping to size 
        // await ScreenCapture.FullyScrenShotCapture("/home/mparry/Active Code/FullScreenshot.png");
    }

    public async Task LoadImageToUi(string sourceImagePath)
    {
        await Dispatcher.UIThread.InvokeAsync(() =>
        {
            // Load the new image into the gui, newest at the top left
            ImageBoxUserControlList?.Insert(0, new UserControlBoxViewModel(sourceImagePath)
            {
                SelectedImage = new Bitmap(sourceImagePath),
                ImageCreatedAt = File.GetCreationTime(sourceImagePath)
            });

            MainWindow? mainWindow =
                (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
                ?.MainWindow as MainWindow;

            // mainWindow?.MyScrollViewer.ScrollToEnd();
        });
    }

    // needs the service running via terminal command "ydotoold &"
    private static async Task PressPrintScreenAsync()
    {
        // Start ydotoold if not already running
        if (Process.GetProcessesByName("ydotoold").Length == 0)
            Process.Start(new ProcessStartInfo
            {
                FileName = "bash",
                Arguments = "-c \"ydotoold >/dev/null 2>&1 &\"",
                UseShellExecute = false,
                CreateNoWindow = true
            });
        await Task.Delay(1000);


        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = "ydotool",
            Arguments = "key SysRq",
            UseShellExecute = false
        });

        if (process != null)
            await process.WaitForExitAsync();
    }


    [RelayCommand]
    public async Task PasteCommand()
    {
        var desktop = (IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;
        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Wait);
        await Task.Delay(200);

        if (App.Clipboard != null)
        {
            Bitmap? bitmapFromClipboard = await App.Clipboard.TryGetBitmapAsync();
            string pastedImageName =
                $"Pasted Image {DateTime.Now:yyyy-MM-dd HH-mm-ss-ff}.png";

            if (bitmapFromClipboard != null && SelectedWorkSpace != null)
            {
                // Writes the bitmap image from clipboard to a physical file
                string path = Path.Combine(SelectedWorkSpace.DirectoryPath, pastedImageName);
                await using var stream = File.Create(path);
                bitmapFromClipboard.Save(stream);

                // Loads the new image to the UserControl List
                ImageInfo imgInfo = ImageLoader.GetSingleImage(path, bitmapFromClipboard);
                ImageBoxUserControlList?.Add(new UserControlBoxViewModel(imgInfo.FilePath)
                {
                    SelectedImage = imgInfo.Image,
                    ImageCreatedAt = DateTime.Now
                });
            }
        }

        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Arrow);
    }

    #endregion


    #region OnChange Methods

    partial void OnSelectedWorkSpaceChanged(WorkSpaceComboBox? value)
    {
        SaveConfigFromGui();

        if (!string.IsNullOrEmpty(SelectedWorkSpace?.DirectoryPath))
        {
            // Load Images into the MainWindow's User Controls
            LoadImagesFromPath(SelectedWorkSpace.DirectoryPath);
        }
    }

    #endregion


    #region Private Methods

    private void SaveConfigFromGui()
    {
        JsonConfig jsonConfig = ConfigManager.LoadConfig();

        jsonConfig.WorkSpaces = WorkSpaceCombobox;
        jsonConfig.SelectedWorkSpace = SelectedWorkSpace;

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;

        // WindowResolution will remain unchanged from the LoadConfig result unless the owner window exists
        if (owner != null)
        {
            jsonConfig.WindowResolution = new MainWindowResolution()
            {
                WindowWidth = owner.Width,
                WindowHeight = owner.Height
            };
        }

        ConfigManager.SaveConfig(jsonConfig);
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

        return jsonConfig;
    }

    private void LoadImagesFromPath(string path)
    {
        Dictionary<string, ImageInfo> imagesDict = ImageLoader.GetImages(path);
        ImageBoxUserControlList = [];

        foreach (KeyValuePair<string, ImageInfo> img in imagesDict
                     .OrderByDescending(x => File.GetLastWriteTime(Path.Combine(path, x.Key))))
        {
            ImageBoxUserControlList.Add(new UserControlBoxViewModel(Path.Combine(path, img.Key))
            {
                SelectedImage = img.Value.Image,
                ImageCreatedAt = File.GetLastWriteTime(Path.Combine(path, img.Key))
            });
        }
    }

    #endregion
}