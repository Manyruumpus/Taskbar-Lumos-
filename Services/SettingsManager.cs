using TaskbarLumos.Models;
using TaskbarLumos.Settings;

namespace TaskbarLumos.Services
{
    public sealed class SettingsManager
    {
        private static SettingsManager? _instance;
        public static SettingsManager Instance => _instance ??= new SettingsManager();

        private readonly SettingsStore _store = new SettingsStore();

        public AppSettings CurrentSettings { get; private set; }

        private SettingsManager()
        {
            CurrentSettings = _store.Load();
        }

        public void Reload()
        {
            CurrentSettings = _store.Load();
        }

        public void SaveSettings()
        {
            _store.Save(CurrentSettings);
        }

        public int GetStepSize(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.StepSize;

            return 10;
        }

        public bool IsFeatureEnabled(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.Enabled;

            return true;
        }

        public string GetKeybinding(string featureName)
        {
            if (CurrentSettings.Features.TryGetValue(featureName, out var feature))
                return feature.Keys;

            return "";
        }

        public string SettingsPath => _store.SettingsPath;
    }
}
