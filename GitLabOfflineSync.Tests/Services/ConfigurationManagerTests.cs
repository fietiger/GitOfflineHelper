using NUnit.Framework;
using Microsoft.Extensions.Logging;
using Moq;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.Models;
using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class ConfigurationManagerTests
    {
        private ConfigurationManager _configManager;
        private Mock<ILogger<ConfigurationManager>> _mockLogger;
        private string _testConfigDirectory;
        private string _testConfigFilePath;

        [SetUp]
        public void SetUp()
        {
            _mockLogger = new Mock<ILogger<ConfigurationManager>>();
            
            // 创建测试配置目录
            _testConfigDirectory = Path.Combine(Path.GetTempPath(), "GitLabOfflineSyncTest", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testConfigDirectory);
            
            _testConfigFilePath = Path.Combine(_testConfigDirectory, "appsettings.json");
            
            // 使用自定义配置目录创建ConfigurationManager
            _configManager = new ConfigurationManager(_mockLogger.Object, _testConfigDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testConfigDirectory))
            {
                Directory.Delete(_testConfigDirectory, true);
            }
        }

        [Test]
        public async Task LoadConfigurationAsync_WithNonExistentFile_ReturnsDefaultConfiguration()
        {
            // Act
            var result = await _configManager.LoadConfigurationAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1.0", result.ConfigVersion);
            Assert.AreEqual(string.Empty, result.OfflineRepositoryPath);
            Assert.AreEqual(string.Empty, result.OnlineRepositoryPath);
            Assert.AreEqual(string.Empty, result.GitLabRemoteUrl);
            Assert.IsNotNull(result.RemovableMediaPaths);
        }

        [Test]
        public async Task SaveConfigurationAsync_WithValidConfiguration_SavesSuccessfully()
        {
            // Arrange
            var config = new AppConfiguration
            {
                OfflineRepositoryPath = "C:\\offline\\repo",
                OnlineRepositoryPath = "C:\\online\\repo",
                GitLabRemoteUrl = "https://gitlab.com/user/repo.git",
                ConfigVersion = "1.0"
            };

            // Act
            await _configManager.SaveConfigurationAsync(config);

            // Assert - 验证配置被保存（通过重新加载验证）
            var loadedConfig = await _configManager.LoadConfigurationAsync();
            Assert.AreEqual(config.OfflineRepositoryPath, loadedConfig.OfflineRepositoryPath);
            Assert.AreEqual(config.OnlineRepositoryPath, loadedConfig.OnlineRepositoryPath);
            Assert.AreEqual(config.GitLabRemoteUrl, loadedConfig.GitLabRemoteUrl);
        }

        [Test]
        public void SaveConfigurationAsync_WithNullConfiguration_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.ThrowsAsync<ArgumentNullException>(async () => 
                await _configManager.SaveConfigurationAsync(null));
        }

        [Test]
        public async Task ValidateRepositoryPathAsync_WithValidPath_ReturnsTrue()
        {
            // Arrange
            var validPath = _testConfigDirectory; // 使用已存在的测试目录

            // Act
            var result = await _configManager.ValidateRepositoryPathAsync(validPath);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidateRepositoryPathAsync_WithEmptyPath_ReturnsFalse()
        {
            // Act
            var result = await _configManager.ValidateRepositoryPathAsync("");

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateRepositoryPathAsync_WithNullPath_ReturnsFalse()
        {
            // Act
            var result = await _configManager.ValidateRepositoryPathAsync(null);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateRepositoryPathAsync_WithNonExistentPath_ReturnsFalse()
        {
            // Arrange
            var nonExistentPath = Path.Combine(_testConfigDirectory, "nonexistent");

            // Act
            var result = await _configManager.ValidateRepositoryPathAsync(nonExistentPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithValidHttpsUrl_ReturnsTrue()
        {
            // Arrange
            var validUrl = "https://gitlab.com/user/repo.git";

            // Act
            var result = await _configManager.ValidateGitLabUrlAsync(validUrl);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithValidHttpUrl_ReturnsTrue()
        {
            // Arrange
            var validUrl = "http://gitlab.example.com/user/repo.git";

            // Act
            var result = await _configManager.ValidateGitLabUrlAsync(validUrl);

            // Assert
            Assert.IsTrue(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithEmptyUrl_ReturnsFalse()
        {
            // Act
            var result = await _configManager.ValidateGitLabUrlAsync("");

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithNullUrl_ReturnsFalse()
        {
            // Act
            var result = await _configManager.ValidateGitLabUrlAsync(null);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithInvalidUrl_ReturnsFalse()
        {
            // Arrange
            var invalidUrl = "invalid-url";

            // Act
            var result = await _configManager.ValidateGitLabUrlAsync(invalidUrl);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task ValidateGitLabUrlAsync_WithInvalidProtocol_ReturnsFalse()
        {
            // Arrange
            var invalidUrl = "ftp://gitlab.com/user/repo.git";

            // Act
            var result = await _configManager.ValidateGitLabUrlAsync(invalidUrl);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task LoadConfigurationAsync_WithInvalidJsonFile_ReturnsDefaultConfiguration()
        {
            // Arrange
            var invalidJson = "{ invalid json content";
            await File.WriteAllTextAsync(_testConfigFilePath, invalidJson);

            // Act
            var result = await _configManager.LoadConfigurationAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1.0", result.ConfigVersion);
        }

        [Test]
        public async Task LoadConfigurationAsync_WithEmptyFile_ReturnsDefaultConfiguration()
        {
            // Arrange
            await File.WriteAllTextAsync(_testConfigFilePath, "");

            // Act
            var result = await _configManager.LoadConfigurationAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1.0", result.ConfigVersion);
        }

        [Test]
        public async Task LoadConfigurationAsync_WithOldVersionConfig_MigratesConfiguration()
        {
            // Arrange
            var oldConfig = new AppConfiguration
            {
                OfflineRepositoryPath = "C:\\old\\offline",
                OnlineRepositoryPath = "C:\\old\\online",
                GitLabRemoteUrl = "https://old.gitlab.com/repo.git",
                ConfigVersion = "0.9"
            };
            var oldConfigJson = JsonConvert.SerializeObject(oldConfig, Formatting.Indented);
            await File.WriteAllTextAsync(_testConfigFilePath, oldConfigJson);

            // Act
            var result = await _configManager.LoadConfigurationAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1.0", result.ConfigVersion);
            Assert.AreEqual(oldConfig.OfflineRepositoryPath, result.OfflineRepositoryPath);
            Assert.AreEqual(oldConfig.OnlineRepositoryPath, result.OnlineRepositoryPath);
            Assert.AreEqual(oldConfig.GitLabRemoteUrl, result.GitLabRemoteUrl);
        }

        [Test]
        public async Task SaveConfigurationAsync_CreatesBackupFile()
        {
            // Arrange
            var initialConfig = new AppConfiguration
            {
                OfflineRepositoryPath = "C:\\initial\\repo",
                ConfigVersion = "1.0"
            };
            await _configManager.SaveConfigurationAsync(initialConfig);

            var updatedConfig = new AppConfiguration
            {
                OfflineRepositoryPath = "C:\\updated\\repo",
                ConfigVersion = "1.0"
            };

            // Act
            await _configManager.SaveConfigurationAsync(updatedConfig);

            // Assert
            var backupFiles = Directory.GetFiles(_testConfigDirectory, "*.backup.*");
            Assert.IsTrue(backupFiles.Length > 0, "应该创建备份文件");
        }

        [Test]
        public async Task ValidateRepositoryPathAsync_WithPathTraversalAttack_ReturnsFalse()
        {
            // Arrange
            var maliciousPath = _testConfigDirectory + "\\..\\..\\nonexistent";

            // Act
            var result = await _configManager.ValidateRepositoryPathAsync(maliciousPath);

            // Assert
            Assert.IsFalse(result);
        }

        [Test]
        public async Task LoadConfigurationAsync_WithNullJsonContent_ReturnsDefaultConfiguration()
        {
            // Arrange
            await File.WriteAllTextAsync(_testConfigFilePath, "null");

            // Act
            var result = await _configManager.LoadConfigurationAsync();

            // Assert
            Assert.IsNotNull(result);
            Assert.AreEqual("1.0", result.ConfigVersion);
        }

        [Test]
        public async Task SaveConfigurationAsync_SetsCorrectConfigVersion()
        {
            // Arrange
            var config = new AppConfiguration
            {
                OfflineRepositoryPath = "C:\\test\\repo",
                ConfigVersion = "0.5" // 旧版本
            };

            // Act
            await _configManager.SaveConfigurationAsync(config);

            // Assert
            var savedConfig = await _configManager.LoadConfigurationAsync();
            Assert.AreEqual("1.0", savedConfig.ConfigVersion);
        }    }

}