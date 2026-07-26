using System;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

public partial class UserControlBoxViewModel : ViewModelBase
{
    [ObservableProperty] private int width4to3 = 400;

    [ObservableProperty] private int height4to3 = 300;

    [ObservableProperty] private bool viewButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

private static int count = 0;
    
    [RelayCommand]
    public void ViewImageCommand()
    {
        Console.WriteLine($"View image command {count}");
        count++; 
    }

    public UserControlBoxViewModel()
    {
        ViewButtonVisible = false; // starts as hidden for axaml preview purposes
    }
}