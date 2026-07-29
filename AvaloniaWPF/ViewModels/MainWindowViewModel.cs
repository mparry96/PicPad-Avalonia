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
                new WorkSpaceConfigWindowViewModel("temp","temp"),
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        Window? owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        if (owner != null) await configWorkSpaceWindow.ShowDialog(owner);
        
        string? newWorkSpaceId = (configWorkSpaceWindow.DataContext as WorkSpaceConfigWindowViewModel)
            ?.WorkSpaceToConfigure?.WorkSpaceId;

        string? newWorkSpacePath = (configWorkSpaceWindow.DataContext as WorkSpaceConfigWindowViewModel)
            ?.WorkSpaceToConfigure?.DirectoryPath;

        if (string.IsNullOrEmpty(newWorkSpaceId) || string.IsNullOrEmpty(newWorkSpacePath))
        {
            return;
        }
        
        WorkSpaceComboBox newWsSelected = new WorkSpaceComboBox(newWorkSpaceId, newWorkSpacePath);
        
        WorkSpaceCombobox?.Add(newWsSelected); // Adds the new workspace to the dropdown combobox
        
        SelectedWorkSpace = newWsSelected; // Update currently selected workspace
        
        LoadImagesFromPath(newWorkSpacePath); // Load images from the new path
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


        string? newWorkSpaceId = (configWorkSpaceWindow.DataContext as WorkSpaceConfigWindowViewModel)
            ?.WorkSpaceToConfigure?.WorkSpaceId;

        string? newWorkSpacePath = (configWorkSpaceWindow.DataContext as WorkSpaceConfigWindowViewModel)
            ?.WorkSpaceToConfigure?.DirectoryPath;

        if (string.IsNullOrEmpty(newWorkSpaceId) || string.IsNullOrEmpty(newWorkSpacePath))
        {
            return;
        }

        // Updates the WorkSpace combobox to reflect changes made via the Workspace Config Edit Window
        WorkSpaceComboBox newWsSelected = new WorkSpaceComboBox(newWorkSpaceId, newWorkSpacePath);
        if (SelectedWorkSpace != null && WorkSpaceCombobox != null)
        {
            int index = WorkSpaceCombobox.IndexOf(SelectedWorkSpace);
            WorkSpaceCombobox[index] = newWsSelected;
        }

        SelectedWorkSpace = newWsSelected; // Update currently selected workspace
        LoadImagesFromPath(newWorkSpacePath); // Load images from the new path
        SaveConfigFromGui();
    }


    [RelayCommand]
    public async Task SnipCommand()
    {
        // Quick botch for now, simualte printscreen button
        // The watcher picks up the new image
        await PressPrintScreenAsync(); 
        return;

        // ToDo The propper way to get a full screenshot for wayland, which needs cropping to size 
        await ScreenCapture.FullyScrenShotCapture("/home/mparry/Active Code/FullScreenshot.png");
    }

    public void LoadImageToUi(string sourceImagePath)
    {
        // Load the new image into the gui
        ImageBoxUserControlList?.Add(new UserControlBoxViewModel(sourceImagePath)
        {
            SelectedImage = new Bitmap(sourceImagePath)
        });
        
        Console.WriteLine($"Count after: {ImageBoxUserControlList?.Count}");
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
                    SelectedImage = imgInfo.Image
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

        foreach (KeyValuePair<string, ImageInfo> img in imagesDict)
        {
            ImageBoxUserControlList.Add(new UserControlBoxViewModel(Path.Combine(path, img.Key))
            {
                SelectedImage = img.Value.Image
            });
        }
    }

    #endregion
}