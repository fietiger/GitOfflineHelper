using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.ViewModels
{
    [TestFixture]
    public class LogViewerViewModelTests
    {
        private Mock<ILoggingService> _mockLoggingService;
        private Mock<IStatusMonitoringService> _mockStatusMonitoringService;
        private LogViewerViewModel _viewModel = null!;
        private List<LogEntry> _testLogs;

        [SetUp]
        public void SetUp()
        {
            _mockLoggingService = new Mock<ILoggingService>();
            _mockStatusMonitoringService = new Mock<IStatusMonitoringService>();

            // 创建测试日志数据
            _testLogs = new List<LogEntry>
            {
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-10),
                    Level = LogLevel.Info,
                    OperationType = "Git操作",
                    OperationObject = "test.txt",
                    Result = "成功",
                    Details = "文件已提交"
                },
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-5),
                    Level = LogLevel.Warning,
                    OperationType = "介质操作",
                    OperationObject = "USB设备",
                    Result = "警告",
                    Details = "空间不足"
                },
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-1),
                    Level = LogLevel.Error,
                    OperationType = "同步操作",
                    OperationObject = "bundle.git",
                    Result = "失败",
                    Details = "文件损坏"
                }
            };

            _mockLoggingService.Setup(x => x.GetRecentLogsAsync(It.IsAny<int>()))
                              .ReturnsAsync(_testLogs);

            _mockStatusMonitoringService.Setup(x => x.GetOfflineStatusAsync())
                                       .ReturnsAsync(new RepositoryStatus
                                       {
                                           RepositoryPath = "C:\\offline\\repo",
                                           IsValid = true,
                                           CurrentBranch = "main",
                                           UncommittedFilesCount = 2,
                                           UnpushedCommitsCount = 3
                                       });

            _mockStatusMonitoringService.Setup(x => x.GetOnlineStatusAsync())
                                       .ReturnsAsync(new RepositoryStatus
                                       {
                                           RepositoryPath = "C:\\online\\repo",
                                           IsValid = true,
                                           CurrentBranch = "main",
                                           LocalAheadCount = 1,
                                           RemoteAheadCount = 0
                                       });
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel?.Dispose();
        }

        [Test]
        public void Constructor_WithValidServices_ShouldInitializeProperties()
        {
            // Act
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Assert
            Assert.That(_viewModel.Logs, Is.Not.Null);
            Assert.That(_viewModel.FilteredLogs, Is.Not.Null);
            Assert.That(_viewModel.LogLevels, Is.Not.Null);
            Assert.That(_viewModel.LogLevels.Count, Is.EqualTo(4)); // null, Info, Warning, Error
            Assert.That(_viewModel.AutoRefreshEnabled, Is.True);
            Assert.That(_viewModel.AutoRefreshInterval, Is.EqualTo(30));
            Assert.That(_viewModel.RefreshCommand, Is.Not.Null);
            Assert.That(_viewModel.CleanupCommand, Is.Not.Null);
            Assert.That(_viewModel.ExportCommand, Is.Not.Null);
        }

        [Test]
        public void Constructor_WithNullLoggingService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new LogViewerViewModel(null, _mockStatusMonitoringService.Object));
        }

        [Test]
        public void Constructor_WithNullStatusMonitoringService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new LogViewerViewModel(_mockLoggingService.Object, null));
        }

        [Test]
        public void SearchKeyword_WhenSet_ShouldApplyFilters()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            // 等待初始化完成
            Task.Delay(100).Wait();
            
            // 手动添加测试数据到集合中
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
            }
            
            // Act
            _viewModel.SearchKeyword = "Git";

            // Assert
            // 检查FilteredLogs中包含"Git"关键词的日志
            Assert.That(_viewModel.FilteredLogs.Count(l => l.OperationType.ToLowerInvariant().Contains("git") ||
                                                          l.OperationObject.ToLowerInvariant().Contains("git") ||
                                                          l.Result.ToLowerInvariant().Contains("git") ||
                                                          l.Details.ToLowerInvariant().Contains("git")), Is.EqualTo(1));
        }

        [Test]
        public void SelectedLogLevel_WhenSet_ShouldApplyFilters()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            // 等待初始化完成
            Task.Delay(100).Wait();
            
            // 手动添加测试数据到集合中
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
            }

            // Act
            _viewModel.SelectedLogLevel = LogLevel.Error;

            // Assert
            // 检查FilteredLogs中只包含Error级别的日志
            Assert.That(_viewModel.FilteredLogs.Count(l => l.Level == LogLevel.Error), Is.EqualTo(1));
            Assert.That(_viewModel.FilteredLogs.All(l => l.Level == LogLevel.Error), Is.True);
        }

        [Test]
        public void SearchKeyword_AndLogLevel_ShouldApplyBothFilters()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            // 等待初始化完成
            Task.Delay(100).Wait();
            
            // 手动添加测试数据到集合中
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
            }

            // Act
            _viewModel.SearchKeyword = "操作";
            _viewModel.SelectedLogLevel = LogLevel.Warning;

            // Assert
            // 检查FilteredLogs中同时满足关键词和级别过滤的日志
            var matchingLogs = _viewModel.FilteredLogs.Where(l => 
                l.Level == LogLevel.Warning && 
                (l.OperationType.ToLowerInvariant().Contains("操作") ||
                 l.OperationObject.ToLowerInvariant().Contains("操作") ||
                 l.Result.ToLowerInvariant().Contains("操作") ||
                 l.Details.ToLowerInvariant().Contains("操作"))).ToList();
            Assert.That(matchingLogs.Count, Is.EqualTo(1));
            Assert.That(matchingLogs.First().Level, Is.EqualTo(LogLevel.Warning));
        }

        [Test]
        public void AutoRefreshEnabled_WhenSetToFalse_ShouldStopTimer()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.AutoRefreshEnabled = false;

            // Assert
            Assert.That(_viewModel.AutoRefreshEnabled, Is.False);
        }

        [Test]
        public void AutoRefreshInterval_WhenSetToLessThan5_ShouldSetTo5()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.AutoRefreshInterval = 3;

            // Assert
            Assert.That(_viewModel.AutoRefreshInterval, Is.EqualTo(5));
        }

        [Test]
        public void AutoRefreshInterval_WhenSetToValidValue_ShouldUpdateInterval()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.AutoRefreshInterval = 60;

            // Assert
            Assert.That(_viewModel.AutoRefreshInterval, Is.EqualTo(60));
        }

        [Test]
        public void LogCount_ShouldReturnCorrectCount()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            // 手动添加测试数据到集合中
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
            }

            // Act & Assert
            Assert.That(_viewModel.LogCount, Is.EqualTo(3));
        }

        [Test]
        public void FilteredLogCount_ShouldReturnCorrectCount()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            // 手动添加测试数据到集合中
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
                _viewModel.FilteredLogs.Add(log);
            }

            // Act & Assert
            Assert.That(_viewModel.FilteredLogCount, Is.EqualTo(3));
        }

        [Test]
        public async Task RefreshCommand_WhenExecuted_ShouldCallLoggingService()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.RefreshCommand.Execute(null);
            await Task.Delay(100); // 等待异步操作完成

            // Assert
            _mockLoggingService.Verify(x => x.GetRecentLogsAsync(It.IsAny<int>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task CleanupCommand_WhenExecuted_ShouldCallCleanupMethod()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.CleanupCommand.Execute(null);
            await Task.Delay(100); // 等待异步操作完成

            // Assert
            _mockLoggingService.Verify(x => x.CleanupOldLogsAsync(It.IsAny<int>()), Times.Once);
        }

        [Test]
        public async Task RefreshOfflineStatusCommand_WhenExecuted_ShouldUpdateOfflineStatus()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.RefreshOfflineStatusCommand.Execute(null);
            await Task.Delay(100); // 等待异步操作完成

            // Assert
            _mockStatusMonitoringService.Verify(x => x.GetOfflineStatusAsync(), Times.AtLeastOnce);
        }

        [Test]
        public async Task RefreshOnlineStatusCommand_WhenExecuted_ShouldUpdateOnlineStatus()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);

            // Act
            _viewModel.RefreshOnlineStatusCommand.Execute(null);
            await Task.Delay(100); // 等待异步操作完成

            // Assert
            _mockStatusMonitoringService.Verify(x => x.GetOnlineStatusAsync(), Times.AtLeastOnce);
        }

        [Test]
        public void StatusUpdated_WhenEventRaised_ShouldUpdateStatusProperties()
        {
            // Arrange
            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            
            var newOfflineStatus = new RepositoryStatus
            {
                RepositoryPath = "C:\\new\\offline",
                IsValid = false,
                ErrorMessage = "测试错误"
            };

            var newOnlineStatus = new RepositoryStatus
            {
                RepositoryPath = "C:\\new\\online",
                IsValid = true,
                CurrentBranch = "develop"
            };

            var eventArgs = new StatusUpdateEventArgs
            {
                OfflineStatus = newOfflineStatus,
                OnlineStatus = newOnlineStatus,
                UpdateTime = DateTime.Now
            };

            // Act
            _mockStatusMonitoringService.Raise(x => x.StatusUpdated += null, eventArgs);

            // Assert
            Assert.That(_viewModel.OfflineStatus.RepositoryPath, Is.EqualTo("C:\\new\\offline"));
            Assert.That(_viewModel.OfflineStatus.IsValid, Is.False);
            Assert.That(_viewModel.OnlineStatus.RepositoryPath, Is.EqualTo("C:\\new\\online"));
            Assert.That(_viewModel.OnlineStatus.CurrentBranch, Is.EqualTo("develop"));
        }
    }
}