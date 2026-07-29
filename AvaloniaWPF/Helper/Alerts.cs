using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using MsBox.Avalonia;

namespace AvaloniaWPF.Helper;

public static class Alerts
{
    public static void AlertNewImagesOnStartup(int countNewImages)
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        
        if (mainWindow != null)
            MessageBoxManager
                .GetMessageBoxStandard(
                    "PicPad",
                    $"{countNewImages} new screenshots found, and moved to workspace")
                .ShowWindowDialogAsync(
                    mainWindow);

    }

    public static void AlertOnWorkSpaceConfigWindow(string message)
    {
        var mainWindow = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)
            ?.MainWindow;
        
        if (mainWindow != null)
            MessageBoxManager
                .GetMessageBoxStandard(
                    "PicPad",
                    message)
                .ShowWindowDialogAsync(
                    mainWindow);
    }
}