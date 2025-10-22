using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Moq;
using CommunityToolkit.Mvvm.Input;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;

namespace GitLabOfflineSync.Tests.ViewModels
{
    [TestFixture]
    public class SyncWizardViewModelTests
    {
        private Mock<IConfigurationManager> _mockConfigManager;
        private Mock<IGitOperationsService> _mockGitService;
        private Mock<IRemovableMediaManager> _mockMediaManager;
        private Mock<ISynchronizationService> _mockSyncService;
        private Mock<ILoggingService> _mockLoggingService;
        private SyncWizardViewModel _viewModel;

        [SetUp]
        public void Setup()
        {
            _mockConfigManager = new Mock<IConfigurationManager>();
            _mockGitService = new Mock<IGitOperationsService>();
            _mockMediaManager = new Mock<IRemovableMediaManager>();
            _mockSyncService = new Mock<ISynchronizationService>();
            _mockLoggingService = new Mock<ILoggingService>();

            // Setup default configuration
            _mockConfigManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration
                {
                    OfflineRepositoryPath = @"C:\OfflineRepo",
                    OnlineRepositoryPath = @"C:\OnlineRepo"
                });

            // Setup default media
            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ReturnsAsync(new List<MediaInfo>
                {
                    new MediaInfo { DriveLetter = "E:", Path = @"E:\", IsWritable = true }
                });

            _viewModel = new SyncWizardViewModel(
                _mockConfigManager.Object,
                _mockGitService.Object,
                _mockMediaManager.Object,
                _mockSyncService.Object,
                _mockLoggingService.Object);
        }

        [Test]
        public void Constructor_ShouldInitializeStepsCorrectly()
        {
            // Assert
            Assert.AreEqual(5, _viewModel.Steps.Count);
            Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
            Assert.IsTrue(_viewModel.Steps.First().IsActive);
            Assert.IsFalse(_viewModel.Steps.Skip(1).Any(s => s.IsActive));
        }

        [Test]
        public void Constructor_ShouldLoadAvailableRepositories()
        {
            // Assert
            Assert.IsTrue(_viewModel.AvailableRepositories.Count > 0);
            Assert.IsTrue(_viewModel.AvailableRepositories.Any(r => r.Contains("离线仓库")));
            Assert.IsTrue(_viewModel.AvailableRepositories.Any(r => r.Contains("在线仓库")));
        }

        [Test]
        public void Constructor_ShouldLoadAvailableMedia()
        {
            // Assert
            Assert.IsTrue(_viewModel.AvailableMedia.Count > 0);
            Assert.AreEqual("E:", _viewModel.AvailableMedia.First().DriveLetter);
        }

        [Test]
        public void CurrentStep_WhenChanged_ShouldUpdateStepStates()
        {
            // Act
            _viewModel.CurrentStep = WizardStep.SelectFiles;

            // Assert
            Assert.IsFalse(_viewModel.Steps[(int)WizardStep.SelectDirection].IsActive);
            Assert.IsTrue(_viewModel.Steps[(int)WizardStep.SelectFiles].IsActive);
            Assert.IsTrue(_viewModel.Steps[(int)WizardStep.SelectDirection].IsCompleted);
        }

        [Test]
        public void CanGoNext_ShouldBeTrueInitially()
        {
            // Assert
            Assert.IsTrue(_viewModel.CanGoNext);
        }

        [Test]
        public void CanGoPrevious_ShouldBeFalseInitially()
        {
            // Assert
            Assert.IsFalse(_viewModel.CanGoPrevious);
        }

        [Test]
        public void CanFinish_ShouldBeFalseInitially()
        {
            // Assert
            Assert.IsFalse(_viewModel.CanFinish);
        }

        [Test]
        public void IsProcessing_WhenTrue_ShouldDisableNavigation()
        {
            // Act
            _viewModel.IsProcessing = true;

            // Assert
            Assert.IsFalse(_viewModel.CanGoNext);
            Assert.IsFalse(_viewModel.CanGoPrevious);
            Assert.IsFalse(_viewModel.CanFinish);
        }

