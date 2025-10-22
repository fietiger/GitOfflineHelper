using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace GitLabOfflineSync.Models
{
    public class AppConfiguration
    {
        public string OfflineRepositoryPath { get; set; } = string.Empty;
        public string OnlineRepositoryPath { get; set; } = string.Empty;
        public string GitLabRemoteUrl { get; set; } = string.Empty;
        public List<string> RemovableMediaPaths { get; set; } = new List<string>();
        public string ConfigVersion { get; set; } = "1.0";

        /// <summary>
        /// 验证离线仓库路径是否有效
        /// </summary>
        public ValidationResult ValidateOfflineRepositoryPath()
        {
            return ValidateRepositoryPath(OfflineRepositoryPath, "离线仓库路径");
        }

        /// <summary>
        /// 验证在线仓库路径是否有效
        /// </summary>
        public ValidationResult ValidateOnlineRepositoryPath()
        {
            return ValidateRepositoryPath(OnlineRepositoryPath, "在线仓库路径");
        }

        /// <summary>
        /// 验证GitLab远程URL是否有效
        /// </summary>
        public ValidationResult ValidateGitLabUrl()
        {
            if (string.IsNullOrWhiteSpace(GitLabRemoteUrl))
            {
                return new ValidationResult(false, "GitLab URL不能为空");
            }

            // 检查URL格式
            if (!Uri.TryCreate(GitLabRemoteUrl, UriKind.Absolute, out var uri))
            {
                return new ValidationResult(false, "URL格式错误");
            }

            // 检查协议
            if (uri.Scheme != "https" && uri.Scheme != "http")
            {
                return new ValidationResult(false, "URL必须使用HTTP或HTTPS协议");
            }

            // 检查是否为GitLab URL格式
            var gitLabPattern = @"^https?://[^/]+(/.*)?\.git$|^https?://[^/]+(/.*)?$";
            if (!Regex.IsMatch(GitLabRemoteUrl, gitLabPattern, RegexOptions.IgnoreCase))
            {
                return new ValidationResult(false, "URL格式不符合GitLab仓库格式");
            }

            return new ValidationResult(true, "GitLab URL格式有效");
        }

        /// <summary>
        /// 验证可移动介质路径列表
        /// </summary>
        public ValidationResult ValidateRemovableMediaPaths()
        {
            if (RemovableMediaPaths == null)
            {
                RemovableMediaPaths = new List<string>();
                return new ValidationResult(true, "可移动介质路径列表已初始化");
            }

            var invalidPaths = new List<string>();
            foreach (var path in RemovableMediaPaths)
            {
                if (string.IsNullOrWhiteSpace(path))
                {
                    invalidPaths.Add("空路径");
                    continue;
                }

                if (!IsValidPath(path))
                {
                    invalidPaths.Add(path);
                }
            }

            if (invalidPaths.Count > 0)
            {
                return new ValidationResult(false, $"以下路径无效: {string.Join(", ", invalidPaths)}");
            }

            return new ValidationResult(true, "所有可移动介质路径有效");
        }

        /// <summary>
        /// 验证整个配置的有效性
        /// </summary>
        public ValidationResult ValidateConfiguration()
        {
            var results = new List<ValidationResult>
            {
                ValidateOfflineRepositoryPath(),
                ValidateOnlineRepositoryPath(),
                ValidateGitLabUrl(),
                ValidateRemovableMediaPaths()
            };

            var errors = new List<string>();
            foreach (var result in results)
            {
                if (!result.IsValid)
                {
                    errors.Add(result.ErrorMessage);
                }
            }

            if (errors.Count > 0)
            {
                return new ValidationResult(false, string.Join("; ", errors));
            }

            return new ValidationResult(true, "配置验证通过");
        }

        /// <summary>
        /// 通用仓库路径验证方法
        /// </summary>
        private ValidationResult ValidateRepositoryPath(string path, string pathType)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return new ValidationResult(false, $"{pathType}不能为空");
            }

            if (!IsValidPath(path))
            {
                return new ValidationResult(false, $"{pathType}格式无效");
            }

            // 检查路径是否存在
            if (!Directory.Exists(path))
            {
                return new ValidationResult(false, $"{pathType}不存在: {path}");
            }

            // 检查是否有访问权限
            try
            {
                Directory.GetDirectories(path);
            }
            catch (UnauthorizedAccessException)
            {
                return new ValidationResult(false, $"没有访问{pathType}的权限: {path}");
            }
            catch (Exception ex)
            {
                return new ValidationResult(false, $"访问{pathType}时发生错误: {ex.Message}");
            }

            return new ValidationResult(true, $"{pathType}有效");
        }

        /// <summary>
        /// 检查路径格式是否有效
        /// </summary>
        private bool IsValidPath(string path)
        {
            try
            {
                // 防止路径遍历攻击
                var fullPath = Path.GetFullPath(path);
                return !fullPath.Contains("..");
            }
            catch
            {
                return false;
            }
        }
    }

    public class EnvironmentConfiguration
    {
        public string Name { get; set; } = string.Empty;
        public string RepositoryPath { get; set; } = string.Empty;
        public string RemoteUrl { get; set; } = string.Empty;
        public string DefaultBranch { get; set; } = "main";
        public bool IsOnlineEnvironment { get; set; }

        /// <summary>
        /// 验证环境配置的有效性
        /// </summary>
        public ValidationResult ValidateEnvironmentConfiguration()
        {
            var errors = new List<string>();

            // 验证环境名称
            if (string.IsNullOrWhiteSpace(Name))
            {
                errors.Add("环境名称不能为空");
            }

            // 验证仓库路径
            var pathValidation = ValidateRepositoryPath();
            if (!pathValidation.IsValid)
            {
                errors.Add(pathValidation.ErrorMessage);
            }

            // 验证远程URL（仅对在线环境）
            if (IsOnlineEnvironment)
            {
                var urlValidation = ValidateRemoteUrl();
                if (!urlValidation.IsValid)
                {
                    errors.Add(urlValidation.ErrorMessage);
                }
            }

            // 验证默认分支名称
            if (string.IsNullOrWhiteSpace(DefaultBranch))
            {
                errors.Add("默认分支名称不能为空");
            }
            else if (!IsValidBranchName(DefaultBranch))
            {
                errors.Add("默认分支名称格式无效");
            }

            if (errors.Count > 0)
            {
                return new ValidationResult(false, string.Join("; ", errors));
            }

            return new ValidationResult(true, "环境配置验证通过");
        }

        /// <summary>
        /// 验证仓库路径
        /// </summary>
        public ValidationResult ValidateRepositoryPath()
        {
            if (string.IsNullOrWhiteSpace(RepositoryPath))
            {
                return new ValidationResult(false, "仓库路径不能为空");
            }

            try
            {
                var fullPath = Path.GetFullPath(RepositoryPath);
                if (fullPath.Contains(".."))
                {
                    return new ValidationResult(false, "仓库路径包含非法字符");
                }

                if (!Directory.Exists(RepositoryPath))
                {
                    return new ValidationResult(false, $"仓库路径不存在: {RepositoryPath}");
                }

                return new ValidationResult(true, "仓库路径有效");
            }
            catch (Exception ex)
            {
                return new ValidationResult(false, $"仓库路径验证失败: {ex.Message}");
            }
        }

        /// <summary>
        /// 验证远程URL
        /// </summary>
        public ValidationResult ValidateRemoteUrl()
        {
            if (string.IsNullOrWhiteSpace(RemoteUrl))
            {
                return new ValidationResult(false, "远程URL不能为空");
            }

            if (!Uri.TryCreate(RemoteUrl, UriKind.Absolute, out var uri))
            {
                return new ValidationResult(false, "远程URL格式错误");
            }

            if (uri.Scheme != "https" && uri.Scheme != "http")
            {
                return new ValidationResult(false, "远程URL必须使用HTTP或HTTPS协议");
            }

            return new ValidationResult(true, "远程URL有效");
        }

        /// <summary>
        /// 验证分支名称格式
        /// </summary>
        private bool IsValidBranchName(string branchName)
        {
            // Git分支名称规则：不能包含空格、特殊字符等
            var branchPattern = @"^[a-zA-Z0-9._/-]+$";
            return Regex.IsMatch(branchName, branchPattern) && 
                   !branchName.StartsWith("/") && 
                   !branchName.EndsWith("/") &&
                   !branchName.Contains("//");
        }
    }

    public class SyncConfiguration
    {
        public SyncFileType PreferredSyncType { get; set; } = SyncFileType.Bundle;
        public bool AutoDeleteProcessedFiles { get; set; } = false;
        public int MaxSyncFileSize { get; set; } = 2147483647; // 2GB
        public string DefaultSyncFolder { get; set; } = "sync_files";

        /// <summary>
        /// 验证同步配置的有效性
        /// </summary>
        public ValidationResult ValidateSyncConfiguration()
        {
            var errors = new List<string>();

            // 验证最大同步文件大小
            if (MaxSyncFileSize <= 0)
            {
                errors.Add("最大同步文件大小必须大于0");
            }
            else if (MaxSyncFileSize > int.MaxValue)
            {
                errors.Add("最大同步文件大小超出限制");
            }

            // 验证默认同步文件夹名称
            var folderValidation = ValidateDefaultSyncFolder();
            if (!folderValidation.IsValid)
            {
                errors.Add(folderValidation.ErrorMessage);
            }

            // 验证首选同步类型
            if (!Enum.IsDefined(typeof(SyncFileType), PreferredSyncType))
            {
                errors.Add("首选同步类型无效");
            }

            if (errors.Count > 0)
            {
                return new ValidationResult(false, string.Join("; ", errors));
            }

            return new ValidationResult(true, "同步配置验证通过");
        }

        /// <summary>
        /// 验证默认同步文件夹名称
        /// </summary>
        public ValidationResult ValidateDefaultSyncFolder()
        {
            if (string.IsNullOrWhiteSpace(DefaultSyncFolder))
            {
                return new ValidationResult(false, "默认同步文件夹名称不能为空");
            }

            // 检查是否为相对路径（不应包含路径分隔符）
            if (DefaultSyncFolder.Contains(Path.DirectorySeparatorChar) || 
                DefaultSyncFolder.Contains(Path.AltDirectorySeparatorChar))
            {
                return new ValidationResult(false, "默认同步文件夹名称不应包含路径分隔符");
            }

            // 检查文件夹名称是否包含非法字符
            var invalidChars = Path.GetInvalidFileNameChars();
            if (DefaultSyncFolder.IndexOfAny(invalidChars) >= 0)
            {
                return new ValidationResult(false, "默认同步文件夹名称包含非法字符");
            }

            return new ValidationResult(true, "默认同步文件夹名称有效");
        }

        /// <summary>
        /// 获取格式化的最大文件大小字符串
        /// </summary>
        public string GetFormattedMaxFileSize()
        {
            const double KB = 1024;
            const double MB = KB * 1024;
            const double GB = MB * 1024;

            if (MaxSyncFileSize >= GB)
            {
                return $"{MaxSyncFileSize / GB:F1} GB";
            }
            else if (MaxSyncFileSize >= MB)
            {
                return $"{MaxSyncFileSize / MB:F1} MB";
            }
            else if (MaxSyncFileSize >= KB)
            {
                return $"{MaxSyncFileSize / KB:F1} KB";
            }
            else
            {
                return $"{MaxSyncFileSize} Bytes";
            }
        }
    }
}