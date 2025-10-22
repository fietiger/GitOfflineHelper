using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using GitLabOfflineSync.Models;
using Microsoft.Extensions.Logging;

namespace GitLabOfflineSync.Services
{
    public class ConfigurationManager : IConfigurationManager
    {
        private readonly ILogger<ConfigurationManager> _logger;
        private readonly string _configFilePath;
        private readonly string _configDirectory;
        private const string ConfigFileName = "appsettings.json";
        private const string CurrentConfigVersion = "1.0";

        public ConfigurationManager(ILogger<ConfigurationManager> logger) 
            : this(logger, null)
        {
        }

        public ConfigurationManager(ILogger<ConfigurationManager> logger, string? customConfigDirectory)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            // 如果提供了自定义配置目录，使用它；否则使用默认的AppData目录
            _configDirectory = customConfigDirectory ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GitLabOfflineSync");
            
            _configFilePath = Path.Combine(_configDirectory, ConfigFileName);
        }

        /// <summary>
        /// 异步加载配置文件
        /// </summary>
        public async Task<AppConfiguration> LoadConfigurationAsync()
        {
            try
            {
                _logger.LogInformation("开始加载配置文件: {ConfigFilePath}", _configFilePath);

                // 如果配置文件不存在，创建默认配置
                if (!File.Exists(_configFilePath))
                {
                    _logger.LogInformation("配置文件不存在，创建默认配置");
                    var defaultConfig = CreateDefaultConfiguration();
                    await SaveConfigurationAsync(defaultConfig);
                    return defaultConfig;
                }

                // 读取配置文件内容
                var jsonContent = await File.ReadAllTextAsync(_configFilePath);
                
                if (string.IsNullOrWhiteSpace(jsonContent))
                {
                    _logger.LogWarning("配置文件为空，使用默认配置");
                    return CreateDefaultConfiguration();
                }

                // 反序列化配置
                var config = JsonConvert.DeserializeObject<AppConfiguration>(jsonContent);
                
                if (config == null)
                {
                    _logger.LogWarning("配置文件反序列化失败，使用默认配置");
                    return CreateDefaultConfiguration();
                }

                // 检查配置版本并进行迁移
                config = await MigrateConfigurationIfNeededAsync(config);

                _logger.LogInformation("配置文件加载成功");
                return config;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "配置文件JSON格式错误，使用默认配置");
                return CreateDefaultConfiguration();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载配置文件时发生错误，使用默认配置");
                return CreateDefaultConfiguration();
            }
        }

        /// <summary>
        /// 异步保存配置文件
        /// </summary>
        public async Task SaveConfigurationAsync(AppConfiguration config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            try
            {
                _logger.LogInformation("开始保存配置文件: {ConfigFilePath}", _configFilePath);

                // 确保配置目录存在
                Directory.CreateDirectory(_configDirectory);

                // 设置配置版本
                config.ConfigVersion = CurrentConfigVersion;

                // 序列化配置
                var jsonContent = JsonConvert.SerializeObject(config, Formatting.Indented);

                // 创建备份文件
                await CreateBackupIfExistsAsync();

                // 写入配置文件
                await File.WriteAllTextAsync(_configFilePath, jsonContent);

                _logger.LogInformation("配置文件保存成功");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存配置文件时发生错误");
                throw;
            }
        }

        /// <summary>
        /// 异步验证仓库路径
        /// </summary>
        public async Task<bool> ValidateRepositoryPathAsync(string path)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(path))
                    {
                        _logger.LogWarning("仓库路径为空");
                        return false;
                    }

                    // 检查路径格式
                    if (!IsValidPath(path))
                    {
                        _logger.LogWarning("仓库路径格式无效: {Path}", path);
                        return false;
                    }

                    // 检查路径是否存在
                    if (!Directory.Exists(path))
                    {
                        _logger.LogWarning("仓库路径不存在: {Path}", path);
                        return false;
                    }

                    // 检查访问权限
                    try
                    {
                        Directory.GetDirectories(path);
                        _logger.LogDebug("仓库路径验证成功: {Path}", path);
                        return true;
                    }
                    catch (UnauthorizedAccessException)
                    {
                        _logger.LogWarning("没有访问仓库路径的权限: {Path}", path);
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "验证仓库路径时发生错误: {Path}", path);
                    return false;
                }
            });
        }

        /// <summary>
        /// 异步验证GitLab URL
        /// </summary>
        public async Task<bool> ValidateGitLabUrlAsync(string url)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(url))
                    {
                        _logger.LogWarning("GitLab URL为空");
                        return false;
                    }

                    // 检查URL格式
                    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                    {
                        _logger.LogWarning("GitLab URL格式无效: {Url}", url);
                        return false;
                    }

                    // 检查协议
                    if (uri.Scheme != "https" && uri.Scheme != "http")
                    {
                        _logger.LogWarning("GitLab URL协议无效，必须是HTTP或HTTPS: {Url}", url);
                        return false;
                    }

                    _logger.LogDebug("GitLab URL验证成功: {Url}", url);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "验证GitLab URL时发生错误: {Url}", url);
                    return false;
                }
            });
        }

        /// <summary>
        /// 创建默认配置
        /// </summary>
        private AppConfiguration CreateDefaultConfiguration()
        {
            return new AppConfiguration
            {
                OfflineRepositoryPath = string.Empty,
                OnlineRepositoryPath = string.Empty,
                GitLabRemoteUrl = string.Empty,
                RemovableMediaPaths = new System.Collections.Generic.List<string>(),
                ConfigVersion = CurrentConfigVersion
            };
        }

        /// <summary>
        /// 如果需要，迁移配置文件版本
        /// </summary>
        private async Task<AppConfiguration> MigrateConfigurationIfNeededAsync(AppConfiguration config)
        {
            if (string.IsNullOrEmpty(config.ConfigVersion) || config.ConfigVersion != CurrentConfigVersion)
            {
                _logger.LogInformation("检测到配置版本不匹配，开始迁移: {OldVersion} -> {NewVersion}", 
                    config.ConfigVersion ?? "未知", CurrentConfigVersion);

                // 执行配置迁移逻辑
                var migratedConfig = await MigrateConfigurationAsync(config);
                
                // 保存迁移后的配置
                await SaveConfigurationAsync(migratedConfig);
                
                _logger.LogInformation("配置迁移完成");
                return migratedConfig;
            }

            return config;
        }

        /// <summary>
        /// 执行配置迁移
        /// </summary>
        private async Task<AppConfiguration> MigrateConfigurationAsync(AppConfiguration oldConfig)
        {
            return await Task.Run(() =>
            {
                var newConfig = new AppConfiguration
                {
                    ConfigVersion = CurrentConfigVersion
                };

                // 迁移现有配置项
                if (oldConfig != null)
                {
                    newConfig.OfflineRepositoryPath = oldConfig.OfflineRepositoryPath ?? string.Empty;
                    newConfig.OnlineRepositoryPath = oldConfig.OnlineRepositoryPath ?? string.Empty;
                    newConfig.GitLabRemoteUrl = oldConfig.GitLabRemoteUrl ?? string.Empty;
                    newConfig.RemovableMediaPaths = oldConfig.RemovableMediaPaths ?? 
                        new System.Collections.Generic.List<string>();
                }

                // 在这里可以添加更多版本特定的迁移逻辑
                // 例如：
                // if (oldConfig.ConfigVersion == "0.9")
                // {
                //     // 执行从0.9到1.0的特定迁移逻辑
                // }

                return newConfig;
            });
        }

        /// <summary>
        /// 如果配置文件存在，创建备份
        /// </summary>
        private async Task CreateBackupIfExistsAsync()
        {
            if (File.Exists(_configFilePath))
            {
                try
                {
                    var backupPath = $"{_configFilePath}.backup.{DateTime.Now:yyyyMMddHHmmss}";
                    await Task.Run(() => File.Copy(_configFilePath, backupPath, true));
                    _logger.LogDebug("配置文件备份已创建: {BackupPath}", backupPath);

                    // 清理旧的备份文件（保留最近5个）
                    await CleanupOldBackupsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "创建配置文件备份时发生错误");
                    // 不抛出异常，因为备份失败不应阻止配置保存
                }
            }
        }

        /// <summary>
        /// 清理旧的备份文件
        /// </summary>
        private async Task CleanupOldBackupsAsync()
        {
            await Task.Run(() =>
            {
                try
                {
                    var backupFiles = Directory.GetFiles(_configDirectory, "*.backup.*");
                    if (backupFiles.Length > 5)
                    {
                        Array.Sort(backupFiles);
                        for (int i = 0; i < backupFiles.Length - 5; i++)
                        {
                            File.Delete(backupFiles[i]);
                            _logger.LogDebug("已删除旧备份文件: {BackupFile}", backupFiles[i]);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "清理旧备份文件时发生错误");
                }
            });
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
}