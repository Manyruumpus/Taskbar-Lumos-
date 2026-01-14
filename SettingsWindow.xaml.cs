using System;
using System.Windows;
using TaskbarLumos.Settings;

namespace TaskbarLumos
{
    public partial class SettingsWindow : Window
    {
        private readonly SettingsStore store = new();
        private AppSettings settings = new();

        public SettingsWindow()
        {
            InitializeComponent();

            settings = store.Load();

            // For now: same ScrollStep shown in both tabs (we will make them separate next).
            // BrightnessStepBox.Text = settings.ScrollStep.ToString();
            // VolumeStepBox.Text = settings.ScrollStep.ToString();

            BrightnessStepBox.Text = settings.BrightnessScrollStep.ToString();
            VolumeStepBox.Text = settings.VolumeScrollStep.ToString();


            // Select tab based on CurrentMode
            if (string.Equals(settings.CurrentMode, "Volume", StringComparison.OrdinalIgnoreCase))
                ModeTabs.SelectedIndex = 1;
            else
                ModeTabs.SelectedIndex = 0;

            CancelBtn.Click += (_, __) => Close();
            SaveBtn.Click += (_, __) => SaveAndClose();
        }

        private void SaveAndClose()
        {
            if (!int.TryParse(BrightnessStepBox.Text, out var bStep) ||
                !int.TryParse(VolumeStepBox.Text, out var vStep))
            {
                System.Windows.MessageBox.Show("Steps must be numbers.");
                return;
            }

            bStep = Math.Clamp(bStep, 1, 25);
            vStep = Math.Clamp(vStep, 1, 25);

            settings.BrightnessScrollStep = bStep;
            settings.VolumeScrollStep = vStep;

            // Keep CurrentMode based on selected tab (optional but nice)
            settings.CurrentMode = (ModeTabs.SelectedIndex == 1) ? "Volume" : "Brightness";

            store.Save(settings);
            System.Windows.Application.Current.Properties["ReloadSettings"] = true;
            Close();
        }
    }
}
