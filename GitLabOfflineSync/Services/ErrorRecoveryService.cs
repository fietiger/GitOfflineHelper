using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 错误恢复服务实现
    /// </summary>
    public class ErrorRecoveryService : IErrorRecoveryService
    {
        private readonly IGitOperationsService _gitOperationsService;
        private readonly IRemovableMediaManager _mediaManager;
        private readonly IConfigurationManager _configurationManager;
        private readonly ILoggingService _loggingService;

        // 重试配置
        private const int MaxRetryAttempts = 3;
        private const int RetryDelayMs = 1000;

        public ErrorRecoveryService(
            IGitOperationsService gitOperationsService,
            IRemovableMediaManager mediaManager,
            IConfigurationManager configurationManager,
            ILoggingService loggingService)
        {
            _gitOperationsService = gitOperationsService ?? throw new ArgumentNullException(nameof(gitOperationsService));
            _mediaManager = mediaManager ?? throw new ArgumentNullException(nameof(mediaManager));
            _configurationManager = configurationManager ?? throw new ArgumentNullException(nameof(configurationManager));
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
        }

        public async Task<bool> TryRecoverAsync(GitLabSyncException exception)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "TryRecover", $"开始尝试恢复错误: {exception.ErrorType}");

            try
            {
                return exception switch
                {
                    GitOperationException gitEx => await TryRecoverFromGitErrorAsync(gitEx),
                    MediaOperationException mediaEx => await TryRecoverFromMediaErrorAsync(mediaEx),
                    SynchronizationException syncEx => await TryRecoverFromSyncErrorAsync(syncEx),
                    ConfigurationException configEx => await TryRecoverFromConfigurationErrorAsync(configEx),
                    _ => false
                };
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "TryRecover", ex);
                return false;
            }
        }

        public async Task<bool> TryRecoverFromGitErrorAsync(GitOperationException exception)
        {
            return exception.ErrorType switch
            {
                ErrorType.UncommittedChanges => await HandleUncommittedChangesAsync(exception.RepositoryPath),
                ErrorType.NetworkTimeout => await RetryWithBackoffAsync(() => HandleNetworkTimeoutAsync(exception)),
                ErrorType.MergeConflict => await HandleMergeConflictAsync(exception.RepositoryPath),
                ErrorType.RepositoryNotFound => await HandleRepositoryNotFoundAsync(exception.RepositoryPath),
                ErrorType.InvalidGitRepository => await HandleInvalidRepositoryAsync(exception.RepositoryPath),
                _ => false
            };
        }

        public async Task<bool> TryRecoverFromMediaErrorAsync(MediaOperationException exception)
        {
            return exception.ErrorType switch
            {
                ErrorType.MediaNotAccessible => await HandleMediaNotAccessibleAsync(exception.MediaPath),
                ErrorType.InsufficientSpace => await HandleInsufficientSpaceAsync(exception.MediaPath),
                ErrorType.PermissionDenied => await HandlePermissionDeniedAsync(exception.MediaPath),
                ErrorType.FileCorrupted => await HandleFileCorruptedAsync(exception.MediaPath),
                _ => false
            };
        }

        public async Task<bool> TryRecoverFromSyncErrorAsync(SynchronizationException exception)
        {
            return exception.ErrorType switch
            {
                ErrorType.ConflictResolutionRequired => await HandleConflictResolutionAsync(exception),
                ErrorType.PatchValidationFailed => await HandlePatchValidationFailedAsync(exception.SyncFilePath),
                ErrorType.BundleValidationFailed => await HandleBundleValidationFailedAsync(exception.SyncFilePath),
                ErrorType.VersionIncompatible => await HandleVersionIncompatibleAsync(exception),
                _ => false
            };
        }

        public async Task<bool> TryRecoverFromConfigurationErrorAsync(ConfigurationException exception)
        {
            return exception.ErrorType switch
            {
                ErrorType.ConfigurationFileCorrupted => await HandleConfigurationCorruptedAsync(),
                ErrorType.InvalidRepositoryPath => await HandleInvalidRepositoryPathAsync(),
                ErrorType.InvalidGitLabUrl => await HandleInvalidGitLabUrlAsync(),
                _ => false
            };
        }

        public string GetUserFriendlyMessage(GitLabSyncException exception)
        {
            var messages = new Dictionary<ErrorType, string>
            {
                [ErrorType.InvalidRepositoryPath] = "仓库路径无效，请检查路径是否存在且为有效的Git仓库。",
                [ErrorType.InvalidGitLabUrl] = "GitLab URL格式错误或无法访问，请检查网络连接和URL格式。",
                [ErrorType.ConfigurationFileCorrupted] = "配置文件已损坏，将使用默认配置。",
                [ErrorType.RepositoryNotFound] = "未找到Git仓库，请检查路径或初始化仓库。",
                [ErrorType.UncommittedChanges] = "存在未提交的变更，请先提交或回退变更。",
                [ErrorType.NetworkTimeout] = "网络连接超时，请检查网络连接。",
                [ErrorType.MergeConflict] = "存在合并冲突，需要手动解决冲突文件。",
                [ErrorType.MediaNotAccessible] = "无法访问可移动介质，请检查设备连接。",
                [ErrorType.InsufficientSpace] = "介质空间不足，请清理空间或使用其他介质。",
                [ErrorType.FileCorrupted] = "文件已损坏或格式不支持，请重新生成同步文件。",
                [ErrorType.PermissionDenied] = "权限不足，请检查文件和介质的读写权限。",
                [ErrorType.ConflictResolutionRequired] = "需要解决合并冲突，请手动处理冲突文件。",
                [ErrorType.PatchValidationFailed] = "补丁文件验证失败，文件可能已损坏。",
                [ErrorType.BundleValidationFailed] = "Bundle文件验证失败，文件可能已损坏。"
            };

            return messages.TryGetValue(exception.ErrorType, out var message) 
                ? message 
                : $"发生未知错误: {exception.Message}";
        }

        public string GetRecoverySuggestion(GitLabSyncException exception)
        {
            var suggestions = new Dictionary<ErrorType, string>
            {
                [ErrorType.InvalidRepositoryPath] = "请重新配置正确的仓库路径。",
                [ErrorType.InvalidGitLabUrl] = "请检查网络连接并重新配置GitLab URL。",
                [ErrorType.ConfigurationFileCorrupted] = "请重新配置应用程序设置。",
                [ErrorType.RepositoryNotFound] = "请检查路径或使用'git init'初始化仓库。",
                [ErrorType.UncommittedChanges] = "请使用'git commit'提交变更或'git reset --hard'回退变更。",
                [ErrorType.NetworkTimeout] = "请检查网络连接后重试。",
                [ErrorType.MergeConflict] = "请手动编辑冲突文件并提交解决方案。",
                [ErrorType.MediaNotAccessible] = "请重新插入介质设备或检查设备状态。",
                [ErrorType.InsufficientSpace] = "请清理介质空间或使用容量更大的介质。",
                [ErrorType.FileCorrupted] = "请重新生成同步文件。",
                [ErrorType.PermissionDenied] = "请以管理员身份运行或检查文件权限。",
                [ErrorType.ConflictResolutionRequired] = "请使用Git工具手动解决冲突。",
                [ErrorType.PatchValidationFailed] = "请重新生成补丁文件。",
                [ErrorType.BundleValidationFailed] = "请重新生成Bundle文件。"
            };

            return suggestions.TryGetValue(exception.ErrorType, out var suggestion) 
                ? suggestion 
                : "请联系技术支持获取帮助。";
        }

        public bool CanAutoRecover(GitLabSyncException exception)
        {
            var autoRecoverableErrors = new HashSet<ErrorType>
            {
                ErrorType.NetworkTimeout,
                ErrorType.MediaNotAccessible,
                ErrorType.ConfigurationFileCorrupted
            };

            return autoRecoverableErrors.Contains(exception.ErrorType) && 
                   exception.RecoveryStrategy == RecoveryStrategy.AutoRecover;
        }

        // 私有恢复方法实现
        private async Task<bool> HandleUncommittedChangesAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleUncommittedChanges", $"处理未提交变更: {repositoryPath}");
            
            try
            {
                // 检查仓库状态
                var status = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                if (status != null && status.HasUncommittedChanges)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleUncommittedChanges", 
                        $"检测到未提交变更，需要用户干预: {repositoryPath}");
                    
                    // 记录未提交的文件列表
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleUncommittedChanges", 
                        $"未提交文件数量: {status.UncommittedFilesCount}");
                }
                
                // 这里需要用户干预，无法自动恢复
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleUncommittedChanges", ex);
                return false;
            }
        }

        private async Task<bool> HandleNetworkTimeoutAsync(GitOperationException exception)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleNetworkTimeout", "处理网络超时错误");
            
            try
            {
                // 检查网络连接状态
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleNetworkTimeout", "检查网络连接状态");
                
                // 尝试简单的网络连接测试
                var isNetworkAvailable = await TestNetworkConnectivityAsync();
                if (!isNetworkAvailable)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleNetworkTimeout", "网络连接不可用");
                    return false;
                }
                
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleNetworkTimeout", "网络连接正常，可以重试");
                return true;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleNetworkTimeout", ex);
                return false;
            }
        }

        private async Task<bool> HandleMergeConflictAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleMergeConflict", $"处理合并冲突: {repositoryPath}");
            
            try
            {
                // 检查仓库状态以获取冲突文件信息
                var status = await _gitOperationsService.GetRepositoryStatusAsync(repositoryPath);
                if (status != null)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleMergeConflict", 
                        $"仓库状态检查完成，需要手动解决冲突: {repositoryPath}");
                }
                
                // 合并冲突需要用户手动解决
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleMergeConflict", ex);
                return false;
            }
        }

        private async Task<bool> HandleRepositoryNotFoundAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleRepositoryNotFound", $"处理仓库未找到: {repositoryPath}");
            
            try
            {
                // 检查路径是否存在
                if (!System.IO.Directory.Exists(repositoryPath))
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleRepositoryNotFound", 
                        $"目录不存在: {repositoryPath}");
                    return false;
                }
                
                // 检查是否为Git仓库
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (!isValidRepo)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleRepositoryNotFound", 
                        $"目录存在但不是有效的Git仓库: {repositoryPath}");
                    
                    // 可以考虑提示用户是否要初始化仓库，但这需要用户确认
                    return false;
                }
                
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleRepositoryNotFound", 
                    $"仓库路径有效: {repositoryPath}");
                return true;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleRepositoryNotFound", ex);
                return false;
            }
        }

        private async Task<bool> HandleInvalidRepositoryAsync(string repositoryPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInvalidRepository", $"处理无效仓库: {repositoryPath}");
            
            try
            {
                // 尝试验证仓库
                var isValid = await _gitOperationsService.IsValidRepositoryAsync(repositoryPath);
                if (isValid)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInvalidRepository", 
                        $"仓库验证通过: {repositoryPath}");
                    return true;
                }
                
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInvalidRepository", 
                    $"仓库验证失败，需要用户重新配置: {repositoryPath}");
                
                // 无效仓库需要用户重新配置
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleInvalidRepository", ex);
                return false;
            }
        }

        private async Task<bool> HandleMediaNotAccessibleAsync(string mediaPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleMediaNotAccessible", $"处理介质不可访问: {mediaPath}");
            
            try
            {
                // 等待一段时间后重试，可能是介质正在初始化
                await Task.Delay(2000);
                
                // 尝试刷新介质列表
                var availableMedia = await _mediaManager.GetAvailableMediaAsync();
                if (availableMedia != null)
                {
                    var mediaFound = false;
                    foreach (var media in availableMedia)
                    {
                        if (media.Path.Equals(mediaPath, StringComparison.OrdinalIgnoreCase))
                        {
                            mediaFound = true;
                            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleMediaNotAccessible", 
                                $"介质重新可用: {mediaPath}");
                            break;
                        }
                    }
                    
                    if (!mediaFound)
                    {
                        await _loggingService.LogOperationAsync("ErrorRecovery", "HandleMediaNotAccessible", 
                            $"介质仍不可访问: {mediaPath}");
                    }
                    
                    return mediaFound;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleMediaNotAccessible", ex);
                return false;
            }
        }

        private async Task<bool> HandleInsufficientSpaceAsync(string mediaPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInsufficientSpace", $"处理空间不足: {mediaPath}");
            
            try
            {
                // 检查当前可用空间
                var availableMedia = await _mediaManager.GetAvailableMediaAsync();
                foreach (var media in availableMedia)
                {
                    if (media.Path.Equals(mediaPath, StringComparison.OrdinalIgnoreCase))
                    {
                        await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInsufficientSpace", 
                            $"介质空间信息 - 总空间: {media.TotalSpace / (1024 * 1024)} MB, 可用空间: {media.FreeSpace / (1024 * 1024)} MB");
                        
                        // 尝试清理临时文件
                        var cleanupResult = await CleanupTemporaryFilesAsync(mediaPath);
                        if (cleanupResult)
                        {
                            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInsufficientSpace", 
                                "临时文件清理成功，可能释放了一些空间");
                            return true;
                        }
                        
                        break;
                    }
                }
                
                // 空间不足需要用户清理或更换介质
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInsufficientSpace", 
                    "无法自动释放足够空间，需要用户干预");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleInsufficientSpace", ex);
                return false;
            }
        }

        private async Task<bool> HandlePermissionDeniedAsync(string mediaPath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePermissionDenied", $"处理权限不足: {mediaPath}");
            
            try
            {
                // 检查介质是否为只读
                var availableMedia = await _mediaManager.GetAvailableMediaAsync();
                foreach (var media in availableMedia)
                {
                    if (media.Path.Equals(mediaPath, StringComparison.OrdinalIgnoreCase))
                    {
                        await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePermissionDenied", 
                            $"介质写入权限: {(media.IsWritable ? "可写" : "只读")}");
                        
                        if (!media.IsWritable)
                        {
                            await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePermissionDenied", 
                                "介质为只读状态，无法写入文件");
                            return false;
                        }
                        
                        break;
                    }
                }
                
                // 尝试创建测试文件来验证权限
                var testFilePath = System.IO.Path.Combine(mediaPath, "test_permission.tmp");
                try
                {
                    await System.IO.File.WriteAllTextAsync(testFilePath, "test");
                    System.IO.File.Delete(testFilePath);
                    
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePermissionDenied", 
                        "权限测试成功，介质可写");
                    return true;
                }
                catch
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePermissionDenied", 
                        "权限测试失败，介质不可写");
                    return false;
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandlePermissionDenied", ex);
                return false;
            }
        }

        private async Task<bool> HandleFileCorruptedAsync(string filePath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", $"处理文件损坏: {filePath}");
            
            try
            {
                // 检查文件是否存在
                if (!System.IO.File.Exists(filePath))
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", 
                        $"文件不存在: {filePath}");
                    return false;
                }
                
                // 检查文件大小
                var fileInfo = new System.IO.FileInfo(filePath);
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", 
                    $"文件大小: {fileInfo.Length} 字节");
                
                if (fileInfo.Length == 0)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", 
                        "文件为空，可能已损坏");
                    return false;
                }
                
                // 尝试验证文件完整性
                var isValid = await _mediaManager.ValidateFileIntegrityAsync(filePath);
                if (isValid)
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", 
                        "文件完整性验证通过");
                    return true;
                }
                
                await _loggingService.LogOperationAsync("ErrorRecovery", "HandleFileCorrupted", 
                    "文件完整性验证失败，需要重新生成");
                return false;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "HandleFileCorrupted", ex);
                return false;
            }
        }

        private async Task<bool> CleanupTemporaryFilesAsync(string mediaPath)
        {
            try
            {
                await _loggingService.LogOperationAsync("ErrorRecovery", "CleanupTemporaryFiles", $"清理临时文件: {mediaPath}");
                
                var tempPatterns = new[] { "*.tmp", "*.temp", "~*", ".DS_Store", "Thumbs.db" };
                var cleanedFiles = 0;
                
                foreach (var pattern in tempPatterns)
                {
                    var tempFiles = System.IO.Directory.GetFiles(mediaPath, pattern, System.IO.SearchOption.AllDirectories);
                    foreach (var tempFile in tempFiles)
                    {
                        try
                        {
                            System.IO.File.Delete(tempFile);
                            cleanedFiles++;
                        }
                        catch
                        {
                            // 忽略无法删除的文件
                        }
                    }
                }
                
                await _loggingService.LogOperationAsync("ErrorRecovery", "CleanupTemporaryFiles", 
                    $"清理了 {cleanedFiles} 个临时文件");
                
                return cleanedFiles > 0;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "CleanupTemporaryFiles", ex);
                return false;
            }
        }

        private async Task<bool> HandleConflictResolutionAsync(SynchronizationException exception)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleConflictResolution", "处理冲突解决");
            
            // 冲突解决需要用户干预
            return false;
        }

        private async Task<bool> HandlePatchValidationFailedAsync(string patchFilePath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandlePatchValidationFailed", $"处理补丁验证失败: {patchFilePath}");
            
            // 补丁验证失败需要重新生成
            return false;
        }

        private async Task<bool> HandleBundleValidationFailedAsync(string bundleFilePath)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleBundleValidationFailed", $"处理Bundle验证失败: {bundleFilePath}");
            
            // Bundle验证失败需要重新生成
            return false;
        }

        private async Task<bool> HandleVersionIncompatibleAsync(SynchronizationException exception)
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleVersionIncompatible", "处理版本不兼容");
            
            // 版本不兼容需要升级或降级
            return false;
        }

        private async Task<bool> HandleConfigurationCorruptedAsync()
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleConfigurationCorrupted", "处理配置文件损坏");
            
            try
            {
                // 尝试使用默认配置
                var defaultConfig = new AppConfiguration
                {
                    OfflineRepositoryPath = "",
                    OnlineRepositoryPath = "",
                    GitLabRemoteUrl = "",
                    RemovableMediaPaths = new List<string>(),
                    ConfigVersion = "1.0"
                };
                
                await _configurationManager.SaveConfigurationAsync(defaultConfig);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private async Task<bool> HandleInvalidRepositoryPathAsync()
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInvalidRepositoryPath", "处理无效仓库路径");
            
            // 无效路径需要用户重新配置
            return false;
        }

        private async Task<bool> HandleInvalidGitLabUrlAsync()
        {
            await _loggingService.LogOperationAsync("ErrorRecovery", "HandleInvalidGitLabUrl", "处理无效GitLab URL");
            
            // 无效URL需要用户重新配置
            return false;
        }

        private async Task<bool> RetryWithBackoffAsync(Func<Task<bool>> operation)
        {
            for (int attempt = 1; attempt <= MaxRetryAttempts; attempt++)
            {
                try
                {
                    await _loggingService.LogOperationAsync("ErrorRecovery", "RetryWithBackoff", $"重试操作，第 {attempt} 次尝试");
                    
                    if (await operation())
                    {
                        await _loggingService.LogOperationAsync("ErrorRecovery", "RetryWithBackoff", $"重试成功，第 {attempt} 次尝试");
                        return true;
                    }
                }
                catch (Exception ex)
                {
                    await _loggingService.LogErrorAsync("ErrorRecovery", "RetryWithBackoff", ex);
                }

                if (attempt < MaxRetryAttempts)
                {
                    await Task.Delay(RetryDelayMs * attempt); // 指数退避
                }
            }

            await _loggingService.LogOperationAsync("ErrorRecovery", "RetryWithBackoff", $"重试失败，已达到最大重试次数 {MaxRetryAttempts}");
            return false;
        }

        private async Task<bool> TestNetworkConnectivityAsync()
        {
            try
            {
                await _loggingService.LogOperationAsync("ErrorRecovery", "TestNetworkConnectivity", "测试网络连接");
                
                // 简单的网络连接测试
                using var client = new System.Net.NetworkInformation.Ping();
                var reply = await client.SendPingAsync("8.8.8.8", 5000);
                
                var isConnected = reply.Status == System.Net.NetworkInformation.IPStatus.Success;
                await _loggingService.LogOperationAsync("ErrorRecovery", "TestNetworkConnectivity", 
                    $"网络连接测试结果: {(isConnected ? "成功" : "失败")}");
                
                return isConnected;
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ErrorRecovery", "TestNetworkConnectivity", ex);
                return false;
            }
        }
    }
}