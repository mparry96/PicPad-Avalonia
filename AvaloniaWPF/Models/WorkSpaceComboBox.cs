using System.IO;

namespace AvaloniaWPF.Models;

public class WorkSpaceComboBox
{
    public string WorkSpaceId { get; set; }
    public string DisplayName => $"WorkSpace: {WorkSpaceId}";
    
    public string DirectoryPath { get; set; }

    public WorkSpaceComboBox(string workSpaceId,  string directoryPath)
    {
        WorkSpaceId = workSpaceId;
        DirectoryPath = directoryPath;
    }

}