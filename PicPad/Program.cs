using Avalonia;
using System;
using PicPad.Helper;

namespace PicPad;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        if (!SingleInstance.IsFirstInstance()) // Don't want two Main Windows out of sync
        {
            throw new Exception("Another instance is already running.");
        }
        BuildAvaloniaApp() .StartWithClassicDesktopLifetime(args);

        
    } 
    // Avalonia configuration, don't remove; also used by visual designer.
    private static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .UseWaylandWithFallback()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
    }
}