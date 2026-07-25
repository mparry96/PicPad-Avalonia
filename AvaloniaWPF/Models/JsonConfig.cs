using System.Collections.ObjectModel;

namespace AvaloniaWPF.Models;

public class JsonConfig
{
    public MainWindowResolution? WindowResolution { get; set; }
    public int BoxSizeId { get; set; } = 1;
    public WorkSpaceComboBox? SelectedWorkSpace { get; set; }
    public ObservableCollection<WorkSpaceComboBox>? WorkSpaces { get; set; }
    
    
}

