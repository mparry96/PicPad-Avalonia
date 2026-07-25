using System.Collections.ObjectModel;

namespace AvaloniaWPF.Models;

public class JsonConfig
{
    public Resolution? WindowResolution { get; set; }
    public WorkSpaceComboBox? SelectedWorkSpace { get; set; }
    public ObservableCollection<WorkSpaceComboBox>? WorkSpaces { get; set; }
    
    
}

public abstract class Resolution
{
    public int WindowWidth { get; set; } = 980;

    public int WindowHeight { get; set; } = 800;
}