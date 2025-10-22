using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Moq;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class ErrorRecoveryServiceTests
    {
        private Mock<IGitOperationsService> _mockGitService;
        private Mock<IRemovableMediaManager> _mockMediaManager;
        private Mock<IConfigurationManager> _mockConfigManager;
        private Mock<ILoggingService> _mockLoggingService;
        private ErrorRecoveryService _errorRecoveryService;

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
        }

        [Test]
        public void Constructor_WithNullGitService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new ErrorRecoveryService(
                null,
                _mockMediaManager.Object,
                _mockConfigManager.Object,
                _mockLoggingService.Object));
        }

        [Test]
        public void Constructor_WithNullMediaManager_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new ErrorRecoveryService(
                _mockGitService.Object,
                null,
                _mockConfigManager.Object,
                _mockLoggingService.Object));
        }

        [Test]
        public void Constructor_WithNullConfigManager_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new ErrorRecoveryService(
                _mockGitService.Object,
                _mockMediaManager.Object,
                null,
                _mockLoggingService.Object));
        }

        [Test]
        public void Constructor_WithNullLoggingService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new ErrorRecoveryService(
                _mockGitService.Object,
                _mockMediaManager.Object,
                _mockConfigManager.Object,
                null));
        }

        [Test]
        public async Task TryRecoverAsync_WithGitOperationException_ShouldCallGitErrorRecovery()
        {
            // Arrange
            var exception = new GitOperationException(ErrorType.UncommittedChanges, "Test error", @"C:\TestRepo");

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "ErrorRecovery", 
                "TryRecover", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task TryRecoverAsync_WithMediaOperationException_ShouldCallMediaErrorRecovery()
        {
            // Arrange
            var exception = new MediaOperationException(ErrorType.MediaNotAccessible, "Test error", @"E:\");

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "ErrorRecovery", 
                "TryRecover", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task TryRecoverAsync_WithSynchronizationException_ShouldCallSyncErrorRecovery()
        {
            // Arrange
            var exception = new SynchronizationException(ErrorType.ConflictResolutionRequired, "Test error");

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "ErrorRecovery", 
                "TryRecover", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task TryRecoverAsync_WithConfigurationException_ShouldCallConfigErrorRecovery()
        {
            // Arrange
            var exception = new ConfigurationException(ErrorType.ConfigurationFileCorrupted, "Test error");

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "ErrorRecovery", 
                "TryRecover", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task TryRecoverAsync_WithUnknownException_ShouldReturnFalse()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.UnexpectedError, "Unknown error");

            // Act
            var result = await _errorRecoveryService.TryRecoverAsync(exception);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRecoverFromConfigurationErrorAsync_WithCorruptedConfig_ShouldSaveDefaultConfig()
        {
            // Arrange
            var exception = new ConfigurationException(ErrorType.ConfigurationFileCorrupted, "Config corrupted");
            _mockConfigManager.Setup(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()))
                             .Returns(Task.CompletedTask);

            // Act
            var result = await _errorRecoveryService.TryRecoverFromConfigurationErrorAsync(exception);

            // Assert
            Assert.That(result, Is.True);
            _mockConfigManager.Verify(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromConfigurationErrorAsync_WithSaveFailure_ShouldReturnFalse()
        {
            // Arrange
            var exception = new ConfigurationException(ErrorType.ConfigurationFileCorrupted, "Config corrupted");
            _mockConfigManager.Setup(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()))
                             .ThrowsAsync(new InvalidOperationException("Save failed"));

            // Act
            var result = await _errorRecoveryService.TryRecoverFromConfigurationErrorAsync(exception);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public void GetUserFriendlyMessage_WithKnownErrorType_ShouldReturnCorrectMessage()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.InvalidRepositoryPath, "Test error");

            // Act
            var message = _errorRecoveryService.GetUserFriendlyMessage(exception);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
            Assert.That(message, Does.Contain("仓库路径无效"));
        }

        [Test]
        public void GetUserFriendlyMessage_WithUnknownErrorType_ShouldReturnGenericMessage()
        {
            // Arrange
            var exception = new GitLabSyncException((ErrorType)999, "Unknown error");

            // Act
            var message = _errorRecoveryService.GetUserFriendlyMessage(exception);

            // Assert
            Assert.That(message, Does.Contain("发生未知错误"));
        }

        [Test]
        public void GetRecoverySuggestion_WithKnownErrorType_ShouldReturnCorrectSuggestion()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.NetworkTimeout, "Network error");

            // Act
            var suggestion = _errorRecoveryService.GetRecoverySuggestion(exception);

            // Assert
            Assert.That(suggestion, Is.Not.Null);
            Assert.That(suggestion, Is.Not.Empty);
            Assert.That(suggestion, Does.Contain("检查网络连接"));
        }

        [Test]
        public void GetRecoverySuggestion_WithUnknownErrorType_ShouldReturnGenericSuggestion()
        {
            // Arrange
            var exception = new GitLabSyncException((ErrorType)999, "Unknown error");

            // Act
            var suggestion = _errorRecoveryService.GetRecoverySuggestion(exception);

            // Assert
            Assert.That(suggestion, Does.Contain("联系技术支持"));
        }

        [Test]
        public void CanAutoRecover_WithAutoRecoverableError_ShouldReturnTrue()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.NetworkTimeout, "Network error", 
                ErrorSeverity.Warning, RecoveryStrategy.AutoRecover);

            // Act
            var canRecover = _errorRecoveryService.CanAutoRecover(exception);

            // Assert
            Assert.That(canRecover, Is.True);
        }

        [Test]
        public void CanAutoRecover_WithNonAutoRecoverableError_ShouldReturnFalse()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.UncommittedChanges, "Uncommitted changes", 
                ErrorSeverity.Error, RecoveryStrategy.UserIntervention);

            // Act
            var canRecover = _errorRecoveryService.CanAutoRecover(exception);

            // Assert
            Assert.That(canRecover, Is.False);
        }

        [Test]
        public void CanAutoRecover_WithAutoRecoverableErrorButWrongStrategy_ShouldReturnFalse()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.NetworkTimeout, "Network error", 
                ErrorSeverity.Warning, RecoveryStrategy.UserIntervention);

            // Act
            var canRecover = _errorRecoveryService.CanAutoRecover(exception);

            // Assert
            Assert.That(canRecover, Is.False);
        }

        [Test]
        public async Task TryRecoverFromGitErrorAsync_WithUncommittedChanges_ShouldReturnFalse()
        {
            // Arrange
            var exception = new GitOperationException(ErrorType.UncommittedChanges, "Uncommitted changes", @"C:\TestRepo");

            // Act
            var result = await _errorRecoveryService.TryRecoverFromGitErrorAsync(exception);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRecoverFromMediaErrorAsync_WithMediaNotAccessible_ShouldTryRefreshMedia()
        {
            // Arrange
            var exception = new MediaOperationException(ErrorType.MediaNotAccessible, "Media not accessible", @"E:\");
            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                            .ReturnsAsync(new[] { new MediaInfo { DriveLetter = "E", Path = @"E:\" } });

            // Act
            var result = await _errorRecoveryService.TryRecoverFromMediaErrorAsync(exception);

            // Assert
            Assert.That(result, Is.True);
            _mockMediaManager.Verify(x => x.GetAvailableMediaAsync(), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromMediaErrorAsync_WithMediaRefreshFailure_ShouldReturnFalse()
        {
            // Arrange
            var exception = new MediaOperationException(ErrorType.MediaNotAccessible, "Media not accessible", @"E:\");
            _mockMediaManager.Setup(x => x.GetAvailableMediaAsync())
                            .ThrowsAsync(new InvalidOperationException("Refresh failed"));

            // Act
            var result = await _errorRecoveryService.TryRecoverFromMediaErrorAsync(exception);

            // Assert
            Assert.That(result, Is.False);
        }
    }
}