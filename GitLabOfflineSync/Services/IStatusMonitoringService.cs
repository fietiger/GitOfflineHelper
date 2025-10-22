using System;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface IStatusMonitoringService
    {
        /// <summary>
        /// 状态更新事件
        /// </summary>
        event EventHandler<StatusUpdateEventArgs>? StatusUpdated;

        /// <summary>
        /// 开始状态监控
        /// </summary>
        /// <param name="offlineRepositoryPath">离线仓库路径</param>
        /// <param name="onlineRepositoryPath">在线仓库路径</param>
        /// <param name="autoRefreshIntervalSeconds">自动刷新间隔（秒）</param>
        Task StartMonitoringAsync(string? offlineRepositoryPath, string? onlineRepositoryPath, int autoRefreshIntervalSeconds = 30);

        /// <summary>
        /// 停止状态监控
        /// </summary>
        Task StopMonitoringAsync();

        /// <summary>
        /// 手动刷新状态
        /// </summary>
        Task RefreshStatusAsync();

        /// <summary>
        /// 获取当前离线环境状态
        /// </summary>
        Task<RepositoryStatus> GetOfflineStatusAsync();

        /// <summary>
        /// 获取当前在线环境状态
        /// </summary>
        Task<RepositoryStatus> GetOnlineStatusAsync();

        /// <summary>
        /// 检查监控是否正在运行
        /// </summary>
        bool IsMonitoring { get; }
    }

    public class StatusUpdateEventArgs : EventArgs
    {
        public RepositoryStatus? OfflineStatus { get; set; }
        public RepositoryStatus? OnlineStatus { get; set; }
        public DateTime UpdateTime { get; set; }
    }

    public class RepositoryStatus
    {
        public string RepositoryPath { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public bool HasUncommittedChanges { get; set; }
        public int UncommittedFilesCount { get; set; }
        public int UnpushedCommitsCount { get; set; }
        public int LocalAheadCount { get; set; }
        public int RemoteAheadCount { get; set; }
        public string CurrentBranch { get; set; } = string.Empty;
        public DateTime LastUpdateTime { get; set; }
        public string? ErrorMessage { get; set; }
    }
}