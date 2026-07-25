using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaWPF.Helper;
using AvaloniaWPF.Models;
using AvaloniaWPF.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<UserControlBoxViewModel>? imageBoxUserControlList;

    [ObservableProperty] private ObservableCollection<BoxSizeCombobox> boxSizeCombobox;

    [ObservableProperty] private BoxSizeCombobox? selectedBoxSize;

    [ObservableProperty] private WorkSpaceComboBox? selectedWorkSpace;

    [ObservableProperty] private ObservableCollection<WorkSpaceComboBox>? workSpaceCombobox;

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

        if (owner != null)
        {
            await configWorkSpaceWindow.ShowDialog(owner);
        }


      
   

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
        if (SelectedWorkSpace != null)
        {
            int index = WorkSpaceCombobox.IndexOf(SelectedWorkSpace);
            WorkSpaceCombobox[index] = newWsSelected;
        }
        SelectedWorkSpace = newWsSelected; // Update currently selected workspace
        LoadImagesFromPath(newWorkSpacePath); // Load images from the new path

        SaveConfig();

    }

    private void SaveConfig()
    {
        // Save changes to config
        JsonConfig jsonConfig = new JsonConfig()
        {
            WorkSpaces = WorkSpaceCombobox,
            SelectedWorkSpace = SelectedWorkSpace
        };
        ConfigManager.SaveConfig(jsonConfig);
    }


    partial void OnSelectedWorkSpaceChanged(WorkSpaceComboBox? value)
    {
        SaveConfig();
        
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
    }


    public MainWindowViewModel()
    {
        LoggingWithSerilog.LoggingWithSerilogStart();
        
        // Load Config to the MainWindow visuals
        var jsonConfig = ConfigManager.LoadConfig();
        if (jsonConfig.WorkSpaces != null)
        {
            WorkSpaceCombobox = jsonConfig.WorkSpaces;
        }
        if (jsonConfig.SelectedWorkSpace != null)
        {
            if (WorkSpaceCombobox != null)
                foreach (var ws in WorkSpaceCombobox)
                {
                    if (ws.WorkSpaceId == jsonConfig.SelectedWorkSpace.WorkSpaceId)
                    {
                        SelectedWorkSpace = ws;
                    }
                }
        }
        
        // populates sizes combobox 400x300 etc
        BoxSizeCombobox = PopulateBoxSizes.PopulateBoxSizeCombobox(); 

        // Sets initial selected User Control size
        int idInitialBoxSize = 1;
        foreach (BoxSizeCombobox sizeCombobox in BoxSizeCombobox)
        {
            if (sizeCombobox.Id == idInitialBoxSize)
            {
                SelectedBoxSize = sizeCombobox;
            }
        }
    }

    private void LoadImagesFromPath(string path)
    {
        Dictionary<string, ImageInfo> imagesDict = ImageLoader.GetImages(path);
        ImageBoxUserControlList = new ObservableCollection<UserControlBoxViewModel>();

        foreach (var img in imagesDict)
        {
            if (SelectedBoxSize != null)
            {
                ImageBoxUserControlList.Add(new UserControlBoxViewModel()
                {
                    Width4to3 = SelectedBoxSize.BoxWidth,
                    Height4to3 = SelectedBoxSize.BoxHeight,
                    SelectedImage = img.Value.Image
                });
            }
        }
    }

    // private void PopulateWorkspaces()
    // {
    //     // Populate workspaces combobox
    //     var workspaces = new List<WorkSpaceComboBox>(); // Temporary variable, pre "Order by"
    //     HashSet<string> addedWorkspaces = []; // prevents duplicates
    //
    //     workspaces.Add(new WorkSpaceComboBox("WK1", "/home/mparry/Pictures/Screenshots/temp/WK1/"));
    //     workspaces.Add(new WorkSpaceComboBox("WK2", "/home/mparry/Pictures/Screenshots/temp/WK2/"));
    //     workspaces.Add(new WorkSpaceComboBox("WK3", "/home/mparry/Pictures/Screenshots/temp/WK3/"));
    //     
    //     WorkSpaceCombobox = new ObservableCollection<WorkSpaceComboBox>(
    //         workspaces.OrderBy(x => x.WorkSpaceId, StringComparer.OrdinalIgnoreCase)
    //     );
    // }
}