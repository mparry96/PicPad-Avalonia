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
    [ObservableProperty] private ObservableCollection<UserControlBoxViewModel> imageBoxUserControlList;

    [ObservableProperty] private ObservableCollection<BoxSizeCombobox> boxSizeCombobox;

    [ObservableProperty] private BoxSizeCombobox? selectedBoxSize;

    [ObservableProperty] private ObservableCollection<WorkSpaceComboBox> workSpaceCombobox;

    [ObservableProperty] private WorkSpaceComboBox? selectedWorkSpace;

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
        BoxSizeCombobox = PopulateBoxSizes.PopulateBoxSizeCombobox(); // populates sizes combobox 400x300 etc

        // Sets initial selected User Control size
        int idInitialBoxSize = 1;
        foreach (BoxSizeCombobox sizeCombobox in BoxSizeCombobox)
        {
            if (sizeCombobox.Id == idInitialBoxSize)
            {
                SelectedBoxSize = sizeCombobox;
            }
        }

        // Load Images into the MainWindow's User Controls
        Dictionary<string, ImageInfo> imagesDict = ImageLoader.GetImages("/home/mparry/Pictures/Screenshots");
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

        // Populate workspaces combobox
        var workspaces = new List<WorkSpaceComboBox>(); // Temporary variable, pre "Order by"
        HashSet<string> addedWorkspaces = []; // prevents duplicates

        foreach (var img in imagesDict)
        {
            if (string.IsNullOrEmpty(img.Value.FolderName)) continue;

            if (addedWorkspaces.Add(img.Value.FolderName))
            {
                workspaces.Add(new WorkSpaceComboBox(img.Value.FolderName, "/home/mparry/Pictures/Screenshots"));
            }
        }

        WorkSpaceCombobox = new ObservableCollection<WorkSpaceComboBox>(
            workspaces.OrderBy(x => x.WorkSpaceId, StringComparer.OrdinalIgnoreCase)
        );


        // Sets initial selected WorkSpace
        string initialWorkspace = "Default";
        foreach (var ws in WorkSpaceCombobox)
        {
            if (ws.WorkSpaceId == initialWorkspace)
            {
                SelectedWorkSpace = ws;
            }
        }
    }
}