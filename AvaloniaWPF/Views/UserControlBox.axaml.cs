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

    private void View_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.ViewButtonVisible = true;
    }

    private void View_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.ViewButtonVisible = false;
    }
    
    
    private void Edit_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.EditButtonVisible = true;
    }

    private void Edit_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.EditButtonVisible = false;
    }
    
    
}