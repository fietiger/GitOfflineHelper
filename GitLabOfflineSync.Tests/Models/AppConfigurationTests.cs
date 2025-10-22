using NUnit.Framework;
using GitLabOfflineSync.Models;
using System.Collections.Generic;
using System.IO;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class AppConfigurationTests
    {
        private AppConfiguration _appConfig;
        private string _testDirectory;

        [SetUp]
        public void SetUp()
        {
            _appConfig = new AppConfiguration();
            _testDirectory = Path.Combine(Path.GetTempPath(), "GitLabOfflineSyncTest");
            Directory.CreateDirectory(_testDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_testDirectory))
            {
                Directory.Delete(_testDirectory, true);
            }
        }

        [Test]
        public void ValidateOfflineRepositoryPath_WithValidPath_ReturnsValid()
        {
            // Arrange
            _appConfig.OfflineRepositoryPath = _testDirectory;

            // Act
            var result = _appConfig.ValidateOfflineRepositoryPath();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateOfflineRepositoryPath_WithEmptyPath_ReturnsInvalid()
        {
            // Arrange
            _appConfig.OfflineRepositoryPath = "";

            // Act
            var result = _appConfig.ValidateOfflineRepositoryPath();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("离线仓库路径不能为空"));
        }

        [Test]
        public void ValidateOfflineRepositoryPath_WithNonExistentPath_ReturnsInvalid()
        {
            // Arrange
            _appConfig.OfflineRepositoryPath = Path.Combine(_testDirectory, "nonexistent");

            // Act
            var result = _appConfig.ValidateOfflineRepositoryPath();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("不存在"));
        }

        [Test]
        public void ValidateOnlineRepositoryPath_WithValidPath_ReturnsValid()
        {
            // Arrange
            _appConfig.OnlineRepositoryPath = _testDirectory;

            // Act
            var result = _appConfig.ValidateOnlineRepositoryPath();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateGitLabUrl_WithValidHttpsUrl_ReturnsValid()
        {
            // Arrange
            _appConfig.GitLabRemoteUrl = "https://gitlab.com/user/repo.git";

            // Act
            var result = _appConfig.ValidateGitLabUrl();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateGitLabUrl_WithValidHttpUrl_ReturnsValid()
        {
            // Arrange
            _appConfig.GitLabRemoteUrl = "http://gitlab.example.com/user/repo.git";

            // Act
            var result = _appConfig.ValidateGitLabUrl();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateGitLabUrl_WithEmptyUrl_ReturnsInvalid()
        {
            // Arrange
            _appConfig.GitLabRemoteUrl = "";

            // Act
            var result = _appConfig.ValidateGitLabUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("不能为空"));
        }

        [Test]
        public void ValidateGitLabUrl_WithInvalidFormat_ReturnsInvalid()
        {
            // Arrange
            _appConfig.GitLabRemoteUrl = "invalid-url";

            // Act
            var result = _appConfig.ValidateGitLabUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("URL格式错误"));
        }

        [Test]
        public void ValidateGitLabUrl_WithInvalidProtocol_ReturnsInvalid()
        {
            // Arrange
            _appConfig.GitLabRemoteUrl = "ftp://gitlab.com/user/repo.git";

            // Act
            var result = _appConfig.ValidateGitLabUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("HTTP或HTTPS协议"));
        }

        [Test]
        public void ValidateRemovableMediaPaths_WithValidPaths_ReturnsValid()
        {
            // Arrange
            _appConfig.RemovableMediaPaths = new List<string> { _testDirectory };

            // Act
            var result = _appConfig.ValidateRemovableMediaPaths();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateRemovableMediaPaths_WithEmptyList_ReturnsValid()
        {
            // Arrange
            _appConfig.RemovableMediaPaths = new List<string>();

            // Act
            var result = _appConfig.ValidateRemovableMediaPaths();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateRemovableMediaPaths_WithNullList_InitializesAndReturnsValid()
        {
            // Arrange
            _appConfig.RemovableMediaPaths = null;

            // Act
            var result = _appConfig.ValidateRemovableMediaPaths();

            // Assert
            Assert.IsTrue(result.IsValid);
            Assert.IsNotNull(_appConfig.RemovableMediaPaths);
        }

        [Test]
        public void ValidateConfiguration_WithAllValidData_ReturnsValid()
        {
            // Arrange
            _appConfig.OfflineRepositoryPath = _testDirectory;
            _appConfig.OnlineRepositoryPath = _testDirectory;
            _appConfig.GitLabRemoteUrl = "https://gitlab.com/user/repo.git";
            _appConfig.RemovableMediaPaths = new List<string> { _testDirectory };

            // Act
            var result = _appConfig.ValidateConfiguration();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateConfiguration_WithInvalidData_ReturnsInvalid()
        {
            // Arrange
            _appConfig.OfflineRepositoryPath = "";
            _appConfig.OnlineRepositoryPath = "";
            _appConfig.GitLabRemoteUrl = "invalid-url";

            // Act
            var result = _appConfig.ValidateConfiguration();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("离线仓库路径不能为空"));
        }
    }
}