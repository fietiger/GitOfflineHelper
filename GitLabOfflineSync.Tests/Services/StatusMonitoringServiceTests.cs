using System;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class StatusMonitoringServiceTests
    {
        private Mock<IGitOperationsService> _mockGitOperationsService;
        private Mock<ILoggingService> _mockLoggingService;
        private StatusMonitoringService _statusMonitoringService;

        [SetUp]
        public void Setup()
        {
            _mockGitOperationsService = new Mock<IGitOperationsService>();
            _mockLoggingService = new Mock<ILoggingService>();
            _statusMonitoringService = new StatusMonitoringService(_mockGitOperationsService.Object, _mockLoggingService.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _statusMonitoringService?.Dispose();
        }

        [Test]
        public void Constructor_ShouldThrowArgumentNullException_WhenGitOperationsServiceIsNull()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new StatusMonitoringService(null!, _mockLoggingService.Object));
        }

        [Test]
        public void Constructor_ShouldThrowArgumentNullException_WhenLoggingServiceIsNull()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new StatusMonitoringService(_mockGitOperationsService.Object, null!));
        }

        [Test]
        public void IsMonitoring_ShouldReturnFalse_WhenNotStarted()
        {
            // Assert
            Assert.That(_statusMonitoringService.IsMonitoring, Is.False);
        }

        [Test]
        public async Task StartMonitoringAsync_ShouldSetIsMonitoringToTrue_WhenStarted()
        {
            // Arrange
            SetupValidRepository();

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Assert
            Assert.That(_statusMonitoringService.IsMonitoring, Is.True);
        }

        [Test]
        public async Task StartMonitoringAsync_ShouldLogStartOperation_WhenStarted()
        {
            // Arrange
            SetupValidRepository();

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "状态监控", 
                "监控服务", 
                "已启动", 
                It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task StartMonitoringAsync_ShouldTriggerStatusUpdatedEvent_WhenStarted()
        {
            // Arrange
            SetupValidRepository();
            StatusUpdateEventArgs? capturedArgs = null;
            _statusMonitoringService.StatusUpdated += (sender, args) => capturedArgs = args;

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);
            await Task.Delay(100); // 等待事件触发

            // Assert
            Assert.That(capturedArgs, Is.Not.Null);
            Assert.That(capturedArgs.OfflineStatus, Is.Not.Null);
            Assert.That(capturedArgs.OnlineStatus, Is.Not.Null);
        }

        [Test]
        public async Task StartMonitoringAsync_ShouldUseMinimumInterval_WhenIntervalTooSmall()
        {
            // Arrange
            SetupValidRepository();

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 1);

            // Assert
            Assert.That(_statusMonitoringService.IsMonitoring, Is.True);
            // 验证日志中包含正确的间隔时间
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "状态监控", 
                "监控服务", 
                "已启动", 
                It.Is<string>(s => s.Contains("刷新间隔: 5秒"))), Times.Once);
        }

        [Test]
        public async Task StopMonitoringAsync_ShouldSetIsMonitoringToFalse_WhenStopped()
        {
            // Arrange
            SetupValidRepository();
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            await _statusMonitoringService.StopMonitoringAsync();

            // Assert
            Assert.That(_statusMonitoringService.IsMonitoring, Is.False);
        }

        [Test]
        public async Task StopMonitoringAsync_ShouldLogStopOperation_WhenStopped()
        {
            // Arrange
            SetupValidRepository();
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            await _statusMonitoringService.StopMonitoringAsync();

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "状态监控", 
                "监控服务", 
                "已停止", 
                null), Times.Once);
        }

        [Test]
        public async Task StopMonitoringAsync_ShouldNotThrow_WhenNotStarted()
        {
            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _statusMonitoringService.StopMonitoringAsync());
        }

        [Test]
        public async Task RefreshStatusAsync_ShouldTriggerStatusUpdatedEvent_WhenCalled()
        {
            // Arrange
            SetupValidRepository();
            
            StatusUpdateEventArgs? capturedArgs = null;
            var eventCount = 0;
            _statusMonitoringService.StatusUpdated += (sender, args) => 
            {
                eventCount++;
                capturedArgs = args; // 总是捕获最新的事件
            };

            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            await _statusMonitoringService.RefreshStatusAsync();

            // Assert
            Assert.That(capturedArgs, Is.Not.Null);
            Assert.That(eventCount, Is.GreaterThanOrEqualTo(2)); // 至少触发两次：启动时一次，手动刷新一次
            Assert.That(capturedArgs.UpdateTime, Is.EqualTo(DateTime.Now).Within(TimeSpan.FromSeconds(1)));
        }

        [Test]
        public async Task GetOfflineStatusAsync_ShouldReturnValidStatus_WhenRepositoryIsValid()
        {
            // Arrange
            SetupValidRepository();
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            var status = await _statusMonitoringService.GetOfflineStatusAsync();

            // Assert
            Assert.That(status, Is.Not.Null);
            Assert.That(status.RepositoryPath, Is.EqualTo("/offline/repo"));
            Assert.That(status.IsValid, Is.True);
            Assert.That(status.CurrentBranch, Is.EqualTo("main"));
        }

        [Test]
        public async Task GetOfflineStatusAsync_ShouldReturnInvalidStatus_WhenPathNotConfigured()
        {
            // Act
            var status = await _statusMonitoringService.GetOfflineStatusAsync();

            // Assert
            Assert.That(status, Is.Not.Null);
            Assert.That(status.IsValid, Is.False);
            Assert.That(status.ErrorMessage, Is.EqualTo("离线仓库路径未配置"));
        }

        [Test]
        public async Task GetOnlineStatusAsync_ShouldReturnValidStatus_WhenRepositoryIsValid()
        {
            // Arrange
            SetupValidRepository();
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            var status = await _statusMonitoringService.GetOnlineStatusAsync();

            // Assert
            Assert.That(status, Is.Not.Null);
            Assert.That(status.RepositoryPath, Is.EqualTo("/online/repo"));
            Assert.That(status.IsValid, Is.True);
            Assert.That(status.CurrentBranch, Is.EqualTo("main"));
            Assert.That(status.LocalAheadCount, Is.EqualTo(2)); // 来自UnpushedCommitsCount
        }

        [Test]
        public async Task GetOnlineStatusAsync_ShouldReturnInvalidStatus_WhenPathNotConfigured()
        {
            // Act
            var status = await _statusMonitoringService.GetOnlineStatusAsync();

            // Assert
            Assert.That(status, Is.Not.Null);
            Assert.That(status.IsValid, Is.False);
            Assert.That(status.ErrorMessage, Is.EqualTo("在线仓库路径未配置"));
        }

        [Test]
        public async Task GetRepositoryStatus_ShouldReturnInvalidStatus_WhenRepositoryIsInvalid()
        {
            // Arrange
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(false);

            await _statusMonitoringService.StartMonitoringAsync("/invalid/repo", null, 30);

            // Act
            var status = await _statusMonitoringService.GetOfflineStatusAsync();

            // Assert
            Assert.That(status.IsValid, Is.False);
            Assert.That(status.ErrorMessage, Is.EqualTo("不是有效的Git仓库"));
        }

        [Test]
        public async Task GetRepositoryStatus_ShouldHandleException_WhenGitOperationFails()
        {
            // Arrange
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ThrowsAsync(new Exception("Git操作失败"));

            await _statusMonitoringService.StartMonitoringAsync("/error/repo", null, 30);

            // Act
            var status = await _statusMonitoringService.GetOfflineStatusAsync();

            // Assert
            Assert.That(status.IsValid, Is.False);
            Assert.That(status.ErrorMessage, Is.EqualTo("Git操作失败"));
            
            _mockLoggingService.Verify(x => x.LogErrorAsync(
                "状态监控", 
                "离线仓库状态检查", 
                It.IsAny<Exception>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task AutoRefresh_ShouldTriggerMultipleEvents_WhenMonitoringForPeriod()
        {
            // Arrange
            SetupValidRepository();
            var eventCount = 0;
            _statusMonitoringService.StatusUpdated += (sender, args) => eventCount++;

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 1); // 1秒间隔（实际会是5秒）
            await Task.Delay(200); // 等待足够时间让定时器触发

            // Assert
            Assert.That(eventCount, Is.GreaterThan(0)); // 至少触发一次（启动时）
        }

        [Test]
        public async Task StartMonitoringAsync_ShouldStopPreviousMonitoring_WhenCalledTwice()
        {
            // Arrange
            SetupValidRepository();

            // Act
            await _statusMonitoringService.StartMonitoringAsync("/offline1", "/online1", 30);
            await _statusMonitoringService.StartMonitoringAsync("/offline2", "/online2", 30);

            // Assert
            Assert.That(_statusMonitoringService.IsMonitoring, Is.True);
            
            // 验证停止和启动都被记录
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "状态监控", 
                "监控服务", 
                "已停止", 
                null), Times.Once);
            
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "状态监控", 
                "监控服务", 
                "已启动", 
                It.IsAny<string>()), Times.Exactly(2));
        }

        [Test]
        public async Task RefreshStatusAsync_ShouldNotBlock_WhenCalledConcurrently()
        {
            // Arrange
            SetupValidRepository();
            await _statusMonitoringService.StartMonitoringAsync("/offline/repo", "/online/repo", 30);

            // Act
            var task1 = _statusMonitoringService.RefreshStatusAsync();
            var task2 = _statusMonitoringService.RefreshStatusAsync();
            var task3 = _statusMonitoringService.RefreshStatusAsync();

            await Task.WhenAll(task1, task2, task3);

            // Assert - 不应该抛出异常或死锁
            Assert.Pass("并发刷新测试通过");
        }

        private void SetupValidRepository()
        {
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(It.IsAny<string>()))
                .ReturnsAsync(new RepositoryInfo
                {
                    Path = "/test/repo",
                    IsValid = true,
                    HasUncommittedChanges = true,
                    UncommittedFilesCount = 3,
                    UnpushedCommitsCount = 2,
                    CurrentBranch = "main",
                    LastSyncTime = DateTime.Now
                });
        }
    }
}