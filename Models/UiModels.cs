using System.ComponentModel;
using System.Runtime.CompilerServices;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Models
{
    /// <summary>
    /// 可选择软件 - 用于 UI 展示的软件项（支持选中/取消选中）
    /// 继承自 ViewModelBase 以支持数据绑定
    /// </summary>
    public class SelectableSoftware : ViewModelBase
    {
        private bool _isSelected;
        /// <summary>软件名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>所属分类</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>安装文件名</summary>
        public string File { get; set; } = string.Empty;
        /// <summary>安装器类型</summary>
        public string InstallerType { get; set; } = string.Empty;
        /// <summary>安装顺序</summary>
        public int Order { get; set; }

        /// <summary>是否被选中（支持数据绑定）</summary>
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }

    /// <summary>
    /// 软件显示项 - 用于在部署详情对话框中展示软件信息
    /// </summary>
    public class SoftwareDisplayItem
    {
        /// <summary>安装顺序</summary>
        public int Order { get; set; }
        /// <summary>软件名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>所属分类</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>状态描述</summary>
        public string Status { get; set; } = string.Empty;
    }

    /// <summary>
    /// 可选择选项 - 用于 UI 中的可选项展示（支持选中/取消选中）
    /// 实现 INotifyPropertyChanged 以支持数据绑定
    /// </summary>
    public class SelectableOption : INotifyPropertyChanged
    {
        /// <summary>选项名称</summary>
        public string Name { get; set; } = string.Empty;
        /// <summary>所属分类</summary>
        public string Category { get; set; } = string.Empty;
        /// <summary>关联的文件</summary>
        public string File { get; set; } = string.Empty;

        private bool _isSelected;
        /// <summary>是否被选中（支持数据绑定）</summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        /// <summary>属性变更事件</summary>
        public event PropertyChangedEventHandler? PropertyChanged;
        /// <summary>触发属性变更通知</summary>
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
