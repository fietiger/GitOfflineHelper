using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Moq;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class GitErrorRecoveryServiceTests
    {
        private Mock<IGitOperationsService> _mockGitService;
        private Mock<ILoggingService> _mockLoggingService;
        private GitErrorRecoveryService _gitErrorRecoveryService;

        [SetUp]
        public void SetUp()
        {
            _mockGitService = new Mock<IGitOperationsService>();
            _mockLoggingService = new Mock<ILoggingService>();

            _gitErrorRecoveryService = new GitErrorRecoveryService(
                _mockGitService.Object,
                _mockLoggingService.Object);
        }

        [Test]
        public void Constructor_WithNullGitService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new GitErrorRecoveryService(
                null,
                _mockLoggingService.Object));
        }

        [Test]
        public void Constructor_WithNullLoggingService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new GitErrorRecoveryService(
                _mockGitService.Object,
                null));
        }

        [Test]
        public async Task TryRecoverFromPushErrorAsync_WithInvalidRepository_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var remoteName = "origin";
            var branchName = "main";

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(false);

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromPushErrorAsync(repositoryPath, remoteName, branchName);

            // Assert
            Assert.That(result, Is.False);
            _mockGitService.Verify(x => x.IsValidRepositoryAsync(repositoryPath), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromPushErrorAsync_WithUncommittedChanges_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var remoteName = "origin";
            var branchName = "main";

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(true);
            
            _mockGitService.Setup(x => x.GetRepositoryStatusAsync(repositoryPath))
                          .ReturnsAsync(new RepositoryInfo { HasUncommittedChanges = true });

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromPushErrorAsync(repositoryPath, remoteName, branchName);

            // Assert
            Assert.That(result, Is.False);
            _mockGitService.Verify(x => x.GetRepositoryStatusAsync(repositoryPath), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromPushErrorAsync_WithSuccessfulPullAndPush_ShouldReturnTrue()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var remoteName = "origin";
            var branchName = "main";

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(true);
            
            _mockGitService.Setup(x => x.GetRepositoryStatusAsync(repositoryPath))
                          .ReturnsAsync(new RepositoryInfo { HasUncommittedChanges = false });
            
            _mockGitService.Setup(x => x.PullFromRemoteAsync(repositoryPath, remoteName, branchName))
                          .ReturnsAsync(true);
            
            _mockGitService.Setup(x => x.PushToRemoteAsync(repositoryPath, remoteName, branchName))
                          .ReturnsAsync(true);

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromPushErrorAsync(repositoryPath, remoteName, branchName);

            // Assert
            Assert.That(result, Is.True);
            _mockGitService.Verify(x => x.PullFromRemoteAsync(repositoryPath, remoteName, branchName), Times.Once);
            _mockGitService.Verify(x => x.PushToRemoteAsync(repositoryPath, remoteName, branchName), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromPullErrorAsync_WithInvalidRepository_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var remoteName = "origin";
            var branchName = "main";

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ReturnsAsync(false);

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromPullErrorAsync(repositoryPath, remoteName, branchName);

            // Assert
            Assert.That(result, Is.False);
            _mockGitService.Verify(x => x.IsValidRepositoryAsync(repositoryPath), Times.Once);
        }

        [Test]
        public async Task TryRecoverFromMergeConflictAsync_WithNullConflictFiles_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            string[] conflictFiles = null;

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromMergeConflictAsync(repositoryPath, conflictFiles);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRecoverFromMergeConflictAsync_WithEmptyConflictFiles_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var conflictFiles = new string[0];

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromMergeConflictAsync(repositoryPath, conflictFiles);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRecoverFromMergeConflictAsync_WithConflictFiles_ShouldLogAndReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var conflictFiles = new[] { "file1.txt", "file2.cs" };

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromMergeConflictAsync(repositoryPath, conflictFiles);

            // Assert
            Assert.That(result, Is.False);
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "GitErrorRecovery", 
                "TryRecoverFromMergeConflict", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task TryRepairCorruptedRepositoryAsync_WithMissingGitDirectory_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\NonExistentRepo";

            // Act
            var result = await _gitErrorRecoveryService.TryRepairCorruptedRepositoryAsync(repositoryPath);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRepairRepositoryIndexAsync_ShouldLogOperation()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";

            // Act
            var result = await _gitErrorRecoveryService.TryRepairRepositoryIndexAsync(repositoryPath);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "GitErrorRecovery", 
                "TryRepairRepositoryIndex", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task TryRecoverLostCommitAsync_WithEmptyCommitSha_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var commitSha = "";

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverLostCommitAsync(repositoryPath, commitSha);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TryRecoverLostCommitAsync_WithValidCommitSha_ShouldLogOperation()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var commitSha = "abc123def456";

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverLostCommitAsync(repositoryPath, commitSha);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "GitErrorRecovery", 
                "TryRecoverLostCommit", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task TryRecoverFromPushErrorAsync_WithException_ShouldReturnFalse()
        {
            // Arrange
            var repositoryPath = @"C:\TestRepo";
            var remoteName = "origin";
            var branchName = "main";

            _mockGitService.Setup(x => x.IsValidRepositoryAsync(repositoryPath))
                          .ThrowsAsync(new InvalidOperationException("Test exception"));

            // Act
            var result = await _gitErrorRecoveryService.TryRecoverFromPushErrorAsync(repositoryPath, remoteName, branchName);

            // Assert
            Assert.That(result, Is.False);
            _mockLoggingService.Verify(x => x.LogErrorAsync(
                "GitErrorRecovery", 
                "TryRecoverFromPushError", 
                It.IsAny<Exception>()), Times.Once);
        }
    }
}