using System.Collections.Generic;

namespace TaskbarLumos.Models
{
    public class AppSettings
    {
        public int SchemaVersion { get; set; } = 1;
        public Dictionary<string, FeatureSettings> Features { get; set; } = new();
        
        public AppSettings()
        {
            // Initialize default settings
            Features["Brightness"] = new FeatureSettings
            {
                Enabled = true,
                Keys = "Scroll",
                StepSize = 10
            };
            
            Features["Volume"] = new FeatureSettings
            {
                Enabled = true,
                Keys = "Alt + Scroll",
                StepSize = 2
            };
            
            Features["Contrast"] = new FeatureSettings
            {
                Enabled = true,
                Keys = "Ctrl + Scroll",
                StepSize = 10
            };
            
            Features["ColorTemperature"] = new FeatureSettings
            {
                Enabled = true,
                Keys = "Ctrl+Alt + Scroll",
                StepSize = 100
            };
            
            Features["NightLight"] = new FeatureSettings
            {
                Enabled = true,
                Keys = "Shift + Scroll",
                StepSize = 5
            };
        }
    }
    
    public class FeatureSettings
    {
        public bool Enabled { get; set; }
        public string Keys { get; set; } = "";
        public int StepSize { get; set; }
    }
}
