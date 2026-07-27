using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using Avalonia.Markup.Xaml;
using AvaloniaWPF.ViewModels;
using AvaloniaWPF.Views;
using Avalonia.Input.Platform;

namespace AvaloniaWPF;

public partial class App : Application
{
    public static IClipboard? Clipboard { get; private set; }
    
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(),
            };
            
            Clipboard = desktop.MainWindow.Clipboard;
        }

        base.OnFrameworkInitializationCompleted();
    }
}