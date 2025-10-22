using System;
using System.Threading;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public class StatusMonitoringService : IStatusMonitoringService, IDisposable
    {
        private readonly IGitOperationsService _gitOperationsService;
        private readonly ILoggingService _loggingService;
        private Timer? _refreshTimer;
        private string? _offlineRepositoryPath;
        private string? _onlineRepositoryPath;
        private int _refreshIntervalSeconds;
        private bool _isMonitoring;
        private readonly SemaphoreSlim _refreshSemaphore;

        public event EventHandler<StatusUpdateEventArgs>? StatusUpdated;

        public bool IsMonitoring => _isMonitoring;

        public StatusMonitoringService(IGitOperationsService gitOperationsService, ILoggingService loggingService)
        {
            _gitOperationsService = gitOperationsService ?? throw new ArgumentNullException(nameof(gitOperationsService));
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _refreshSemaphore = new SemaphoreSlim(1, 1);
        }

        public async Task StartMonitoringAsync(string? offlineRepositoryPath, string? onlineRepositoryPath, int autoRefreshIntervalSeconds = 30)
        {
            if (_isMonitoring)
            {
                await StopMonitoringAsync();
            }

            _offlineRepositoryPath = offlineRepositoryPath;
            _onlineRepositoryPath = onlineRepositoryPath;
            _refreshIntervalSeconds = Math.Max(autoRefreshIntervalSeconds, 5); // 最小5秒间隔

            _isMonitoring = true;

            // 立即执行一次状态检查
            await RefreshStatusAsync();

            // 启动定时器
            _refreshTimer = new Timer(async _ => await RefreshStatusAsync(), null, 
                TimeSpan.FromSeconds(_refreshIntervalSeconds), 
                TimeSpan.FromSeconds(_refreshIntervalSeconds));

            await _loggingService.LogOperationAsync("状态监控", "监控服务", "已启动", 
                $"离线路径: {_offlineRepositoryPath}, 在线路径: {_onlineRepositoryPath}, 刷新间隔: {_refreshIntervalSeconds}秒");
        }

        public async Task StopMonitoringAsync()
        {
            if (!_isMonitoring)
                return;

            _isMonitoring = false;

            _refreshTimer?.Dispose();
            _refreshTimer = null;

            await _loggingService.LogOperationAsync("状态监控", "监控服务", "已停止");
        }

        public async Task RefreshStatusAsync()
        {
            if (!_refreshSemaphore.Wait(100)) // 避免并发刷新
                return;

            try
            {
                var updateArgs = new StatusUpdateEventArgs
                {
                    UpdateTime = DateTime.Now
                };

                // 检查离线仓库状态
                if (!string.IsNullOrWhiteSpace(_offlineRepositoryPath))
                {
                    updateArgs.OfflineStatus = await GetRepositoryStatusAsync(_offlineRepositoryPath, "离线");
                }

                // 检查在线仓库状态
                if (!string.IsNullOrWhiteSpace(_onlineRepositoryPath))
                {
                    updateArgs.OnlineStatus = await GetRepositoryStatusAsync(_onlineRepositoryPath, "在线");
                }

                // 触发状态更新事件
                StatusUpdated?.Invoke(this, updateArgs);
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("状态监控", "状态刷新", ex);
            }
            finally
            {
                _refreshSemaphore.Release();
            }
        }

        public async Task<RepositoryStatus> GetOfflineStatusAsync()
        {
            if (string.IsNullOrWhiteSpace(_offlineRepositoryPath))
            {
                return new RepositoryStatus
                {
                    RepositoryPath = string.Empty,
                    IsValid = false,
                    ErrorMessage = "离线仓库路径未配置"
                };
            }

            return await GetRepositoryStatusAsync(_offlineRepositoryPath, "离线");
        }

        public async Task<RepositoryStatus> GetOnlineStatusAsync()
        {
            if (string.IsNullOrWhiteSpace(_onlineRepositoryPath))
            {
                return new RepositoryStatus
                {
                    RepositoryPath = string.Empty,
                    IsValid = false,
                    ErrorMessage = "在线仓库路径未配置"
                };
            }

            return await GetRepositoryStatusAsync(_onlineRepositoryPath, "在线");
        }

        private async Task<RepositoryStatus> GetRepositoryStatusAsync(string repositoryPath, string environmentType)
        {
            var status = new RepositoryStatus
            {
                RepositoryPath = repositoryPath,
                LastUpdateTime = DateTime.Now
            };

            try
            {
                // 检查仓库是否有效
                status.IsValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);

                if (!status.IsValid)
                {
                    status.ErrorMessage = "不是有效的Git仓库";
                    return status;
                }

                // 获取仓库详细状态
                var repoInfo = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                
                status.HasUncommittedChanges = repoInfo.HasUncommittedChanges;
                status.UncommittedFilesCount = repoInfo.UncommittedFilesCount;
                status.UnpushedCommitsCount = repoInfo.UnpushedCommitsCount;
                status.CurrentBranch = repoInfo.CurrentBranch;

                // 对于在线环境，检查与远程的差异
                if (environmentType == "在线")
                {
                    try
                    {
                        // 这里可以扩展获取远程分支差异的逻辑
                        // 目前使用UnpushedCommitsCount作为本地领先数
                        status.LocalAheadCount = repoInfo.UnpushedCommitsCount;
                        status.RemoteAheadCount = 0; // 需要实际的Git操作来获取
                    }
                    catch (Exception ex)
                    {
                        await _loggingService.LogWarningAsync("状态监控", $"{environmentType}仓库远程检查", 
                            $"无法获取远程分支差异: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                status.IsValid = false;
                status.ErrorMessage = ex.Message;
                await _loggingService.LogErrorAsync("状态监控", $"{environmentType}仓库状态检查", ex);
            }

            return status;
        }

        public void Dispose()
        {
            _refreshTimer?.Dispose();
            _refreshSemaphore?.Dispose();
        }
    }
}