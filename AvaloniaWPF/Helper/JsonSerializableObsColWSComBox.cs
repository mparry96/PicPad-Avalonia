using System.Text.Json.Serialization;
using System.Collections.ObjectModel;
using AvaloniaWPF.Models;

namespace AvaloniaWPF.Helper;

[JsonSerializable(typeof(ObservableCollection<WorkSpaceComboBox>))]
[JsonSourceGenerationOptions(WriteIndented = true)]
public partial class JsonSerializableObsColWSComBox : JsonSerializerContext
{
    
}