using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// Git错误恢复服务实现
    /// </summary>
    public class GitErrorRecoveryService : IGitErrorRecoveryService
    {
        private readonly IGitOperationsService _gitOperationsService;
        private readonly ILoggingService _loggingService;

        public GitErrorRecoveryService(
            IGitOperationsService gitOperationsService,
            ILoggingService loggingService)
        {
            _gitOperationsService = gitOperationsService ?? throw new ArgumentNullException(nameof(gitOperationsService));
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
        }

        public async Task<bool> TryRecoverFromPushErrorAsync(string repositoryPath, string remoteName, string branchName)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                $"尝试恢复推送错误: {repositoryPath}, 远程: {remoteName}, 分支: {branchName}");

            try
            {
                // 检查仓库状态
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (!isValid)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                        "仓库无效，无法恢复推送错误");
                    return false;
                }

                // 检查是否有未提交的变更
                var status = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                if (status?.HasUncommittedChanges == true)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                        "存在未提交变更，需要先处理");
                    return false;
                }

                // 尝试先拉取远程变更
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                    "尝试先拉取远程变更");
                
                var pullResult = await _gitOperationsService.PullFromRemoteAsync(repositoryPath, remoteName, branchName);
                if (pullResult)
                {
                    // 拉取成功后重试推送
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                        "拉取成功，重试推送");
                    
                    var pushResult = await _gitOperationsService.PushToRemoteAsync(repositoryPath, remoteName, branchName);
                    if (pushResult)
                    {
                        await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                            "推送恢复成功");
                        return true;
                    }
                }

                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPushError", 
                    "推送恢复失败");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRecoverFromPushError", ex);
                return false;
            }
        }

        public async Task<bool> TryRecoverFromPullErrorAsync(string repositoryPath, string remoteName, string branchName)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                $"尝试恢复拉取错误: {repositoryPath}, 远程: {remoteName}, 分支: {branchName}");

            try
            {
                // 检查仓库状态
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (!isValid)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                        "仓库无效，无法恢复拉取错误");
                    return false;
                }

                // 检查网络连接
                var networkTest = await TestNetworkConnectivityAsync();
                if (!networkTest)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                        "网络连接不可用，无法恢复拉取错误");
                    return false;
                }

                // 检查是否有未提交的变更
                var status = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                if (status?.HasUncommittedChanges == true)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                        "存在未提交变更，需要先处理");
                    return false;
                }

                // 重试拉取操作
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                    "重试拉取操作");
                
                var pullResult = await _gitOperationsService.PullFromRemoteAsync(repositoryPath, remoteName, branchName);
                if (pullResult)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                        "拉取恢复成功");
                    return true;
                }

                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromPullError", 
                    "拉取恢复失败");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRecoverFromPullError", ex);
                return false;
            }
        }

        public async Task<bool> TryRecoverFromMergeConflictAsync(string repositoryPath, string[] conflictFiles)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", 
                $"尝试恢复合并冲突: {repositoryPath}, 冲突文件数: {conflictFiles?.Length ?? 0}");

            try
            {
                if (conflictFiles == null || conflictFiles.Length == 0)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", 
                        "没有冲突文件信息");
                    return false;
                }

                // 记录冲突文件
                foreach (var conflictFile in conflictFiles)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", 
                        $"冲突文件: {conflictFile}");
                }

                // 检查冲突文件是否存在
                var existingConflictFiles = conflictFiles.Where(f => File.Exists(Path.Combine(repositoryPath, f))).ToArray();
                
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", 
                    $"存在的冲突文件数: {existingConflictFiles.Length}");

                // 合并冲突需要用户手动解决，这里只能提供信息
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", 
                    "合并冲突需要用户手动解决");
                
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRecoverFromMergeConflict", ex);
                return false;
            }
        }

        public async Task<bool> TryRepairCorruptedRepositoryAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                $"尝试修复损坏的仓库: {repositoryPath}");

            try
            {
                // 检查.git目录是否存在
                var gitDir = Path.Combine(repositoryPath, ".git");
                if (!Directory.Exists(gitDir))
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                        ".git目录不存在，仓库可能未初始化");
                    return false;
                }

                // 检查关键文件
                var headFile = Path.Combine(gitDir, "HEAD");
                var configFile = Path.Combine(gitDir, "config");
                
                if (!File.Exists(headFile))
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                        "HEAD文件缺失，尝试创建");
                    
                    try
                    {
                        await File.WriteAllTextAsync(headFile, "ref: refs/heads/main\n");
                    }
                    catch (Exception ex)
                    {
                        await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRepairCorruptedRepository", ex);
                    }
                }

                if (!File.Exists(configFile))
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                        "config文件缺失，仓库可能严重损坏");
                    return false;
                }

                // 尝试验证修复后的仓库
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (isValid)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                        "仓库修复成功");
                    return true;
                }

                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairCorruptedRepository", 
                    "仓库修复失败");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRepairCorruptedRepository", ex);
                return false;
            }
        }

        public async Task<bool> TryRepairRepositoryIndexAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairRepositoryIndex", 
                $"尝试修复仓库索引: {repositoryPath}");

            try
            {
                var gitDir = Path.Combine(repositoryPath, ".git");
                var indexFile = Path.Combine(gitDir, "index");
                
                if (File.Exists(indexFile))
                {
                    // 备份当前索引文件
                    var backupFile = $"{indexFile}.backup.{DateTime.Now:yyyyMMddHHmmss}";
                    File.Copy(indexFile, backupFile);
                    
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairRepositoryIndex", 
                        $"索引文件已备份到: {backupFile}");
                    
                    // 删除损坏的索引文件，让Git重新创建
                    File.Delete(indexFile);
                    
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairRepositoryIndex", 
                        "已删除损坏的索引文件");
                }

                // 验证仓库状态
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (isValid)
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairRepositoryIndex", 
                        "索引修复成功");
                    return true;
                }

                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRepairRepositoryIndex", 
                    "索引修复失败");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRepairRepositoryIndex", ex);
                return false;
            }
        }

        public async Task<bool> TryRecoverLostCommitAsync(string repositoryPath, string commitSha)
        {
            await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverLostCommit", 
                $"尝试恢复丢失的提交: {repositoryPath}, SHA: {commitSha}");

            try
            {
                if (string.IsNullOrWhiteSpace(commitSha))
                {
                    await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverLostCommit", 
                        "提交SHA为空");
                    return false;
                }

                // 检查提交是否真的丢失
                // 这里需要使用Git命令来检查，但由于我们使用的是抽象接口，
                // 实际实现可能需要直接调用Git命令或使用LibGit2Sharp的高级功能
                
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverLostCommit", 
                    $"检查提交是否存在: {commitSha}");

                // 由于当前接口限制，这里只能记录日志
                // 实际的提交恢复需要更复杂的Git操作
                await _loggingService.LogOperationAsync("GitErrorRecovery", "TryRecoverLostCommit", 
                    "提交恢复需要更高级的Git操作，建议使用Git命令行工具");

                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("GitErrorRecovery", "TryRecoverLostCommit", ex);
                return false;
            }
        }

        private async Task<bool> TestNetworkConnectivityAsync()
        {
            try
            {
                using var client = new System.Net.NetworkInformation.Ping();
                var reply = await client.SendPingAsync("8.8.8.8", 5000);
                return reply.Status == System.Net.NetworkInformation.IPStatus.Success;
            }
            catch
            {
                return false;
            }
        }
    }
}