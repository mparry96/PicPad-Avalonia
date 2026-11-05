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
    [ObservableProperty] private string title = "WorkSpace Configuration";

    [ObservableProperty] private string workSpaceIdObservable = string.Empty;

    [ObservableProperty] private string directoryPathObservable = string.Empty;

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
            DirectoryPathObservable = folders[0].Path.LocalPath;
        }
    }


    [RelayCommand]
    public void SaveConfig()
    {
        if (string.IsNullOrEmpty(WorkSpaceIdObservable) ||
            string.IsNullOrEmpty(DirectoryPathObservable))
        {
            return;
        }

        if (!Directory.Exists(DirectoryPathObservable))
        {
            Alerts.AlertOnWorkSpaceConfigWindow("The File Path must exist");
            return;
        }

        MainWindowViewModel? mainWindow =
            ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
                ?.MainWindow)?.DataContext as MainWindowViewModel;


        if (mainWindow == null) return;

        if (Title == "Add WorkSpace") // Only need to check it already exists when adding a new one
        {
            if (mainWindow.WorkSpaceCombobox?.Any(ws =>
                    string.Equals(ws.WorkSpaceId,
                        WorkSpaceIdObservable,
                        StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(ws.DirectoryPath,
                        DirectoryPathObservable,
                        StringComparison.OrdinalIgnoreCase)) == true)
            {
                Alerts.AlertOnWorkSpaceConfigWindow("The WorkSpace must be unique");
                return; // workspace name or path already exists
            }
        }

        WorkSpaceComboBox? newOne;

        if (Title == "Add WorkSpace")
        {
            newOne = new WorkSpaceComboBox()
            {
                WorkSpaceId = WorkSpaceIdObservable,
                DirectoryPath = DirectoryPathObservable
            };

            mainWindow.WorkSpaceCombobox?.Add(newOne);
        }
        else
        {
            // Find the workspace currently being edited
            newOne = mainWindow.WorkSpaceCombobox?
                .FirstOrDefault(x => x.WorkSpaceId == mainWindow.SelectedWorkSpace?.WorkSpaceId);

            if (newOne == null)
                return;

            newOne.WorkSpaceId = WorkSpaceIdObservable;
            newOne.DirectoryPath = DirectoryPathObservable;
        }

        // Sort the workspaces alphabetically
        if (mainWindow.WorkSpaceCombobox != null)
        {
            var sorted = mainWindow.WorkSpaceCombobox
                .OrderBy(w => w.DisplayName)
                .ToList();

            mainWindow.WorkSpaceCombobox.Clear();

            foreach (var workspace in sorted)
            {
                mainWindow.WorkSpaceCombobox.Add(workspace);
            }
        }


        mainWindow.SelectedWorkSpace = newOne; // Update currently selected workspace

        RequestClose?.Invoke();
    }

    [RelayCommand]
    public void DeleteConfig()
    {
        if (string.IsNullOrEmpty(WorkSpaceIdObservable) ||
            string.IsNullOrEmpty(DirectoryPathObservable))
        {
            return;
        }

        if (!Directory.Exists(DirectoryPathObservable))
        {
            return;
        }

        MainWindowViewModel? mainWindow =
            ((Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
                ?.MainWindow)?.DataContext as MainWindowViewModel;

        if (mainWindow == null) return;

        mainWindow.SelectedWorkSpace = null; // Can't have the deleted workspace being the currently selected one

        // Necessary complexity here because WorkSpaceToConfigure is not the same object instance as the one inside WorkSpaceCombobox
        var itemToRemove = mainWindow?.WorkSpaceCombobox?
            .FirstOrDefault(x => x.WorkSpaceId == WorkSpaceIdObservable);

        if (itemToRemove != null)
        {
            mainWindow?.WorkSpaceCombobox?.Remove(itemToRemove);
        }

        RequestClose?.Invoke();
    }
}