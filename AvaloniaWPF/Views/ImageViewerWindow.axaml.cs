using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class ImageViewerWindow : Window
{
    private bool _hasDoneInitialFit;

    public ImageViewerWindow()
    {
        InitializeComponent();

        DataContext = new ImageViewerWindowViewModel();

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape)
                Close();
        };

        Opened += (_, _) =>
        {
            Dispatcher.UIThread.Post(FitImageToWindowOnce, DispatcherPriority.Loaded);
        };
    }

    private void FitImageToWindowOnce()
    {
        if (_hasDoneInitialFit)
            return;

        if (DataContext is not ImageViewerWindowViewModel vm ||
            vm.BitmapToEdit is null)
            return;

        var viewportWidth = ImageScrollViewer.Bounds.Width;
        var viewportHeight = ImageScrollViewer.Bounds.Height;

        if (viewportWidth <= 0 || viewportHeight <= 0)
            return;

        var imageWidth = vm.BitmapToEdit.PixelSize.Width;
        var imageHeight = vm.BitmapToEdit.PixelSize.Height;

        if (imageWidth <= 0 || imageHeight <= 0)
            return;

        var fitX = viewportWidth / imageWidth;
        var fitY = viewportHeight / imageHeight;

        vm.ZoomSlider = Math.Min(fitX, fitY);

        ImageScrollViewer.Offset = new Vector(0, 0);

        _hasDoneInitialFit = true;
    }

    private void ImageScrollViewer_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (DataContext is not ImageViewerWindowViewModel vm)
            return;

        var oldZoom = vm.ZoomSlider;

        if (oldZoom <= 0)
            oldZoom = 0.05;

        var mousePosition = e.GetPosition(ImageScrollViewer);

        var imageX = (ImageScrollViewer.Offset.X + mousePosition.X) / oldZoom;
        var imageY = (ImageScrollViewer.Offset.Y + mousePosition.Y) / oldZoom;

        var zoomFactor = Math.Pow(1.1, e.Delta.Y);

        var newZoom = Math.Clamp(oldZoom * zoomFactor, 0.05, 10);

        vm.ZoomSlider = newZoom;

        ImageScrollViewer.Offset = new Vector(
            imageX * newZoom - mousePosition.X,
            imageY * newZoom - mousePosition.Y
        );

        e.Handled = true;
    }
}