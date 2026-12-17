using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using PicPad.ViewModels;

namespace PicPad.Views;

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