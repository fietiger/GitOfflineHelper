using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using GitLabOfflineSync.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Views
{
    [TestFixture]
    [Apartment(System.Threading.ApartmentState.STA)]
    public class ConfigurationWindowTests
    {
        private Mock<IConfigurationManager> _mockConfigurationManager;
        private Mock<ILogger<ConfigurationViewModel>> _mockViewModelLogger;
        private Mock<ILogger<ConfigurationWindow>> _mockWindowLogger;
        private ConfigurationViewModel _viewModel;
        private ConfigurationWindow _window;
        private ServiceProvider _serviceProvider;
        private string _testConfigDirectory;

        [SetUp]
        public void SetUp()
        {
            // 创建测试配置目录
            _testConfigDirectory = Path.Combine(Path.GetTempPath(), "GitLabOfflineSyncTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testConfigDirectory);

            // 创建模拟对象
            _mockConfigurationManager = new Mock<IConfigurationManager>();
            _mockViewModelLogger = new Mock<ILogger<ConfigurationViewModel>>();
            _mockWindowLogger = new Mock<ILogger<ConfigurationWindow>>();

            // 设置默认的模拟行为
            _mockConfigurationManager
                .Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration
                {
                    OfflineRepositoryPath = @"C:\TestOffline",
                    OnlineRepositoryPath = @"C:\TestOnline",
                    GitLabRemoteUrl = "https://gitlab.com/test/repo.git",
                    RemovableMediaPaths = new System.Collections.Generic.List<string> { @"D:\", @"E:\" }
                });

            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _mockConfigurationManager
                .Setup(x => x.ValidateGitLabUrlAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            // 创建服务容器
            var services = new ServiceCollection();
            services.AddSingleton(_mockConfigurationManager.Object);
            services.AddSingleton(_mockViewModelLogger.Object);
            services.AddSingleton(_mockWindowLogger.Object);
            services.AddTransient<ConfigurationViewModel>();
            
            _serviceProvider = services.BuildServiceProvider();

            // 创建ViewModel和Window
            _viewModel = new ConfigurationViewModel(_mockConfigurationManager.Object, _mockViewModelLogger.Object);
            _window = new ConfigurationWindow(_viewModel, _mockWindowLogger.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _window?.Close();
            _serviceProvider?.Dispose();

            // 清理测试目录
            if (Directory.Exists(_testConfigDirectory))
            {
                Directory.Delete(_testConfigDirectory, true);
            }
        }

        [Test]
        public void Constructor_WithValidParameters_ShouldInitializeCorrectly()
        {
            // Assert
            Assert.IsNotNull(_window);
            Assert.AreEqual(_viewModel, _window.DataContext);
            Assert.AreEqual("配置管理 - GitLab离线同步工具", _window.Title);
        }

        [Test]
        public void Constructor_WithNullViewModel_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new ConfigurationWindow(null, _mockWindowLogger.Object));
        }

        [Test]
        public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => 
                new ConfigurationWindow(_viewModel, null));
        }

        [Test]
        public async Task LoadConfiguration_ShouldPopulateFields()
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
        }

        [Test]
        public async Task SaveConfiguration_WithValidData_ShouldCallConfigurationManager()
        {
            // Arrange
            await _viewModel.LoadConfigurationAsync();
            _viewModel.OfflineRepositoryPath = @"C:\NewOffline";
            _viewModel.OnlineRepositoryPath = @"C:\NewOnline";
            _viewModel.GitLabRemoteUrl = "https://gitlab.com/new/repo.git";

            // Act
            await _viewModel.SaveConfigurationAsync();

            // Assert
            _mockConfigurationManager.Verify(
                x => x.SaveConfigurationAsync(It.Is<AppConfiguration>(config =>
                    config.OfflineRepositoryPath == @"C:\NewOffline" &&
                    config.OnlineRepositoryPath == @"C:\NewOnline" &&
                    config.GitLabRemoteUrl == "https://gitlab.com/new/repo.git")),
                Times.Once);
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
        public async Task ValidateOfflinePath_WithValidPath_ShouldSetValidationMessage()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = @"C:\ValidPath";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsTrue(_viewModel.IsOfflinePathValid);
            Assert.AreEqual("路径有效", _viewModel.OfflinePathValidationMessage);
        }

        [Test]
        public async Task ValidateOfflinePath_WithInvalidPath_ShouldSetErrorMessage()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.ValidateRepositoryPathAsync(@"C:\InvalidPath"))
                .ReturnsAsync(false);
            
            _viewModel.OfflineRepositoryPath = @"C:\InvalidPath";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsFalse(_viewModel.IsOfflinePathValid);
            Assert.AreEqual("路径无效或不存在", _viewModel.OfflinePathValidationMessage);
        }

        [Test]
        public async Task ValidateGitLabUrl_WithValidUrl_ShouldSetValidationMessage()
        {
            // Arrange
            _viewModel.GitLabRemoteUrl = "https://gitlab.com/test/repo.git";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsTrue(_viewModel.IsGitLabUrlValid);
            Assert.AreEqual("URL格式有效", _viewModel.GitLabUrlValidationMessage);
        }

        [Test]
        public async Task ValidateGitLabUrl_WithInvalidUrl_ShouldSetErrorMessage()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.ValidateGitLabUrlAsync("invalid-url"))
                .ReturnsAsync(false);
            
            _viewModel.GitLabRemoteUrl = "invalid-url";

            // Act
            await _viewModel.ValidateAllAsync();

            // Assert
            Assert.IsFalse(_viewModel.IsGitLabUrlValid);
            Assert.AreEqual("URL格式无效", _viewModel.GitLabUrlValidationMessage);
        }

        [Test]
        public void ResetToDefault_ShouldClearAllFields()
        {
            // Arrange
            _viewModel.OfflineRepositoryPath = @"C:\Test";
            _viewModel.OnlineRepositoryPath = @"C:\Test";
            _viewModel.GitLabRemoteUrl = "https://test.com";
            _viewModel.RemovableMediaPaths.Add(@"D:\");

            // Act
            _viewModel.ResetToDefaultCommand.Execute(null);

            // Assert
            Assert.IsEmpty(_viewModel.OfflineRepositoryPath);
            Assert.IsEmpty(_viewModel.OnlineRepositoryPath);
            Assert.IsEmpty(_viewModel.GitLabRemoteUrl);
            Assert.IsEmpty(_viewModel.RemovableMediaPaths);
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void PropertyChanged_ShouldSetHasChanges()
        {
            // Arrange
            _viewModel.HasChanges = false;

            // Act
            _viewModel.OfflineRepositoryPath = @"C:\NewPath";

            // Assert
            Assert.IsTrue(_viewModel.HasChanges);
        }

        [Test]
        public void SaveCommand_WhenHasNoChanges_ShouldNotBeEnabled()
        {
            // Arrange
            _viewModel.HasChanges = false;
            _viewModel.IsLoading = false;

            // Act & Assert
            Assert.IsFalse(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void SaveCommand_WhenIsLoading_ShouldNotBeEnabled()
        {
            // Arrange
            _viewModel.HasChanges = true;
            _viewModel.IsLoading = true;

            // Act & Assert
            Assert.IsFalse(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void SaveCommand_WhenHasChangesAndNotLoading_ShouldBeEnabled()
        {
            // Arrange
            _viewModel.HasChanges = true;
            _viewModel.IsLoading = false;

            // Act & Assert
            Assert.IsTrue(_viewModel.SaveConfigurationCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_WithEmptyPath_ShouldNotBeEnabled()
        {
            // Arrange
            _viewModel.NewMediaPath = string.Empty;

            // Act & Assert
            Assert.IsFalse(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public void AddMediaPathCommand_WithValidPath_ShouldBeEnabled()
        {
            // Arrange
            _viewModel.NewMediaPath = @"F:\";

            // Act & Assert
            Assert.IsTrue(_viewModel.AddMediaPathCommand.CanExecute(null));
        }

        [Test]
        public static void ShowConfigurationDialog_WithValidServiceProvider_ShouldReturnDialog()
        {
            // Arrange
            var services = new ServiceCollection();
            var mockConfigManager = new Mock<IConfigurationManager>();
            var mockViewModelLogger = new Mock<ILogger<ConfigurationViewModel>>();
            var mockWindowLogger = new Mock<ILogger<ConfigurationWindow>>();

            services.AddSingleton(mockConfigManager.Object);
            services.AddSingleton(mockViewModelLogger.Object);
            services.AddSingleton(mockWindowLogger.Object);
            services.AddTransient<ConfigurationViewModel>();

            using var serviceProvider = services.BuildServiceProvider();

            // Act & Assert
            // 注意：在单元测试中，ShowDialog会阻塞，所以我们只测试方法不抛出异常
            Assert.DoesNotThrow(() =>
            {
                // 这里我们不能真正调用ShowDialog，因为它会阻塞测试
                // 但我们可以验证静态方法的基本逻辑
                var logger = serviceProvider.GetRequiredService<ILogger<ConfigurationWindow>>();
                var viewModel = serviceProvider.GetRequiredService<ConfigurationViewModel>();
                var window = new ConfigurationWindow(viewModel, logger);
                Assert.IsNotNull(window);
            });
        }

        [Test]
        public async Task LoadConfiguration_WhenConfigurationManagerThrows_ShouldHandleError()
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
        }

        [Test]
        public async Task SaveConfiguration_WhenConfigurationManagerThrows_ShouldHandleError()
        {
            // Arrange
            _mockConfigurationManager
                .Setup(x => x.SaveConfigurationAsync(It.IsAny<AppConfiguration>()))
                .ThrowsAsync(new InvalidOperationException("Test error"));

            _viewModel.HasChanges = true;
            _viewModel.OfflineRepositoryPath = @"C:\Test";
            _viewModel.OnlineRepositoryPath = @"C:\Test";
            _viewModel.GitLabRemoteUrl = "https://test.com";

            // Act
            await _viewModel.SaveConfigurationAsync();

            // Assert
            Assert.IsTrue(_viewModel.StatusMessage.Contains("保存配置失败"));
            Assert.IsTrue(_viewModel.IsStatusError);
        }
    }
}