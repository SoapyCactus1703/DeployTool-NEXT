using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using SmartDeployTool.Helpers;
using SmartDeployTool.Models;
using SmartDeployTool.Services;

namespace SmartDeployTool.ViewModels
{
    public abstract class HardwareViewModelBase : ViewModelBase
    {
        protected readonly IHardwareMonitorService _hardwareMonitor;
        protected readonly IDialogService _dialogService;
        protected readonly Dictionary<string, object?> _cachedValues = new();
        protected readonly Dictionary<string, Func<object?>> _propertyGetters = new();
        private List<string> _pendingNotifications = new();
        private bool _batchUpdateActive;

        public string CpuName => _hardwareMonitor.CpuName;
        public float CpuLoad => _hardwareMonitor.CpuLoad;
        public float CpuTemperature => _hardwareMonitor.CpuTemperature;
        public float CpuFrequency => _hardwareMonitor.CpuFrequency;
        public int CpuL2CacheSize => _hardwareMonitor.CpuL2CacheSize;
        public int CpuL3CacheSize => _hardwareMonitor.CpuL3CacheSize;
        public string CpuManufacturer => _hardwareMonitor.CpuManufacturer;
        public string CpuSocket => _hardwareMonitor.CpuSocket;
        public float CpuVoltage => _hardwareMonitor.CpuVoltage;
        public float CpuPower => _hardwareMonitor.CpuPower;
        public string CpuStepping => _hardwareMonitor.CpuStepping;
        public string CpuRevision => _hardwareMonitor.CpuRevision;
        public string CpuProcess => _hardwareMonitor.CpuProcess;
        public string CpuTdp => _hardwareMonitor.CpuTdp;
        public CpuCoreInfo[] CpuCores => _hardwareMonitor.CpuCores;
        public string CpuL2CacheText => CpuL2CacheSize > 0 ? $"{CpuL2CacheSize} KB" : "--";
        public string CpuL3CacheText => CpuL3CacheSize > 0 ? $"{CpuL3CacheSize / 1024} MB" : "--";
        public string CpuLoadText => FormatHelper.FormatPercent(CpuLoad);
        public string CpuTemperatureText => FormatHelper.FormatTemperature(CpuTemperature);
        public string CpuFrequencyText => FormatHelper.FormatFrequency(CpuFrequency);
        public string CpuVoltageText => CpuVoltage > 0 ? $"{CpuVoltage:F2} V" : "-- V";
        public string CpuPowerText => CpuPower > 0 ? $"{CpuPower:F1} W" : "-- W";
        public bool HasCpuCoreTemperatures => _hardwareMonitor.CpuCores.Length > 0;

        public string GpuName => _hardwareMonitor.GpuName;
        public float GpuLoad => _hardwareMonitor.GpuLoad;
        public float GpuTemperature => _hardwareMonitor.GpuTemperature;
        public float GpuMemoryUsed => _hardwareMonitor.GpuMemoryUsed;
        public float GpuMemoryTotal => _hardwareMonitor.GpuMemoryTotal;
        public float GpuMemoryFree => _hardwareMonitor.GpuMemoryFree;
        public string GpuDriverVersion => _hardwareMonitor.GpuDriverVersion;
        public string GpuLoadText => FormatHelper.FormatPercent(GpuLoad);
        public string GpuTemperatureText => FormatHelper.FormatTemperature(GpuTemperature);
        public string GpuMemoryText => FormatHelper.FormatGpuMemory(GpuMemoryUsed, GpuMemoryTotal);

        public int GpuCount => _hardwareMonitor.GpuCount;
        public int CurrentGpuIndex => _hardwareMonitor.CurrentGpuIndex;
        public bool HasMultipleGpus => _hardwareMonitor.GpuCount > 1;
        public string GpuIndexText => GpuCount > 1 ? $"{CurrentGpuIndex + 1}/{GpuCount}" : "";

        public float MemoryLoad => _hardwareMonitor.MemoryLoad;
        public float MemoryAvailable => _hardwareMonitor.MemoryAvailable;
        public float MemoryTotal => _hardwareMonitor.MemoryTotal;
        public string MemoryInfo => _hardwareMonitor.MemoryInfo;

        public float CpuFanSpeed => _hardwareMonitor.CpuFanSpeed;
        public float GpuFanSpeed => _hardwareMonitor.GpuFanSpeed;
        public string CpuFanSpeedText => CpuFanSpeed > 0 ? $"{(int)CpuFanSpeed} RPM" : "-- RPM";
        public string GpuFanSpeedText => GpuFanSpeed > 0 ? $"{(int)GpuFanSpeed} RPM" : "-- RPM";

        public DiskInfo[] Disks => _hardwareMonitor.Disks;
        public NetworkInfo[] Networks => _hardwareMonitor.Networks;

