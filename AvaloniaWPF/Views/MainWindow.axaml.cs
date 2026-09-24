using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    // ReSharper disable once AsyncVoidEventHandlerMethod
    private async void DelayOption_Click(object? sender, RoutedEventArgs e)
    {
            if (sender is not MenuItem menuItem ||
                !int.TryParse(menuItem.Tag?.ToString(), out var delaySeconds)) return;

            if (DataContext is not MainWindowViewModel mainWinVm)
                return;

            mainWinVm.DelayValue = delaySeconds;
            await mainWinVm.SnipCommand();
            mainWinVm.DelayValue = 0;
    }
}