using System.IO;
using System.Text.Json.Serialization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaWPF.Models;

public class WorkSpaceComboBox 
{
    public string WorkSpaceId { get; set; } = string.Empty;

    public string DirectoryPath { get; set; } = string.Empty;
  
    [JsonIgnore]
    public string DisplayName => $"WorkSpace: {WorkSpaceId}";
}