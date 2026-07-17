namespace AvaloniaWPF.Models;

public class WorkSpaceComboBox
{
    public string WorkSpaceId { get; set; }
    public string DisplayName { get; set; }

    public WorkSpaceComboBox(string workSpaceId)
    {
        WorkSpaceId = workSpaceId;
        
        DisplayName = $"WorkSpace: {WorkSpaceId}"; 
    }

}