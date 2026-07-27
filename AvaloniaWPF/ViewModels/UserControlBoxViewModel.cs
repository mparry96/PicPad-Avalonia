using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using AvaloniaWPF.Models;
using AvaloniaWPF.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

public partial class UserControlBoxViewModel : ViewModelBase
{
    [ObservableProperty] private int width4to3 = 400;

    [ObservableProperty] private int height4to3 = 300;

    [ObservableProperty] private bool viewButtonVisible = true;

    [ObservableProperty] private bool editButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

    private string? ImagePath { get; set; }


    private static int count = 0;

    [RelayCommand]
    public void ViewImageCommand()
    {
        Console.WriteLine($"View image {ImagePath} {count}");
        count++;

        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        if (File.Exists("/app/bin/qview"))
        {
            // Running inside Flatpak
            string viewer = "/app/bin/qview";
            Process.Start(new ProcessStartInfo
            {
                FileName = viewer,
                Arguments = $"\"{ImagePath}\"",
                UseShellExecute = false
            });
        }
        else // For running on Dev
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "flatpak",
                Arguments = $"run org.gnome.Loupe \"{ImagePath}\"",
                UseShellExecute = false
            });
        }
    }

    [RelayCommand]
    public void EditImageCommand()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;
        
        EditWindow ew = new EditWindow();
        
        ew.Show();


    }

    public UserControlBoxViewModel(string imagePath)
    {
        ImagePath = imagePath;
        ViewButtonVisible = false; // starts as hidden for axaml preview purposes
        EditButtonVisible = false;
    }

    public UserControlBoxViewModel()
    {
        // Required to render axaml preview
    }
}