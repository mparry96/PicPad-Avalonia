using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using AvaloniaWPF.ViewModels;

namespace AvaloniaWPF.Views;

public partial class WorkSpaceConfigWindow : Window
{
    public WorkSpaceConfigWindow()
    {
        InitializeComponent();
        DataContext = new  WorkSpaceConfigWindowViewModel();
        
        DataContextChanged += (_, _) =>
        {
            if (DataContext is WorkSpaceConfigWindowViewModel vm)
            {
                vm.RequestClose += Close;
            }
        };
    }
}