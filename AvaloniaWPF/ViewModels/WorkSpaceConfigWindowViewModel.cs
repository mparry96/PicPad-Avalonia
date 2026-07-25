using System;
using AvaloniaWPF.Models;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

public partial class WorkSpaceConfigWindowViewModel : ViewModelBase
{
    [ObservableProperty] private WorkSpaceComboBox? workSpaceToConfigure;


    public event Action? RequestClose;

    [RelayCommand]
    public void SaveConfig()
    {
        if (string.IsNullOrEmpty(WorkSpaceToConfigure?.WorkSpaceId) || string.IsNullOrEmpty(WorkSpaceToConfigure?.DirectoryPath))
        {
            return;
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