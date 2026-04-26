using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using SmartDeployTool.Helpers;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public class GpuButtonInfo : INotifyPropertyChanged
    {
        private bool _isCurrent;

        public int GpuIndex { get; }
        public int DisplayIndex => GpuIndex + 1;

        public bool IsCurrent
        {
            get => _isCurrent;
            set { _isCurrent = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        public GpuButtonInfo(int gpuIndex, bool isCurrent)
        {
            GpuIndex = gpuIndex;
            _isCurrent = isCurrent;
        }

        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class SystemOverviewViewModel : HardwareViewModelBase
    {
        private const int MaxNetworkHistoryPoints = 120;

        private readonly Queue<double> _networkDownloadHistory = new();
        private readonly Queue<double> _networkUploadHistory = new();
        private double _networkPeakSpeed = 1;
        private List<GpuButtonInfo>? _gpuButtons;

        public event Action<float, float>? DataUpdated;

        public double CpuTemperaturePercent => Math.Min(CpuTemperature, 100);
        public string CpuTemperaturePercentText => FormatHelper.FormatTemperature(CpuTemperature);

        public double GpuTemperaturePercent => Math.Min(GpuTemperature, 100);
        public string GpuTemperaturePercentText => FormatHelper.FormatTemperature(GpuTemperature);

        public bool CanSwitchToPrevGpu => _hardwareMonitor.CurrentGpuIndex > 0;
        public bool CanSwitchToNextGpu => _hardwareMonitor.CurrentGpuIndex < _hardwareMonitor.GpuCount - 1;

        public List<GpuButtonInfo> GpuButtons
        {
            get
            {
                if (_gpuButtons == null || _gpuButtons.Count != _hardwareMonitor.GpuCount)
                {
                    _gpuButtons = new List<GpuButtonInfo>();
                    for (int i = 0; i < _hardwareMonitor.GpuCount; i++)
                    {
                        _gpuButtons.Add(new GpuButtonInfo(i, i == _hardwareMonitor.CurrentGpuIndex));
                    }
                }
                else
                {
                    foreach (var btn in _gpuButtons)
                    {
                        btn.IsCurrent = btn.GpuIndex == _hardwareMonitor.CurrentGpuIndex;
                    }
                }
                return _gpuButtons;
            }
        }

        public string MemoryLoadText => MemoryInfo;
        public string MemoryAvailableText => $"可用：{MemoryAvailable:F1} GB";

        public float TotalDownloadSpeed
        {
            get
            {
                var nets = _hardwareMonitor.Networks;
                if (nets == null) return 0;
                float total = 0;
                foreach (var n in nets) total += n.DownloadSpeed;
                return total;
            }
        }

        public float TotalUploadSpeed
        {
            get
            {
                var nets = _hardwareMonitor.Networks;
                if (nets == null) return 0;
                float total = 0;
                foreach (var n in nets) total += n.UploadSpeed;
                return total;
            }
        }

        public string TotalDownloadSpeedText => FormatHelper.FormatNetworkSpeed(TotalDownloadSpeed);
        public string TotalUploadSpeedText => FormatHelper.FormatNetworkSpeed(TotalUploadSpeed);

        public string MonitorDebugInfo => _hardwareMonitor.MonitorDebugInfo;

        public ICommand SwitchGpuCommand { get; }
        public ICommand ShowDetailCommand { get; }

        private static readonly string[] _dynamicProperties =
        {
            nameof(CpuLoad), nameof(CpuTemperature), nameof(CpuFrequency),
            nameof(CpuLoadText), nameof(CpuTemperatureText), nameof(CpuFrequencyText),
            nameof(CpuTemperaturePercent), nameof(CpuTemperaturePercentText),
            nameof(GpuLoad), nameof(GpuTemperature), nameof(GpuMemoryUsed),
            nameof(GpuLoadText), nameof(GpuTemperatureText), nameof(GpuMemoryText),
            nameof(GpuTemperaturePercent), nameof(GpuTemperaturePercentText),
            nameof(MemoryLoad), nameof(MemoryAvailable), nameof(MemoryLoadText), nameof(MemoryAvailableText),
            nameof(CpuFanSpeed), nameof(GpuFanSpeed), nameof(CpuFanSpeedText), nameof(GpuFanSpeedText),
            nameof(Disks), nameof(Networks),
            nameof(TotalDownloadSpeed), nameof(TotalUploadSpeed),
            nameof(TotalDownloadSpeedText), nameof(TotalUploadSpeedText)
        };

        private static readonly string[] _staticProperties =
        {
            nameof(CpuName), nameof(GpuName), nameof(GpuDriverVersion),
            nameof(GpuCount), nameof(CurrentGpuIndex), nameof(HasMultipleGpus),
            nameof(CanSwitchToPrevGpu), nameof(CanSwitchToNextGpu), nameof(GpuIndexText),
            nameof(MemoryTotal), nameof(MemoryInfo),
            nameof(OsName), nameof(OsVersion), nameof(OsInstallDate),
            nameof(WindowsActivated), nameof(OfficeInstalled), nameof(OfficeActivated),
            nameof(WindowsActivationText), nameof(OfficeActivationText),
            nameof(MachineName), nameof(UserName), nameof(MonitorDebugInfo)
        };

        public SystemOverviewViewModel(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
            : base(hardwareMonitor, dialogService)
        {
            SwitchGpuCommand = new RelayCommand(param =>
            {
                if (param is int index)
                    SwitchToGpu(index);
            });
            ShowDetailCommand = new RelayCommand(_ => ShowDetail());

            CompilePropertyGetters(_dynamicProperties, _staticProperties);
        }

        private void SwitchToGpu(int index)
        {
            if (index >= 0 && index < _hardwareMonitor.GpuCount && index != _hardwareMonitor.CurrentGpuIndex)
            {
                _hardwareMonitor.SwitchGpu(index);
                NotifyGpuChanged();
                OnPropertyChanged(nameof(CanSwitchToPrevGpu));
                OnPropertyChanged(nameof(CanSwitchToNextGpu));
                _ = GpuButtons;
            }
        }

        private void ShowDetail()
        {
            _dialogService.ShowSystemDetailWindow();
        }

        public void UpdateData()
        {
            UpdateDynamicProperties(_dynamicProperties);

            var dl = Math.Max(0, (double)TotalDownloadSpeed);
            var ul = Math.Max(0, (double)TotalUploadSpeed);

            _networkDownloadHistory.Enqueue(dl);
            _networkUploadHistory.Enqueue(ul);

            while (_networkDownloadHistory.Count > MaxNetworkHistoryPoints)
                _networkDownloadHistory.Dequeue();
            while (_networkUploadHistory.Count > MaxNetworkHistoryPoints)
                _networkUploadHistory.Dequeue();

            var currentMax = Math.Max(dl, ul);
            _networkPeakSpeed = Math.Max(_networkPeakSpeed * 0.95, currentMax);
            _networkPeakSpeed = Math.Max(_networkPeakSpeed, 1);

            DataUpdated?.Invoke(TotalDownloadSpeed, TotalUploadSpeed);
        }

        public (double[] Downloads, double[] Uploads, double PeakSpeed) GetNetworkHistory()
        {
            return (_networkDownloadHistory.ToArray(), _networkUploadHistory.ToArray(), _networkPeakSpeed);
        }

        public void InitializeData()
        {
            InitializeStaticProperties(_staticProperties);
            foreach (var name in _dynamicProperties)
            {
                OnPropertyChanged(name);
                _cachedValues.Remove(name);
            }
            OnPropertyChanged(nameof(GpuButtons));
        }
    }
}
