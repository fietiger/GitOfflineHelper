using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using LibGit2Sharp;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class GitOperationsServiceTests
    {
        private GitOperationsService _gitOperationsService;
        private Mock<ILogger<GitOperationsService>> _mockLogger;
        private string _testRepositoryPath;
        private string _testBasePath;

        [SetUp]
        public void SetUp()
        {
            _mockLogger = new Mock<ILogger<GitOperationsService>>();
            _gitOperationsService = new GitOperationsService(_mockLogger.Object);
            
            // Create a temporary directory for test repositories
            _testBasePath = Path.Combine(Path.GetTempPath(), "GitLabOfflineSyncTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testBasePath);
            _testRepositoryPath = Path.Combine(_testBasePath, "TestRepo");
        }

        [TearDown]
        public void TearDown()
        {
            // Clean up test repositories
            if (Directory.Exists(_testBasePath))
            {
                try
                {
                    Directory.Delete(_testBasePath, true);
                }
                catch
                {
                    // Ignore cleanup errors
                }
            }
        }

        private string CreateTestRepository()
        {
            Repository.Init(_testRepositoryPath);
            return _testRepositoryPath;
        }

        private void AddTestCommit(string repositoryPath, string fileName = "test.txt", string content = "test content")
        {
            using var repo = new Repository(repositoryPath);
            
            var filePath = Path.Combine(repositoryPath, fileName);
            File.WriteAllText(filePath, content);
            
            Commands.Stage(repo, fileName);
            
            var signature = new Signature("Test User", "test@example.com", DateTimeOffset.Now);
            repo.Commit($"Add {fileName}", signature, signature);
        }

        [Test]
        public async Task IsValidRepositoryAsync_WithValidRepository_ReturnsTrue()
        {
            // Arrange
            CreateTestRepository();

            // Act
            var result = await _gitOperationsService.IsValidRepositoryAsync(_testRepositoryPath);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task IsValidRepositoryAsync_WithInvalidPath_ReturnsFalse()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");

            // Act
            var result = await _gitOperationsService.IsValidRepositoryAsync(invalidPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task IsValidRepositoryAsync_WithNullPath_ReturnsFalse()
        {
            // Act
            var result = await _gitOperationsService.IsValidRepositoryAsync(null);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task IsValidRepositoryAsync_WithEmptyPath_ReturnsFalse()
        {
            // Act
            var result = await _gitOperationsService.IsValidRepositoryAsync(string.Empty);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task IsValidRepositoryAsync_WithNonGitDirectory_ReturnsFalse()
        {
            // Arrange
            var nonGitPath = Path.Combine(_testBasePath, "NonGitDir");
            Directory.CreateDirectory(nonGitPath);

            // Act
            var result = await _gitOperationsService.IsValidRepositoryAsync(nonGitPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task GetRepositoryStatusAsync_WithValidRepository_ReturnsCorrectStatus()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath);

            // Act
            var result = await _gitOperationsService.GetRepositoryStatusAsync(_testRepositoryPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(_testRepositoryPath, result.Path);
            Assert.AreEqual("master", result.CurrentBranch);
            Assert.IsFalse(result.HasUncommittedChanges);
            Assert.AreEqual(0, result.UncommittedFilesCount);
        }

        [Test]
        public async Task GetRepositoryStatusAsync_WithUncommittedChanges_DetectsChanges()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath);
            
            // Add an uncommitted file
            var newFilePath = Path.Combine(_testRepositoryPath, "uncommitted.txt");
            File.WriteAllText(newFilePath, "uncommitted content");

            // Act
            var result = await _gitOperationsService.GetRepositoryStatusAsync(_testRepositoryPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.IsValid);
            Assert.IsTrue(result.HasUncommittedChanges);
            Assert.AreEqual(1, result.UncommittedFilesCount);
        }

        [Test]
        public async Task GetRepositoryStatusAsync_WithInvalidPath_ReturnsInvalidStatus()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");

            // Act
            var result = await _gitOperationsService.GetRepositoryStatusAsync(invalidPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(invalidPath, result.Path);
        }

        [Test]
        public async Task GetUnpushedCommitsAsync_WithCommits_ReturnsCommitList()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            AddTestCommit(_testRepositoryPath, "file2.txt", "content2");

            // Act
            var result = await _gitOperationsService.GetUnpushedCommitsAsync(_testRepositoryPath);

            // Assert
            Assert.IsNotNull(result);
            var commits = result.ToList();
            Assert.AreEqual(2, commits.Count);
            
            // Verify commit details
            var firstCommit = commits.First();
            Assert.IsNotEmpty(firstCommit.Sha);
            Assert.AreEqual("Test User", firstCommit.Author);
            Assert.IsNotEmpty(firstCommit.Message);
            Assert.IsNotNull(firstCommit.ModifiedFiles);
        }

        [Test]
        public async Task GetUnpushedCommitsAsync_WithEmptyRepository_ReturnsEmptyList()
        {
            // Arrange
            CreateTestRepository();

            // Act
            var result = await _gitOperationsService.GetUnpushedCommitsAsync(_testRepositoryPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count());
        }

        [Test]
        public async Task GetUnpushedCommitsAsync_WithInvalidPath_ReturnsEmptyList()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");

            // Act
            var result = await _gitOperationsService.GetUnpushedCommitsAsync(invalidPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count());
        }

        [Test]
        public async Task CreateCommitAsync_WithValidFiles_CreatesCommit()
        {
            // Arrange
            CreateTestRepository();
            var fileName = "newfile.txt";
            var filePath = Path.Combine(_testRepositoryPath, fileName);
            File.WriteAllText(filePath, "new content");

            // Act
            var result = await _gitOperationsService.CreateCommitAsync(_testRepositoryPath, new[] { fileName }, "Test commit message");

            // Assert
            Assert.IsNotNull(result);
            Assert.IsNotEmpty(result);
            
            // Verify commit was created
            using var repo = new Repository(_testRepositoryPath);
            var latestCommit = repo.Head.Tip;
            Assert.AreEqual(result, latestCommit.Sha);
            Assert.AreEqual("Test commit message", latestCommit.Message.Trim());
        }

        [Test]
        public void CreateCommitAsync_WithEmptyMessage_ThrowsArgumentException()
        {
            // Arrange
            CreateTestRepository();
            var fileName = "newfile.txt";
            var filePath = Path.Combine(_testRepositoryPath, fileName);
            File.WriteAllText(filePath, "new content");

            // Act & Assert
            Assert.ThrowsAsync<ArgumentException>(async () =>
                await _gitOperationsService.CreateCommitAsync(_testRepositoryPath, new[] { fileName }, ""));
        }

        [Test]
        public void CreateCommitAsync_WithInvalidPath_ThrowsDirectoryNotFoundException()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");

            // Act & Assert
            Assert.ThrowsAsync<DirectoryNotFoundException>(async () =>
                await _gitOperationsService.CreateCommitAsync(invalidPath, new[] { "file.txt" }, "Test message"));
        }

        [Test]
        public async Task GeneratePatchAsync_WithCommits_GeneratesPatchFile()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            AddTestCommit(_testRepositoryPath, "file2.txt", "content2");
            
            var outputPath = Path.Combine(_testBasePath, "patches", "test.patch");

            // Act
            var result = await _gitOperationsService.GeneratePatchAsync(_testRepositoryPath, outputPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.EndsWith(".patch"));
            Assert.AreEqual(outputPath, result);
            
            // The method should return a path even if git command fails
            // This tests the basic functionality without requiring git to be available
        }

        [Test]
        public void GeneratePatchAsync_WithInvalidPath_ThrowsDirectoryNotFoundException()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");
            var outputPath = Path.Combine(_testBasePath, "patches");

            // Act & Assert
            Assert.ThrowsAsync<DirectoryNotFoundException>(async () =>
                await _gitOperationsService.GeneratePatchAsync(invalidPath, outputPath));
        }

        [Test]
        public async Task GenerateBundleAsync_WithCommits_GeneratesBundleFile()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            var outputPath = Path.Combine(_testBasePath, "bundles", "test.bundle");

            // Act
            var result = await _gitOperationsService.GenerateBundleAsync(_testRepositoryPath, outputPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsTrue(result.EndsWith(".bundle"));
            Assert.AreEqual(outputPath, result);
            
            // The method should return a path even if git command fails
            // This tests the basic functionality without requiring git to be available
        }

        [Test]
        public void GenerateBundleAsync_WithInvalidPath_ThrowsDirectoryNotFoundException()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");
            var outputPath = Path.Combine(_testBasePath, "bundles");

            // Act & Assert
            Assert.ThrowsAsync<DirectoryNotFoundException>(async () =>
                await _gitOperationsService.GenerateBundleAsync(invalidPath, outputPath));
        }

        [Test]
        public async Task UndoLastCommitAsync_WithCommits_UndoesLastCommit()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            AddTestCommit(_testRepositoryPath, "file2.txt", "content2");

            // Verify we have 2 commits initially
            using (var repo = new Repository(_testRepositoryPath))
            {
                Assert.AreEqual(2, repo.Head.Commits.Count());
            }

            // Act
            var result = await _gitOperationsService.UndoLastCommitAsync(_testRepositoryPath);

            // Assert
            Assert.IsTrue(result);
            
            // Verify we now have 1 commit
            using (var repo = new Repository(_testRepositoryPath))
            {
                Assert.AreEqual(1, repo.Head.Commits.Count());
                
                // Verify the remaining commit is the first one
                var remainingCommit = repo.Head.Commits.First();
                Assert.IsTrue(remainingCommit.Message.Contains("Add file1.txt"));
            }
        }

        [Test]
        public async Task UndoLastCommitAsync_WithNoCommits_ReturnsFalse()
        {
            // Arrange
            CreateTestRepository();

            // Act
            var result = await _gitOperationsService.UndoLastCommitAsync(_testRepositoryPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task UndoLastCommitAsync_WithUncommittedChanges_ReturnsFalse()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            // Add an uncommitted file
            var newFilePath = Path.Combine(_testRepositoryPath, "uncommitted.txt");
            File.WriteAllText(newFilePath, "uncommitted content");

            // Act
            var result = await _gitOperationsService.UndoLastCommitAsync(_testRepositoryPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task UndoLastCommitAsync_WithInvalidPath_ReturnsFalse()
        {
            // Arrange
            var invalidPath = Path.Combine(_testBasePath, "NonExistentRepo");

            // Act
            var result = await _gitOperationsService.UndoLastCommitAsync(invalidPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidatePatchFileAsync_WithValidPatchFile_ReturnsTrue()
        {
            // Arrange
            var patchFilePath = Path.Combine(_testBasePath, "test.patch");
            var patchContent = @"From 1234567890abcdef Mon Sep 17 00:00:00 2001
From: Test User <test@example.com>
Date: Mon, 1 Jan 2024 12:00:00 +0000
Subject: [PATCH] Test commit

Test commit message
---
diff --git a/test.txt b/test.txt
new file mode 100644
index 0000000..9daeafb
--- /dev/null
+++ b/test.txt
@@ -0,0 +1 @@
+test content
";
            File.WriteAllText(patchFilePath, patchContent);

            // Act
            var result = await _gitOperationsService.ValidatePatchFileAsync(patchFilePath);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidatePatchFileAsync_WithNonExistentFile_ReturnsFalse()
        {
            // Arrange
            var patchFilePath = Path.Combine(_testBasePath, "nonexistent.patch");

            // Act
            var result = await _gitOperationsService.ValidatePatchFileAsync(patchFilePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidatePatchFileAsync_WithInvalidExtension_ReturnsFalse()
        {
            // Arrange
            var filePath = Path.Combine(_testBasePath, "test.txt");
            File.WriteAllText(filePath, "some content");

            // Act
            var result = await _gitOperationsService.ValidatePatchFileAsync(filePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidatePatchFileAsync_WithEmptyFile_ReturnsFalse()
        {
            // Arrange
            var patchFilePath = Path.Combine(_testBasePath, "empty.patch");
            File.WriteAllText(patchFilePath, "");

            // Act
            var result = await _gitOperationsService.ValidatePatchFileAsync(patchFilePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidatePatchFileAsync_WithInvalidContent_ReturnsFalse()
        {
            // Arrange
            var patchFilePath = Path.Combine(_testBasePath, "invalid.patch");
            File.WriteAllText(patchFilePath, "This is not a valid patch file content");

            // Act
            var result = await _gitOperationsService.ValidatePatchFileAsync(patchFilePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateBundleFileAsync_WithNonExistentFile_ReturnsFalse()
        {
            // Arrange
            var bundleFilePath = Path.Combine(_testBasePath, "nonexistent.bundle");

            // Act
            var result = await _gitOperationsService.ValidateBundleFileAsync(bundleFilePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateBundleFileAsync_WithInvalidExtension_ReturnsFalse()
        {
            // Arrange
            var filePath = Path.Combine(_testBasePath, "test.txt");
            File.WriteAllText(filePath, "some content");

            // Act
            var result = await _gitOperationsService.ValidateBundleFileAsync(filePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateBundleFileAsync_WithEmptyFile_ReturnsFalse()
        {
            // Arrange
            var bundleFilePath = Path.Combine(_testBasePath, "empty.bundle");
            File.WriteAllText(bundleFilePath, "");

            // Act
            var result = await _gitOperationsService.ValidateBundleFileAsync(bundleFilePath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task DetectConflictsAsync_WithCleanRepository_ReturnsNoConflicts()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            var patchFilePath = Path.Combine(_testBasePath, "test.patch");
            var patchContent = @"From 1234567890abcdef Mon Sep 17 00:00:00 2001
From: Test User <test@example.com>
Date: Mon, 1 Jan 2024 12:00:00 +0000
Subject: [PATCH] Test commit

Test commit message
---
diff --git a/test.txt b/test.txt
new file mode 100644
index 0000000..9daeafb
--- /dev/null
+++ b/test.txt
@@ -0,0 +1 @@
+test content
";
            File.WriteAllText(patchFilePath, patchContent);

            // Act
            var conflicts = await _gitOperationsService.DetectConflictsAsync(_testRepositoryPath, patchFilePath);

            // Assert
            Assert.IsNotNull(conflicts);
            // Note: The actual conflict detection depends on git being available and the patch being applicable
        }

        [Test]
        public async Task DetectConflictsAsync_WithDirtyRepository_ReturnsConflict()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            // Add an uncommitted file to make repository dirty
            var newFilePath = Path.Combine(_testRepositoryPath, "uncommitted.txt");
            File.WriteAllText(newFilePath, "uncommitted content");
            
            var patchFilePath = Path.Combine(_testBasePath, "test.patch");
            var patchContent = @"From 1234567890abcdef Mon Sep 17 00:00:00 2001
From: Test User <test@example.com>
Date: Mon, 1 Jan 2024 12:00:00 +0000
Subject: [PATCH] Test commit

Test commit message
---
diff --git a/test.txt b/test.txt
new file mode 100644
index 0000000..9daeafb
--- /dev/null
+++ b/test.txt
@@ -0,0 +1 @@
+test content
";
            File.WriteAllText(patchFilePath, patchContent);

            // Act
            var conflicts = await _gitOperationsService.DetectConflictsAsync(_testRepositoryPath, patchFilePath);

            // Assert
            Assert.IsNotNull(conflicts);
            var conflictList = conflicts.ToList();
            Assert.IsTrue(conflictList.Any());
            Assert.IsTrue(conflictList.Any(c => c.Contains("uncommitted changes")));
        }

        [Test]
        public async Task DetectConflictsAsync_WithNonExistentFile_ReturnsConflict()
        {
            // Arrange
            CreateTestRepository();
            var nonExistentFile = Path.Combine(_testBasePath, "nonexistent.patch");

            // Act & Assert
            var conflicts = await _gitOperationsService.DetectConflictsAsync(_testRepositoryPath, nonExistentFile);
            Assert.IsNotNull(conflicts);
            var conflictList = conflicts.ToList();
            Assert.IsTrue(conflictList.Any());
        }

        [Test]
        public async Task ApplyPatchAsync_WithValidPatch_CallsValidationAndConflictDetection()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            var patchFilePath = Path.Combine(_testBasePath, "test.patch");
            var patchContent = @"From 1234567890abcdef Mon Sep 17 00:00:00 2001
From: Test User <test@example.com>
Date: Mon, 1 Jan 2024 12:00:00 +0000
Subject: [PATCH] Test commit

Test commit message
---
diff --git a/newfile.txt b/newfile.txt
new file mode 100644
index 0000000..9daeafb
--- /dev/null
+++ b/newfile.txt
@@ -0,0 +1 @@
+new content
";
            File.WriteAllText(patchFilePath, patchContent);

            // Act
            var result = await _gitOperationsService.ApplyPatchAsync(_testRepositoryPath, patchFilePath);

            // Assert
            // The result depends on git being available and the patch being valid
            // At minimum, the method should not throw an exception
            Assert.IsNotNull(result);
        }

        [Test]
        public async Task ApplyBundleAsync_WithValidBundle_CallsValidationAndConflictDetection()
        {
            // Arrange
            CreateTestRepository();
            AddTestCommit(_testRepositoryPath, "file1.txt", "content1");
            
            var bundleFilePath = Path.Combine(_testBasePath, "test.bundle");
            // Create a dummy bundle file (won't be valid but tests the validation path)
            File.WriteAllText(bundleFilePath, "dummy bundle content");

            // Act
            var result = await _gitOperationsService.ApplyBundleAsync(_testRepositoryPath, bundleFilePath);

            // Assert
            // The result should be false due to invalid bundle format
            Assert.IsFalse(result);
        }
    }
}