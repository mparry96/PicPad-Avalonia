using System.Collections.ObjectModel;
using AvaloniaWPF.Models;

namespace AvaloniaWPF.Helper;

public static class PopulateBoxSizes
{
    
    public static ObservableCollection<BoxSizeCombobox> PopulateBoxSizeCombobox()
    {
        ObservableCollection<BoxSizeCombobox> BoxSizeCombobox = [];

        BoxSizeCombobox opt1 = new BoxSizeCombobox(300, 225);
        BoxSizeCombobox.Add(opt1);
        
        BoxSizeCombobox opt2 = new BoxSizeCombobox(400, 300);
        BoxSizeCombobox.Add(opt2);

        BoxSizeCombobox opt3 = new BoxSizeCombobox(500, 375);
        BoxSizeCombobox.Add(opt3);
        
        LoggingWithSerilog.Logger($"Populated {BoxSizeCombobox.Count} BoxSizes");
        
        return BoxSizeCombobox;
    }
}