using CommunityToolkit.Mvvm.ComponentModel;

namespace PicPad.Models;

public class MainWindowResolution : ObservableObject
{
    public double WindowWidth { get; set; } = 980;

    public double WindowHeight { get; set; } = 800;
}