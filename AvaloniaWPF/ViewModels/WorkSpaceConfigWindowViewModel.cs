using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using AvaloniaWPF.Helper;
using AvaloniaWPF.Models;
using CommunityToolkit.Mvvm.Input;


namespace AvaloniaWPF.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

[SuppressMessage("ReSharper", "UsePatternMatching")]
public partial class WorkSpaceConfigWindowViewModel : ViewModelBase
{
    [ObservableProperty] private WorkSpaceComboBox? workSpaceToConfigure;
    
    public event Action? RequestClose;
    
    
    [RelayCommand]
    private async Task BrowseFolder()
    {
        var mainWindow =
            (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;

        if (mainWindow == null)
            return;

        var folders = await mainWindow.StorageProvider.OpenFolderPickerAsync(
            new FolderPickerOpenOptions
            {
                Title = "Select Workspace Folder",
                AllowMultiple = false
            });

        if (folders.Count > 0)
        {
            WorkSpaceToConfigure?.DirectoryPath = folders[0].Path.LocalPath;
        }
    }




    [RelayCommand]
    public void SaveConfig()
    {
        if (string.IsNullOrEmpty(WorkSpaceToConfigure?.WorkSpaceId) ||
            string.IsNullOrEmpty(WorkSpaceToConfigure?.DirectoryPath))
        {
            return;
        }
        
        if (!Directory.Exists(WorkSpaceToConfigure?.DirectoryPath))
        {
            Alerts.AlertOnWorkSpaceConfigWindow("The File Path must exist");
            return;
        }
        
        MainWindowViewModel? mainWindow = ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow)?.DataContext as MainWindowViewModel;


        if (mainWindow == null) return;
        
        if (mainWindow.WorkSpaceCombobox?.Any(ws =>
                string.Equals(ws.WorkSpaceId,
                    WorkSpaceToConfigure.WorkSpaceId,
                    StringComparison.OrdinalIgnoreCase) ||
                string.Equals(ws.DirectoryPath,
                    WorkSpaceToConfigure.DirectoryPath,
                    StringComparison.OrdinalIgnoreCase)) == true)
        {
            Alerts.AlertOnWorkSpaceConfigWindow("The WorkSpace must be unique");
            return; // workspace name or path already exists
        }
        
        mainWindow.WorkSpaceCombobox
            ?.Add(WorkSpaceToConfigure); // Adds the new workspace to the dropdown combobox on MainWinow

        mainWindow.SelectedWorkSpace = WorkSpaceToConfigure; // Update currently selected workspace
            
        RequestClose?.Invoke();
    }

    [RelayCommand]
    public void DeleteConfig()
    {
        if (string.IsNullOrEmpty(WorkSpaceToConfigure?.WorkSpaceId) ||
            string.IsNullOrEmpty(WorkSpaceToConfigure?.DirectoryPath))
        {
            return;
        }

        if (!Directory.Exists(WorkSpaceToConfigure?.DirectoryPath))
        {
            return;
        }

        MainWindowViewModel? mainWindow = ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow)?.DataContext as MainWindowViewModel;
        
        if (mainWindow == null) return;

        mainWindow.SelectedWorkSpace = null; // Can't have the deleted workspace being the currently selected one

        // Necessary complexity here because WorkSpaceToConfigure is not the same object instance as the one inside WorkSpaceCombobox
        var itemToRemove = mainWindow?.WorkSpaceCombobox?
            .FirstOrDefault(x => x.WorkSpaceId == WorkSpaceToConfigure.WorkSpaceId);

        if (itemToRemove != null)
        {
            mainWindow?.WorkSpaceCombobox?.Remove(itemToRemove);
        }
        
        RequestClose?.Invoke();
    }


    public WorkSpaceConfigWindowViewModel(string id, string path)
    {
        WorkSpaceToConfigure = new WorkSpaceComboBox(id, path);
    }

    public WorkSpaceConfigWindowViewModel()
    {
        // Keep this, the constructor without any parameters seems required for rendering the Xaml preview
    }
}