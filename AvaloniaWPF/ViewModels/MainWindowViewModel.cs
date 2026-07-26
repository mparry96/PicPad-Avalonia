using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Shapes;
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

    [ObservableProperty] private ObservableCollection<BoxSizeCombobox> boxSizeCombobox;

    [ObservableProperty] private BoxSizeCombobox? selectedBoxSize;

    [ObservableProperty] private WorkSpaceComboBox? selectedWorkSpace;

    [ObservableProperty] private ObservableCollection<WorkSpaceComboBox>? workSpaceCombobox;


    public MainWindowViewModel()
    {
        LoggingWithSerilog.LoggingWithSerilogStart();

        // populates sizes combobox 400x300 etc
        BoxSizeCombobox = PopulateBoxSizes.PopulateBoxSizeCombobox();

        // Load Config to the MainWindow visuals
        var conf = LoadConfigForGui();

        if (!string.IsNullOrEmpty((conf.SelectedWorkSpace?.DirectoryPath)))
        {
            LoadImagesFromPath(conf.SelectedWorkSpace.DirectoryPath);
        }
    }

    #region Relay Commands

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

    #endregion


    #region OnChange Methods

    partial void OnWindowWidthChanged(double value)
    {
        SaveConfigFromGui();
    }

    partial void OnWindowHeightChanged(double value)
    {
        SaveConfigFromGui();
    }

    partial void OnSelectedWorkSpaceChanged(WorkSpaceComboBox? value)
    {
        SaveConfigFromGui();

        if (!string.IsNullOrEmpty(SelectedWorkSpace?.DirectoryPath))
        {
            // Load Images into the MainWindow's User Controls
            LoadImagesFromPath(SelectedWorkSpace.DirectoryPath);
        }
    }

    partial void OnSelectedBoxSizeChanged(BoxSizeCombobox? value)
    {
        if (value == null) return;

        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract 
        if (ImageBoxUserControlList is null) return; // This is needed to check if it's been initialized

        foreach (var uc in ImageBoxUserControlList)
        {
            uc.Height4to3 = value.BoxHeight;
            uc.Width4to3 = value.BoxWidth;
        }

        SaveConfigFromGui();
    }

    #endregion


    #region Private Methods

    private void SaveConfigFromGui()
    {
        JsonConfig jsonConfig = ConfigManager.LoadConfig();

        jsonConfig.WorkSpaces = WorkSpaceCombobox;
        jsonConfig.SelectedWorkSpace = SelectedWorkSpace;
        jsonConfig.BoxSizeId = SelectedBoxSize?.Id ?? 1;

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

        foreach (var bs in BoxSizeCombobox)
        {
            if (bs.Id == jsonConfig.BoxSizeId)
            {
                SelectedBoxSize = bs;
            }
        }

        SelectedBoxSize ??= BoxSizeCombobox[0];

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
            if (SelectedBoxSize != null)
            {
                ImageBoxUserControlList.Add(new UserControlBoxViewModel(Path.Combine(path, img.Key))
                {
                    Width4to3 = SelectedBoxSize.BoxWidth,
                    Height4to3 = SelectedBoxSize.BoxHeight,
                    SelectedImage = img.Value.Image
                });
            }
        }
    }

    #endregion
}