        public string OsName => _hardwareMonitor.OsName;
        public string OsVersion => _hardwareMonitor.OsVersion;
        public string OsInstallDate => _hardwareMonitor.OsInstallDate;
        public bool WindowsActivated => _hardwareMonitor.WindowsActivated;
        public bool OfficeInstalled => _hardwareMonitor.OfficeInstalled;
        public bool OfficeActivated => _hardwareMonitor.OfficeActivated;
        public string WindowsActivationText => WindowsActivated ? "已激活" : "未激活";
        public string OfficeActivationText => OfficeInstalled
            ? (OfficeActivated ? "已激活" : "未激活")
            : "未安装";

        public string MachineName => _hardwareMonitor.MachineName;
        public string UserName => _hardwareMonitor.UserName;
        public string ComputerModel => _hardwareMonitor.ComputerModel;
        public string ComputerManufacturer => _hardwareMonitor.ComputerManufacturer;

        public string BiosManufacturer => _hardwareMonitor.BiosManufacturer;
        public string BiosDate => _hardwareMonitor.BiosDate;
        public string DotNetVersion => _hardwareMonitor.DotNetVersion;
        public string SecureBootStatus => _hardwareMonitor.SecureBootStatus;
        public string BiosMode => _hardwareMonitor.BiosMode;
        public string PowerPlan => _hardwareMonitor.PowerPlan;
        public string VirtualMemoryTotal => _hardwareMonitor.VirtualMemoryTotal;

        protected HardwareViewModelBase(IHardwareMonitorService hardwareMonitor, IDialogService dialogService)
        {
            _hardwareMonitor = hardwareMonitor;
            _dialogService = dialogService;
        }

        protected void CompilePropertyGetters(string[] dynamicProperties, string[]? staticProperties = null)
        {
            var allProperties = staticProperties != null
                ? dynamicProperties.Concat(staticProperties)
                : dynamicProperties;

            var param = Expression.Parameter(typeof(object), "obj");

            foreach (var name in allProperties)
            {
                var prop = GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (prop == null) continue;

                var castThis = Expression.Convert(param, GetType());
                var propAccess = Expression.Property(castThis, prop);
                var castResult = Expression.Convert(propAccess, typeof(object));
                var lambda = Expression.Lambda<Func<object?, object>>(castResult, param);
                var compiled = lambda.Compile();
                _propertyGetters[name] = () => compiled(this);
            }
        }

        protected void NotifyIfChanged(string propertyName)
        {
            object? value;
            if (_propertyGetters.TryGetValue(propertyName, out var getter))
            {
                value = getter();
            }
            else
            {
                value = GetType().GetProperty(propertyName)?.GetValue(this);
            }

            if (_cachedValues.TryGetValue(propertyName, out var cached))
            {
                if (Equals(cached, value)) return;
            }

            _cachedValues[propertyName] = value;

            if (_batchUpdateActive)
            {
                _pendingNotifications.Add(propertyName);
            }
            else
            {
                OnPropertyChanged(propertyName);
            }
        }

        protected void UpdateDynamicProperties(string[] dynamicProperties)
        {
            _batchUpdateActive = true;
            try
            {
                foreach (var name in dynamicProperties)
                {
                    NotifyIfChanged(name);
                }
            }
            finally
            {
                _batchUpdateActive = false;
                FlushPendingNotifications();
            }
        }

        private void FlushPendingNotifications()
        {
            if (_pendingNotifications.Count == 0) return;

            var notifications = _pendingNotifications;
            _pendingNotifications = new List<string>();

            foreach (var name in notifications)
            {
                OnPropertyChanged(name);
            }
        }

        protected void InitializeStaticProperties(string[] staticProperties)
        {
            foreach (var name in staticProperties)
            {
                OnPropertyChanged(name);
            }
        }

        protected void NotifyGpuChanged()
        {
            OnPropertyChanged(nameof(GpuName));
            OnPropertyChanged(nameof(GpuLoad));
            OnPropertyChanged(nameof(GpuTemperature));
            OnPropertyChanged(nameof(GpuMemoryUsed));
            OnPropertyChanged(nameof(GpuMemoryTotal));
            OnPropertyChanged(nameof(GpuMemoryFree));
            OnPropertyChanged(nameof(GpuDriverVersion));
            OnPropertyChanged(nameof(GpuLoadText));
            OnPropertyChanged(nameof(GpuTemperatureText));
            OnPropertyChanged(nameof(GpuMemoryText));
            OnPropertyChanged(nameof(CurrentGpuIndex));
            OnPropertyChanged(nameof(HasMultipleGpus));
            OnPropertyChanged(nameof(GpuIndexText));
        }

        public string FormatDiskSize(long bytes) => FormatHelper.FormatDiskSize(bytes);
        public string FormatNetworkSpeed(float bytesPerSecond) => FormatHelper.FormatNetworkSpeed(bytesPerSecond);
    }
}
