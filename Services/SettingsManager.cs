using System;
using System.IO;
using System.Text.Json;
using TaskbarLumos.Models;

namespace TaskbarLumos.Services
{
    public class SettingsManager
    {
        private static readonly string SettingsFolder = 
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskbarLumos");
        private static readonly string SettingsFile = Path.Combine(SettingsFolder, "settings.json");
        
        private static SettingsManager? _instance;
        public static SettingsManager Instance => _instance ??= new SettingsManager();
        
        public AppSettings CurrentSettings { get; private set; }
        
        private SettingsManager()
        {
            CurrentSettings = LoadSettings();
        }
        
        public AppSettings LoadSettings()
        {
            try
            {
                if (!Directory.Exists(SettingsFolder))
                    Directory.CreateDirectory(SettingsFolder);
                
                if (File.Exists(SettingsFile))
                {
                    var json = File.ReadAllText(SettingsFile);
                    var settings = JsonSerializer.Deserialize<AppSettings>(json);
                    if (settings != null)
                    {
                        CurrentSettings = settings;
                        return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to load settings: {ex.Message}");
            }
            
            // Return defaults if load fails
            CurrentSettings = new AppSettings();
            return CurrentSettings;
        }
        
        public void SaveSettings()
        {
            try
            {
                if (!Directory.Exists(SettingsFolder))
                    Directory.CreateDirectory(SettingsFolder);
                
                var options = new JsonSerializerOptions 
                { 
                    WriteIndented = true 
                };
                var json = JsonSerializer.Serialize(CurrentSettings, options);
                File.WriteAllText(SettingsFile, json);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to save settings: {ex.Message}");
                throw;
            }
        }
        
        public int GetStepSize(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.StepSize;
            return 10; // default
        }
        
        public bool IsFeatureEnabled(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.Enabled;
            return true; // default
        }
        
        public string GetKeybinding(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.Keys;
            return "";
        }
    }
}
