using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// Git错误恢复服务接口
    /// </summary>
    public interface IGitErrorRecoveryService
    {
        /// <summary>
        /// 尝试从Git推送错误中恢复
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <param name="remoteName">远程名称</param>
        /// <param name="branchName">分支名称</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromPushErrorAsync(string repositoryPath, string remoteName, string branchName);

        /// <summary>
        /// 尝试从Git拉取错误中恢复
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <param name="remoteName">远程名称</param>
        /// <param name="branchName">分支名称</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromPullErrorAsync(string repositoryPath, string remoteName, string branchName);

        /// <summary>
        /// 尝试从合并冲突中恢复
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <param name="conflictFiles">冲突文件列表</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverFromMergeConflictAsync(string repositoryPath, string[] conflictFiles);

        /// <summary>
        /// 尝试修复损坏的Git仓库
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <returns>是否成功修复</returns>
        Task<bool> TryRepairCorruptedRepositoryAsync(string repositoryPath);

        /// <summary>
        /// 检查并修复仓库索引
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <returns>是否成功修复</returns>
        Task<bool> TryRepairRepositoryIndexAsync(string repositoryPath);

        /// <summary>
        /// 尝试恢复丢失的提交
        /// </summary>
        /// <param name="repositoryPath">仓库路径</param>
        /// <param name="commitSha">提交SHA</param>
        /// <returns>是否成功恢复</returns>
        Task<bool> TryRecoverLostCommitAsync(string repositoryPath, string commitSha);
    }
}