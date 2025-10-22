using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using Moq;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class ErrorRecoveryIntegrationTests
    {
        private Mock<IGitOperationsService> _mockGitService;
        private Mock<IRemovableMediaManager> _mockMediaManager;
        private Mock<IConfigurationManager> _mockConfigManager;
        private Mock<ILoggingService> _mockLoggingService;
        private ErrorRecoveryService _errorRecoveryService;
        private GitErrorRecoveryService _gitErrorRecoveryService;
        private NetworkErrorRecoveryService _networkErrorRecoveryService;

        [SetUp]
        public void SetUp()
        {
            _mockGitService = new Mock<IGitOperationsService>();
            _mockMediaManager = new Mock<IRemovableMediaManager>();
            _mockConfigManager = new Mock<IConfigurationManager>();
            _mockLoggingService = new Mock<ILoggingService>();

            _errorRecoveryService = new ErrorRecoveryService(
                _mockGitService.Object,
                _mockMediaManager.Object,
                _mockConfigManager.Object,
                _mockLoggingService.Object);

            _gitErrorRecoveryService = new GitErrorRecoveryService(
                _mockGitService.Object,
                _mockLoggingService.Object);

            _networkErrorRecoveryService = new NetworkErrorRecoveryService(_mockLoggingService.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _networkErrorRecoveryService?.Dispose();
        }

        [Test]
        public async Task IntegratedErrorRecovery_GitPushFailure_ShouldAttemptRecovery()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var exception = new GitOperationException(ErrorType.PushFailed, "Push failed", repositoryPath);

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(true);
            
            _mockGitService.Setup(x => x.GetRepositoryStatusAsync(repositoryPath))
                          .ReturnsAsync(new RepositoryInfo { HasUncommittedChanges = false });
            
            _mockGitService.Setup(x => x.PullFromRemoteAsync(repositoryPath, "origin", "main"))
                          .ReturnsAsync(true);
            
            _mockGitService.Setup(x => x.PushToRemoteAsync(repositoryPath, "origin", "main"))
                          .ReturnsAsync(true);

            // Act
            var mainRecoveryResult = await _errorRecoveryService.TryRecoverAsync(exception);
            var gitRecoveryResult = await _gitErrorRecoveryService.TryRecoverFromPushErrorAsync(repositoryPath, "origin", "main");

            // Assert
            Assert.That(gitRecoveryResult, Is.True);
            _mockGitService.Verify(x => x.PullFromRemoteAsync(repositoryPath, "origin", "main"), Times.Once);
            _mockGitService.Verify(x => x.PushToRemoteAsync(repositoryPath, "origin", "main"), Times.Once);
        }

        [Test]
        public async Task IntegratedErrorRecovery_NetworkTimeout_ShouldRetryWithBackoff()
        {
            // Arrange
            var exception = new GitOperationException(ErrorType.NetworkTimeout, "Network timeout", @"C:\TestRepo");
            var attemptCount = 0;

            var networkOperation = new Func<Task<bool>>(() =>
            {
                attemptCount++;
                if (attemptCount < 3)
                {
                    throw new TimeoutException("Network timeout");
                }
                return Task.FromResult(true);
            });

            // Act
            var networkResult = await _networkErrorRecoveryService.ExecuteWithRetryAsync(networkOperation, 3, 100);
            var mainRecoveryResult = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            Assert.That(networkResult, Is.True);
            Assert.That(attemptCount, Is.EqualTo(3));
        }

        [Test]
        public async Task IntegratedErrorRecovery_MediaNotAccessible_ShouldRefreshAndRetry()
        {
            // Arrange
            var mediaPath = @"E:\";
            var exception = new MediaOperationException(ErrorType.MediaNotAccessible, "Media not accessible", mediaPath);

            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                            .ReturnsAsync(new[] 
                            { 
                                new MediaInfo 
                                { 
                                    Path = mediaPath, 
                                    DriveLetter = "E", 
                                    IsWritable = true,
                                    TotalSpace = 1000000000,
                                    FreeSpace = 500000000
                                } 
                            });

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            _mockMediaManager.Verify(x => x.GetAvailableMediaAsync(), Times.AtLeastOnce);
        }

        [Test]
        public async Task IntegratedErrorRecovery_ConfigurationCorrupted_ShouldRestoreDefaults()
        {
            // Arrange
            var exception = new ConfigurationException(ErrorType.ConfigurationFileCorrupted, "Config corrupted");

            _mockConfigManager.Setup(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()))
                             .Returns(Task.CompletedTask);

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            Assert.That(result, Is.True);
            _mockConfigManager.Verify(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()), Times.Once);
        }

        [Test]
        public async Task IntegratedErrorRecovery_MultipleErrors_ShouldHandleSequentially()
        {
            // Arrange
            var gitException = new GitOperationException(ErrorType.UncommittedChanges, "Uncommitted changes", @"C:\TestRepo");
            var mediaException = new MediaOperationException(ErrorType.InsufficientSpace, "Insufficient space", @"E:\");
            var configException = new ConfigurationException(ErrorType.InvalidRepositoryPath, "Invalid path");

            _mockGitService.Setup(x => x.GetRepositoryStatusAsync(@"C:\TestRepo"))
                          .ReturnsAsync(new RepositoryInfo { HasUncommittedChanges = true, UncommittedFilesCount = 3 });

            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                            .ReturnsAsync(new[] 
                            { 
                                new MediaInfo 
                                { 
                                    Path = @"E:\", 
                                    FreeSpace = 1000, 
                                    TotalSpace = 1000000 
                                } 
                            });

            // Act
            var gitResult = await _errorRecoveryService.TryRecoverAsync(gitException);
            var mediaResult = await _errorRecoveryService.TryRecoverAsync(mediaException);
            var configResult = await _errorRecoveryService.TryRecoverAsync(configException);

            // Assert
            Assert.That(gitResult, Is.False); // Uncommitted changes need user intervention
            Assert.That(mediaResult, Is.False); // Insufficient space needs user action
            Assert.That(configResult, Is.False); // Invalid path needs user reconfiguration
        }

        [Test]
        public async Task IntegratedErrorRecovery_SyncFileCorrupted_ShouldValidateAndRecommendRegeneration()
        {
            // Arrange
            var syncFilePath = @"E:\sync\test.patch";
            var exception = new SynchronizationException(ErrorType.PatchValidationFailed, "Patch validation failed", syncFilePath);

            _mockMediaManager.Setup(x => x.ValidateFileIntegrityAsync(syncFilePath))
                            .ReturnsAsync(false);

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            Assert.That(result, Is.False); // File corruption requires regeneration
        }

        [Test]
        public async Task IntegratedErrorRecovery_NetworkAndGitCombined_ShouldHandleBothLayers()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var gitException = new GitOperationException(ErrorType.NetworkTimeout, "Network timeout during push", repositoryPath);

            // First test network connectivity
            var networkStatus = await _networkErrorRecoveryService.GetNetworkStatusAsync();
            
            // Then attempt Git recovery
            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(true);

            // Act
            var gitRecoveryResult = await _errorRecoveryService.TryRecoverAsync(gitException);

            // Assert
            Assert.That(networkStatus, Is.Not.Null);
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task IntegratedErrorRecovery_ErrorMessageLocalization_ShouldProvideLocalizedMessages()
        {
            // Arrange
            var errorMessageService = new ErrorMessageService();
            var exception = new GitOperationException(ErrorType.MergeConflict, "Merge conflict", @"C:\TestRepo");

            // Act
            var chineseMessage = errorMessageService.GetLocalizedMessage(exception.ErrorType, new System.Globalization.CultureInfo("zh-CN"));
            var englishMessage = errorMessageService.GetLocalizedMessage(exception.ErrorType, new System.Globalization.CultureInfo("en-US"));
            var chineseSuggestion = errorMessageService.GetLocalizedSuggestion(exception.ErrorType, new System.Globalization.CultureInfo("zh-CN"));
            var formattedMessage = errorMessageService.FormatErrorMessage(exception, new System.Globalization.CultureInfo("zh-CN"));

            // Assert
            Assert.That(chineseMessage, Does.Contain("合并冲突"));
            Assert.That(englishMessage, Does.Contain("Merge conflicts"));
            Assert.That(chineseSuggestion, Does.Contain("手动"));
            Assert.That(formattedMessage, Does.Contain("建议:"));
        }

        [Test]
        public async Task IntegratedErrorRecovery_ComplexScenario_ShouldHandleMultipleRecoveryAttempts()
        {
            // Arrange - Simulate a complex scenario where multiple recovery attempts are needed
            var repositoryPath = @"C:\TestRepo";
            var mediaPath = @"E:\";
            
            // Second attempt: Media not accessible
            var mediaException = new MediaOperationException(ErrorType.MediaNotAccessible, "Media not accessible", mediaPath);
            
            // Third attempt: Success after media becomes available
            _mockMediaManager.SetupSequence(x => x.GetAvailableMediaAsync())
                            .ReturnsAsync(new MediaInfo[0]) // First call returns empty array (no media found)
                            .ReturnsAsync(new[] { new MediaInfo { Path = mediaPath, IsWritable = true } }); // Second call succeeds

            // Act
            var mediaResult1 = await _errorRecoveryService.TryRecoverAsync(mediaException);
            var mediaResult2 = await _errorRecoveryService.TryRecoverAsync(mediaException);

            // Assert
            Assert.That(mediaResult1, Is.False); // First media attempt fails (empty media list)
            Assert.That(mediaResult2, Is.True);  // Second media attempt succeeds (media found)
        }
    }
}