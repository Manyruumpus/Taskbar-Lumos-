using System;
using System.Windows;
using System.Windows.Input;
using TaskbarLumos.Control;
using TaskbarLumos.Hook;
using TaskbarLumos.Pages;
using TaskbarLumos.OSD;

namespace TaskbarLumos
{
    public partial class MainWindow : Window
    {   
        private readonly OSD.OsdService _osd = new();
        private DateTime _lastModeToggleUtc = DateTime.MinValue;
        private readonly MouseHook _hook = new();
        private LumosMode _mode = LumosMode.Brightness;
        private readonly VolumeController _volume = new();
        private readonly BrightnessController _brightness = new();
        private readonly FocusDimController _focusDim;
        private HomePage? _homePage;

        public MainWindow()
        {
            InitializeComponent();
            _focusDim = new FocusDimController(_brightness);
            Loaded += OnLoaded;
            Closing += OnClosing;
            Closed += (_, _) => _hook.Dispose();
            // Show Home page by default
            ShowHomePage();
        }
        public void NavigateToSettings()
        {
            SettingsButton_Click(this, new RoutedEventArgs());
        }

        private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
        {
            // If user explicitly requested exit, allow it
            if (System.Windows.Application.Current.Properties["ExitRequested"] is bool exit && exit)
            {
                return;
            }
            
            // Otherwise, minimize to tray instead of closing
            e.Cancel = true;
            Hide();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _hook.TaskbarMiddleClick += (_, _) =>
                {
                    var now = DateTime.UtcNow;
                    if ((now - _lastModeToggleUtc).TotalMilliseconds < 300) return;
                    
                    _lastModeToggleUtc = now;
                    _mode = _mode == LumosMode.Brightness ? LumosMode.Volume : LumosMode.Brightness;
                    
                    UpdateHomeStatus($"Mode changed to {_mode}. Scroll on the taskbar to apply.");
                };

                _hook.TaskbarWheel += (_, ev) =>
                {
                    var settings = Services.SettingsManager.Instance;
                    
                    // Get current modifier states
                    bool ctrl = Keyboard.IsKeyDown(Key.LeftCtrl) || Keyboard.IsKeyDown(Key.RightCtrl);
                    bool alt = Keyboard.IsKeyDown(Key.LeftAlt) || Keyboard.IsKeyDown(Key.RightAlt);
                    bool shift = Keyboard.IsKeyDown(Key.LeftShift) || Keyboard.IsKeyDown(Key.RightShift);
                    
                    bool ok = false;
                    string msg = "";
                    string mode = "";
                    int value = 0;

                    // Priority order: Check most specific combinations first
                    var features = new[]
                    {
                        ("NightLight", "Night Light"),
                        ("ColorTemperature", "Color Temp"),
                        ("Contrast", "Contrast"),
                        ("Volume", "Volume"),
                        ("Brightness", "Brightness")
                    };

                    foreach (var (featureName, displayName) in features)
                    {
                        if (!settings.IsFeatureEnabled(featureName))
                            continue;

                        var keybinding = settings.GetKeybinding(featureName);
                        var parsed = Services.KeybindingParser.Parse(keybinding);

                        if (Services.KeybindingParser.Matches(parsed, ctrl, alt, shift, true))
                        {
                            mode = displayName;
                            int step = settings.GetStepSize(featureName);

                            switch (featureName)
                            {
                                case "NightLight":
                                    ok = _brightness.TryAdjustNightLightStrengthAtPoint(ev.X, ev.Y, ev.Delta, step, out msg);
                                    // Extract value from message (Night Light: 50% strength)
                                    var parts = msg.Split(':');
                                    if (parts.Length > 1 && int.TryParse(parts[1].Trim().Replace("% strength", ""), out int v))
                                        value = v;
                                    break;

                                case "ColorTemperature":
                                    ok = _brightness.TryAdjustColorTemperatureAtPoint(ev.X, ev.Y, ev.Delta, step, out msg);
                                    // Extract current Kelvin value from message (ColorTemp: 5500K)
                                    parts = msg.Split(':');
                                    if (parts.Length > 1)
                                    {
                                        var kelvinPart = parts[1].Trim().Replace("K", "").Trim();
                                        if (int.TryParse(kelvinPart, out int kelvin))
                                        {
                                            // Map 2700K-6500K to 0-100 for display
                                            value = Math.Clamp((int)Math.Round((kelvin - 2700) * 100.0 / (6500 - 2700)), 0, 100);
                                        }
                                    }
                                    break;

                                case "Contrast":
                                    ok = _brightness.TryAdjustContrastAtPoint(ev.X, ev.Y, ev.Delta, step, out msg);
                                    // Extract value (Contrast: 50 → 60)
                                    if (msg.Contains("→"))
                                    {
                                        parts = msg.Split('→');
                                        if (parts.Length > 1 && int.TryParse(parts[1].Trim().Split(' ')[0], out v))
                                            value = v;
                                    }
                                    break;

                                case "Volume":
                                    ok = _volume.TryAdjustMasterVolume(ev.Delta, step, out value, out msg);
                                    break;

                                case "Brightness":
                                    ok = _brightness.TryAdjustBrightnessAtPoint(ev.X, ev.Y, ev.Delta, step, out value, out msg);
                                    break;
                            }
                            // Found a match, stop checking other features
                            if (ok)
                            {
                                _osd.ShowAtPoint(mode, value, ev.X, ev.Y);
                                break;
                            }
                        }
                    }

                    UpdateHomeStatus($"Mode={_mode} | Shift={shift} | Alt={alt} | Ctrl={ctrl}\n" +
                                    $"Delta={ev.Delta} | {ev.WindowClass} | ({ev.X},{ev.Y})\n" +
                                    (ok ? msg : $"FAILED: {msg}"));
                };
                
                _hook.TaskbarDoubleClick += (_, ev) =>
                {
                    // don’t block the hook thread
                    _ = System.Threading.Tasks.Task.Run(() =>
                    {
                        int dimLevel = 20; // simple default for now
                        _focusDim.ToggleAtPoint(ev.X, ev.Y, dimLevel, out var msg);
                        Dispatcher.Invoke(() =>
                        {
                            UpdateHomeStatus(msg);
                            _osd.ShowAtPoint("Focus Dim", _focusDim.IsEnabled ? dimLevel : 100, ev.X, ev.Y);
                        });
                    });
                };

                _hook.Start();
                UpdateHomeStatus("Hook started. Scroll on the taskbar to adjust brightness.");
            }
            catch (Exception ex)
            {
                UpdateHomeStatus("Hook failed to start: " + ex.Message);
            }
        }

        private void HomeButton_Click(object sender, RoutedEventArgs e)
        {
            ShowHomePage();
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Content = new SettingsPage();
        }

        private void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            ContentFrame.Content = new AboutPage();
        }

        private void ShowHomePage()
        {
            _homePage = new HomePage();
            ContentFrame.Content = _homePage;
        }

        private void UpdateHomeStatus(string status)
        {
            Dispatcher.Invoke(() =>
            {
                _homePage?.UpdateStatus(status);
            });
        }
    }
}
