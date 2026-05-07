using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using SmartDeployTool.ViewModels;

namespace SmartDeployTool.Services
{
    public interface INavigationService
    {
        ViewModelBase CurrentViewModel { get; }
        int SelectedNavIndex { get; }
        int MinNavIndex { get; }
        int MaxNavIndex { get; }
        event Action<ViewModelBase>? CurrentViewModelChanged;
        event Action<int>? SelectedNavIndexChanged;
        void NavigateTo(int index);
    }

    public class NavigationService : INavigationService
    {
        private readonly ILogService _logService;
        private readonly Dictionary<int, ViewModelBase> _pages;
        private readonly Dictionary<int, Func<Task>?> _initActions;

        private ViewModelBase _currentViewModel;
        private int _selectedNavIndex;

        public ViewModelBase CurrentViewModel => _currentViewModel;
        public int SelectedNavIndex => _selectedNavIndex;
        public int MinNavIndex => _pages.Keys.Min();
        public int MaxNavIndex => _pages.Keys.Max();

        public event Action<ViewModelBase>? CurrentViewModelChanged;
        public event Action<int>? SelectedNavIndexChanged;

        public NavigationService(ILogService logService, Dictionary<int, ViewModelBase> pageMap, Dictionary<int, Func<Task>?>? initActions = null)
        {
            _logService = logService;
            _pages = pageMap;
            _initActions = initActions ?? new Dictionary<int, Func<Task>?>();

            _currentViewModel = _pages.TryGetValue(1, out var first) ? first : throw new ArgumentException("页面映射必须包含索引 1");
            _selectedNavIndex = 1;
        }

        public void NavigateTo(int index)
        {
            if (!_pages.TryGetValue(index, out var page)) return;

            var pageName = index switch
            {
                1 => "系统概况",
                2 => "部署工具",
                3 => "优化工具",
                4 => "驱动安装",
                _ => $"页面{index}"
            };
            _logService.LogInfo($"导航到: {pageName}");

            _currentViewModel.OnDeactivated();

            _currentViewModel = page;
            _selectedNavIndex = index;

            _currentViewModel.OnActivated();

            if (_initActions.TryGetValue(index, out var initAction) && initAction != null)
            {
                _ = SafeInitAsync(initAction);
            }

            CurrentViewModelChanged?.Invoke(_currentViewModel);
            SelectedNavIndexChanged?.Invoke(index);
        }

        private async Task SafeInitAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                _logService.LogError($"异步初始化异常: {ex.Message}");
            }
        }
    }
}