        [Test]
        public void SelectedMedia_WhenChanged_ShouldUpdateSyncOperation()
        {
            // Arrange
            var media = new MediaInfo { DriveLetter = "F:", Path = @"F:\" };

            // Act
            _viewModel.SelectedMedia = media;

            // Assert
            Assert.AreEqual(media, _viewModel.SyncOperation.SelectedMedia);
        }

        [Test]
        public async Task NextCommand_WithValidDirectionSelection_ShouldAdvanceStep()
        {
            // Arrange
            _viewModel.SelectedSourceRepository = "离线仓库: C:\\OfflineRepo";
            _viewModel.SelectedTargetRepository = "在线仓库: C:\\OnlineRepo";

            // Act
            await ((AsyncRelayCommand)_viewModel.NextCommand).ExecuteAsync(null);

            // Assert
            Assert.AreEqual(WizardStep.SelectFiles, _viewModel.CurrentStep);
            Assert.AreEqual(SyncDirection.OfflineToOnline, _viewModel.SyncOperation.Direction);
        }

        [Test]
        public async Task NextCommand_WithInvalidDirectionSelection_ShouldNotAdvanceStep()
        {
            // Arrange - No repositories selected

            // Act
            await ((AsyncRelayCommand)_viewModel.NextCommand).ExecuteAsync(null);

            // Assert
            Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
            Assert.IsTrue(_viewModel.StatusMessage.Contains("请选择"));
        }

        [Test]
        public void PreviousCommand_FromSecondStep_ShouldGoBackToFirstStep()
        {
            // Arrange
            _viewModel.CurrentStep = WizardStep.SelectFiles;

            // Act
            ((RelayCommand)_viewModel.PreviousCommand).Execute(null);

            // Assert
            Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
        }

        [Test]
        public async Task RefreshMediaCommand_ShouldReloadAvailableMedia()
        {
            // Arrange
            var newMedia = new List<MediaInfo>
            {
                new MediaInfo { DriveLetter = "F:", Path = @"F:\", IsWritable = true }
            };
            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ReturnsAsync(newMedia);

            // Act
            await ((AsyncRelayCommand)_viewModel.RefreshMediaCommand).ExecuteAsync(null);

            // Assert
            _mockMediaManager.Verify(x => x.GetAvailableMediaAsync(), Times.AtLeast(2));
        }

        [Test]
        public async Task RefreshSyncFilesCommand_WithSelectedMedia_ShouldLoadSyncFiles()
        {
            // Arrange
            var media = new MediaInfo { DriveLetter = "E:", Path = @"E:\" };
            var syncFiles = new List<SyncFileInfo>
            {
                new SyncFileInfo { FileName = "test.patch", FileType = SyncFileType.Patch, IsValid = true }
            };

            _viewModel.SelectedMedia = media;
            _mockMediaManager.Setup(x => x.GetSyncFilesFromMediaAsync(media.Path))
                .ReturnsAsync(syncFiles);

            // Act
            await ((AsyncRelayCommand)_viewModel.RefreshSyncFilesCommand).ExecuteAsync(null);

            // Assert
            _mockMediaManager.Verify(x => x.GetSyncFilesFromMediaAsync(media.Path), Times.AtLeastOnce);
        }

        [Test]
        public void ResetWizard_ShouldResetAllProperties()
        {
            // Arrange
            _viewModel.CurrentStep = WizardStep.Complete;
            _viewModel.SelectedSourceRepository = "test";
            _viewModel.IsProcessing = true;

            // Act
            ((RelayCommand)_viewModel.CancelCommand).Execute(null);

            // Assert
            Assert.AreEqual(WizardStep.SelectDirection, _viewModel.CurrentStep);
            Assert.AreEqual(string.Empty, _viewModel.SelectedSourceRepository);
            Assert.IsFalse(_viewModel.IsProcessing);
        }

        [Test]
        public async Task ExecuteOfflineToOnlineSyncAsync_WithValidOperation_ShouldCompleteSuccessfully()
        {
            // Arrange
            _viewModel.SyncOperation.Direction = SyncDirection.OfflineToOnline;
            _viewModel.SyncOperation.SourceRepository = @"C:\OfflineRepo";
            _viewModel.SyncOperation.TargetRepository = @"C:\OnlineRepo";
            _viewModel.SyncOperation.SelectedMedia = new MediaInfo { Path = @"E:\" };

            var generateResult = new SyncResult { IsSuccess = true, GeneratedFilePath = @"E:\sync.bundle" };
            var applyResult = new SyncResult { IsSuccess = true };

            _mockSyncService.Setup(x => x.GenerateOfflineToOnlineSyncAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(generateResult);
            _mockSyncService.Setup(x => x.ApplyOfflineToOnlineSyncAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(applyResult);
            _mockSyncService.Setup(x => x.PushChangesToGitLabAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            _viewModel.CurrentStep = WizardStep.Execute;
            await Task.Delay(100); // Allow async execution to complete

            // Assert
            _mockSyncService.Verify(x => x.GenerateOfflineToOnlineSyncAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            _mockSyncService.Verify(x => x.ApplyOfflineToOnlineSyncAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            _mockSyncService.Verify(x => x.PushChangesToGitLabAsync(It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task ExecuteOnlineToOfflineSyncAsync_WithValidOperation_ShouldCompleteSuccessfully()
        {
            // Arrange
            _viewModel.SyncOperation.Direction = SyncDirection.OnlineToOffline;
            _viewModel.SyncOperation.SourceRepository = @"C:\OnlineRepo";
            _viewModel.SyncOperation.TargetRepository = @"C:\OfflineRepo";
            _viewModel.SyncOperation.SelectedMedia = new MediaInfo { Path = @"E:\" };

            var generateResult = new SyncResult { IsSuccess = true, GeneratedFilePath = @"E:\sync.bundle" };
            var applyResult = new SyncResult { IsSuccess = true };

            _mockSyncService.Setup(x => x.PullChangesFromGitLabAsync(It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockSyncService.Setup(x => x.GenerateOnlineToOfflineSyncAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(generateResult);
            _mockSyncService.Setup(x => x.ApplyOnlineToOfflineSyncAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(applyResult);

            // Act
            _viewModel.CurrentStep = WizardStep.Execute;
            await Task.Delay(100); // Allow async execution to complete

            // Assert
            _mockSyncService.Verify(x => x.PullChangesFromGitLabAsync(It.IsAny<string>()), Times.Once);
            _mockSyncService.Verify(x => x.GenerateOnlineToOfflineSyncAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
            _mockSyncService.Verify(x => x.ApplyOnlineToOfflineSyncAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        }

        [Test]
        public void ValidateDirectionSelection_WithValidSelection_ShouldReturnTrue()
        {
            // Arrange
            _viewModel.SelectedSourceRepository = "离线仓库: C:\\OfflineRepo";
            _viewModel.SelectedTargetRepository = "在线仓库: C:\\OnlineRepo";

            // Act
            var result = _viewModel.GetType()
                .GetMethod("ValidateDirectionSelection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(_viewModel, null);

            // Assert
            Assert.IsTrue((bool)result);
            Assert.AreEqual(SyncDirection.OfflineToOnline, _viewModel.SyncOperation.Direction);
        }

        [Test]
        public void ValidateDirectionSelection_WithInvalidSelection_ShouldReturnFalse()
        {
            // Arrange - Same repository for source and target
            _viewModel.SelectedSourceRepository = "离线仓库: C:\\OfflineRepo";
            _viewModel.SelectedTargetRepository = "离线仓库: C:\\OfflineRepo";

            // Act
            var result = _viewModel.GetType()
                .GetMethod("ValidateDirectionSelection", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.Invoke(_viewModel, null);

            // Assert
            Assert.IsFalse((bool)result);
            Assert.IsTrue(_viewModel.StatusMessage.Contains("无效"));
        }

        [Test]
        public async Task ValidateFileSelectionAsync_WithoutSelectedMedia_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.SelectedMedia = null;

            // Act
            var method = _viewModel.GetType()
                .GetMethod("ValidateFileSelectionAsync", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var result = await (Task<bool>)method.Invoke(_viewModel, null);

            // Assert
            Assert.IsFalse(result);
            Assert.IsTrue(_viewModel.StatusMessage.Contains("请选择可移动介质"));
        }

        [Test]
        public void UpdateStepStates_ShouldSetCorrectStates()
        {
            // Arrange
            _viewModel.CurrentStep = WizardStep.Preview;

            // Act
            var method = _viewModel.GetType()
                .GetMethod("UpdateStepStates", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(_viewModel, null);

            // Assert
            Assert.IsTrue(_viewModel.Steps[(int)WizardStep.Preview].IsActive);
            Assert.IsTrue(_viewModel.Steps[(int)WizardStep.SelectDirection].IsCompleted);
            Assert.IsTrue(_viewModel.Steps[(int)WizardStep.SelectFiles].IsCompleted);
            Assert.IsFalse(_viewModel.Steps[(int)WizardStep.Execute].IsCompleted);
            Assert.IsTrue(_viewModel.CanGoPrevious);
            Assert.IsTrue(_viewModel.CanGoNext);
            Assert.IsFalse(_viewModel.CanFinish);
        }

        [Test]
        public void UpdateStepStates_AtCompleteStep_ShouldEnableFinish()
        {
            // Arrange
            _viewModel.CurrentStep = WizardStep.Complete;

            // Act
            var method = _viewModel.GetType()
                .GetMethod("UpdateStepStates", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            method.Invoke(_viewModel, null);

            // Assert
            Assert.IsTrue(_viewModel.CanFinish);
            Assert.IsFalse(_viewModel.CanGoNext);
        }
    }
}
