using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using Microsoft.Extensions.Logging;

namespace GitLabOfflineSync.ViewModels
{
    public partial class ConfigurationViewModel : ViewModelBase
    {
        private readonly IConfigurationManager _configurationManager;
        private readonly ILogger<ConfigurationViewModel> _logger;

        [ObservableProperty]
        private string _offlineRepositoryPath = string.Empty;

        [ObservableProperty]
        private string _onlineRepositoryPath = string.Empty;

        [ObservableProperty]
        private string _gitLabRemoteUrl = string.Empty;

        [ObservableProperty]
        private ObservableCollection<string> _removableMediaPaths = new();

        [ObservableProperty]
        private string _newMediaPath = string.Empty;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private bool _hasChanges;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private bool _isStatusError;

        [ObservableProperty]
        private string _offlinePathValidationMessage = string.Empty;

        [ObservableProperty]
        private bool _isOfflinePathValid = true;

        [ObservableProperty]
        private string _onlinePathValidationMessage = string.Empty;

        [ObservableProperty]
        private bool _isOnlinePathValid = true;

        [ObservableProperty]
        private string _gitLabUrlValidationMessage = string.Empty;

        [ObservableProperty]
        private bool _isGitLabUrlValid = true;

        public ICommand SaveConfigurationCommand { get; }
        public ICommand LoadConfigurationCommand { get; }
        public ICommand BrowseOfflinePathCommand { get; }
        public ICommand BrowseOnlinePathCommand { get; }
        public ICommand AddMediaPathCommand { get; }
        public ICommand RemoveMediaPathCommand { get; }
        public ICommand ValidateAllCommand { get; }
        public ICommand ResetToDefaultCommand { get; }

        public ConfigurationViewModel(IConfigurationManager configurationManager, ILogger<ConfigurationViewModel> logger)
        {
            _configurationManager = configurationManager ?? throw new ArgumentNullException(nameof(configurationManager));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // Initialize commands
            SaveConfigurationCommand = new AsyncRelayCommand(SaveConfigurationAsync, CanSaveConfiguration);
            LoadConfigurationCommand = new AsyncRelayCommand(LoadConfigurationAsync);
            BrowseOfflinePathCommand = new RelayCommand(BrowseOfflinePath);
            BrowseOnlinePathCommand = new RelayCommand(BrowseOnlinePath);
            AddMediaPathCommand = new RelayCommand(AddMediaPath, CanAddMediaPath);
            RemoveMediaPathCommand = new RelayCommand<string>(RemoveMediaPath);
            ValidateAllCommand = new AsyncRelayCommand(ValidateAllAsync);
            ResetToDefaultCommand = new RelayCommand(ResetToDefault);

            // Subscribe to property changes to track modifications
            PropertyChanged += OnPropertyChanged;
        }

