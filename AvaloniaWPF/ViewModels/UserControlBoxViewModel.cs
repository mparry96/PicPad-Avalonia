using System;
using System.Diagnostics;
using System.IO;
using Avalonia.Media.Imaging;
using AvaloniaWPF.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

public partial class UserControlBoxViewModel : ViewModelBase
{
    [ObservableProperty] private int width4to3 = 400;

    [ObservableProperty] private int height4to3 = 300;

    [ObservableProperty] private bool viewButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

    public string ImagePath { get; set; }


    private static int count = 0;

    [RelayCommand]
    public void ViewImageCommand()
    {
        Console.WriteLine($"View image {ImagePath} {count}");
        count++;

        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        string viewer;

        if (File.Exists("/app/bin/qview"))
        {
            // Running inside Flatpak
            viewer = "/app/bin/qview";
            Process.Start(new ProcessStartInfo
            {
                FileName = viewer,
                Arguments = $"\"{ImagePath}\"",
                UseShellExecute = false
            });
        }
        else
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "flatpak",
                Arguments = $"run org.gnome.Loupe \"{ImagePath}\"",
                
               // Arguments = $"run com.interversehq.qView \"{ImagePath}\"",
                UseShellExecute = false
            });
        }

 
        
        // Process.Start(new ProcessStartInfo
        // {
        //     FileName = "xdg-open",
        //     Arguments = $"\"{ImagePath}\"",
        //     UseShellExecute = true
        // });
    }

    public UserControlBoxViewModel(string imagePath)
    {
        ImagePath = imagePath;
        ViewButtonVisible = false; // starts as hidden for axaml preview purposes
    }
}