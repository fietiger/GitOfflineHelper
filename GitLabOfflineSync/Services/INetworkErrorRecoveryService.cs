using System;
using System.Threading.Tasks;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 网络错误恢复服务接口
    /// </summary>
    public interface INetworkErrorRecoveryService
    {
        /// <summary>
        /// 测试网络连接
        /// </summary>
        /// <returns>网络是否可用</returns>
        Task<bool> TestNetworkConnectivityAsync();

        /// <summary>
        /// 测试特定主机的连接
        /// </summary>
        /// <param name="host">主机地址</param>
        /// <param name="timeout">超时时间（毫秒）</param>
        /// <returns>是否可以连接</returns>
        Task<bool> TestHostConnectivityAsync(string host, int timeout = 5000);

        /// <summary>
        /// 带重试的网络操作
        /// </summary>
        /// <typeparam name="T">返回类型</typeparam>
        /// <param name="operation">网络操作</param>
        /// <param name="maxRetries">最大重试次数</param>
        /// <param name="retryDelay">重试延迟（毫秒）</param>
        /// <returns>操作结果</returns>
        Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, int maxRetries = 3, int retryDelay = 1000);

        /// <summary>
        /// 带重试的网络操作（无返回值）
        /// </summary>
        /// <param name="operation">网络操作</param>
        /// <param name="maxRetries">最大重试次数</param>
        /// <param name="retryDelay">重试延迟（毫秒）</param>
        /// <returns>是否成功</returns>
        Task<bool> ExecuteWithRetryAsync(Func<Task> operation, int maxRetries = 3, int retryDelay = 1000);

        /// <summary>
        /// 检查GitLab服务器连接
        /// </summary>
        /// <param name="gitLabUrl">GitLab服务器URL</param>
        /// <returns>是否可以连接</returns>
        Task<bool> TestGitLabConnectivityAsync(string gitLabUrl);

        /// <summary>
        /// 获取网络状态信息
        /// </summary>
        /// <returns>网络状态信息</returns>
        Task<NetworkStatus> GetNetworkStatusAsync();
    }

    /// <summary>
    /// 网络状态信息
    /// </summary>
    public class NetworkStatus
    {
        public bool IsConnected { get; set; }
        public bool IsInternetAvailable { get; set; }
        public string ConnectionType { get; set; } = string.Empty;
        public long LatencyMs { get; set; }
        public DateTime LastChecked { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;
    }
}