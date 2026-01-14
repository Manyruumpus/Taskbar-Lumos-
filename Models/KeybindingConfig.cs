using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TaskbarLumos.Models
{
    public class KeybindingConfig : INotifyPropertyChanged
    {
        private bool _enabled;
        private string _keys = "";

        public string FeatureName { get; set; } = "";
        public string Description { get; set; } = "";

        public bool Enabled
        {
            get => _enabled;
            set
            {
                if (_enabled != value)
                {
                    _enabled = value;
                    OnPropertyChanged();
                }
            }
        }

        public string Keys
        {
            get => _keys;
            set
            {
                if (_keys != value)
                {
                    _keys = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}
