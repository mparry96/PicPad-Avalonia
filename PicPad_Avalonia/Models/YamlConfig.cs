using Avalonia.Controls;

namespace PicPad_Avalonia.Models;

public class YamlConfig
{
    // The defaults set here will be written to a new yaml config file in app data if one doesn't already exist
    public double WindowWidth { get; set; } = 796;
    public double WindowHeight { get; set; } = 714;
    public WindowState WindowState { get; set; } = WindowState.Normal;
    public string Context { get; set; } = "Default";
}