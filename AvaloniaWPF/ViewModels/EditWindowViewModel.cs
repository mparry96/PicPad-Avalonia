using Avalonia.Media.Imaging;

namespace AvaloniaWPF.ViewModels;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

public partial class EditWindowViewModel : ViewModelBase
{
    [ObservableProperty] public Bitmap? bitmapToEdit;

    [ObservableProperty] public double zoomSlider = 1.0; // 100% zoom default

    public EditWindowViewModel()
    {
        BitmapToEdit ??= new Bitmap("/home/mparry/Pictures/pikachu/wide.jpg");
    }

}
