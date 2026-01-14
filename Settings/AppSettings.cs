namespace TaskbarLumos.Settings
{
    public sealed class AppSettings
    {
        public int SchemaVersion { get; set; } = 2;

        // New: separate presets
        public int BrightnessScrollStep { get; set; } = 10;
        public int VolumeScrollStep { get; set; } = 2;

        // Keep for compatibility with old files (SchemaVersion 1)
        public int ScrollStep { get; set; } = 10;

        public string CurrentMode { get; set; } = "Brightness";
    }
}
