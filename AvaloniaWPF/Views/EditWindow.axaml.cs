using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class EditWindow : Window
{
    public EditWindow()
    {
        InitializeComponent();
        DataContext = new EditWindowViewModel();
    }
}