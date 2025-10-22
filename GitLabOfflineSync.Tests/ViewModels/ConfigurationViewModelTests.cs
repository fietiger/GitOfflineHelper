using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.ViewModels
{
    [TestFixture]
    public class ConfigurationViewModelTests
    {
        private Mock<IConfigurationManager> _mockConfigurationManager;
        private Mock<ILogger<ConfigurationViewModel>> _mockLogger;
        private ConfigurationViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _mockConfigurationManager = new Mock<IConfigurationManager>();
            _mockLogger = new Mock<ILogger<ConfigurationViewModel>>();

            // 设置默认的模拟行为
            _mockConfigurationManager
                .Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration
                {
                    OfflineRepositoryPath = @"C:\TestOffline",
                    OnlineRepositoryPath = @"C:\TestOnline",
                    GitLabRemoteUrl = "https://gitlab.com/test/repo.git",
                    RemovableMediaPaths = new List<string> { @"D:\", @"E:\" }
                });

            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _mockConfigurationManager
                .Setup(x => x.ValidateGitLabUrlAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _viewModel = new ConfigurationViewModel(_mockConfigurationManager.Object, _mockLogger.Object);
        }

        [Test]
        public void Constructor_WithNullConfigurationManager_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new ConfigurationViewModel(null, _mockLogger.Object));
        }

        [Test]
        public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new ConfigurationViewModel(_mockConfigurationManager.Object, null));
        }

        [Test]
        public void Constructor_WithValidParameters_ShouldInitializeProperties()
        {
            // Assert
            Assert.IsNotNull(_viewModel.SaveConfigurationCommand);
            Assert.IsNotNull(_viewModel.LoadConfigurationCommand);
            Assert.IsNotNull(_viewModel.BrowseOfflinePathCommand);
            Assert.IsNotNull(_viewModel.BrowseOnlinePathCommand);
            Assert.IsNotNull(_viewModel.AddMediaPathCommand);
            Assert.IsNotNull(_viewModel.RemoveMediaPathCommand);
            Assert.IsNotNull(_viewModel.ValidateAllCommand);
            Assert.IsNotNull(_viewModel.ResetToDefaultCommand);
            Assert.IsNotNull(_viewModel.RemovableMediaPaths);
        }

        [Test]
        public async Task LoadConfigurationAsync_ShouldSetPropertiesFromConfiguration()
        {
            // Act
            await _viewModel.LoadConfigurationAsync();

            // Assert
            Assert.AreEqual(@"C:\TestOffline", _viewModel.OfflineRepositoryPath);
            Assert.AreEqual(@"C:\TestOnline", _viewModel.OnlineRepositoryPath);
            Assert.AreEqual("https://gitlab.com/test/repo.git", _viewModel.GitLabRemoteUrl);
            Assert.AreEqual(2, _viewModel.RemovableMediaPaths.Count);
            Assert.Contains(@"D:\", _viewModel.RemovableMediaPaths.ToArray());
            Assert.Contains(@"E:\", _viewModel.RemovableMediaPaths.ToArray());
            Assert.IsFalse(_viewModel.HasChanges);
            Assert.IsFalse(_viewModel.IsLoading);
        }

        [Test]
        public async Task LoadConfigurationAsync_WhenExceptionThrown_ShouldSetErrorStatus()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.LoadConfigurationAsync())
                .ThrowsAsync(new InvalidOperationException("Test error"));

            // Act
            await _viewModel.LoadConfigurationAsync();

            // Assert
            Assert.IsTrue(_viewModel.StatusMessage.Contains("加载配置失败"));
            Assert.IsTrue(_viewModel.IsStatusError);
            Assert.IsFalse(_viewModel.IsLoading);
        }

        [Test]
        public async Task SaveConfigurationAsync_WithValidData_ShouldCallConfigurationManager()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = @"C:\TestOffline";
            _viewModel.OnlineRepositoryPath = @"C:\TestOnline";
            _viewModel.GitLabRemoteUrl = "https://gitlab.com/test/repo.git";
            _viewModel.HasChanges = true;

            // Act
            await _viewModel.SaveConfigurationAsync();

            // Assert
            _mockConfigurationManager.Verify(
                x => x.SaveConfigurationAsync(It.Is<AppConfiguration>(config =>
                    config.OfflineRepositoryPath == @"C:\TestOffline" &&
                    config.OnlineRepositoryPath == @"C:\TestOnline" &&
                    config.GitLabRemoteUrl == "https://gitlab.com/test/repo.git")),
                Times.Once);
            Assert.IsFalse(_viewModel.HasChanges);
            Assert.IsFalse(_viewModel.IsLoading);
        }

        [Test]
        public async Task SaveConfigurationAsync_WithInvalidData_ShouldNotSave()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(It.IsAny<string>()))
                .ReturnsAsync(false);

            _viewModel.OfflineRepositoryPath = @"C:\InvalidPath";
            _viewModel.HasChanges = true;

            // Act
            await _viewModel.SaveConfigurationAsync();

            // Assert
            _mockConfigurationManager.Verify(
                x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()),
                Times.Never);
            Assert.IsTrue(_viewModel.StatusMessage.Contains("配置验证失败"));
            Assert.IsTrue(_viewModel.IsStatusError);
        }

        [Test]
        public async Task SaveConfigurationAsync_WhenExceptionThrown_ShouldSetErrorStatus()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()))
                .ThrowsAsync(new InvalidOperationException("Test error"));

            _viewModel.OfflineRepositoryPath = @"C:\TestOffline";
            _viewModel.OnlineRepositoryPath = @"C:\TestOnline";
            _viewModel.GitLabRemoteUrl = "https://gitlab.com/test/repo.git";
            _viewModel.HasChanges = true;

            // Act
            await _viewModel.SaveConfigurationAsync();

            // Assert
            Assert.IsTrue(_viewModel.StatusMessage.Contains("保存配置失败"));
            Assert.IsTrue(_viewModel.IsStatusError);
            Assert.IsFalse(_viewModel.IsLoading);
        }

        [Test]
        public void AddMediaPath_WithValidPath_ShouldAddToCollection()
        {
            // Arrange
            _viewModel.NewMediaPath = @"F:\";

            // Act
            _viewModel.AddMediaPathCommand.Execute(null);

            // Assert
            Assert.Contains(@"F:\", _viewModel.RemovableMediaPaths.ToArray());
            Assert.IsEmpty(_viewModel.NewMediaPath);
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void AddMediaPath_WithEmptyPath_ShouldNotAdd()
        {
            // Arrange
            _viewModel.NewMediaPath = string.Empty;
            var initialCount = _viewModel.RemovableMediaPaths.Count;

            // Act
            _viewModel.AddMediaPathCommand.Execute(null);

            // Assert
            Assert.AreEqual(initialCount, _viewModel.RemovableMediaPaths.Count);
        }

        [Test]
        public void AddMediaPath_WithDuplicatePath_ShouldNotAdd()
        {
            // Arrange
            _viewModel.RemovableMediaPaths.Add(@"D:\");
            _viewModel.NewMediaPath = @"D:\";
            var initialCount = _viewModel.RemovableMediaPaths.Count;

            // Act
            _viewModel.AddMediaPathCommand.Execute(null);

            // Assert
            Assert.AreEqual(initialCount, _viewModel.RemovableMediaPaths.Count);
        }

        [Test]
        public void RemoveMediaPath_WithExistingPath_ShouldRemoveFromCollection()
        {
            // Arrange
            _viewModel.RemovableMediaPaths.Add(@"D:\");
            _viewModel.RemovableMediaPaths.Add(@"E:\");

            // Act
            _viewModel.RemoveMediaPathCommand.Execute(@"D:\");

            // Assert
            Assert.IsFalse(_viewModel.RemovableMediaPaths.Contains(@"D:\"));
            Assert.IsTrue(_viewModel.RemovableMediaPaths.Contains(@"E:\"));
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void RemoveMediaPath_WithNonExistingPath_ShouldNotChangeCollection()
        {
            // Arrange
            _viewModel.RemovableMediaPaths.Add(@"D:\");
            var initialCount = _viewModel.RemovableMediaPaths.Count;

            // Act
            _viewModel.RemoveMediaPathCommand.Execute(@"F:\");

            // Assert
            Assert.AreEqual(initialCount, _viewModel.RemovableMediaPaths.Count);
        }

        [Test]
        public async Task ValidateAllAsync_WithValidPaths_ShouldSetValidationMessages()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = @"C:\ValidOffline";
            _viewModel.OnlineRepositoryPath = @"C:\ValidOnline";
            _viewModel.GitLabRemoteUrl = "https://gitlab.com/valid/repo.git";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsTrue(_viewModel.IsOfflinePathValid);
            Assert.AreEqual("路径有效", _viewModel.OfflinePathValidationMessage);
            Assert.IsTrue(_viewModel.IsOnlinePathValid);
            Assert.AreEqual("路径有效", _viewModel.OnlinePathValidationMessage);
            Assert.IsTrue(_viewModel.IsGitLabUrlValid);
            Assert.AreEqual("URL格式有效", _viewModel.GitLabUrlValidationMessage);
        }

        [Test]
        public async Task ValidateAllAsync_WithInvalidPaths_ShouldSetErrorMessages()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(It.IsAny<string>()))
                .ReturnsAsync(false);
            _mockConfigurationManager
                .Setup(x => x.ValidateGitLabUrlAsync(It.IsAny<string>()))
                .ReturnsAsync(false);

            _viewModel.OfflineRepositoryPath = @"C:\InvalidOffline";
            _viewModel.OnlineRepositoryPath = @"C:\InvalidOnline";
            _viewModel.GitLabRemoteUrl = "invalid-url";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsFalse(_viewModel.IsOfflinePathValid);
            Assert.AreEqual("路径无效或不存在", _viewModel.OfflinePathValidationMessage);
            Assert.IsFalse(_viewModel.IsOnlinePathValid);
            Assert.AreEqual("路径无效或不存在", _viewModel.OnlinePathValidationMessage);
            Assert.IsFalse(_viewModel.IsGitLabUrlValid);
            Assert.AreEqual("URL格式无效", _viewModel.GitLabUrlValidationMessage);
        }

        [Test]
        public async Task ValidateAllAsync_WithEmptyPaths_ShouldSetEmptyErrorMessages()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = string.Empty;
            _viewModel.OnlineRepositoryPath = string.Empty;
            _viewModel.GitLabRemoteUrl = string.Empty;

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsFalse(_viewModel.IsOfflinePathValid);
            Assert.AreEqual("离线仓库路径不能为空", _viewModel.OfflinePathValidationMessage);
            Assert.IsFalse(_viewModel.IsOnlinePathValid);
            Assert.AreEqual("在线仓库路径不能为空", _viewModel.OnlinePathValidationMessage);
            Assert.IsFalse(_viewModel.IsGitLabUrlValid);
            Assert.AreEqual("GitLab URL不能为空", _viewModel.GitLabUrlValidationMessage);
        }

        [Test]
        public void ResetToDefault_ShouldClearAllProperties()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = @"C:\Test";
            _viewModel.OnlineRepositoryPath = @"C:\Test";
            _viewModel.GitLabRemoteUrl = "https://test.com";
            _viewModel.RemovableMediaPaths.Add(@"D:\");
            _viewModel.NewMediaPath = @"E:\";

            // Act
            _viewModel.ResetToDefaultCommand.Execute(null);

            // Assert
            Assert.IsEmpty(_viewModel.OfflineRepositoryPath);
            Assert.IsEmpty(_viewModel.OnlineRepositoryPath);
            Assert.IsEmpty(_viewModel.GitLabRemoteUrl);
            Assert.IsEmpty(_viewModel.RemovableMediaPaths);
            Assert.IsEmpty(_viewModel.NewMediaPath);
            Assert.IsTrue(_viewModel.HasChanges);
            Assert.AreEqual("已重置为默认配置", _viewModel.StatusMessage);
            Assert.IsFalse(_viewModel.IsStatusError);
        }

        [Test]
        public void PropertyChanged_OnOfflineRepositoryPath_ShouldSetHasChanges()
        {
            // Arrange
            _viewModel.HasChanges = false;

            // Act
            _viewModel.OfflineRepositoryPath = @"C:\NewPath";

            // Assert
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void PropertyChanged_OnOnlineRepositoryPath_ShouldSetHasChanges()
        {
            // Arrange
            _viewModel.HasChanges = false;

            // Act
            _viewModel.OnlineRepositoryPath = @"C:\NewPath";

            // Assert
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void PropertyChanged_OnGitLabRemoteUrl_ShouldSetHasChanges()
        {
            // Arrange
            _viewModel.HasChanges = false;

            // Act
            _viewModel.GitLabRemoteUrl = "https://new.gitlab.com";

            // Assert
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void SaveConfigurationCommand_CanExecute_WhenHasChangesAndNotLoading_ShouldReturnTrue()
        {
            // Arrange
            _viewModel.HasChanges = true;
            _viewModel.IsLoading = false;

            // Act & Assert
            Assert.IsTrue(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void SaveConfigurationCommand_CanExecute_WhenNoChanges_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.HasChanges = false;
            _viewModel.IsLoading = false;

            // Act & Assert
            Assert.IsFalse(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void SaveConfigurationCommand_CanExecute_WhenLoading_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.HasChanges = true;
            _viewModel.IsLoading = true;

            // Act & Assert
            Assert.IsFalse(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_CanExecute_WithValidPath_ShouldReturnTrue()
        {
            // Arrange
            _viewModel.NewMediaPath = @"F:\";

            // Act & Assert
            Assert.IsTrue(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_CanExecute_WithEmptyPath_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.NewMediaPath = string.Empty;

            // Act & Assert
            Assert.IsFalse(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_CanExecute_WithWhitespacePath_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.NewMediaPath = "   ";

            // Act & Assert
            Assert.IsFalse(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_CanExecute_WithDuplicatePath_ShouldReturnFalse()
        {
            // Arrange
            _viewModel.RemovableMediaPaths.Add(@"D:\");
            _viewModel.NewMediaPath = @"D:\";

            // Act & Assert
            Assert.IsFalse(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public async Task ValidationMethods_WhenExceptionThrown_ShouldSetErrorMessages()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(It.IsAny<string>()))
                .ThrowsAsync(new InvalidOperationException("Validation error"));

            _viewModel.OfflineRepositoryPath = @"C:\TestPath";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsFalse(_viewModel.IsOfflinePathValid);
            Assert.IsTrue(_viewModel.OfflinePathValidationMessage.Contains("验证失败"));
        }
    }
}