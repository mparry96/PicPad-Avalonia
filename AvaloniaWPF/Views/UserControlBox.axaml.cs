using Avalonia.Controls;
using Avalonia.Input;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class UserControlBox : UserControl
{
    private bool _isOnVisualTree;
    private UserControlBoxViewModel? _activeViewModel;

    public UserControlBox()
    {
        InitializeComponent();
        AttachedToVisualTree += (_, _) =>
        {
            _isOnVisualTree = true;
            UpdateActiveViewModel();
        };
        DetachedFromVisualTree += (_, _) =>
        {
            _isOnVisualTree = false;
            UpdateActiveViewModel();
        };
        DataContextChanged += (_, _) => UpdateActiveViewModel();
    }

    private void UpdateActiveViewModel()
    {
        UserControlBoxViewModel? viewModel = _isOnVisualTree
            ? DataContext as UserControlBoxViewModel
            : null;
        if (ReferenceEquals(viewModel, _activeViewModel))
            return;

        _activeViewModel?.UnloadThumbnail();
        _activeViewModel = viewModel;
        if (viewModel != null)
            _ = viewModel.LoadThumbnailAsync();
    }

    private void Edit_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.EditButtonVisible = true;
    }

    private void Edit_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.EditButtonVisible = false;
    }
    
    private void Save_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.SaveButtonVisible = true;
    }

    private void Save_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.SaveButtonVisible = false;
    }

    private void Copy_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.CopyButtonVisible = true;
    }

    private void Copy_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.CopyButtonVisible = false;
    }
    
    
    private void Delete_OnPointerEntered(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.DeleteButtonVisible = true;
    }

    private void Delete_OnPointerExited(object? sender, PointerEventArgs e)
    {
        (this.DataContext as UserControlBoxViewModel)?.DeleteButtonVisible = false;
    }
}