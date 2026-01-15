using Newtonsoft.Json;
using System;
using System.IO;
using TaskbarLumos.Models;

namespace TaskbarLumos.Settings
{
    public sealed class SettingsStore
    {
        private readonly string _dir;
        private readonly string _path;

        public SettingsStore()
        {
            _dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "TaskbarLumos"
            );
            _path = Path.Combine(_dir, "lumos.settings.json");
        }

        public AppSettings Load()
        {
            Directory.CreateDirectory(_dir);

            if (!File.Exists(_path))
                return new AppSettings();

            var json = File.ReadAllText(_path);
            return JsonConvert.DeserializeObject<AppSettings>(json) ?? new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            Directory.CreateDirectory(_dir);

            var json = JsonConvert.SerializeObject(settings, Formatting.Indented);

            var tmp = _path + ".tmp";
            File.WriteAllText(tmp, json);

            if (File.Exists(_path))
                File.Replace(tmp, _path, null);
            else
                File.Move(tmp, _path);
        }

        public string SettingsPath => _path;
    }
}
