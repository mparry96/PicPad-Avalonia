using AvaloniaWPF.Models;

namespace AvaloniaWPF.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;

public partial class WorkSpaceConfigWindowViewModel : ViewModelBase
{
    [ObservableProperty] private WorkSpaceComboBox? workSpaceToConfigure;


    public WorkSpaceConfigWindowViewModel(string id, string path)
    {
        WorkSpaceToConfigure = new WorkSpaceComboBox(id, path);
        
    }
}