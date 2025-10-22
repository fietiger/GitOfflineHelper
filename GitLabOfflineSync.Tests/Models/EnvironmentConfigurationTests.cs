using NUnit.Framework;
using GitLabOfflineSync.Models;
using System.IO;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class EnvironmentConfigurationTests
    {
        private EnvironmentConfiguration _envConfig;
        private string _testDirectory;

        [SetUp]
        public void SetUp()
        {
            _envConfig = new EnvironmentConfiguration();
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
        public void ValidateEnvironmentConfiguration_WithValidOfflineConfig_ReturnsValid()
        {
            // Arrange
            _envConfig.Name = "Offline Environment";
            _envConfig.RepositoryPath = _testDirectory;
            _envConfig.DefaultBranch = "main";
            _envConfig.IsOnlineEnvironment = false;

            // Act
            var result = _envConfig.ValidateEnvironmentConfiguration();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateEnvironmentConfiguration_WithValidOnlineConfig_ReturnsValid()
        {
            // Arrange
            _envConfig.Name = "Online Environment";
            _envConfig.RepositoryPath = _testDirectory;
            _envConfig.RemoteUrl = "https://gitlab.com/user/repo.git";
            _envConfig.DefaultBranch = "main";
            _envConfig.IsOnlineEnvironment = true;

            // Act
            var result = _envConfig.ValidateEnvironmentConfiguration();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateEnvironmentConfiguration_WithEmptyName_ReturnsInvalid()
        {
            // Arrange
            _envConfig.Name = "";
            _envConfig.RepositoryPath = _testDirectory;
            _envConfig.DefaultBranch = "main";

            // Act
            var result = _envConfig.ValidateEnvironmentConfiguration();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("环境名称不能为空"));
        }

        [Test]
        public void ValidateEnvironmentConfiguration_OnlineWithoutRemoteUrl_ReturnsInvalid()
        {
            // Arrange
            _envConfig.Name = "Online Environment";
            _envConfig.RepositoryPath = _testDirectory;
            _envConfig.RemoteUrl = "";
            _envConfig.DefaultBranch = "main";
            _envConfig.IsOnlineEnvironment = true;

            // Act
            var result = _envConfig.ValidateEnvironmentConfiguration();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("远程URL不能为空"));
        }

        [Test]
        public void ValidateRepositoryPath_WithValidPath_ReturnsValid()
        {
            // Arrange
            _envConfig.RepositoryPath = _testDirectory;

            // Act
            var result = _envConfig.ValidateRepositoryPath();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateRepositoryPath_WithEmptyPath_ReturnsInvalid()
        {
            // Arrange
            _envConfig.RepositoryPath = "";

            // Act
            var result = _envConfig.ValidateRepositoryPath();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("仓库路径不能为空"));
        }

        [Test]
        public void ValidateRepositoryPath_WithNonExistentPath_ReturnsInvalid()
        {
            // Arrange
            _envConfig.RepositoryPath = Path.Combine(_testDirectory, "nonexistent");

            // Act
            var result = _envConfig.ValidateRepositoryPath();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("不存在"));
        }

        [Test]
        public void ValidateRemoteUrl_WithValidHttpsUrl_ReturnsValid()
        {
            // Arrange
            _envConfig.RemoteUrl = "https://gitlab.com/user/repo.git";

            // Act
            var result = _envConfig.ValidateRemoteUrl();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateRemoteUrl_WithValidHttpUrl_ReturnsValid()
        {
            // Arrange
            _envConfig.RemoteUrl = "http://gitlab.example.com/user/repo.git";

            // Act
            var result = _envConfig.ValidateRemoteUrl();

            // Assert
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void ValidateRemoteUrl_WithEmptyUrl_ReturnsInvalid()
        {
            // Arrange
            _envConfig.RemoteUrl = "";

            // Act
            var result = _envConfig.ValidateRemoteUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("远程URL不能为空"));
        }

        [Test]
        public void ValidateRemoteUrl_WithInvalidFormat_ReturnsInvalid()
        {
            // Arrange
            _envConfig.RemoteUrl = "invalid-url";

            // Act
            var result = _envConfig.ValidateRemoteUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("远程URL格式错误"));
        }

        [Test]
        public void ValidateRemoteUrl_WithInvalidProtocol_ReturnsInvalid()
        {
            // Arrange
            _envConfig.RemoteUrl = "ftp://gitlab.com/user/repo.git";

            // Act
            var result = _envConfig.ValidateRemoteUrl();

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.That(result.ErrorMessage, Contains.Substring("HTTP或HTTPS协议"));
        }

        [TestCase("main", true)]
        [TestCase("develop", true)]
        [TestCase("feature/new-feature", true)]
        [TestCase("hotfix/bug-fix", true)]
        [TestCase("release/v1.0.0", true)]
        [TestCase("", false)]
        [TestCase("invalid branch name", false)]
        [TestCase("/invalid", false)]
        [TestCase("invalid/", false)]
        [TestCase("invalid//branch", false)]
        public void ValidateEnvironmentConfiguration_WithDifferentBranchNames_ReturnsExpectedResult(string branchName, bool expectedValid)
        {
            // Arrange
            _envConfig.Name = "Test Environment";
            _envConfig.RepositoryPath = _testDirectory;
            _envConfig.DefaultBranch = branchName;
            _envConfig.IsOnlineEnvironment = false;

            // Act
            var result = _envConfig.ValidateEnvironmentConfiguration();

            // Assert
            Assert.AreEqual(expectedValid, result.IsValid);
            if (!expectedValid)
            {
                Assert.That(result.ErrorMessage, Is.Not.Empty);
            }
        }
    }
}