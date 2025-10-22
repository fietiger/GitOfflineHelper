using NUnit.Framework;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class SyncConfigurationTests
    {
        private SyncConfiguration _syncConfig;

        [SetUp]
        public void SetUp()
        {
            _syncConfig = new SyncConfiguration();
        }

        [Test]
        public void ValidateSyncConfiguration_WithDefaultValues_ReturnsValid()
        {
            // Act
            var result = _syncConfig.ValidateSyncConfiguration();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateSyncConfiguration_WithValidCustomValues_ReturnsValid()
        {
            // Arrange
            _syncConfig.PreferredSyncType = SyncFileType.Patch;
            _syncConfig.AutoDeleteProcessedFiles = true;
            _syncConfig.MaxSyncFileSize = 1073741824; // 1GB
            _syncConfig.DefaultSyncFolder = "custom_sync";

            // Act
            var result = _syncConfig.ValidateSyncConfiguration();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateSyncConfiguration_WithZeroMaxFileSize_ReturnsInvalid()
        {
            // Arrange
            _syncConfig.MaxSyncFileSize = 0;

            // Act
            var result = _syncConfig.ValidateSyncConfiguration();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("最大同步文件大小必须大于0"));
        }

        [Test]
        public void ValidateSyncConfiguration_WithNegativeMaxFileSize_ReturnsInvalid()
        {
            // Arrange
            _syncConfig.MaxSyncFileSize = -1;

            // Act
            var result = _syncConfig.ValidateSyncConfiguration();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("最大同步文件大小必须大于0"));
        }

        [Test]
        public void ValidateDefaultSyncFolder_WithValidName_ReturnsValid()
        {
            // Arrange
            _syncConfig.DefaultSyncFolder = "valid_folder_name";

            // Act
            var result = _syncConfig.ValidateDefaultSyncFolder();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateDefaultSyncFolder_WithEmptyName_ReturnsInvalid()
        {
            // Arrange
            _syncConfig.DefaultSyncFolder = "";

            // Act
            var result = _syncConfig.ValidateDefaultSyncFolder();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("默认同步文件夹名称不能为空"));
        }

        [Test]
        public void ValidateDefaultSyncFolder_WithInvalidCharacters_ReturnsInvalid()
        {
            // Arrange
            _syncConfig.DefaultSyncFolder = "invalid<>folder";

            // Act
            var result = _syncConfig.ValidateDefaultSyncFolder();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("包含非法字符"));
        }

        [Test]
        public void ValidateDefaultSyncFolder_WithPathSeparator_ReturnsInvalid()
        {
            // Arrange
            _syncConfig.DefaultSyncFolder = "folder/subfolder";

            // Act
            var result = _syncConfig.ValidateDefaultSyncFolder();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("不应包含路径分隔符"));
        }

        [TestCase(1024, "1.0 KB")]
        [TestCase(1048576, "1.0 MB")]
        [TestCase(1073741824, "1.0 GB")]
        [TestCase(2147483647, "2.0 GB")]
        [TestCase(512, "512 Bytes")]
        [TestCase(1536, "1.5 KB")]
        [TestCase(2621440, "2.5 MB")]
        public void GetFormattedMaxFileSize_WithDifferentSizes_ReturnsCorrectFormat(int size, string expected)
        {
            // Arrange
            _syncConfig.MaxSyncFileSize = size;

            // Act
            var result = _syncConfig.GetFormattedMaxFileSize();

            // Assert
            Assert.AreEqual(expected, result);
        }

        [Test]
        public void PreferredSyncType_DefaultValue_IsBundle()
        {
            // Assert
            Assert.AreEqual(SyncFileType.Bundle, _syncConfig.PreferredSyncType);
        }

        [Test]
        public void AutoDeleteProcessedFiles_DefaultValue_IsFalse()
        {
            // Assert
            Assert.IsFalse(_syncConfig.AutoDeleteProcessedFiles);
        }

        [Test]
        public void MaxSyncFileSize_DefaultValue_Is2GB()
        {
            // Assert
            Assert.AreEqual(2147483647, _syncConfig.MaxSyncFileSize);
        }

        [Test]
        public void DefaultSyncFolder_DefaultValue_IsSyncFiles()
        {
            // Assert
            Assert.AreEqual("sync_files", _syncConfig.DefaultSyncFolder);
        }
    }
}