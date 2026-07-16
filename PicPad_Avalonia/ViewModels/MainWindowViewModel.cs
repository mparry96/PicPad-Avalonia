using PicPad_Avalonia.Models;

namespace PicPad_Avalonia.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    #region Properties

    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;


    private YamlConfig _yamlConfig;

    public YamlConfig YamlConfig
    {
        get { return _yamlConfig; }
        set
        {
            _yamlConfig = value;
            ScrollViewerWidth = value.WindowWidth - 50;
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
}