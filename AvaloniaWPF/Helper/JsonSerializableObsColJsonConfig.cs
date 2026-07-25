using System.Text.Json.Serialization;
using System.Collections.ObjectModel;
using AvaloniaWPF.Models;

namespace AvaloniaWPF.Helper;

[JsonSerializable(typeof(JsonConfig))]
[JsonSourceGenerationOptions(WriteIndented = true)]
public partial class JsonSerializableObsColJsonConfig : JsonSerializerContext
{
    
}