using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Media.Imaging;
using AvaloniaWPF.Views;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MsBox.Avalonia;


namespace AvaloniaWPF.ViewModels;

public partial class UserControlBoxViewModel : ViewModelBase
{
    [ObservableProperty] private bool editButtonVisible = true;

    [ObservableProperty] private bool saveButtonVisible = true;

    [ObservableProperty] private bool copyButtonVisible = true;

    [ObservableProperty] private bool deleteButtonVisible = true;

    [ObservableProperty] private Bitmap? selectedImage;

    private string ImagePath { get; set; } = null!;
    
    public DateTime ImageCreatedAt { get; set; }

    [RelayCommand]
    public void ViewCommand()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        EditWindow ew = new EditWindow();
        (ew.DataContext as EditWindowViewModel)?.BitmapToEdit = new Bitmap(ImagePath);


        ew.Show();
    }

    [RelayCommand]
    public async Task EditCommand(Window owner)
    {
        string originalFolder = Path.Combine(
            Path.GetDirectoryName(ImagePath)!,
            ".PicPad Original Images");

        Directory.CreateDirectory(originalFolder);

        string destinationPath = Path.Combine(originalFolder, Path.GetFileName(ImagePath));

        File.Copy(ImagePath, destinationPath, overwrite: true);

        await EditWithPintaAsync();
        
        SelectedImage = new Bitmap(ImagePath); // Reload the edited image
         
        await MessageBoxManager
            .GetMessageBoxStandard(
                "PicPad",
                $"Re-Loaded Edited Image {Path.GetFileName(ImagePath)}")
            .ShowWindowDialogAsync(owner);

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
        var lifetime =
            Application.Current?.ApplicationLifetime
                as IClassicDesktopStyleApplicationLifetime;

        ObservableCollection<UserControlBoxViewModel>? userControlBoxViewModels =
            (lifetime?.MainWindow?.DataContext as MainWindowViewModel)
            ?.ImageBoxUserControlList;

        if (userControlBoxViewModels == null || string.IsNullOrEmpty(ImagePath))
            return;

        Process.Start(new ProcessStartInfo
        {
            FileName = "gio",
            ArgumentList =
            {
                "trash",
                ImagePath
            },
            UseShellExecute = false
        });

        userControlBoxViewModels.Remove(this);
    }

    public UserControlBoxViewModel(string imagePath)
    {
        ImagePath = imagePath;

        // these start as hidden for preview purposes
        DeleteButtonVisible = false;
        EditButtonVisible = false;
        SaveButtonVisible = false;
        CopyButtonVisible = false;
    }

    public UserControlBoxViewModel()
    {
       // This constructor is just for the preview
    }

    private async Task EditWithPintaAsync()
    {
        if (string.IsNullOrWhiteSpace(ImagePath) || !File.Exists(ImagePath))
            return;

        var psi = new ProcessStartInfo
        {
            UseShellExecute = false
        };

        bool runningInFlatpak =
            !string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable("FLATPAK_ID"));

        if (runningInFlatpak)
        {
            psi.FileName = "flatpak-spawn";

            psi.ArgumentList.Add("--host");
            psi.ArgumentList.Add("flatpak");
            psi.ArgumentList.Add("run");
            psi.ArgumentList.Add("com.github.PintaProject.Pinta");
            psi.ArgumentList.Add(ImagePath);
        }
        else
        {
            // ***Note*** This doesn't work from Rider, IDK why exactly
            // But run it manually form the debug path instead and it works, so the code is correct
            // /home/mparry/Active Code/PicPad-Avalonia/AvaloniaWPF/bin/Debug/net10.0/AvaloniaWPF
            
            psi.FileName = "/usr/bin/flatpak";
            psi.ArgumentList.Add("run");
            psi.ArgumentList.Add("com.github.PintaProject.Pinta");
            psi.ArgumentList.Add(ImagePath);
        }

        using var process = Process.Start(psi);

        if (process == null)
            return;

        await process.WaitForExitAsync();   // Pinta has been closed
        

    }
}