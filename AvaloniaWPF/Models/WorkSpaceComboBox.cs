using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaWPF.Models;

public partial class WorkSpaceComboBox : ObservableObject
{
    [ObservableProperty]
    private string workSpaceId;

    [ObservableProperty]
    private string directoryPath;
  
    public string DisplayName => $"WorkSpace: {WorkSpaceId}";
    
    public WorkSpaceComboBox(string workSpaceId,  string directoryPath)
    {
        WorkSpaceId = workSpaceId;
        DirectoryPath = directoryPath;
    }
    

}