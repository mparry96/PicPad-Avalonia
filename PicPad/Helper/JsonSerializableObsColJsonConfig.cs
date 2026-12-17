using System.Text.Json.Serialization;
using System.Collections.ObjectModel;
using PicPad.Models;

namespace PicPad.Helper;

[JsonSerializable(typeof(JsonConfig))]
[JsonSourceGenerationOptions(WriteIndented = true)]
public partial class JsonSerializableObsColJsonConfig : JsonSerializerContext
{
    
}