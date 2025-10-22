using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.ViewModels
{
    public partial class MainViewModel : ViewModelBase
    {
        private readonly IConfigurationManager _configurationManager;
        private readonly IGitOperationsService _gitOperationsService;
        private readonly IRemovableMediaManager _removableMediaManager;
        private readonly ISynchronizationService _synchronizationService;
        private readonly ILoggingService _loggingService;
        private readonly IStatusMonitoringService _statusMonitoringService;

        public MainViewModel(
            IConfigurationManager configurationManager,
            IGitOperationsService gitOperationsService,
            IRemovableMediaManager removableMediaManager,
            ISynchronizationService synchronizationService,
            ILoggingService loggingService,
            IStatusMonitoringService statusMonitoringService)
        {
            _configurationManager = configurationManager;
            _gitOperationsService = gitOperationsService;
            _removableMediaManager = removableMediaManager;
            _synchronizationService = synchronizationService;
            _loggingService = loggingService;
            _statusMonitoringService = statusMonitoringService;

            // 初始化集合
            AvailableMedia = new ObservableCollection<MediaInfoViewModel>();
            
            // 订阅介质事件
            _removableMediaManager.MediaInserted += OnMediaInserted;
            _removableMediaManager.MediaRemoved += OnMediaRemoved;
            
            // 初始化数据
            _ = InitializeAsync();
        }

        #region 基本属性

        [ObservableProperty]
        private string _title = "GitLab 离在线环境同步管理";

        [ObservableProperty]
        private bool _isOfflineEnvironment = true;

        [ObservableProperty]
        private bool _isOnlineEnvironment = false;

        [ObservableProperty]
        private string _statusMessage = "就绪";

        [ObservableProperty]
        private bool _isOperationInProgress = false;

        [ObservableProperty]
        private int _progressValue = 0;

        [ObservableProperty]
        private string _progressText = "";

        [ObservableProperty]
        private DateTime _lastUpdateTime = DateTime.Now;

        #endregion

        #region 仓库状态属性

        [ObservableProperty]
        private string _currentRepositoryPath = "未配置";

        [ObservableProperty]
        private string _repositoryStatusText = "未知";

        [ObservableProperty]
        private Brush _repositoryStatusColor = Brushes.Gray;

        [ObservableProperty]
        private string _currentBranch = "未知";

        [ObservableProperty]
        private string _uncommittedChangesText = "0 个文件";

        [ObservableProperty]
        private string _unpushedCommitsText = "0 个提交";

        [ObservableProperty]
        private string _lastSyncTimeText = "从未同步";

        #endregion

        #region 介质管理属性

        [ObservableProperty]
        private ObservableCollection<MediaInfoViewModel> _availableMedia;

        [ObservableProperty]
        private MediaInfoViewModel? _selectedMedia;

        [ObservableProperty]
        private int _detectedMediaCount = 0;

        #endregion

        #region 环境切换

        partial void OnIsOfflineEnvironmentChanged(bool value)
        {
            if (value)
            {
                IsOnlineEnvironment = false;
                _ = RefreshRepositoryStatusAsync();
            }
        }

        partial void OnIsOnlineEnvironmentChanged(bool value)
        {
            if (value)
            {
                IsOfflineEnvironment = false;
                _ = RefreshRepositoryStatusAsync();
            }
        }

        #endregion

        #region 命令

        [RelayCommand]
        private async Task ShowConfigurationAsync()
        {
            try
            {
                StatusMessage = "打开配置窗口...";
                await _loggingService.LogOperationAsync("UI操作", "配置窗口", "打开配置管理窗口");
                
                // TODO: 在后续任务中实现配置窗口
                MessageBox.Show("配置窗口将在后续任务中实现", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                
                StatusMessage = "就绪";
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("UI操作", "配置窗口", ex);
                StatusMessage = "打开配置窗口失败";
                MessageBox.Show($"打开配置窗口失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task ShowLogViewerAsync()
        {
            try
            {
                StatusMessage = "打开日志查看器...";
                await _loggingService.LogOperationAsync("UI操作", "日志查看器", "打开日志查看窗口");
                
                // TODO: 在后续任务中实现日志查看器
                MessageBox.Show("日志查看器将在后续任务中实现", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                
                StatusMessage = "就绪";
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("UI操作", "日志查看器", ex);
                StatusMessage = "打开日志查看器失败";
                MessageBox.Show($"打开日志查看器失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task RefreshStatusAsync()
        {
            try
            {
                StatusMessage = "刷新状态中...";
                IsOperationInProgress = true;
                ProgressValue = 0;
                ProgressText = "正在刷新...";

                await RefreshRepositoryStatusAsync();
                await RefreshMediaListAsync();

                ProgressValue = 100;
                ProgressText = "完成";
                StatusMessage = "状态刷新完成";
                LastUpdateTime = DateTime.Now;

                await Task.Delay(1000); // 显示完成状态1秒
                IsOperationInProgress = false;
                StatusMessage = "就绪";
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("状态刷新", "全部状态", ex);
                StatusMessage = "状态刷新失败";
                IsOperationInProgress = false;
                MessageBox.Show($"状态刷新失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task StartOfflineToOnlineSyncAsync()
        {
            try
            {
                StatusMessage = "开始离线到在线同步...";
                await _loggingService.LogOperationAsync("同步操作", "离线到在线", "开始同步流程");
                
                // TODO: 在后续任务中实现同步向导
                MessageBox.Show("同步向导将在后续任务中实现", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                
                StatusMessage = "就绪";
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("同步操作", "离线到在线", ex);
                StatusMessage = "同步操作失败";
                MessageBox.Show($"同步操作失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task StartOnlineToOfflineSyncAsync()
        {
            try
            {
                StatusMessage = "开始在线到离线同步...";
                await _loggingService.LogOperationAsync("同步操作", "在线到离线", "开始同步流程");
                
                // TODO: 在后续任务中实现同步向导
                MessageBox.Show("同步向导将在后续任务中实现", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                
                StatusMessage = "就绪";
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("同步操作", "在线到离线", ex);
                StatusMessage = "同步操作失败";
                MessageBox.Show($"同步操作失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        [RelayCommand]
        private async Task RefreshMediaAsync()
        {
            try
            {
                StatusMessage = "刷新介质列表...";
                await RefreshMediaListAsync();
                StatusMessage = "介质列表刷新完成";
                LastUpdateTime = DateTime.Now;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("介质管理", "刷新列表", ex);
                StatusMessage = "介质列表刷新失败";
                MessageBox.Show($"介质列表刷新失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #endregion

        #region 私有方法

        private async Task InitializeAsync()
        {
            try
            {
                await RefreshRepositoryStatusAsync();
                await RefreshMediaListAsync();
                LastUpdateTime = DateTime.Now;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("初始化", "主窗口", ex);
            }
        }

        private async Task RefreshRepositoryStatusAsync()
        {
            try
            {
                var config = await _configurationManager.LoadConfigurationAsync();
                
                // 根据当前环境获取仓库路径
                var repositoryPath = IsOfflineEnvironment ? config.OfflineRepositoryPath : config.OnlineRepositoryPath;
                CurrentRepositoryPath = string.IsNullOrEmpty(repositoryPath) ? "未配置" : repositoryPath;

                if (string.IsNullOrEmpty(repositoryPath))
                {
                    RepositoryStatusText = "未配置";
                    RepositoryStatusColor = Brushes.Gray;
                    CurrentBranch = "未知";
                    UncommittedChangesText = "0 个文件";
                    UnpushedCommitsText = "0 个提交";
                    LastSyncTimeText = "从未同步";
                    return;
                }

                // 检查仓库是否有效
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (!isValid)
                {
                    RepositoryStatusText = "无效仓库";
                    RepositoryStatusColor = Brushes.Red;
                    CurrentBranch = "未知";
                    UncommittedChangesText = "0 个文件";
                    UnpushedCommitsText = "0 个提交";
                    LastSyncTimeText = "从未同步";
                    return;
                }

                // 获取仓库状态
                var repoInfo = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                
                // 更新状态显示
                RepositoryStatusText = repoInfo.HasUncommittedChanges ? "有未提交变更" : "干净";
                RepositoryStatusColor = repoInfo.HasUncommittedChanges ? Brushes.Orange : Brushes.Green;
                CurrentBranch = repoInfo.CurrentBranch;
                UncommittedChangesText = $"{repoInfo.UncommittedFilesCount} 个文件";
                UnpushedCommitsText = $"{repoInfo.UnpushedCommitsCount} 个提交";
                LastSyncTimeText = repoInfo.LastSyncTime == default ? "从未同步" : repoInfo.LastSyncTime.ToString("yyyy-MM-dd HH:mm:ss");
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("状态刷新", "仓库状态", ex);
                RepositoryStatusText = "状态获取失败";
                RepositoryStatusColor = Brushes.Red;
            }
        }

        private async Task RefreshMediaListAsync()
        {
            try
            {
                var mediaList = await _removableMediaManager.GetAvailableMediaAsync();
                
                Application.Current.Dispatcher.Invoke(() =>
                {
                    AvailableMedia.Clear();
                    foreach (var media in mediaList)
                    {
                        AvailableMedia.Add(new MediaInfoViewModel(media));
                    }
                    DetectedMediaCount = AvailableMedia.Count;
                });
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("介质管理", "获取介质列表", ex);
            }
        }

        private async void OnMediaInserted(object? sender, MediaEventArgs e)
        {
            try
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    AvailableMedia.Add(new MediaInfoViewModel(e.MediaInfo));
                    DetectedMediaCount = AvailableMedia.Count;
                });
                
                StatusMessage = $"检测到新介质: {e.MediaInfo.DriveLetter}";
                await _loggingService.LogOperationAsync("介质事件", e.MediaInfo.DriveLetter, "介质插入");
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("介质事件", "插入处理", ex);
            }
        }

        private async void OnMediaRemoved(object? sender, MediaEventArgs e)
        {
            try
            {
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    var mediaToRemove = AvailableMedia.FirstOrDefault(m => m.DriveLetter == e.MediaInfo.DriveLetter);
                    if (mediaToRemove != null)
                    {
                        AvailableMedia.Remove(mediaToRemove);
                        DetectedMediaCount = AvailableMedia.Count;
                    }
                });
                
                StatusMessage = $"介质已移除: {e.MediaInfo.DriveLetter}";
                await _loggingService.LogOperationAsync("介质事件", e.MediaInfo.DriveLetter, "介质移除");
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("介质事件", "移除处理", ex);
            }
        }

        #endregion
    }

    /// <summary>
    /// 介质信息的ViewModel包装类
    /// </summary>
    public class MediaInfoViewModel : ViewModelBase
    {
        private readonly MediaInfo _mediaInfo;

        public MediaInfoViewModel(MediaInfo mediaInfo)
        {
            _mediaInfo = mediaInfo;
        }

        public string DriveLetter => _mediaInfo.DriveLetter;
        public string Path => _mediaInfo.Path;
        public long TotalSpace => _mediaInfo.TotalSpace;
        public long FreeSpace => _mediaInfo.FreeSpace;
        public bool IsWritable => _mediaInfo.IsWritable;

        public string FormattedFreeSpace
        {
            get
            {
                const double KB = 1024;
                const double MB = KB * 1024;
                const double GB = MB * 1024;

                if (FreeSpace >= GB)
                    return $"{FreeSpace / GB:F1} GB";
                else if (FreeSpace >= MB)
                    return $"{FreeSpace / MB:F1} MB";
                else if (FreeSpace >= KB)
                    return $"{FreeSpace / KB:F1} KB";
                else
                    return $"{FreeSpace} B";
            }
        }

        public Brush StatusColor => IsWritable ? Brushes.Green : Brushes.Red;
        public string StatusText => IsWritable ? "可写" : "只读";
    }
}