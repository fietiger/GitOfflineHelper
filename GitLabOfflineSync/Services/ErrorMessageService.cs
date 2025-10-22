using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    /// <summary>
    /// 错误消息本地化服务实现
    /// </summary>
    public class ErrorMessageService : IErrorMessageService
    {
        private CultureInfo _currentCulture;
        private readonly Dictionary<string, Dictionary<ErrorType, string>> _messages;
        private readonly Dictionary<string, Dictionary<ErrorType, string>> _suggestions;
        private readonly Dictionary<string, Dictionary<ErrorType, string>> _titles;

        public ErrorMessageService()
        {
            _currentCulture = CultureInfo.CurrentCulture;
            _messages = InitializeMessages();
            _suggestions = InitializeSuggestions();
            _titles = InitializeTitles();
        }

        public string GetLocalizedMessage(ErrorType errorType, CultureInfo culture = null)
        {
            var targetCulture = culture ?? _currentCulture;
            var cultureName = GetBestMatchingCulture(targetCulture.Name);

            if (_messages.TryGetValue(cultureName, out var messages) &&
                messages.TryGetValue(errorType, out var message))
            {
                return message;
            }

            // 回退到英文
            if (_messages.TryGetValue("en", out var englishMessages) &&
                englishMessages.TryGetValue(errorType, out var englishMessage))
            {
                return englishMessage;
            }

            return $"Unknown error: {errorType}";
        }

        public string GetLocalizedSuggestion(ErrorType errorType, CultureInfo culture = null)
        {
            var targetCulture = culture ?? _currentCulture;
            var cultureName = GetBestMatchingCulture(targetCulture.Name);

            if (_suggestions.TryGetValue(cultureName, out var suggestions) &&
                suggestions.TryGetValue(errorType, out var suggestion))
            {
                return suggestion;
            }

            // 回退到英文
            if (_suggestions.TryGetValue("en", out var englishSuggestions) &&
                englishSuggestions.TryGetValue(errorType, out var englishSuggestion))
            {
                return englishSuggestion;
            }

            return "Please contact technical support for assistance.";
        }

        public string GetLocalizedTitle(ErrorType errorType, CultureInfo culture = null)
        {
            var targetCulture = culture ?? _currentCulture;
            var cultureName = GetBestMatchingCulture(targetCulture.Name);

            if (_titles.TryGetValue(cultureName, out var titles) &&
                titles.TryGetValue(errorType, out var title))
            {
                return title;
            }

            // 回退到英文
            if (_titles.TryGetValue("en", out var englishTitles) &&
                englishTitles.TryGetValue(errorType, out var englishTitle))
            {
                return englishTitle;
            }

            return "Error";
        }

        public string FormatErrorMessage(GitLabSyncException exception, CultureInfo culture = null)
        {
            var message = GetLocalizedMessage(exception.ErrorType, culture);
            var suggestion = GetLocalizedSuggestion(exception.ErrorType, culture);

            // 添加上下文信息
            var contextInfo = "";
            if (exception.Context.Any())
            {
                var contextItems = exception.Context.Select(kvp => $"{kvp.Key}: {kvp.Value}");
                contextInfo = $"\n\n详细信息:\n{string.Join("\n", contextItems)}";
            }

            return $"{message}\n\n建议: {suggestion}{contextInfo}";
        }

        public void SetCurrentCulture(CultureInfo culture)
        {
            _currentCulture = culture ?? throw new ArgumentNullException(nameof(culture));
        }

        public CultureInfo[] GetSupportedCultures()
        {
            return new[]
            {
                new CultureInfo("zh-CN"),
                new CultureInfo("en-US")
            };
        }

        private string GetBestMatchingCulture(string cultureName)
        {
            // 优先匹配完整的文化名称
            if (_messages.ContainsKey(cultureName))
                return cultureName;

            // 匹配语言部分
            var languageCode = cultureName.Split('-')[0];
            var matchingCulture = _messages.Keys.FirstOrDefault(k => k.StartsWith(languageCode));
            
            return matchingCulture ?? "zh-CN"; // 默认中文
        }

        private Dictionary<string, Dictionary<ErrorType, string>> InitializeMessages()
        {
            return new Dictionary<string, Dictionary<ErrorType, string>>
            {
                ["zh-CN"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "仓库路径无效，请检查路径是否存在且为有效的Git仓库。",
                    [ErrorType.InvalidGitLabUrl] = "GitLab URL格式错误或无法访问，请检查网络连接和URL格式。",
                    [ErrorType.ConfigurationFileCorrupted] = "配置文件已损坏，将使用默认配置。",
                    [ErrorType.ConfigurationLoadFailed] = "配置文件加载失败。",
                    [ErrorType.ConfigurationSaveFailed] = "配置文件保存失败。",
                    [ErrorType.RepositoryNotFound] = "未找到Git仓库，请检查路径或初始化仓库。",
                    [ErrorType.UncommittedChanges] = "存在未提交的变更，请先提交或回退变更。",
                    [ErrorType.NetworkTimeout] = "网络连接超时，请检查网络连接。",
                    [ErrorType.MergeConflict] = "存在合并冲突，需要手动解决冲突文件。",
                    [ErrorType.GitCommandFailed] = "Git命令执行失败。",
                    [ErrorType.InvalidGitRepository] = "无效的Git仓库。",
                    [ErrorType.PushFailed] = "推送到远程仓库失败。",
                    [ErrorType.PullFailed] = "从远程仓库拉取失败。",
                    [ErrorType.CommitFailed] = "提交操作失败。",
                    [ErrorType.MediaNotAccessible] = "无法访问可移动介质，请检查设备连接。",
                    [ErrorType.InsufficientSpace] = "介质空间不足，请清理空间或使用其他介质。",
                    [ErrorType.FileCorrupted] = "文件已损坏或格式不支持，请重新生成同步文件。",
                    [ErrorType.PermissionDenied] = "权限不足，请检查文件和介质的读写权限。",
                    [ErrorType.MediaNotFound] = "未找到可移动介质。",
                    [ErrorType.CopyFailed] = "文件复制失败。",
                    [ErrorType.DeleteFailed] = "文件删除失败。",
                    [ErrorType.SyncFileGenerationFailed] = "同步文件生成失败。",
                    [ErrorType.SyncFileApplicationFailed] = "同步文件应用失败。",
                    [ErrorType.PatchValidationFailed] = "补丁文件验证失败，文件可能已损坏。",
                    [ErrorType.BundleValidationFailed] = "Bundle文件验证失败，文件可能已损坏。",
                    [ErrorType.ConflictResolutionRequired] = "需要解决合并冲突，请手动处理冲突文件。",
                    [ErrorType.VersionIncompatible] = "版本不兼容，请升级或降级相关组件。",
                    [ErrorType.UnexpectedError] = "发生意外错误。",
                    [ErrorType.ServiceUnavailable] = "服务不可用。",
                    [ErrorType.TimeoutError] = "操作超时。",
                    [ErrorType.CancellationRequested] = "操作已被取消。"
                },
                ["en"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "Invalid repository path. Please check if the path exists and is a valid Git repository.",
                    [ErrorType.InvalidGitLabUrl] = "Invalid GitLab URL format or inaccessible. Please check network connection and URL format.",
                    [ErrorType.ConfigurationFileCorrupted] = "Configuration file is corrupted. Default configuration will be used.",
                    [ErrorType.ConfigurationLoadFailed] = "Failed to load configuration file.",
                    [ErrorType.ConfigurationSaveFailed] = "Failed to save configuration file.",
                    [ErrorType.RepositoryNotFound] = "Git repository not found. Please check the path or initialize the repository.",
                    [ErrorType.UncommittedChanges] = "Uncommitted changes exist. Please commit or revert changes first.",
                    [ErrorType.NetworkTimeout] = "Network connection timeout. Please check network connection.",
                    [ErrorType.MergeConflict] = "Merge conflicts exist. Manual resolution of conflict files is required.",
                    [ErrorType.GitCommandFailed] = "Git command execution failed.",
                    [ErrorType.InvalidGitRepository] = "Invalid Git repository.",
                    [ErrorType.PushFailed] = "Failed to push to remote repository.",
                    [ErrorType.PullFailed] = "Failed to pull from remote repository.",
                    [ErrorType.CommitFailed] = "Commit operation failed.",
                    [ErrorType.MediaNotAccessible] = "Cannot access removable media. Please check device connection.",
                    [ErrorType.InsufficientSpace] = "Insufficient space on media. Please free up space or use another media.",
                    [ErrorType.FileCorrupted] = "File is corrupted or format not supported. Please regenerate sync files.",
                    [ErrorType.PermissionDenied] = "Permission denied. Please check file and media read/write permissions.",
                    [ErrorType.MediaNotFound] = "Removable media not found.",
                    [ErrorType.CopyFailed] = "File copy failed.",
                    [ErrorType.DeleteFailed] = "File deletion failed.",
                    [ErrorType.SyncFileGenerationFailed] = "Sync file generation failed.",
                    [ErrorType.SyncFileApplicationFailed] = "Sync file application failed.",
                    [ErrorType.PatchValidationFailed] = "Patch file validation failed. File may be corrupted.",
                    [ErrorType.BundleValidationFailed] = "Bundle file validation failed. File may be corrupted.",
                    [ErrorType.ConflictResolutionRequired] = "Conflict resolution required. Please manually handle conflict files.",
                    [ErrorType.VersionIncompatible] = "Version incompatible. Please upgrade or downgrade related components.",
                    [ErrorType.UnexpectedError] = "An unexpected error occurred.",
                    [ErrorType.ServiceUnavailable] = "Service unavailable.",
                    [ErrorType.TimeoutError] = "Operation timeout.",
                    [ErrorType.CancellationRequested] = "Operation was cancelled."
                }
            };
        }

        private Dictionary<string, Dictionary<ErrorType, string>> InitializeSuggestions()
        {
            return new Dictionary<string, Dictionary<ErrorType, string>>
            {
                ["zh-CN"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "请重新配置正确的仓库路径。",
                    [ErrorType.InvalidGitLabUrl] = "请检查网络连接并重新配置GitLab URL。",
                    [ErrorType.ConfigurationFileCorrupted] = "请重新配置应用程序设置。",
                    [ErrorType.ConfigurationLoadFailed] = "请检查配置文件权限或重新安装应用程序。",
                    [ErrorType.ConfigurationSaveFailed] = "请检查磁盘空间和文件权限。",
                    [ErrorType.RepositoryNotFound] = "请检查路径或使用'git init'初始化仓库。",
                    [ErrorType.UncommittedChanges] = "请使用'git commit'提交变更或'git reset --hard'回退变更。",
                    [ErrorType.NetworkTimeout] = "请检查网络连接后重试。",
                    [ErrorType.MergeConflict] = "请手动编辑冲突文件并提交解决方案。",
                    [ErrorType.GitCommandFailed] = "请检查Git安装和仓库状态。",
                    [ErrorType.InvalidGitRepository] = "请重新初始化Git仓库或选择有效的仓库路径。",
                    [ErrorType.PushFailed] = "请检查网络连接和远程仓库权限。",
                    [ErrorType.PullFailed] = "请检查网络连接和远程仓库状态。",
                    [ErrorType.CommitFailed] = "请检查文件状态和提交消息。",
                    [ErrorType.MediaNotAccessible] = "请重新插入介质设备或检查设备状态。",
                    [ErrorType.InsufficientSpace] = "请清理介质空间或使用容量更大的介质。",
                    [ErrorType.FileCorrupted] = "请重新生成同步文件。",
                    [ErrorType.PermissionDenied] = "请以管理员身份运行或检查文件权限。",
                    [ErrorType.MediaNotFound] = "请插入可移动介质设备。",
                    [ErrorType.CopyFailed] = "请检查目标路径和权限。",
                    [ErrorType.DeleteFailed] = "请检查文件权限和使用状态。",
                    [ErrorType.SyncFileGenerationFailed] = "请检查仓库状态和目标路径。",
                    [ErrorType.SyncFileApplicationFailed] = "请检查同步文件完整性和目标仓库状态。",
                    [ErrorType.PatchValidationFailed] = "请重新生成补丁文件。",
                    [ErrorType.BundleValidationFailed] = "请重新生成Bundle文件。",
                    [ErrorType.ConflictResolutionRequired] = "请使用Git工具手动解决冲突。",
                    [ErrorType.VersionIncompatible] = "请更新应用程序或相关组件。",
                    [ErrorType.UnexpectedError] = "请联系技术支持获取帮助。",
                    [ErrorType.ServiceUnavailable] = "请稍后重试或联系管理员。",
                    [ErrorType.TimeoutError] = "请检查网络连接或增加超时时间。",
                    [ErrorType.CancellationRequested] = "操作已取消，如需继续请重新执行。"
                },
                ["en"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "Please reconfigure the correct repository path.",
                    [ErrorType.InvalidGitLabUrl] = "Please check network connection and reconfigure GitLab URL.",
                    [ErrorType.ConfigurationFileCorrupted] = "Please reconfigure application settings.",
                    [ErrorType.ConfigurationLoadFailed] = "Please check configuration file permissions or reinstall the application.",
                    [ErrorType.ConfigurationSaveFailed] = "Please check disk space and file permissions.",
                    [ErrorType.RepositoryNotFound] = "Please check the path or use 'git init' to initialize the repository.",
                    [ErrorType.UncommittedChanges] = "Please use 'git commit' to commit changes or 'git reset --hard' to revert changes.",
                    [ErrorType.NetworkTimeout] = "Please check network connection and retry.",
                    [ErrorType.MergeConflict] = "Please manually edit conflict files and commit the resolution.",
                    [ErrorType.GitCommandFailed] = "Please check Git installation and repository status.",
                    [ErrorType.InvalidGitRepository] = "Please reinitialize Git repository or select a valid repository path.",
                    [ErrorType.PushFailed] = "Please check network connection and remote repository permissions.",
                    [ErrorType.PullFailed] = "Please check network connection and remote repository status.",
                    [ErrorType.CommitFailed] = "Please check file status and commit message.",
                    [ErrorType.MediaNotAccessible] = "Please reinsert media device or check device status.",
                    [ErrorType.InsufficientSpace] = "Please free up media space or use a larger capacity media.",
                    [ErrorType.FileCorrupted] = "Please regenerate sync files.",
                    [ErrorType.PermissionDenied] = "Please run as administrator or check file permissions.",
                    [ErrorType.MediaNotFound] = "Please insert removable media device.",
                    [ErrorType.CopyFailed] = "Please check target path and permissions.",
                    [ErrorType.DeleteFailed] = "Please check file permissions and usage status.",
                    [ErrorType.SyncFileGenerationFailed] = "Please check repository status and target path.",
                    [ErrorType.SyncFileApplicationFailed] = "Please check sync file integrity and target repository status.",
                    [ErrorType.PatchValidationFailed] = "Please regenerate patch file.",
                    [ErrorType.BundleValidationFailed] = "Please regenerate bundle file.",
                    [ErrorType.ConflictResolutionRequired] = "Please use Git tools to manually resolve conflicts.",
                    [ErrorType.VersionIncompatible] = "Please update the application or related components.",
                    [ErrorType.UnexpectedError] = "Please contact technical support for assistance.",
                    [ErrorType.ServiceUnavailable] = "Please retry later or contact administrator.",
                    [ErrorType.TimeoutError] = "Please check network connection or increase timeout duration.",
                    [ErrorType.CancellationRequested] = "Operation was cancelled. Please re-execute if needed."
                }
            };
        }

        private Dictionary<string, Dictionary<ErrorType, string>> InitializeTitles()
        {
            return new Dictionary<string, Dictionary<ErrorType, string>>
            {
                ["zh-CN"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "仓库路径错误",
                    [ErrorType.InvalidGitLabUrl] = "GitLab URL错误",
                    [ErrorType.ConfigurationFileCorrupted] = "配置文件损坏",
                    [ErrorType.ConfigurationLoadFailed] = "配置加载失败",
                    [ErrorType.ConfigurationSaveFailed] = "配置保存失败",
                    [ErrorType.RepositoryNotFound] = "仓库未找到",
                    [ErrorType.UncommittedChanges] = "未提交变更",
                    [ErrorType.NetworkTimeout] = "网络超时",
                    [ErrorType.MergeConflict] = "合并冲突",
                    [ErrorType.GitCommandFailed] = "Git命令失败",
                    [ErrorType.InvalidGitRepository] = "无效Git仓库",
                    [ErrorType.PushFailed] = "推送失败",
                    [ErrorType.PullFailed] = "拉取失败",
                    [ErrorType.CommitFailed] = "提交失败",
                    [ErrorType.MediaNotAccessible] = "介质不可访问",
                    [ErrorType.InsufficientSpace] = "空间不足",
                    [ErrorType.FileCorrupted] = "文件损坏",
                    [ErrorType.PermissionDenied] = "权限不足",
                    [ErrorType.MediaNotFound] = "介质未找到",
                    [ErrorType.CopyFailed] = "复制失败",
                    [ErrorType.DeleteFailed] = "删除失败",
                    [ErrorType.SyncFileGenerationFailed] = "同步文件生成失败",
                    [ErrorType.SyncFileApplicationFailed] = "同步文件应用失败",
                    [ErrorType.PatchValidationFailed] = "补丁验证失败",
                    [ErrorType.BundleValidationFailed] = "Bundle验证失败",
                    [ErrorType.ConflictResolutionRequired] = "需要解决冲突",
                    [ErrorType.VersionIncompatible] = "版本不兼容",
                    [ErrorType.UnexpectedError] = "意外错误",
                    [ErrorType.ServiceUnavailable] = "服务不可用",
                    [ErrorType.TimeoutError] = "操作超时",
                    [ErrorType.CancellationRequested] = "操作取消"
                },
                ["en"] = new Dictionary<ErrorType, string>
                {
                    [ErrorType.InvalidRepositoryPath] = "Repository Path Error",
                    [ErrorType.InvalidGitLabUrl] = "GitLab URL Error",
                    [ErrorType.ConfigurationFileCorrupted] = "Configuration File Corrupted",
                    [ErrorType.ConfigurationLoadFailed] = "Configuration Load Failed",
                    [ErrorType.ConfigurationSaveFailed] = "Configuration Save Failed",
                    [ErrorType.RepositoryNotFound] = "Repository Not Found",
                    [ErrorType.UncommittedChanges] = "Uncommitted Changes",
                    [ErrorType.NetworkTimeout] = "Network Timeout",
                    [ErrorType.MergeConflict] = "Merge Conflict",
                    [ErrorType.GitCommandFailed] = "Git Command Failed",
                    [ErrorType.InvalidGitRepository] = "Invalid Git Repository",
                    [ErrorType.PushFailed] = "Push Failed",
                    [ErrorType.PullFailed] = "Pull Failed",
                    [ErrorType.CommitFailed] = "Commit Failed",
                    [ErrorType.MediaNotAccessible] = "Media Not Accessible",
                    [ErrorType.InsufficientSpace] = "Insufficient Space",
                    [ErrorType.FileCorrupted] = "File Corrupted",
                    [ErrorType.PermissionDenied] = "Permission Denied",
                    [ErrorType.MediaNotFound] = "Media Not Found",
                    [ErrorType.CopyFailed] = "Copy Failed",
                    [ErrorType.DeleteFailed] = "Delete Failed",
                    [ErrorType.SyncFileGenerationFailed] = "Sync File Generation Failed",
                    [ErrorType.SyncFileApplicationFailed] = "Sync File Application Failed",
                    [ErrorType.PatchValidationFailed] = "Patch Validation Failed",
                    [ErrorType.BundleValidationFailed] = "Bundle Validation Failed",
                    [ErrorType.ConflictResolutionRequired] = "Conflict Resolution Required",
                    [ErrorType.VersionIncompatible] = "Version Incompatible",
                    [ErrorType.UnexpectedError] = "Unexpected Error",
                    [ErrorType.ServiceUnavailable] = "Service Unavailable",
                    [ErrorType.TimeoutError] = "Timeout Error",
                    [ErrorType.CancellationRequested] = "Operation Cancelled"
                }
            };
        }
    }
}