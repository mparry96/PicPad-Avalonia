using System.Collections.ObjectModel;

namespace AvaloniaWPF.Models;
using System.Threading;

public class BoxSizeCombobox
{
    private static int _nextId;
    public int Id { get; }
    public string DisplayName { get; set; }

    public int BoxWidth { get; } 

    public int BoxHeight { get; }


    public BoxSizeCombobox(int width, int height)
    {
        Id = Interlocked.Increment(ref _nextId);
        
        BoxWidth = width;
        BoxHeight = height;
        
        DisplayName = $"Size: {BoxWidth}x{BoxHeight}"; 
    }


}