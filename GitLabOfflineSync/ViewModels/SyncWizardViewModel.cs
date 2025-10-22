using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.ViewModels
{
    public partial class SyncWizardViewModel : ViewModelBase
    {
        private readonly IConfigurationManager _configurationManager;
        private readonly IGitOperationsService _gitOperationsService;
        private readonly IRemovableMediaManager _mediaManager;
        private readonly ISynchronizationService _syncService;
        private readonly ILoggingService _loggingService;

        [ObservableProperty]
        private ObservableCollection<WizardStepInfo> _steps = new();

        [ObservableProperty]
        private WizardStep _currentStep = WizardStep.SelectDirection;

        [ObservableProperty]
        private SyncOperation _syncOperation = new();

        [ObservableProperty]
        private ObservableCollection<string> _availableRepositories = new();

        [ObservableProperty]
        private ObservableCollection<MediaInfo> _availableMedia = new();

        [ObservableProperty]
        private ObservableCollection<SyncFileInfo> _availableSyncFiles = new();

        [ObservableProperty]
        private string _selectedSourceRepository = string.Empty;

        [ObservableProperty]
        private string _selectedTargetRepository = string.Empty;

        [ObservableProperty]
        private MediaInfo? _selectedMedia;

        [ObservableProperty]
        private bool _isProcessing;

        [ObservableProperty]
        private string _statusMessage = string.Empty;

        [ObservableProperty]
        private int _progressPercentage;

        [ObservableProperty]
        private string _progressText = string.Empty;

        [ObservableProperty]
        private bool _canGoNext = true;

        [ObservableProperty]
        private bool _canGoPrevious;

        [ObservableProperty]
        private bool _canFinish;

        public SyncWizardViewModel(
            IConfigurationManager configurationManager,
            IGitOperationsService gitOperationsService,
            IRemovableMediaManager mediaManager,
            ISynchronizationService syncService,
            ILoggingService loggingService)
        {
            _configurationManager = configurationManager;
            _gitOperationsService = gitOperationsService;
            _mediaManager = mediaManager;
            _syncService = syncService;
            _loggingService = loggingService;

            InitializeSteps();
            InitializeCommands();
            LoadAvailableRepositories();
            LoadAvailableMedia();
        }

        public ICommand NextCommand { get; private set; } = null!;
        public ICommand PreviousCommand { get; private set; } = null!;
        public ICommand FinishCommand { get; private set; } = null!;
        public ICommand CancelCommand { get; private set; } = null!;
        public ICommand RefreshMediaCommand { get; private set; } = null!;
        public ICommand RefreshSyncFilesCommand { get; private set; } = null!;

        private void InitializeCommands()
        {
            NextCommand = new AsyncRelayCommand(NextStepAsync, () => CanGoNext && !IsProcessing);
            PreviousCommand = new RelayCommand(PreviousStep, () => CanGoPrevious && !IsProcessing);
            FinishCommand = new AsyncRelayCommand(FinishAsync, () => CanFinish && !IsProcessing);
            CancelCommand = new RelayCommand(Cancel);
            RefreshMediaCommand = new AsyncRelayCommand(RefreshMediaAsync);
            RefreshSyncFilesCommand = new AsyncRelayCommand(RefreshSyncFilesAsync);
        }

        private void InitializeSteps()
        {
            Steps.Clear();
            Steps.Add(new WizardStepInfo
            {
                Step = WizardStep.SelectDirection,
                Title = "选择同步方向",
                Description = "选择是从离线环境同步到在线环境，还是从在线环境同步到离线环境",
                IsActive = true
            });
            Steps.Add(new WizardStepInfo
            {
                Step = WizardStep.SelectFiles,
                Title = "选择文件和介质",
                Description = "选择要同步的文件和目标介质"
            });
            Steps.Add(new WizardStepInfo
            {
                Step = WizardStep.Preview,
                Title = "预览操作",
                Description = "确认同步操作的详细信息"
            });
            Steps.Add(new WizardStepInfo
            {
                Step = WizardStep.Execute,
                Title = "执行同步",
                Description = "正在执行同步操作"
            });
            Steps.Add(new WizardStepInfo
            {
                Step = WizardStep.Complete,
                Title = "完成",
                Description = "同步操作已完成"
            });

            UpdateStepStates();
        }

        private async void LoadAvailableRepositories()
        {
            try
            {
                var config = await _configurationManager.LoadConfigurationAsync();
                AvailableRepositories.Clear();
                
                if (!string.IsNullOrEmpty(config.OfflineRepositoryPath))
                {
                    AvailableRepositories.Add($"离线仓库: {config.OfflineRepositoryPath}");
                }
                
                if (!string.IsNullOrEmpty(config.OnlineRepositoryPath))
                {
                    AvailableRepositories.Add($"在线仓库: {config.OnlineRepositoryPath}");
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("LoadRepositories", "Configuration", ex);
                StatusMessage = "加载仓库配置失败";
            }
        }

        private async void LoadAvailableMedia()
        {
            try
            {
                var media = await _mediaManager.GetAvailableMediaAsync();
                AvailableMedia.Clear();
                foreach (var item in media)
                {
                    AvailableMedia.Add(item);
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("LoadMedia", "MediaManager", ex);
                StatusMessage = "加载可移动介质失败";
            }
        }

        private async Task NextStepAsync()
        {
            if (!await ValidateCurrentStepAsync())
                return;

            var currentStepIndex = (int)CurrentStep;
            if (currentStepIndex < Steps.Count - 1)
            {
                CurrentStep = (WizardStep)(currentStepIndex + 1);
                await OnStepChangedAsync();
            }
        }

        private void PreviousStep()
        {
            var currentStepIndex = (int)CurrentStep;
            if (currentStepIndex > 0)
            {
                CurrentStep = (WizardStep)(currentStepIndex - 1);
                _ = OnStepChangedAsync();
            }
        }

        private async Task OnStepChangedAsync()
        {
            UpdateStepStates();
            
            switch (CurrentStep)
            {
                case WizardStep.SelectFiles:
                    await LoadSyncFilesForSelectedMediaAsync();
                    break;
                case WizardStep.Preview:
                    await PreparePreviewAsync();
                    break;
                case WizardStep.Execute:
                    await ExecuteSyncAsync();
                    break;
            }
        }

        private async Task<bool> ValidateCurrentStepAsync()
        {
            switch (CurrentStep)
            {
                case WizardStep.SelectDirection:
                    return ValidateDirectionSelection();
                case WizardStep.SelectFiles:
                    return await ValidateFileSelectionAsync();
                case WizardStep.Preview:
                    return true; // Preview step doesn't need validation
                default:
                    return true;
            }
        }

        private bool ValidateDirectionSelection()
        {
            if (string.IsNullOrEmpty(SelectedSourceRepository) || string.IsNullOrEmpty(SelectedTargetRepository))
            {
                StatusMessage = "请选择源仓库和目标仓库";
                return false;
            }

            // Update sync operation based on selection
            if (SelectedSourceRepository.Contains("离线") && SelectedTargetRepository.Contains("在线"))
            {
                SyncOperation.Direction = SyncDirection.OfflineToOnline;
            }
            else if (SelectedSourceRepository.Contains("在线") && SelectedTargetRepository.Contains("离线"))
            {
                SyncOperation.Direction = SyncDirection.OnlineToOffline;
            }
            else
            {
                StatusMessage = "无效的同步方向选择";
                return false;
            }

            StatusMessage = "方向选择有效";
            return true;
        }

        private async Task<bool> ValidateFileSelectionAsync()
        {
            if (SelectedMedia == null)
            {
                StatusMessage = "请选择可移动介质";
                return false;
            }

            if (SyncOperation.Direction == SyncDirection.OfflineToOnline && !AvailableSyncFiles.Any(f => f.IsValid))
            {
                StatusMessage = "请选择要同步的文件";
                return false;
            }

            StatusMessage = "文件选择有效";
            return true;
        }

        private async Task LoadSyncFilesForSelectedMediaAsync()
        {
            if (SelectedMedia == null) return;

            try
            {
                var syncFiles = await _mediaManager.GetSyncFilesFromMediaAsync(SelectedMedia.Path);
                AvailableSyncFiles.Clear();
                foreach (var file in syncFiles)
                {
                    AvailableSyncFiles.Add(file);
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("LoadSyncFiles", SelectedMedia.Path, ex);
                StatusMessage = "加载同步文件失败";
            }
        }

        private async Task PreparePreviewAsync()
        {
            try
            {
                SyncOperation.SelectedMedia = SelectedMedia;
                SyncOperation.SelectedFiles = AvailableSyncFiles.Where(f => f.IsValid).ToList();
                
                StatusMessage = $"准备{(SyncOperation.Direction == SyncDirection.OfflineToOnline ? "离线到在线" : "在线到离线")}同步";
                await _loggingService.LogOperationAsync("PreviewSync", SyncOperation.Direction.ToString(), "准备预览");
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("PreviewSync", "SyncOperation", ex);
                StatusMessage = "准备预览失败";
            }
        }

        private async Task ExecuteSyncAsync()
        {
            IsProcessing = true;
            ProgressPercentage = 0;
            ProgressText = "开始同步操作...";

            try
            {
                SyncResult result;
                
                if (SyncOperation.Direction == SyncDirection.OfflineToOnline)
                {
                    result = await ExecuteOfflineToOnlineSyncAsync();
                }
                else
                {
                    result = await ExecuteOnlineToOfflineSyncAsync();
                }

                if (result.IsSuccess)
                {
                    ProgressPercentage = 100;
                    ProgressText = "同步完成";
                    StatusMessage = "同步操作成功完成";
                    CurrentStep = WizardStep.Complete;
                }
                else
                {
                    StatusMessage = $"同步失败: {result.Message}";
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("ExecuteSync", SyncOperation.Direction.ToString(), ex);
                StatusMessage = $"同步过程中发生错误: {ex.Message}";
            }
            finally
            {
                IsProcessing = false;
                UpdateStepStates();
            }
        }

        private async Task<SyncResult> ExecuteOfflineToOnlineSyncAsync()
        {
            ProgressText = "生成同步文件...";
            ProgressPercentage = 25;

            var generateResult = await _syncService.GenerateOfflineToOnlineSyncAsync(
                SyncOperation.SourceRepository, 
                SyncOperation.SelectedMedia?.Path ?? string.Empty);

            if (!generateResult.IsSuccess)
                return generateResult;

            ProgressText = "应用同步文件...";
            ProgressPercentage = 50;

            var applyResult = await _syncService.ApplyOfflineToOnlineSyncAsync(
                SyncOperation.TargetRepository, 
                generateResult.GeneratedFilePath);

            if (!applyResult.IsSuccess)
                return applyResult;

            ProgressText = "推送到GitLab...";
            ProgressPercentage = 75;

            var pushSuccess = await _syncService.PushChangesToGitLabAsync(SyncOperation.TargetRepository);
            
            return new SyncResult
            {
                IsSuccess = pushSuccess,
                Message = pushSuccess ? "离线到在线同步完成" : "推送到GitLab失败"
            };
        }

        private async Task<SyncResult> ExecuteOnlineToOfflineSyncAsync()
        {
            ProgressText = "从GitLab拉取变更...";
            ProgressPercentage = 25;

            var pullSuccess = await _syncService.PullChangesFromGitLabAsync(SyncOperation.SourceRepository);
            if (!pullSuccess)
            {
                return new SyncResult { IsSuccess = false, Message = "从GitLab拉取变更失败" };
            }

            ProgressText = "生成同步文件...";
            ProgressPercentage = 50;

            var generateResult = await _syncService.GenerateOnlineToOfflineSyncAsync(
                SyncOperation.SourceRepository, 
                SyncOperation.SelectedMedia?.Path ?? string.Empty);

            if (!generateResult.IsSuccess)
                return generateResult;

            ProgressText = "应用同步文件...";
            ProgressPercentage = 75;

            var applyResult = await _syncService.ApplyOnlineToOfflineSyncAsync(
                SyncOperation.TargetRepository, 
                generateResult.GeneratedFilePath);

            return applyResult;
        }

        private async Task FinishAsync()
        {
            try
            {
                await _loggingService.LogOperationAsync("WizardComplete", SyncOperation.Direction.ToString(), "向导完成");
                // Close wizard or reset state
                ResetWizard();
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("WizardFinish", "SyncWizard", ex);
            }
        }

        private void Cancel()
        {
            ResetWizard();
        }

        private async Task RefreshMediaAsync()
        {
            LoadAvailableMedia();
            if (SelectedMedia != null)
            {
                await LoadSyncFilesForSelectedMediaAsync();
            }
        }

        private async Task RefreshSyncFilesAsync()
        {
            if (SelectedMedia != null)
            {
                await LoadSyncFilesForSelectedMediaAsync();
            }
        }

        private void ResetWizard()
        {
            CurrentStep = WizardStep.SelectDirection;
            SyncOperation = new SyncOperation();
            SelectedSourceRepository = string.Empty;
            SelectedTargetRepository = string.Empty;
            SelectedMedia = null;
            IsProcessing = false;
            StatusMessage = string.Empty;
            ProgressPercentage = 0;
            ProgressText = string.Empty;
            
            AvailableSyncFiles.Clear();
            InitializeSteps();
        }

        private void UpdateStepStates()
        {
            for (int i = 0; i < Steps.Count; i++)
            {
                var step = Steps[i];
                step.IsActive = (int)CurrentStep == i;
                step.IsCompleted = (int)CurrentStep > i;
                step.IsEnabled = (int)CurrentStep >= i || step.IsCompleted;
            }

            CanGoPrevious = CurrentStep > WizardStep.SelectDirection && !IsProcessing;
            CanGoNext = CurrentStep < WizardStep.Complete && !IsProcessing;
            CanFinish = CurrentStep == WizardStep.Complete && !IsProcessing;
        }

        partial void OnCurrentStepChanged(WizardStep value)
        {
            UpdateStepStates();
        }

        partial void OnSelectedMediaChanged(MediaInfo? value)
        {
            SyncOperation.SelectedMedia = value;
            if (value != null)
            {
                _ = LoadSyncFilesForSelectedMediaAsync();
            }
        }

        partial void OnIsProcessingChanged(bool value)
        {
            UpdateStepStates();
        }
    }
}