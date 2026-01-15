using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Windows.Forms;

namespace TaskbarLumos.Control
{
    public sealed class FocusDimController
    {
        private readonly BrightnessController _brightness;

        private bool _enabled;
        private readonly Dictionary<string, int> _saved = new();

        public FocusDimController(BrightnessController brightness)
        {
            _brightness = brightness;
        }

        public bool ToggleAtPoint(int clickX, int clickY, int dimLevelPercent, out string message)
        {
            dimLevelPercent = Math.Clamp(dimLevelPercent, 0, 100);

            // Which monitor did the user double-click on?
            var focusScreen = Screen.FromPoint(new System.Drawing.Point(clickX, clickY));

            if (!_enabled)
            {
                _saved.Clear();

                // Save brightness for ALL monitors (best-effort)
                foreach (var screen in Screen.AllScreens)
                {
                    int x = screen.Bounds.Left + 10;
                    int y = screen.Bounds.Top + 10;

                    if (_brightness.TryGetBrightnessAtPoint(x, y, out var cur, out _))
                        _saved[screen.DeviceName] = cur;
                }

                // Dim every monitor EXCEPT the one that was double-clicked
                foreach (var screen in Screen.AllScreens)
                {
                    if (screen.DeviceName == focusScreen.DeviceName)
                        continue;

                    int x = screen.Bounds.Left + 10;
                    int y = screen.Bounds.Top + 10;

                    _brightness.TrySetBrightnessAtPoint(x, y, dimLevelPercent, out _);
                }

                _enabled = true;
                message = $"Focus Dim ON (kept {focusScreen.DeviceName}, dimmed others -> {dimLevelPercent}%)";
                return true;
            }
            else
            {
                // Restore saved brightness for all monitors
                foreach (var screen in Screen.AllScreens)
                {
                    if (!_saved.TryGetValue(screen.DeviceName, out var saved))
                        continue;

                    int x = screen.Bounds.Left + 10;
                    int y = screen.Bounds.Top + 10;

                    _brightness.TrySetBrightnessAtPoint(x, y, saved, out _);
                }

                _enabled = false;
                message = "Focus Dim OFF (restored)";
                return true;
            }
        }

        public bool IsEnabled => _enabled;
    }
}
