using System.Collections.ObjectModel;

namespace SmartDeployTool.Models
{
    public enum OptionType
    {
        ComboBox,
        ToggleSwitch,
        DriverComboBox
    }

    public class OptionGroupViewModel : ObservableObject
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
            set => SetProperty(ref _selectedIndex, value);
        }

        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }
    }
}
