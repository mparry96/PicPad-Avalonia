using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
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

    [ObservableProperty] private bool editButtonVisible = true;

    [ObservableProperty] private bool saveButtonVisible = true;

    [ObservableProperty] private bool copyButtonVisible = true;

    [ObservableProperty] private bool deleteButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

    private string? ImagePath { get; set; }

    private static int count = 0;

    [RelayCommand]
    public void EditCommand()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        EditWindow ew = new EditWindow();
        (ew.DataContext as EditWindowViewModel)?.BitmapToEdit = new Bitmap(ImagePath);


        ew.Show();
    }

    [RelayCommand]
    public void SaveCommand()
    {
    }

    [RelayCommand]
    public async Task CopyCommand()
    {
        if (SelectedImage == null)
            return;
        
        var desktop = (IClassicDesktopStyleApplicationLifetime)Application.Current!.ApplicationLifetime!;
        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Wait);
        
        await Task.Delay(200);
        await App.Clipboard!.SetBitmapAsync(SelectedImage);
        
        desktop.MainWindow?.Cursor = new Cursor(StandardCursorType.Arrow);
    }

    [RelayCommand]
    public void DeleteCommand()
    {
    }

    public UserControlBoxViewModel(string imagePath)
    {
        ImagePath = imagePath;

        // these start as hidden for axaml preview purposes
        DeleteButtonVisible = false;
        EditButtonVisible = false;
        SaveButtonVisible = false;
        CopyButtonVisible = false;
    }

    public UserControlBoxViewModel()
    {
        // Required to render axaml preview
    }
}