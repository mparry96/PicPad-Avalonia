using System.Collections.Generic;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using AvaloniaWPF.Models;
using AvaloniaWPF.Views;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaWPF.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    #region Properties

    [ObservableProperty] 
    private ObservableCollection<UserControlBox> imageBoxUserControlList;

    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;


    private YamlConfig? _yamlConfig;

    public YamlConfig? YamlConfig
    {
        get => _yamlConfig;
        set
        {
            _yamlConfig = value;
            ScrollViewerWidth = value!.WindowWidth - 50;
            MaxWrapPannelWidth = value.WindowWidth - 40;

            OnPropertyChanged(nameof(YamlConfig));
        }
    }


    #endregion
    
    
    #region Bound Properties
    private double _scrollViewerWidth;
    public double ScrollViewerWidth
    {
        get { return _scrollViewerWidth; }
        set
        {
            _scrollViewerWidth = value;
            OnPropertyChanged(nameof(ScrollViewerWidth));
        }
    }
    
    private double _maxWrappannelWidth;
    public double MaxWrapPannelWidth
    {
        get
        {
            return _maxWrappannelWidth;
        }
        set
        {
            _maxWrappannelWidth = value;
            this.OnPropertyChanged(nameof(MaxWrapPannelWidth));
        }
    }

    #endregion


    public MainWindowViewModel()
    {
        ImageBoxUserControlList = new ObservableCollection<UserControlBox>();
        
        UserControlBox userControlBox = new UserControlBox();
        userControlBox.Width = 400;
        userControlBox.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox);
        
        UserControlBox userControlBox2 = new UserControlBox();
        userControlBox2.Width = 400;
        userControlBox2.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox2);
        
        UserControlBox userControlBox3 = new UserControlBox();
        userControlBox3.Width = 400;
        userControlBox3.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox3);
        
        UserControlBox userControlBox4 = new UserControlBox();
        userControlBox4.Width = 400;
        userControlBox4.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox4);
        
        UserControlBox userControlBox5 = new UserControlBox();
        userControlBox5.Width = 400;
        userControlBox5.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox5);
        
        UserControlBox userControlBox6 = new UserControlBox();
        userControlBox6.Width = 400;
        userControlBox6.Height = 300;
        ImageBoxUserControlList?.Add(userControlBox6);
    }
    
}