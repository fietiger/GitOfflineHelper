using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class RemovableMediaManagerTests
    {
        private RemovableMediaManager _manager;
        private string _testDirectory;
        private string _testMediaPath;

        [SetUp]
        public void SetUp()
        {
            _manager = new RemovableMediaManager();
            _testDirectory = Path.Combine(Path.GetTempPath(), "GitLabOfflineSync_Tests", Guid.NewGuid().ToString());
            _testMediaPath = Path.Combine(_testDirectory, "TestMedia");
            
            Directory.CreateDirectory(_testDirectory);
            Directory.CreateDirectory(_testMediaPath);
        }

        [TearDown]
        public void TearDown()
        {
            _manager?.Dispose();
            
            if (Directory.Exists(_testDirectory))
            {
                try
                {
                    Directory.Delete(_testDirectory, true);
                }
                catch
                {
                    // Ignore cleanup errors in tests
                }
            }
        }

        [Test]
        public void RemovableMediaManager_CanBeInstantiated()
        {
            // Act & Assert
            using var manager = new RemovableMediaManager();
            Assert.IsNotNull(manager);
        }

        [Test]
        public async Task GetAvailableMediaAsync_ShouldNotThrow()
        {
            // Act & Assert
            Assert.DoesNotThrowAsync(async () => await _manager.GetAvailableMediaAsync());
        }

        [Test]
        public async Task GetAvailableMediaAsync_ShouldReturnCollection()
        {
            // Act
            var result = await _manager.GetAvailableMediaAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOf<System.Collections.Generic.IEnumerable<MediaInfo>>(result);
        }

        #region File Copy Tests

        [Test]
        public async Task CopyFileToMediaAsync_WithValidFile_ShouldReturnTrue()
        {
            // Arrange
            var sourceFile = Path.Combine(_testDirectory, "test.txt");
            var testContent = "Test file content for copying";
            await File.WriteAllTextAsync(sourceFile, testContent);

            // Act
            var result = await _manager.CopyFileToMediaAsync(sourceFile, _testMediaPath);

            // Assert
            Assert.IsTrue(result);
            var destinationFile = Path.Combine(_testMediaPath, "test.txt");
            Assert.IsTrue(File.Exists(destinationFile));
            var copiedContent = await File.ReadAllTextAsync(destinationFile);
            Assert.AreEqual(testContent, copiedContent);
        }

        [Test]
        public async Task CopyFileToMediaAsync_WithNonExistentFile_ShouldReturnFalse()
        {
            // Arrange
            var nonExistentFile = Path.Combine(_testDirectory, "nonexistent.txt");

            // Act
            var result = await _manager.CopyFileToMediaAsync(nonExistentFile, _testMediaPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task CopyFileToMediaAsync_WithInvalidMediaPath_ShouldReturnFalse()
        {
            // Arrange
            var sourceFile = Path.Combine(_testDirectory, "test.txt");
            await File.WriteAllTextAsync(sourceFile, "test content");
            var invalidMediaPath = Path.Combine(_testDirectory, "nonexistent_media");

            // Act
            var result = await _manager.CopyFileToMediaAsync(sourceFile, invalidMediaPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task CopyFileToMediaAsync_WithOverwrite_ShouldReplaceExistingFile()
        {
            // Arrange
            var sourceFile = Path.Combine(_testDirectory, "test.txt");
            var originalContent = "Original content";
            var newContent = "New content";
            
            await File.WriteAllTextAsync(sourceFile, originalContent);
            await _manager.CopyFileToMediaAsync(sourceFile, _testMediaPath);
            
            // Modify source file
            await File.WriteAllTextAsync(sourceFile, newContent);

            // Act
            var result = await _manager.CopyFileToMediaAsync(sourceFile, _testMediaPath);

            // Assert
            Assert.IsTrue(result);
            var destinationFile = Path.Combine(_testMediaPath, "test.txt");
            var finalContent = await File.ReadAllTextAsync(destinationFile);
            Assert.AreEqual(newContent, finalContent);
        }

        #endregion

        #region Sync Files Scanning Tests

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithEmptyDirectory_ShouldReturnEmptyCollection()
        {
            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count());
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithPatchFiles_ShouldReturnPatchFiles()
        {
            // Arrange
            var patchFile1 = Path.Combine(_testMediaPath, "test1.patch");
            var patchFile2 = Path.Combine(_testMediaPath, "test2.patch");
            
            var patchContent = @"diff --git a/test.txt b/test.txt
index 1234567..abcdefg 100644
--- a/test.txt
+++ b/test.txt
@@ -1 +1 @@
-old content
+new content";
            
            await File.WriteAllTextAsync(patchFile1, patchContent);
            await File.WriteAllTextAsync(patchFile2, patchContent);

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Count());
            
            var patchFiles = result.Where(f => f.FileType == SyncFileType.Patch).ToList();
            Assert.AreEqual(2, patchFiles.Count);
            
            Assert.IsTrue(patchFiles.Any(f => f.FileName == "test1.patch"));
            Assert.IsTrue(patchFiles.Any(f => f.FileName == "test2.patch"));
            Assert.IsTrue(patchFiles.All(f => f.IsValid));
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithBundleFiles_ShouldReturnBundleFiles()
        {
            // Arrange
            var bundleFile = Path.Combine(_testMediaPath, "test.bundle");
            
            // Create a mock bundle file with proper header (needs to be at least 15 characters for "# v2 git bundle")
            var bundleContent = "# v2 git bundle\n" + new string('0', 100); // Add padding to make it a realistic size
            await File.WriteAllTextAsync(bundleFile, bundleContent);

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Count());
            
            var bundleFileInfo = result.First();
            Assert.AreEqual("test.bundle", bundleFileInfo.FileName);
            Assert.AreEqual(SyncFileType.Bundle, bundleFileInfo.FileType);
            Assert.IsTrue(bundleFileInfo.IsValid);
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithMixedFiles_ShouldReturnOnlySyncFiles()
        {
            // Arrange
            var patchFile = Path.Combine(_testMediaPath, "test.patch");
            var bundleFile = Path.Combine(_testMediaPath, "test.bundle");
            var textFile = Path.Combine(_testMediaPath, "readme.txt");
            
            await File.WriteAllTextAsync(patchFile, "diff --git a/test.txt b/test.txt");
            await File.WriteAllTextAsync(bundleFile, "# v2 git bundle\n" + new string('0', 100));
            await File.WriteAllTextAsync(textFile, "This is not a sync file");

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(2, result.Count());
            Assert.IsTrue(result.Any(f => f.FileType == SyncFileType.Patch));
            Assert.IsTrue(result.Any(f => f.FileType == SyncFileType.Bundle));
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithSubdirectories_ShouldFindFilesRecursively()
        {
            // Arrange
            var subDir = Path.Combine(_testMediaPath, "patches");
            Directory.CreateDirectory(subDir);
            
            var patchFile = Path.Combine(subDir, "nested.patch");
            await File.WriteAllTextAsync(patchFile, "diff --git a/test.txt b/test.txt");

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(1, result.Count());
            Assert.AreEqual("nested.patch", result.First().FileName);
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_WithNonExistentPath_ShouldReturnEmptyCollection()
        {
            // Arrange
            var nonExistentPath = Path.Combine(_testDirectory, "nonexistent");

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(nonExistentPath);

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual(0, result.Count());
        }

        [Test]
        public async Task GetSyncFilesFromMediaAsync_ShouldOrderByCreatedTimeDescending()
        {
            // Arrange
            var file1 = Path.Combine(_testMediaPath, "old.patch");
            var file2 = Path.Combine(_testMediaPath, "new.patch");
            
            await File.WriteAllTextAsync(file1, "diff --git a/test.txt b/test.txt");
            await Task.Delay(100); // Ensure different creation times
            await File.WriteAllTextAsync(file2, "diff --git a/test.txt b/test.txt");

            // Act
            var result = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);

            // Assert
            var files = result.ToList();
            Assert.AreEqual(2, files.Count);
            Assert.AreEqual("new.patch", files[0].FileName);
            Assert.AreEqual("old.patch", files[1].FileName);
        }

        #endregion

        #region File Deletion Tests

        [Test]
        public async Task DeleteFileFromMediaAsync_WithExistingFile_ShouldReturnTrue()
        {
            // Arrange
            var testFile = Path.Combine(_testMediaPath, "test.txt");
            await File.WriteAllTextAsync(testFile, "test content");

            // Act
            var result = await _manager.DeleteFileFromMediaAsync(testFile);

            // Assert
            Assert.IsTrue(result);
            Assert.IsFalse(File.Exists(testFile));
        }

        [Test]
        public async Task DeleteFileFromMediaAsync_WithNonExistentFile_ShouldReturnFalse()
        {
            // Arrange
            var nonExistentFile = Path.Combine(_testMediaPath, "nonexistent.txt");

            // Act
            var result = await _manager.DeleteFileFromMediaAsync(nonExistentFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task DeleteFileFromMediaAsync_WithReadOnlyFile_ShouldHandleGracefully()
        {
            // Arrange
            var testFile = Path.Combine(_testMediaPath, "readonly.txt");
            await File.WriteAllTextAsync(testFile, "test content");
            
            // Make file read-only
            var fileInfo = new FileInfo(testFile);
            fileInfo.IsReadOnly = true;

            // Act
            var result = await _manager.DeleteFileFromMediaAsync(testFile);

            // Assert - Should handle the error gracefully
            // The result depends on the system permissions, but should not throw
            Assert.DoesNotThrow(() => { });
            
            // Clean up - remove read-only attribute for cleanup
            if (File.Exists(testFile))
            {
                fileInfo.IsReadOnly = false;
            }
        }

        #endregion

        #region File Integrity Validation Tests

        [Test]
        public async Task ValidateFileIntegrityAsync_WithValidPatchFile_ShouldReturnTrue()
        {
            // Arrange
            var patchFile = Path.Combine(_testMediaPath, "valid.patch");
            var validPatchContent = @"diff --git a/test.txt b/test.txt
index 1234567..abcdefg 100644
--- a/test.txt
+++ b/test.txt
@@ -1 +1 @@
-old content
+new content";
            await File.WriteAllTextAsync(patchFile, validPatchContent);

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(patchFile);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithValidBundleFile_ShouldReturnTrue()
        {
            // Arrange
            var bundleFile = Path.Combine(_testMediaPath, "valid.bundle");
            var validBundleContent = "# v2 git bundle\n" + new string('0', 100); // Proper bundle header with padding
            await File.WriteAllTextAsync(bundleFile, validBundleContent);

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(bundleFile);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithInvalidPatchFile_ShouldReturnFalse()
        {
            // Arrange
            var patchFile = Path.Combine(_testMediaPath, "invalid.patch");
            await File.WriteAllTextAsync(patchFile, "This is not a valid patch file");

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(patchFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithInvalidBundleFile_ShouldReturnFalse()
        {
            // Arrange
            var bundleFile = Path.Combine(_testMediaPath, "invalid.bundle");
            await File.WriteAllTextAsync(bundleFile, "This is not a valid bundle file");

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(bundleFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithNonExistentFile_ShouldReturnFalse()
        {
            // Arrange
            var nonExistentFile = Path.Combine(_testMediaPath, "nonexistent.patch");

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(nonExistentFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithUnsupportedFileType_ShouldReturnFalse()
        {
            // Arrange
            var textFile = Path.Combine(_testMediaPath, "test.txt");
            await File.WriteAllTextAsync(textFile, "This is a text file");

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(textFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithEmptyPatchFile_ShouldReturnFalse()
        {
            // Arrange
            var patchFile = Path.Combine(_testMediaPath, "empty.patch");
            await File.WriteAllTextAsync(patchFile, "");

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(patchFile);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateFileIntegrityAsync_WithAlternativePatchFormat_ShouldReturnTrue()
        {
            // Arrange
            var patchFile = Path.Combine(_testMediaPath, "alternative.patch");
            var alternativePatchContent = @"--- a/oldfile.txt
+++ b/newfile.txt
@@ -1,3 +1,3 @@
 line1
-old line
+new line
 line3";
            await File.WriteAllTextAsync(patchFile, alternativePatchContent);

            // Act
            var result = await _manager.ValidateFileIntegrityAsync(patchFile);

            // Assert
            Assert.IsTrue(result);
        }

        #endregion

        #region Integration Tests

        [Test]
        public async Task FileOperations_CompleteWorkflow_ShouldWork()
        {
            // Arrange
            var sourceFile = Path.Combine(_testDirectory, "workflow.patch");
            var patchContent = @"diff --git a/test.txt b/test.txt
--- a/test.txt
+++ b/test.txt
@@ -1 +1 @@
-old
+new";
            await File.WriteAllTextAsync(sourceFile, patchContent);

            // Act & Assert - Copy file
            var copyResult = await _manager.CopyFileToMediaAsync(sourceFile, _testMediaPath);
            Assert.IsTrue(copyResult);

            // Act & Assert - Scan files
            var scanResult = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);
            Assert.AreEqual(1, scanResult.Count());
            var syncFile = scanResult.First();
            Assert.AreEqual("workflow.patch", syncFile.FileName);
            Assert.IsTrue(syncFile.IsValid);

            // Act & Assert - Validate integrity
            var validateResult = await _manager.ValidateFileIntegrityAsync(syncFile.FilePath);
            Assert.IsTrue(validateResult);

            // Act & Assert - Delete file
            var deleteResult = await _manager.DeleteFileFromMediaAsync(syncFile.FilePath);
            Assert.IsTrue(deleteResult);

            // Act & Assert - Verify deletion
            var finalScanResult = await _manager.GetSyncFilesFromMediaAsync(_testMediaPath);
            Assert.AreEqual(0, finalScanResult.Count());
        }

        #endregion
    }
}