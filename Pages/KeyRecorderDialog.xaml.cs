using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace TaskbarLumos.Pages
{
    public partial class KeyRecorderDialog : Window
    {
        private List<string> _pressedModifiers = new();
        private bool _hasScrollAction = false;
        
        public string? RecordedKeys { get; private set; }

        public KeyRecorderDialog(string featureName, string currentKeys)
        {
            InitializeComponent();
            Title = $"Configure Keybinding - {featureName}";
            RecordedKeysText.Text = currentKeys;
            RecordedKeys = currentKeys;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // Focus the window so it receives key events
            Focus();
        }

        private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            e.Handled = true;
            
            _pressedModifiers.Clear();
            _hasScrollAction = false;

            // Check modifiers
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
                _pressedModifiers.Add("Ctrl");
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
                _pressedModifiers.Add("Alt");
            if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
                _pressedModifiers.Add("Shift");

            // Check if this is the actual key or just modifier
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            
            // Skip if only modifiers are pressed
            if (key == Key.LeftCtrl || key == Key.RightCtrl ||
                key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift)
            {
                UpdateDisplay();
                return;
            }

            // For now, we only support "Scroll" as the action
            // In a full implementation, you could support other keys
            if (key == Key.Escape)
            {
                ClearButton_Click(sender, e);
                return;
            }

            // For simplicity, any other key press assumes "Scroll" action
            _hasScrollAction = true;
            UpdateDisplay();
        }

        private void UpdateDisplay()
        {
            if (!_hasScrollAction && _pressedModifiers.Count == 0)
            {
                RecordedKeysText.Text = "Waiting for input...";
                ValidationText.Text = "Supported modifiers: Ctrl, Alt, Shift (up to 2 combined)";
                ValidationText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(128, 128, 128));
                return;
            }

            // Validate: max 2 modifiers
            if (_pressedModifiers.Count > 2)
            {
                ValidationText.Text = "⚠ Maximum 2 modifiers allowed";
                ValidationText.Foreground = new System.Windows.Media.SolidColorBrush(
                    System.Windows.Media.Color.FromRgb(255, 100, 100));
                return;
            }

            string keysText;
            if (_pressedModifiers.Count > 0)
            {
                keysText = string.Join("+", _pressedModifiers) + " + Scroll";
            }
            else
            {
                keysText = "Scroll";
            }

            RecordedKeysText.Text = keysText;
            RecordedKeys = keysText;
            
            ValidationText.Text = $"✓ Valid keybinding: {keysText}";
            ValidationText.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(100, 200, 100));
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            _pressedModifiers.Clear();
            _hasScrollAction = false;
            RecordedKeys = null;
            RecordedKeysText.Text = "Waiting for input...";
            ValidationText.Text = "Supported modifiers: Ctrl, Alt, Shift (up to 2 combined)";
            ValidationText.Foreground = new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(128, 128, 128));
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(RecordedKeys) && RecordedKeys != "Waiting for input...")
            {
                DialogResult = true;
                Close();
            }
            else
            {
                System.Windows.MessageBox.Show("Please record a keybinding first.", 
                    "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
