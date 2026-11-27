using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaWPF.ViewModels;

public partial class ImageViewerWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    private Bitmap? bitmapToEdit;

    [ObservableProperty]
    private double zoomSlider = 1.0;

    [ObservableProperty]
    private double zoomedImageWidth;

    [ObservableProperty]
    private double zoomedImageHeight;

    public ImageViewerWindowViewModel()
    {
       // BitmapToEdit = new Bitmap("/home/mparry/Pictures/Home/example.png");
       
    }

    partial void OnBitmapToEditChanged(Bitmap? value)
    {
        UpdateZoomedImageSize();
    }

    partial void OnZoomSliderChanged(double value)
    {
        UpdateZoomedImageSize();
    }

    private void UpdateZoomedImageSize()
    {
        if (BitmapToEdit == null)
        {
            ZoomedImageWidth = 0;
            ZoomedImageHeight = 0;
            return;
        }

        ZoomedImageWidth = BitmapToEdit.PixelSize.Width * ZoomSlider;
        ZoomedImageHeight = BitmapToEdit.PixelSize.Height * ZoomSlider;
    }

    [RelayCommand]
    public async Task SaveToFileCommand(Window owner)
    {
        if (BitmapToEdit == null)
            return;

        var file = await owner.StorageProvider.SaveFilePickerAsync(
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
            return;

        await using var stream = await file.OpenWriteAsync();
        BitmapToEdit.Save(stream, PngBitmapEncoderOptions.Default);
    }
}