using System;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Threading.Tasks;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 网络错误恢复服务实现
    /// </summary>
    public class NetworkErrorRecoveryService : INetworkErrorRecoveryService
    {
        private readonly ILoggingService _loggingService;
        private readonly HttpClient _httpClient;

        public NetworkErrorRecoveryService(ILoggingService loggingService)
        {
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
        }

        public async Task<bool> TestNetworkConnectivityAsync()
        {
            await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestNetworkConnectivity", "测试网络连接");

            try
            {
                // 测试多个公共DNS服务器
                var testHosts = new[] { "8.8.8.8", "1.1.1.1", "208.67.222.222" };
                
                foreach (var host in testHosts)
                {
                    if (await TestHostConnectivityAsync(host, 3000))
                    {
                        await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestNetworkConnectivity", 
                            $"网络连接正常，通过主机: {host}");
                        return true;
                    }
                }

                await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestNetworkConnectivity", 
                    "所有测试主机都无法连接");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("NetworkErrorRecovery", "TestNetworkConnectivity", ex);
                return false;
            }
        }

        public async Task<bool> TestHostConnectivityAsync(string host, int timeout = 5000)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, timeout);
                
                var isConnected = reply.Status == IPStatus.Success;
                await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestHostConnectivity", 
                    $"主机 {host} 连接测试: {(isConnected ? "成功" : "失败")}, 状态: {reply.Status}");
                
                return isConnected;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("NetworkErrorRecovery", "TestHostConnectivity", ex);
                return false;
            }
        }

        public async Task<T> ExecuteWithRetryAsync<T>(Func<Task<T>> operation, int maxRetries = 3, int retryDelay = 1000)
        {
            await _loggingService.LogOperationAsync("NetworkErrorRecovery", "ExecuteWithRetry", 
                $"开始执行带重试的操作，最大重试次数: {maxRetries}");

            Exception lastException = null;

            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "ExecuteWithRetry", 
                        $"第 {attempt} 次尝试");

                    var result = await operation();
                    
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "ExecuteWithRetry", 
                        $"操作成功，第 {attempt} 次尝试");
                    
                    return result;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    await _loggingService.LogErrorAsync("NetworkErrorRecovery", "ExecuteWithRetry", ex);

                    if (attempt < maxRetries)
                    {
                        await _loggingService.LogOperationAsync("NetworkErrorRecovery", "ExecuteWithRetry", 
                            $"第 {attempt} 次尝试失败，等待 {retryDelay}ms 后重试");
                        
                        await Task.Delay(retryDelay * attempt); // 指数退避
                    }
                }
            }

            await _loggingService.LogOperationAsync("NetworkErrorRecovery", "ExecuteWithRetry", 
                $"所有重试都失败，最大重试次数: {maxRetries}");

            throw lastException ?? new InvalidOperationException("操作失败且没有异常信息");
        }

        public async Task<bool> ExecuteWithRetryAsync(Func<Task> operation, int maxRetries = 3, int retryDelay = 1000)
        {
            try
            {
                await ExecuteWithRetryAsync(async () =>
                {
                    await operation();
                    return true;
                }, maxRetries, retryDelay);
                
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> TestGitLabConnectivityAsync(string gitLabUrl)
        {
            await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                $"测试GitLab连接: {gitLabUrl}");

            try
            {
                if (string.IsNullOrWhiteSpace(gitLabUrl))
                {
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                        "GitLab URL为空");
                    return false;
                }

                // 解析URL获取主机名
                if (!Uri.TryCreate(gitLabUrl, UriKind.Absolute, out var uri))
                {
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                        "GitLab URL格式无效");
                    return false;
                }

                // 首先测试主机连接
                var hostConnected = await TestHostConnectivityAsync(uri.Host, 5000);
                if (!hostConnected)
                {
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                        $"无法连接到GitLab主机: {uri.Host}");
                    return false;
                }

                // 尝试HTTP连接测试
                try
                {
                    using var response = await _httpClient.GetAsync($"{uri.Scheme}://{uri.Host}", 
                        HttpCompletionOption.ResponseHeadersRead);
                    
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                        $"GitLab HTTP连接测试成功，状态码: {response.StatusCode}");
                    
                    return response.IsSuccessStatusCode || 
                           response.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                           response.StatusCode == System.Net.HttpStatusCode.Forbidden;
                }
                catch (HttpRequestException httpEx)
                {
                    await _loggingService.LogOperationAsync("NetworkErrorRecovery", "TestGitLabConnectivity", 
                        $"GitLab HTTP连接失败: {httpEx.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("NetworkErrorRecovery", "TestGitLabConnectivity", ex);
                return false;
            }
        }

        public async Task<NetworkStatus> GetNetworkStatusAsync()
        {
            await _loggingService.LogOperationAsync("NetworkErrorRecovery", "GetNetworkStatus", "获取网络状态信息");

            var status = new NetworkStatus
            {
                LastChecked = DateTime.Now
            };

            try
            {
                // 检查基本网络连接
                status.IsConnected = NetworkInterface.GetIsNetworkAvailable();
                
                if (status.IsConnected)
                {
                    // 测试互联网连接
                    var startTime = DateTime.Now;
                    status.IsInternetAvailable = await TestNetworkConnectivityAsync();
                    var endTime = DateTime.Now;
                    
                    status.LatencyMs = (long)(endTime - startTime).TotalMilliseconds;
                }

                // 获取连接类型信息
                var networkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
                foreach (var ni in networkInterfaces)
                {
                    if (ni.OperationalStatus == OperationalStatus.Up && 
                        ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    {
                        status.ConnectionType = ni.NetworkInterfaceType.ToString();
                        break;
                    }
                }

                await _loggingService.LogOperationAsync("NetworkErrorRecovery", "GetNetworkStatus", 
                    $"网络状态 - 连接: {status.IsConnected}, 互联网: {status.IsInternetAvailable}, " +
                    $"类型: {status.ConnectionType}, 延迟: {status.LatencyMs}ms");
            }
            catch (Exception ex)
            {
                status.ErrorMessage = ex.Message;
                await _loggingService.LogErrorAsync("NetworkErrorRecovery", "GetNetworkStatus", ex);
            }

            return status;
        }

        public void Dispose()
        {
            _httpClient?.Dispose();
        }
    }
}