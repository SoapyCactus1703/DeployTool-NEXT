using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SmartDeployTool.Models
{
    public enum OptionType
    {
        ComboBox,
        ToggleSwitch,
        DriverComboBox
    }

    public class OptionGroupViewModel : INotifyPropertyChanged
    {
        private int _selectedIndex;
        private bool _isChecked;

        public string Key { get; init; } = "";
        public string Prompt { get; init; } = "";
        public OptionType Type { get; init; }
        public ObservableCollection<string> Options { get; init; } = new();
        public string Description { get; init; } = "";
        public string DriverStatus { get; init; } = "";
        public bool DriverCanInstall { get; init; } = true;

        public int SelectedIndex
        {
            get => _selectedIndex;
            set { _selectedIndex = value; OnPropertyChanged(); }
        }

        public bool IsChecked
        {
            get => _isChecked;
            set { _isChecked = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
