using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.ViewModels
{
    [TestFixture]
    [Apartment(System.Threading.ApartmentState.STA)]
    public class MainViewModelTests
    {
        private Mock<IConfigurationManager> _mockConfigurationManager;
        private Mock<IGitOperationsService> _mockGitOperationsService;
        private Mock<IRemovableMediaManager> _mockRemovableMediaManager;
        private Mock<ISynchronizationService> _mockSynchronizationService;
        private Mock<ILoggingService> _mockLoggingService;
        private Mock<IStatusMonitoringService> _mockStatusMonitoringService;
        private MainViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            // 初始化WPF应用程序上下文（如果尚未初始化）
            if (Application.Current == null)
            {
                new Application();
            }

            _mockConfigurationManager = new Mock<IConfigurationManager>();
            _mockGitOperationsService = new Mock<IGitOperationsService>();
            _mockRemovableMediaManager = new Mock<IRemovableMediaManager>();
            _mockSynchronizationService = new Mock<ISynchronizationService>();
            _mockLoggingService = new Mock<ILoggingService>();
            _mockStatusMonitoringService = new Mock<IStatusMonitoringService>();

            // 设置默认的mock行为
            _mockConfigurationManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration());
            
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(It.IsAny<string>()))
                .ReturnsAsync(new RepositoryInfo());
            
            _mockRemovableMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ReturnsAsync(new List<MediaInfo>());

            _viewModel = new MainViewModel(
                _mockConfigurationManager.Object,
                _mockGitOperationsService.Object,
                _mockRemovableMediaManager.Object,
                _mockSynchronizationService.Object,
                _mockLoggingService.Object,
                _mockStatusMonitoringService.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel = null;
        }

        [Test]
        public void Constructor_ShouldInitializeWithDefaultValues()
        {
            // Assert
            Assert.That(_viewModel.Title, Is.EqualTo("GitLab 离在线环境同步管理"));
            Assert.That(_viewModel.IsOfflineEnvironment, Is.True);
            Assert.That(_viewModel.IsOnlineEnvironment, Is.False);
            Assert.That(_viewModel.StatusMessage, Is.EqualTo("就绪"));
            Assert.That(_viewModel.IsOperationInProgress, Is.False);
            Assert.That(_viewModel.ProgressValue, Is.EqualTo(0));
            Assert.That(_viewModel.AvailableMedia, Is.Not.Null);
            Assert.That(_viewModel.DetectedMediaCount, Is.EqualTo(0));
        }

        [Test]
        public void EnvironmentSelection_WhenOfflineSelected_ShouldUpdateOnlineToFalse()
        {
            // Arrange
            _viewModel.IsOnlineEnvironment = true;

            // Act
            _viewModel.IsOfflineEnvironment = true;

            // Assert
            Assert.That(_viewModel.IsOfflineEnvironment, Is.True);
            Assert.That(_viewModel.IsOnlineEnvironment, Is.False);
        }

        [Test]
        public void EnvironmentSelection_WhenOnlineSelected_ShouldUpdateOfflineToFalse()
        {
            // Arrange
            _viewModel.IsOfflineEnvironment = true;

            // Act
            _viewModel.IsOnlineEnvironment = true;

            // Assert
            Assert.That(_viewModel.IsOnlineEnvironment, Is.True);
            Assert.That(_viewModel.IsOfflineEnvironment, Is.False);
        }

        [Test]
        public async Task ShowConfigurationCommand_ShouldLogOperation()
        {
            // Act
            await _viewModel.ShowConfigurationCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "UI操作", 
                "配置窗口", 
                "打开配置管理窗口",
                null), 
                Times.Once);
        }

        [Test]
        public async Task ShowLogViewerCommand_ShouldLogOperation()
        {
            // Act
            await _viewModel.ShowLogViewerCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "UI操作", 
                "日志查看器", 
                "打开日志查看窗口",
                null), 
                Times.Once);
        }

        [Test]
        public async Task RefreshStatusCommand_ShouldUpdateRepositoryStatus()
        {
            // Arrange
            var config = new AppConfiguration
            {
                OfflineRepositoryPath = @"C:\TestRepo",
                OnlineRepositoryPath = @"C:\OnlineRepo"
            };
            var repoInfo = new RepositoryInfo
            {
                Path = @"C:\TestRepo",
                IsValid = true,
                HasUncommittedChanges = true,
                UncommittedFilesCount = 3,
                UnpushedCommitsCount = 2,
                CurrentBranch = "main"
            };

            _mockConfigurationManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(config);
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(It.IsAny<string>()))
                .ReturnsAsync(repoInfo);

            // Act
            await _viewModel.RefreshStatusCommand.ExecuteAsync(null);

            // Assert
            Assert.That(_viewModel.CurrentRepositoryPath, Is.EqualTo(@"C:\TestRepo"));
            Assert.That(_viewModel.RepositoryStatusText, Is.EqualTo("有未提交变更"));
            Assert.That(_viewModel.CurrentBranch, Is.EqualTo("main"));
            Assert.That(_viewModel.UncommittedChangesText, Is.EqualTo("3 个文件"));
            Assert.That(_viewModel.UnpushedCommitsText, Is.EqualTo("2 个提交"));
        }

        [Test]
        public async Task RefreshStatusCommand_WithInvalidRepository_ShouldShowInvalidStatus()
        {
            // Arrange
            var config = new AppConfiguration
            {
                OfflineRepositoryPath = @"C:\InvalidRepo"
            };

            _mockConfigurationManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(config);
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            await _viewModel.RefreshStatusCommand.ExecuteAsync(null);

            // Assert
            Assert.That(_viewModel.CurrentRepositoryPath, Is.EqualTo(@"C:\InvalidRepo"));
            Assert.That(_viewModel.RepositoryStatusText, Is.EqualTo("无效仓库"));
            Assert.That(_viewModel.RepositoryStatusColor, Is.EqualTo(Brushes.Red));
        }

        [Test]
        public async Task RefreshMediaCommand_ShouldUpdateMediaList()
        {
            // Arrange
            var mediaList = new List<MediaInfo>
            {
                new MediaInfo
                {
                    DriveLetter = "E:",
                    Path = @"E:\",
                    TotalSpace = 8000000000,
                    FreeSpace = 4000000000,
                    IsWritable = true
                },
                new MediaInfo
                {
                    DriveLetter = "F:",
                    Path = @"F:\",
                    TotalSpace = 16000000000,
                    FreeSpace = 8000000000,
                    IsWritable = false
                }
            };

            _mockRemovableMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ReturnsAsync(mediaList);

            // Act
            await _viewModel.RefreshMediaCommand.ExecuteAsync(null);

            // Assert
            Assert.That(_viewModel.DetectedMediaCount, Is.EqualTo(2));
            Assert.That(_viewModel.AvailableMedia.Count, Is.EqualTo(2));
            Assert.That(_viewModel.AvailableMedia.First().DriveLetter, Is.EqualTo("E:"));
            Assert.That(_viewModel.AvailableMedia.First().IsWritable, Is.True);
            Assert.That(_viewModel.AvailableMedia.Last().DriveLetter, Is.EqualTo("F:"));
            Assert.That(_viewModel.AvailableMedia.Last().IsWritable, Is.False);
        }

        [Test]
        public async Task StartOfflineToOnlineSyncCommand_ShouldLogOperation()
        {
            // Act
            await _viewModel.StartOfflineToOnlineSyncCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "同步操作", 
                "离线到在线", 
                "开始同步流程",
                null), 
                Times.Once);
        }

        [Test]
        public async Task StartOnlineToOfflineSyncCommand_ShouldLogOperation()
        {
            // Act
            await _viewModel.StartOnlineToOfflineSyncCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "同步操作", 
                "在线到离线", 
                "开始同步流程",
                null), 
                Times.Once);
        }

        [Test]
        public void MediaInfoViewModel_ShouldFormatFreeSpaceCorrectly()
        {
            // Arrange
            var mediaInfo1 = new MediaInfo { FreeSpace = 1024, IsWritable = true };
            var mediaInfo2 = new MediaInfo { FreeSpace = 1048576, IsWritable = true };
            var mediaInfo3 = new MediaInfo { FreeSpace = 1073741824, IsWritable = false };

            // Act
            var viewModel1 = new MediaInfoViewModel(mediaInfo1);
            var viewModel2 = new MediaInfoViewModel(mediaInfo2);
            var viewModel3 = new MediaInfoViewModel(mediaInfo3);

            // Assert
            Assert.That(viewModel1.FormattedFreeSpace, Is.EqualTo("1.0 KB"));
            Assert.That(viewModel2.FormattedFreeSpace, Is.EqualTo("1.0 MB"));
            Assert.That(viewModel3.FormattedFreeSpace, Is.EqualTo("1.0 GB"));
            Assert.That(viewModel1.StatusColor, Is.EqualTo(Brushes.Green));
            Assert.That(viewModel3.StatusColor, Is.EqualTo(Brushes.Red));
            Assert.That(viewModel1.StatusText, Is.EqualTo("可写"));
            Assert.That(viewModel3.StatusText, Is.EqualTo("只读"));
        }

        [Test]
        public void MediaInserted_ShouldSubscribeToEvent()
        {
            // Assert - 验证事件订阅
            _mockRemovableMediaManager.VerifyAdd(x => x.MediaInserted += It.IsAny<EventHandler<MediaEventArgs>>(), Times.Once);
        }

        [Test]
        public void MediaRemoved_ShouldSubscribeToEvent()
        {
            // Assert - 验证事件订阅
            _mockRemovableMediaManager.VerifyAdd(x => x.MediaRemoved += It.IsAny<EventHandler<MediaEventArgs>>(), Times.Once);
        }

        [Test]
        public async Task RefreshStatusCommand_WithException_ShouldLogError()
        {
            // Arrange
            var exception = new Exception("Test exception");
            _mockConfigurationManager.Setup(x => x.LoadConfigurationAsync())
                .ThrowsAsync(exception);

            // Act
            await _viewModel.RefreshStatusCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogErrorAsync(
                "状态刷新", 
                "仓库状态", 
                exception), 
                Times.Once);
            Assert.That(_viewModel.RepositoryStatusText, Is.EqualTo("状态获取失败"));
            Assert.That(_viewModel.RepositoryStatusColor, Is.EqualTo(Brushes.Red));
        }

        [Test]
        public async Task RefreshMediaCommand_WithException_ShouldLogError()
        {
            // Arrange
            var exception = new Exception("Media access failed");
            _mockRemovableMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ThrowsAsync(exception);

            // Act
            await _viewModel.RefreshMediaCommand.ExecuteAsync(null);

            // Assert
            _mockLoggingService.Verify(x => x.LogErrorAsync(
                "介质管理", 
                "获取介质列表", 
                exception), 
                Times.Once);
        }
    }
}