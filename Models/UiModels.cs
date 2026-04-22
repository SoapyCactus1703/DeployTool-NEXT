using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Models
{
    public class SelectableSoftware : ViewModelBase
    {
        private bool _isSelected;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public string InstallerType { get; set; } = string.Empty;
        public int Order { get; set; }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }

    public class SoftwareDisplayItem
    {
        public int Order { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }

    public class SelectableOption
    {
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string File { get; set; } = string.Empty;
        public bool IsSelected { get; set; }
    }
}
