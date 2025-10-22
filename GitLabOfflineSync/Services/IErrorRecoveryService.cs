using System;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 错误恢复服务接口
    /// </summary>
    public interface IErrorRecoveryService
    {
        /// <summary>
        /// 尝试从异常中恢复
        /// </summary>
        /// <param name="exception">发生的异常</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverAsync(GitLabSyncException exception);

        /// <summary>
        /// 尝试从Git操作错误中恢复
        /// </summary>
        /// <param name="exception">Git操作异常</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromGitErrorAsync(GitOperationException exception);

        /// <summary>
        /// 尝试从介质操作错误中恢复
        /// </summary>
        /// <param name="exception">介质操作异常</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromMediaErrorAsync(MediaOperationException exception);

        /// <summary>
        /// 尝试从同步操作错误中恢复
        /// </summary>
        /// <param name="exception">同步操作异常</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromSyncErrorAsync(SynchronizationException exception);

        /// <summary>
        /// 尝试从配置错误中恢复
        /// </summary>
        /// <param name="exception">配置异常</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromConfigurationErrorAsync(ConfigurationException exception);

        /// <summary>
        /// 获取错误的用户友好消息
        /// </summary>
        /// <param name="exception">异常</param>
        /// <returns>用户友好的错误消息</returns>
        string GetUserFriendlyMessage(GitLabSyncException exception);

        /// <summary>
        /// 获取错误的恢复建议
        /// </summary>
        /// <param name="exception">异常</param>
        /// <returns>恢复建议</returns>
        string GetRecoverySuggestion(GitLabSyncException exception);

        /// <summary>
        /// 检查是否可以自动恢复
        /// </summary>
        /// <param name="exception">异常</param>
        /// <returns>是否可以自动恢复</returns>
        bool CanAutoRecover(GitLabSyncException exception);
    }
}