using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class UserControlBox : UserControl
{
    public UserControlBox()
    {
        InitializeComponent();
    }

    private void OverlayGrid_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.ViewButtonVisible = true;
    }

    private void InputElement_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.ViewButtonVisible = false;
    }
}