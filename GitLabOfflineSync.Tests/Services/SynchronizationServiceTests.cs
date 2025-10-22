using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class SynchronizationServiceTests
    {
        private Mock<IGitOperationsService> _mockGitOperationsService;
        private Mock<IRemovableMediaManager> _mockRemovableMediaManager;
        private Mock<ILogger<SynchronizationService>> _mockLogger;
        private SynchronizationService _synchronizationService;
        private string _testBasePath;
        private string _offlineRepoPath;
        private string _onlineRepoPath;
        private string _mediaPath;

        [SetUp]
        public void SetUp()
        {
            _mockGitOperationsService = new Mock<IGitOperationsService>();
            _mockRemovableMediaManager = new Mock<IRemovableMediaManager>();
            _mockLogger = new Mock<ILogger<SynchronizationService>>();
            
            _synchronizationService = new SynchronizationService(
                _mockGitOperationsService.Object,
                _mockRemovableMediaManager.Object,
                _mockLogger.Object);

            _testBasePath = Path.Combine(Path.GetTempPath(), "SyncServiceTests", Guid.NewGuid().ToString());
            _offlineRepoPath = Path.Combine(_testBasePath, "offline_repo");
            _onlineRepoPath = Path.Combine(_testBasePath, "online_repo");
            _mediaPath = Path.Combine(_testBasePath, "media");

            Directory.CreateDirectory(_testBasePath);
            Directory.CreateDirectory(_offlineRepoPath);
            Directory.CreateDirectory(_onlineRepoPath);
            Directory.CreateDirectory(_mediaPath);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testBasePath))
            {
                Directory.Delete(_testBasePath, true);
            }
        }

        [Test]
        public async Task GenerateOfflineToOnlineSyncAsync_WithValidRepository_ShouldSucceed()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                UnpushedCommitsCount = 3,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_offlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync((string path, string output) => output);
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRemovableMediaManager.Setup(x => x.ValidateFileIntegrityAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.GenerateOfflineToOnlineSyncAsync(_offlineRepoPath, _mediaPath);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("3 commits"));
            Assert.IsNotEmpty(result.GeneratedFilePath);
            Assert.That(result.GeneratedFilePath, Contains.Substring("offline_to_online"));
            Assert.That(result.GeneratedFilePath, Contains.Substring(".bundle"));
        }

        [Test]
        public async Task GenerateOfflineToOnlineSyncAsync_WithInvalidRepository_ShouldFail()
        {
            // Arrange
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(false);

            // Act
            var result = await _synchronizationService.GenerateOfflineToOnlineSyncAsync(_offlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Invalid offline repository path", result.Message);
        }

        [Test]
        public async Task GenerateOfflineToOnlineSyncAsync_WithUncommittedChanges_ShouldFail()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = true,
                UncommittedFilesCount = 2
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(repoStatus);

            // Act
            var result = await _synchronizationService.GenerateOfflineToOnlineSyncAsync(_offlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("uncommitted changes"));
        }

        [Test]
        public async Task GenerateOfflineToOnlineSyncAsync_WithNoUnpushedCommits_ShouldFail()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                UnpushedCommitsCount = 0
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(repoStatus);

            // Act
            var result = await _synchronizationService.GenerateOfflineToOnlineSyncAsync(_offlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("No unpushed commits"));
        }

        [Test]
        public async Task ApplyOfflineToOnlineSyncAsync_WithValidBundleFile_ShouldSucceed()
        {
            // Arrange
            var bundleFile = Path.Combine(_mediaPath, "test.bundle");
            File.WriteAllText(bundleFile, "test bundle content");

            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_onlineRepoPath, bundleFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidateBundleFileAsync(bundleFile))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.ApplyBundleAsync(_onlineRepoPath, bundleFile))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.ApplyOfflineToOnlineSyncAsync(_onlineRepoPath, bundleFile);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully applied"));
        }

        [Test]
        public async Task ApplyOfflineToOnlineSyncAsync_WithValidPatchFile_ShouldSucceed()
        {
            // Arrange
            var patchFile = Path.Combine(_mediaPath, "test.patch");
            File.WriteAllText(patchFile, "test patch content");

            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_onlineRepoPath, patchFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidatePatchFileAsync(patchFile))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.ApplyPatchAsync(_onlineRepoPath, patchFile))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.ApplyOfflineToOnlineSyncAsync(_onlineRepoPath, patchFile);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully applied"));
        }

        [Test]
        public async Task ApplyOfflineToOnlineSyncAsync_WithConflicts_ShouldFail()
        {
            // Arrange
            var bundleFile = Path.Combine(_mediaPath, "test.bundle");
            File.WriteAllText(bundleFile, "test bundle content");

            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            var conflicts = new List<string> { "file1.txt", "file2.txt" };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_onlineRepoPath, bundleFile))
                .ReturnsAsync(conflicts);

            // Act
            var result = await _synchronizationService.ApplyOfflineToOnlineSyncAsync(_onlineRepoPath, bundleFile);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Conflicts detected"));
            Assert.AreEqual(conflicts, result.ConflictFiles);
        }

        [Test]
        public async Task ApplyOfflineToOnlineSyncAsync_WithNonExistentFile_ShouldFail()
        {
            // Arrange
            var nonExistentFile = Path.Combine(_mediaPath, "nonexistent.bundle");

            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);

            // Act
            var result = await _synchronizationService.ApplyOfflineToOnlineSyncAsync(_onlineRepoPath, nonExistentFile);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual("Sync file not found", result.Message);
        }

        [Test]
        public async Task GenerateOnlineToOfflineSyncAsync_WithValidRepository_ShouldSucceed()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync((string path, string output) => output);
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRemovableMediaManager.Setup(x => x.ValidateFileIntegrityAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.GenerateOnlineToOfflineSyncAsync(_onlineRepoPath, _mediaPath);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully generated"));
            Assert.IsNotEmpty(result.GeneratedFilePath);
            Assert.That(result.GeneratedFilePath, Contains.Substring("online_to_offline"));
            Assert.That(result.GeneratedFilePath, Contains.Substring(".bundle"));
        }

        [Test]
        public async Task ApplyOnlineToOfflineSyncAsync_WithValidBundleFile_ShouldSucceed()
        {
            // Arrange
            var bundleFile = Path.Combine(_mediaPath, "test.bundle");
            File.WriteAllText(bundleFile, "test bundle content");

            var repoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidateBundleFileAsync(bundleFile))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.ApplyBundleAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.ApplyOnlineToOfflineSyncAsync(_offlineRepoPath, bundleFile);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully applied"));
        }

        [Test]
        public async Task PushChangesToGitLabAsync_WithValidRepository_ShouldSucceed()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                UnpushedCommitsCount = 2,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.PushToRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.PushChangesToGitLabAsync(_onlineRepoPath);

            // Assert
            Assert.IsTrue(result);
            _mockGitOperationsService.Verify(x => x.PushToRemoteAsync(_onlineRepoPath, "origin", "main"), Times.Once);
        }

        [Test]
        public async Task PushChangesToGitLabAsync_WithNoUnpushedCommits_ShouldReturnTrue()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                UnpushedCommitsCount = 0,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);

            // Act
            var result = await _synchronizationService.PushChangesToGitLabAsync(_onlineRepoPath);

            // Assert
            Assert.IsTrue(result);
            _mockGitOperationsService.Verify(x => x.PushToRemoteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task PullChangesFromGitLabAsync_WithValidRepository_ShouldSucceed()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.PullChangesFromGitLabAsync(_onlineRepoPath);

            // Assert
            Assert.IsTrue(result);
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"), Times.Once);
        }

        [Test]
        public async Task PullChangesFromGitLabAsync_WithUncommittedChanges_ShouldFail()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = true,
                UncommittedFilesCount = 1
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);

            // Act
            var result = await _synchronizationService.PullChangesFromGitLabAsync(_onlineRepoPath);

            // Assert
            Assert.IsFalse(result);
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task ApplyOfflineToOnlineSyncAsync_WithUnsupportedFileFormat_ShouldFail()
        {
            // Arrange
            var unsupportedFile = Path.Combine(_mediaPath, "test.txt");
            File.WriteAllText(unsupportedFile, "test content");

            var repoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_onlineRepoPath, unsupportedFile))
                .ReturnsAsync(new List<string>());

            // Act
            var result = await _synchronizationService.ApplyOfflineToOnlineSyncAsync(_onlineRepoPath, unsupportedFile);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Unsupported sync file format"));
        }

        [Test]
        public async Task GenerateOfflineToOnlineSyncAsync_WhenCopyToMediaFails_ShouldFail()
        {
            // Arrange
            var repoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                UnpushedCommitsCount = 1
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(repoStatus);
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_offlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync((string path, string output) => output);
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await _synchronizationService.GenerateOfflineToOnlineSyncAsync(_offlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Failed to copy sync file"));
        }
    }
}