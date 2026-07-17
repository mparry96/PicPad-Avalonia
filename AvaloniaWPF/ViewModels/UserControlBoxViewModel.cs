using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaWPF.ViewModels;

public partial class UserControlBoxViewModel: ViewModelBase
{
    [ObservableProperty] private int width4to3;
    
    [ObservableProperty] private int height4to3;
    
    
    [ObservableProperty]
    private Bitmap? selectedImage;
    

}