        private void OnPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(OfflineRepositoryPath) or nameof(OnlineRepositoryPath) or nameof(GitLabRemoteUrl))
            {
                HasChanges = true;
                
                // Trigger validation for the changed property
                _ = Task.Run(async () =>
                {
                    switch (e.PropertyName)
                    {
                        case nameof(OfflineRepositoryPath):
                            await ValidateOfflinePathAsync();
                            break;
                        case nameof(OnlineRepositoryPath):
                            await ValidateOnlinePathAsync();
                            break;
                        case nameof(GitLabRemoteUrl):
                            await ValidateGitLabUrlAsync();
                            break;
                    }
                });
            }
        }

        public async Task LoadConfigurationAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "正在加载配置...";
                IsStatusError = false;

                _logger.LogInformation("开始加载配置");

                var config = await _configurationManager.LoadConfigurationAsync();

                OfflineRepositoryPath = config.OfflineRepositoryPath;
                OnlineRepositoryPath = config.OnlineRepositoryPath;
                GitLabRemoteUrl = config.GitLabRemoteUrl;
                
                RemovableMediaPaths.Clear();
                foreach (var path in config.RemovableMediaPaths)
                {
                    RemovableMediaPaths.Add(path);
                }

                HasChanges = false;
                StatusMessage = "配置加载成功";
                _logger.LogInformation("配置加载完成");

                // Validate all paths after loading
                await ValidateAllAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "加载配置时发生错误");
                StatusMessage = $"加载配置失败: {ex.Message}";
                IsStatusError = true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task SaveConfigurationAsync()
        {
            try
            {
                IsLoading = true;
                StatusMessage = "正在保存配置...";
                IsStatusError = false;

                _logger.LogInformation("开始保存配置");

                // Validate all before saving
                await ValidateAllAsync();

                if (!IsOfflinePathValid || !IsOnlinePathValid || !IsGitLabUrlValid)
                {
                    StatusMessage = "配置验证失败，请检查输入";
                    IsStatusError = true;
                    return;
                }

                var config = new AppConfiguration
                {
                    OfflineRepositoryPath = OfflineRepositoryPath,
                    OnlineRepositoryPath = OnlineRepositoryPath,
                    GitLabRemoteUrl = GitLabRemoteUrl,
                    RemovableMediaPaths = new System.Collections.Generic.List<string>(RemovableMediaPaths)
                };

                await _configurationManager.SaveConfigurationAsync(config);

                HasChanges = false;
                StatusMessage = "配置保存成功";
                _logger.LogInformation("配置保存完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "保存配置时发生错误");
                StatusMessage = $"保存配置失败: {ex.Message}";
                IsStatusError = true;
            }
            finally
            {
                IsLoading = false;
            }
        }

        private bool CanSaveConfiguration()
        {
            return !IsLoading && HasChanges;
        }

        private void BrowseOfflinePath()
        {
            var path = BrowseForFolder("选择离线仓库路径");
            if (!string.IsNullOrEmpty(path))
            {
                OfflineRepositoryPath = path;
            }
        }

        private void BrowseOnlinePath()
        {
            var path = BrowseForFolder("选择在线仓库路径");
            if (!string.IsNullOrEmpty(path))
            {
                OnlineRepositoryPath = path;
            }
        }

        private string? BrowseForFolder(string description)
        {
            try
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = description,
                    Multiselect = false
                };

                if (dialog.ShowDialog() == true)
                {
                    return dialog.FolderName;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "浏览文件夹时发生错误");
                StatusMessage = $"浏览文件夹失败: {ex.Message}";
                IsStatusError = true;
            }

            return null;
        }

        private void AddMediaPath()
        {
            if (!string.IsNullOrWhiteSpace(NewMediaPath) && !RemovableMediaPaths.Contains(NewMediaPath))
            {
                RemovableMediaPaths.Add(NewMediaPath);
                NewMediaPath = string.Empty;
                HasChanges = true;
            }
        }

        private bool CanAddMediaPath()
        {
            return !string.IsNullOrWhiteSpace(NewMediaPath) && !RemovableMediaPaths.Contains(NewMediaPath);
        }

        private void RemoveMediaPath(string? path)
        {
            if (!string.IsNullOrEmpty(path) && RemovableMediaPaths.Contains(path))
            {
                RemovableMediaPaths.Remove(path);
                HasChanges = true;
            }
        }

        public async Task ValidateAllAsync()
        {
            await Task.WhenAll(
                ValidateOfflinePathAsync(),
                ValidateOnlinePathAsync(),
                ValidateGitLabUrlAsync()
            );
        }

        private async Task ValidateOfflinePathAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(OfflineRepositoryPath))
                {
                    OfflinePathValidationMessage = "离线仓库路径不能为空";
                    IsOfflinePathValid = false;
                    return;
                }

                var isValid = await _configurationManager.ValidateRepositoryPathAsync(OfflineRepositoryPath);
                if (isValid)
                {
                    OfflinePathValidationMessage = "路径有效";
                    IsOfflinePathValid = true;
                }
                else
                {
                    OfflinePathValidationMessage = "路径无效或不存在";
                    IsOfflinePathValid = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "验证离线仓库路径时发生错误");
                OfflinePathValidationMessage = $"验证失败: {ex.Message}";
                IsOfflinePathValid = false;
            }
        }

        private async Task ValidateOnlinePathAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(OnlineRepositoryPath))
                {
                    OnlinePathValidationMessage = "在线仓库路径不能为空";
                    IsOnlinePathValid = false;
                    return;
                }

                var isValid = await _configurationManager.ValidateRepositoryPathAsync(OnlineRepositoryPath);
                if (isValid)
                {
                    OnlinePathValidationMessage = "路径有效";
                    IsOnlinePathValid = true;
                }
                else
                {
                    OnlinePathValidationMessage = "路径无效或不存在";
                    IsOnlinePathValid = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "验证在线仓库路径时发生错误");
                OnlinePathValidationMessage = $"验证失败: {ex.Message}";
                IsOnlinePathValid = false;
            }
        }

        private async Task ValidateGitLabUrlAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(GitLabRemoteUrl))
                {
                    GitLabUrlValidationMessage = "GitLab URL不能为空";
                    IsGitLabUrlValid = false;
                    return;
                }

                var isValid = await _configurationManager.ValidateGitLabUrlAsync(GitLabRemoteUrl);
                if (isValid)
                {
                    GitLabUrlValidationMessage = "URL格式有效";
                    IsGitLabUrlValid = true;
                }
                else
                {
                    GitLabUrlValidationMessage = "URL格式无效";
                    IsGitLabUrlValid = false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "验证GitLab URL时发生错误");
                GitLabUrlValidationMessage = $"验证失败: {ex.Message}";
                IsGitLabUrlValid = false;
            }
        }

        private void ResetToDefault()
        {
            OfflineRepositoryPath = string.Empty;
            OnlineRepositoryPath = string.Empty;
            GitLabRemoteUrl = string.Empty;
            RemovableMediaPaths.Clear();
            NewMediaPath = string.Empty;
            
            HasChanges = true;
            StatusMessage = "已重置为默认配置";
            IsStatusError = false;
        }
    }
}