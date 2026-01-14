using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using TaskbarLumos.Models;
using TaskbarLumos.Services;

namespace TaskbarLumos.Pages
{
    public partial class SettingsPage : Page
    {
        private ObservableCollection<KeybindingConfig> _keybindings = new();
        private SettingsManager _settingsManager = SettingsManager.Instance;

        public SettingsPage()
        {
            InitializeComponent();
            LoadSettings();
            KeybindingsList.ItemsSource = _keybindings;
        }

        private void LoadSettings()
        {
            var settings = _settingsManager.CurrentSettings;
            
            _keybindings.Clear();
            
            // Load keybindings from settings
            foreach (var kvp in settings.Features)
            {
                string description = kvp.Key switch
                {
                    "Brightness" => "Adjust monitor brightness",
                    "Volume" => "Adjust system volume",
                    "Contrast" => "Adjust monitor contrast",
                    "ColorTemperature" => "Adjust screen warmth/coolness",
                    "NightLight" => "Reduce blue light for eye comfort",
                    _ => ""
                };
                
                _keybindings.Add(new KeybindingConfig
                {
                    FeatureName = kvp.Key,
                    Description = description,
                    Enabled = kvp.Value.Enabled,
                    Keys = kvp.Value.Keys
                });
            }
            
            // Load step sizes to sliders
            BrightnessStepSlider.Value = settings.Features["Brightness"].StepSize;
            VolumeStepSlider.Value = settings.Features["Volume"].StepSize;
            ContrastStepSlider.Value = settings.Features["Contrast"].StepSize;
            ColorTempStepSlider.Value = settings.Features["ColorTemperature"].StepSize;
            NightLightStepSlider.Value = settings.Features["NightLight"].StepSize;
        }

        private void ConfigureButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is System.Windows.Controls.Button button && button.Tag is KeybindingConfig config)
            {
                var dialog = new KeyRecorderDialog(config.FeatureName, config.Keys)
                {
                    Owner = Window.GetWindow(this)
                };

                if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.RecordedKeys))
                {
                    config.Keys = dialog.RecordedKeys;
                }
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Update settings from UI
                foreach (var kb in _keybindings)
                {
                    if (_settingsManager.CurrentSettings.Features.ContainsKey(kb.FeatureName))
                    {
                        _settingsManager.CurrentSettings.Features[kb.FeatureName].Enabled = kb.Enabled;
                        _settingsManager.CurrentSettings.Features[kb.FeatureName].Keys = kb.Keys;
                    }
                }
                
                // Update step sizes
                _settingsManager.CurrentSettings.Features["Brightness"].StepSize = (int)BrightnessStepSlider.Value;
                _settingsManager.CurrentSettings.Features["Volume"].StepSize = (int)VolumeStepSlider.Value;
                _settingsManager.CurrentSettings.Features["Contrast"].StepSize = (int)ContrastStepSlider.Value;
                _settingsManager.CurrentSettings.Features["ColorTemperature"].StepSize = (int)ColorTempStepSlider.Value;
                _settingsManager.CurrentSettings.Features["NightLight"].StepSize = (int)NightLightStepSlider.Value;
                
                // Save to file
                _settingsManager.SaveSettings();
                
                System.Windows.MessageBox.Show("Settings saved successfully!\n\nRestart the app for changes to take full effect.", 
                    "Settings Saved", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (System.Exception ex)
            {
                System.Windows.MessageBox.Show($"Failed to save settings:\n{ex.Message}", 
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
