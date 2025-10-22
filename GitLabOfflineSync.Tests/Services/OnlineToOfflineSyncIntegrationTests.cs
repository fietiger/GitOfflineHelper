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
    public class OnlineToOfflineSyncIntegrationTests
    {
        private Mock<IGitOperationsService> _mockGitOperationsService;
        private Mock<IRemovableMediaManager> _mockRemovableMediaManager;
        private Mock<ILogger<SynchronizationService>> _mockLogger;
        private SynchronizationService _synchronizationService;
        private string _testBasePath;
        private string _onlineRepoPath;
        private string _offlineRepoPath;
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

            _testBasePath = Path.Combine(Path.GetTempPath(), "OnlineToOfflineSyncTests", Guid.NewGuid().ToString());
            _onlineRepoPath = Path.Combine(_testBasePath, "online_repo");
            _offlineRepoPath = Path.Combine(_testBasePath, "offline_repo");
            _mediaPath = Path.Combine(_testBasePath, "media");

            Directory.CreateDirectory(_testBasePath);
            Directory.CreateDirectory(_onlineRepoPath);
            Directory.CreateDirectory(_offlineRepoPath);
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
        public async Task CompleteOnlineToOfflineSync_WithValidRepositories_ShouldSucceed()
        {
            // Arrange - Setup online repository status
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            // Setup offline repository status
            var offlineRepoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            var bundleFile = Path.Combine(_mediaPath, "sync_bundles", "online_to_offline_test.bundle");

            // Mock online repository operations
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync(bundleFile);

            // Mock offline repository operations
            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(offlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidateBundleFileAsync(bundleFile))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.ApplyBundleAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(true);

            // Mock media operations
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRemovableMediaManager.Setup(x => x.ValidateFileIntegrityAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Create the bundle file for testing
            var bundleDir = Path.GetDirectoryName(bundleFile);
            if (!string.IsNullOrEmpty(bundleDir))
            {
                Directory.CreateDirectory(bundleDir);
            }
            File.WriteAllText(bundleFile, "test bundle content");

            // Act - Step 1: Generate sync file from online repository
            var generateResult = await _synchronizationService.GenerateOnlineToOfflineSyncAsync(_onlineRepoPath, _mediaPath);

            // Assert - Generation should succeed
            Assert.IsTrue(generateResult.IsSuccess, $"Generation failed: {generateResult.Message}");
            Assert.That(generateResult.Message, Contains.Substring("Successfully generated"));
            Assert.IsNotEmpty(generateResult.GeneratedFilePath);

            // Act - Step 2: Apply sync file to offline repository
            var applyResult = await _synchronizationService.ApplyOnlineToOfflineSyncAsync(_offlineRepoPath, bundleFile);

            // Assert - Application should succeed
            Assert.IsTrue(applyResult.IsSuccess);
            Assert.That(applyResult.Message, Contains.Substring("Successfully applied"));

            // Verify all expected operations were called
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"), Times.Once);
            _mockGitOperationsService.Verify(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()), Times.Once);
            _mockGitOperationsService.Verify(x => x.ApplyBundleAsync(_offlineRepoPath, bundleFile), Times.Once);
        }

        [Test]
        public async Task GenerateOnlineToOfflineSync_WhenPullFromGitLabFails_ShouldContinueWithWarning()
        {
            // Arrange
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(false); // Simulate pull failure
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync((string path, string output) => output);
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRemovableMediaManager.Setup(x => x.ValidateFileIntegrityAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.GenerateOnlineToOfflineSyncAsync(_onlineRepoPath, _mediaPath);

            // Assert - Should still succeed despite pull failure
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully generated"));

            // Verify pull was attempted but bundle generation continued
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"), Times.Once);
            _mockGitOperationsService.Verify(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()), Times.Once);
        }

        [Test]
        public async Task ApplyOnlineToOfflineSync_WithPatchFile_ShouldSucceed()
        {
            // Arrange
            var patchFile = Path.Combine(_mediaPath, "test_changes.patch");
            File.WriteAllText(patchFile, "test patch content");

            var offlineRepoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(offlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_offlineRepoPath, patchFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidatePatchFileAsync(patchFile))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.ApplyPatchAsync(_offlineRepoPath, patchFile))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.ApplyOnlineToOfflineSyncAsync(_offlineRepoPath, patchFile);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Successfully applied"));
            _mockGitOperationsService.Verify(x => x.ApplyPatchAsync(_offlineRepoPath, patchFile), Times.Once);
        }

        [Test]
        public async Task GenerateOnlineToOfflineSync_WithUncommittedChanges_ShouldFail()
        {
            // Arrange
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = true,
                UncommittedFilesCount = 2
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);

            // Act
            var result = await _synchronizationService.GenerateOnlineToOfflineSyncAsync(_onlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("uncommitted changes"));
            
            // Verify no further operations were attempted
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
            _mockGitOperationsService.Verify(x => x.GenerateBundleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task ApplyOnlineToOfflineSync_WithInvalidBundleFile_ShouldFail()
        {
            // Arrange
            var bundleFile = Path.Combine(_mediaPath, "invalid.bundle");
            File.WriteAllText(bundleFile, "invalid bundle content");

            var offlineRepoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(offlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(new List<string>());
            _mockGitOperationsService.Setup(x => x.ValidateBundleFileAsync(bundleFile))
                .ReturnsAsync(false); // Invalid bundle

            // Act
            var result = await _synchronizationService.ApplyOnlineToOfflineSyncAsync(_offlineRepoPath, bundleFile);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Invalid bundle file format"));
            
            // Verify apply was not attempted
            _mockGitOperationsService.Verify(x => x.ApplyBundleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task CompleteOnlineToOfflineSync_WithMediaValidationFailure_ShouldFail()
        {
            // Arrange
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "main"))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GenerateBundleAsync(_onlineRepoPath, It.IsAny<string>()))
                .ReturnsAsync((string path, string output) => output);
            _mockRemovableMediaManager.Setup(x => x.CopyFileToMediaAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRemovableMediaManager.Setup(x => x.ValidateFileIntegrityAsync(It.IsAny<string>()))
                .ReturnsAsync(false); // Validation failure

            // Act
            var result = await _synchronizationService.GenerateOnlineToOfflineSyncAsync(_onlineRepoPath, _mediaPath);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Sync file validation failed"));
        }

        [Test]
        public async Task ApplyOnlineToOfflineSync_WithConflictingChanges_ShouldFail()
        {
            // Arrange
            var bundleFile = Path.Combine(_mediaPath, "conflicting.bundle");
            File.WriteAllText(bundleFile, "bundle with conflicts");

            var offlineRepoStatus = new RepositoryInfo
            {
                Path = _offlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            var conflicts = new List<string> { "src/main.cs", "README.md" };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_offlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_offlineRepoPath))
                .ReturnsAsync(offlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.DetectConflictsAsync(_offlineRepoPath, bundleFile))
                .ReturnsAsync(conflicts);

            // Act
            var result = await _synchronizationService.ApplyOnlineToOfflineSyncAsync(_offlineRepoPath, bundleFile);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.That(result.Message, Contains.Substring("Conflicts detected"));
            Assert.AreEqual(conflicts, result.ConflictFiles);
            
            // Verify validation and apply were not attempted
            _mockGitOperationsService.Verify(x => x.ValidateBundleFileAsync(It.IsAny<string>()), Times.Never);
            _mockGitOperationsService.Verify(x => x.ApplyBundleAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Test]
        public async Task GenerateOnlineToOfflineSync_CreatesCorrectDirectoryStructure()
        {
            // Arrange
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "main"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);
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
            
            // Verify the generated file path follows the expected pattern
            Assert.That(result.GeneratedFilePath, Contains.Substring("sync_bundles"));
            Assert.That(result.GeneratedFilePath, Contains.Substring("online_to_offline"));
            Assert.That(result.GeneratedFilePath, Contains.Substring(".bundle"));
            
            // Verify the bundle generation was called with correct path structure
            _mockGitOperationsService.Verify(x => x.GenerateBundleAsync(
                _onlineRepoPath, 
                It.Is<string>(path => path.Contains("sync_bundles") && path.Contains("online_to_offline") && path.EndsWith(".bundle"))
            ), Times.Once);
        }

        [Test]
        public async Task PullChangesFromGitLab_WithValidRepository_ShouldCallCorrectMethods()
        {
            // Arrange
            var onlineRepoStatus = new RepositoryInfo
            {
                Path = _onlineRepoPath,
                IsValid = true,
                HasUncommittedChanges = false,
                CurrentBranch = "develop"
            };

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(_onlineRepoPath))
                .ReturnsAsync(true);
            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(_onlineRepoPath))
                .ReturnsAsync(onlineRepoStatus);
            _mockGitOperationsService.Setup(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "develop"))
                .ReturnsAsync(true);

            // Act
            var result = await _synchronizationService.PullChangesFromGitLabAsync(_onlineRepoPath);

            // Assert
            Assert.IsTrue(result);
            _mockGitOperationsService.Verify(x => x.PullFromRemoteAsync(_onlineRepoPath, "origin", "develop"), Times.Once);
        }
    }
}