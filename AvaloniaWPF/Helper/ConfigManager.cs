
using System.Collections.ObjectModel;
using System;
using System.IO;
using System.Text.Json;
using AvaloniaWPF.Models;

namespace AvaloniaWPF.Helper;

public static class ConfigManager
{
    private static string GetConfigFilePath()
    {
        // Get the home directory
        string homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        
        // Define the config directory (usually ~/.config/YourAppName)
        string configDirectory = Path.Combine(homeDirectory, "PicPad-Avalonia");
        
        LoggingWithSerilog.Logger($"configDirectory: {configDirectory}");
  

        // Ensure the directory exists
        if (!Directory.Exists(configDirectory))
        {
            Directory.CreateDirectory(configDirectory);
        }

        // Define the config file path
        return Path.Combine(configDirectory, "config.json");
    }

    public static void SaveConfig(JsonConfig jsonConfig)
    {
        try
        {
            string filePath = GetConfigFilePath();
            
            // Serialize the config object to JSON
            string json = JsonSerializer.Serialize(jsonConfig, JsonSerializableObsColJsonConfig.Default.JsonConfig);
            
            LoggingWithSerilog.Logger($"json config Serialized");

            // Write the JSON to the file
            File.WriteAllText(filePath, json);
            LoggingWithSerilog.Logger($"Configuration saved to {filePath}");
        }
        catch (Exception ex)
        {
            LoggingWithSerilog.Logger($"Error saving configuration:" , ex);
        }
    }

    public static JsonConfig LoadConfig()
    {
        JsonConfig returnValue = new JsonConfig();
        try
        {
            string filePath = GetConfigFilePath();

            // Check if the file exists
            if (File.Exists(filePath))
            {
                // Read the JSON file and deserialize into the object
                string json = File.ReadAllText(filePath);
                returnValue = JsonSerializer.Deserialize(
                    json,
                    JsonSerializableObsColJsonConfig.Default.JsonConfig
                )!;
                
                return returnValue;
            }
            else
            {
                LoggingWithSerilog.Logger("Configuration file not found. Returning default configuration.");
                return returnValue;
            }
        }
        catch (Exception ex)
        {
            LoggingWithSerilog.Logger($"Error loading configuration", ex);
            return returnValue;
        }
    }
}