using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core;
using Avalonia.Data.Core.Plugins;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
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

    private void Show_OnClick(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = desktop.MainWindow;

            if (window == null)
                return;

            window.Show();
            window.WindowState = WindowState.Normal;
            window.Activate();
        }
    }
    
    private void Exit_OnClick(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }

    private async void Snip_OnClick(object? sender, EventArgs e)
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            MainWindowViewModel? win = desktop.MainWindow?.DataContext as MainWindowViewModel;
            
            if (win == null)
                return;
            
            

            await win.SnipCommand();
        }
    }
}