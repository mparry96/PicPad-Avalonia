using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;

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



    [RelayCommand]
    public async Task SaveToFileCommand(Window owner) // CommandParameter in the axaml passes EditWindow view to the ViewModel
    {
        if (BitmapToEdit == null)
            return;

        var file = await owner!.StorageProvider.SaveFilePickerAsync(
            new FilePickerSaveOptions
            {
                Title = "Save Image",
                SuggestedFileName = "image.png",
                DefaultExtension = "png",
                FileTypeChoices =
                [
                    new FilePickerFileType("PNG Image")
                    {
                        Patterns = ["*.png"]
                    }
                ]
            });

        if (file == null)
            return; // user cancelled

        await using var stream = await file.OpenWriteAsync();
        BitmapToEdit.Save(stream);
    }

}
