using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using GitLabOfflineSync.Views;
using Moq;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Views
{
    [TestFixture]
    [Apartment(System.Threading.ApartmentState.STA)]
    public class MainWindowIntegrationTests
    {
        private MainWindow _mainWindow;
        private MainViewModel _viewModel;
        private Mock<IConfigurationManager> _mockConfigurationManager;
        private Mock<IGitOperationsService> _mockGitOperationsService;
        private Mock<IRemovableMediaManager> _mockRemovableMediaManager;
        private Mock<ISynchronizationService> _mockSynchronizationService;
        private Mock<ILoggingService> _mockLoggingService;
        private Mock<IStatusMonitoringService> _mockStatusMonitoringService;

        [SetUp]
        public void SetUp()
        {
            // 初始化WPF应用程序上下文（如果尚未初始化）
            if (Application.Current == null)
            {
                new Application();
            }

            // 创建mock服务
            _mockConfigurationManager = new Mock<IConfigurationManager>();
            _mockGitOperationsService = new Mock<IGitOperationsService>();
            _mockRemovableMediaManager = new Mock<IRemovableMediaManager>();
            _mockSynchronizationService = new Mock<ISynchronizationService>();
            _mockLoggingService = new Mock<ILoggingService>();
            _mockStatusMonitoringService = new Mock<IStatusMonitoringService>();

            // 设置默认的mock行为
            _mockConfigurationManager.Setup(x => x.LoadConfigurationAsync())
                .ReturnsAsync(new AppConfiguration
                {
                    OfflineRepositoryPath = @"C:\TestOfflineRepo",
                    OnlineRepositoryPath = @"C:\TestOnlineRepo",
                    GitLabRemoteUrl = "https://gitlab.example.com/test/repo.git"
                });

            _mockGitOperationsService.Setup(x => x.IsValidRepositoryAsync(It.IsAny<string>()))
                .ReturnsAsync(true);

            _mockGitOperationsService.Setup(x => x.GetRepositoryStatusAsync(It.IsAny<string>()))
                .ReturnsAsync(new RepositoryInfo
                {
                    Path = @"C:\TestOfflineRepo",
                    IsValid = true,
                    HasUncommittedChanges = false,
                    UncommittedFilesCount = 0,
                    UnpushedCommitsCount = 1,
                    CurrentBranch = "main",
                    LastSyncTime = DateTime.Now.AddHours(-2)
                });

            _mockRemovableMediaManager.Setup(x => x.GetAvailableMediaAsync())
                .ReturnsAsync(new[]
                {
                    new MediaInfo
                    {
                        DriveLetter = "E:",
                        Path = @"E:\",
                        TotalSpace = 8000000000,
                        FreeSpace = 4000000000,
                        IsWritable = true
                    }
                });

            // 创建ViewModel和MainWindow
            _viewModel = new MainViewModel(
                _mockConfigurationManager.Object,
                _mockGitOperationsService.Object,
                _mockRemovableMediaManager.Object,
                _mockSynchronizationService.Object,
                _mockLoggingService.Object,
                _mockStatusMonitoringService.Object);

            _mainWindow = new MainWindow(_viewModel);
        }

        [TearDown]
        public void TearDown()
        {
            _mainWindow?.Close();
            _mainWindow = null;
            _viewModel = null;
        }

        [Test]
        public void MainWindow_ShouldInitializeWithCorrectTitle()
        {
            // Assert
            Assert.That(_mainWindow.Title, Is.EqualTo("GitLab 离在线环境同步管理"));
            Assert.That(_mainWindow.DataContext, Is.EqualTo(_viewModel));
        }

        [Test]
        public void MainWindow_ShouldHaveCorrectInitialSize()
        {
            // Assert
            Assert.That(_mainWindow.Height, Is.EqualTo(700));
            Assert.That(_mainWindow.Width, Is.EqualTo(1000));
            Assert.That(_mainWindow.MinHeight, Is.EqualTo(600));
            Assert.That(_mainWindow.MinWidth, Is.EqualTo(800));
            Assert.That(_mainWindow.WindowStartupLocation, Is.EqualTo(WindowStartupLocation.CenterScreen));
        }

        [Test]
        public void MainWindow_ShouldContainRequiredUIElements()
        {
            // 显示窗口以确保UI元素被创建
            _mainWindow.Show();

            // 查找主要UI元素
            var toolBar = FindVisualChild<ToolBar>(_mainWindow);
            var statusBar = FindVisualChild<StatusBar>(_mainWindow);
            var groupBoxes = FindVisualChildren<GroupBox>(_mainWindow);

            // Assert
            Assert.That(toolBar, Is.Not.Null, "应该包含工具栏");
            Assert.That(statusBar, Is.Not.Null, "应该包含状态栏");
            Assert.That(groupBoxes.Count, Is.GreaterThanOrEqualTo(2), "应该包含至少两个GroupBox（环境管理和同步操作）");
        }

        [Test]
        public void MainWindow_ShouldHaveEnvironmentSelectionRadioButtons()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找环境选择的RadioButton
            var radioButtons = FindVisualChildren<RadioButton>(_mainWindow);

            // Assert
            Assert.That(radioButtons.Count, Is.GreaterThanOrEqualTo(2), "应该有至少两个环境选择RadioButton");
            
            // 检查是否有离线和在线环境选项
            bool hasOfflineOption = false;
            bool hasOnlineOption = false;
            
            foreach (var radioButton in radioButtons)
            {
                var content = radioButton.Content?.ToString();
                if (content == "离线环境") hasOfflineOption = true;
                if (content == "在线环境") hasOnlineOption = true;
            }
            
            Assert.That(hasOfflineOption, Is.True, "应该有离线环境选项");
            Assert.That(hasOnlineOption, Is.True, "应该有在线环境选项");
        }

        [Test]
        public void MainWindow_ShouldHaveSyncOperationButtons()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找同步操作按钮
            var buttons = FindVisualChildren<Button>(_mainWindow);
            
            // 检查是否有同步操作按钮
            bool hasOfflineToOnlineButton = false;
            bool hasOnlineToOfflineButton = false;
            
            foreach (var button in buttons)
            {
                var content = button.Content?.ToString();
                if (content == "离线 → 在线") hasOfflineToOnlineButton = true;
                if (content == "在线 → 离线") hasOnlineToOfflineButton = true;
            }
            
            // Assert
            Assert.That(hasOfflineToOnlineButton, Is.True, "应该有离线到在线同步按钮");
            Assert.That(hasOnlineToOfflineButton, Is.True, "应该有在线到离线同步按钮");
        }

        [Test]
        public void MainWindow_ShouldHaveRepositoryStatusDisplay()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找状态显示相关的TextBlock
            var textBlocks = FindVisualChildren<TextBlock>(_mainWindow);
            
            // 检查是否有仓库状态相关的显示
            bool hasRepositoryPathLabel = false;
            bool hasRepositoryStatusLabel = false;
            bool hasBranchLabel = false;
            
            foreach (var textBlock in textBlocks)
            {
                var text = textBlock.Text;
                if (text == "仓库路径:") hasRepositoryPathLabel = true;
                if (text == "仓库状态:") hasRepositoryStatusLabel = true;
                if (text == "当前分支:") hasBranchLabel = true;
            }
            
            // Assert
            Assert.That(hasRepositoryPathLabel, Is.True, "应该有仓库路径标签");
            Assert.That(hasRepositoryStatusLabel, Is.True, "应该有仓库状态标签");
            Assert.That(hasBranchLabel, Is.True, "应该有当前分支标签");
        }

        [Test]
        public void MainWindow_ShouldHaveRemovableMediaSection()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找可移动介质相关的UI元素
            var listBox = FindVisualChild<ListBox>(_mainWindow);
            var textBlocks = FindVisualChildren<TextBlock>(_mainWindow);
            
            // 检查是否有可移动介质标签
            bool hasMediaLabel = false;
            foreach (var textBlock in textBlocks)
            {
                if (textBlock.Text == "可移动介质")
                {
                    hasMediaLabel = true;
                    break;
                }
            }
            
            // Assert
            Assert.That(listBox, Is.Not.Null, "应该有介质列表显示");
            Assert.That(hasMediaLabel, Is.True, "应该有可移动介质标签");
        }

        [Test]
        public void MainWindow_ShouldHaveProgressBarInStatusBar()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找进度条
            var progressBar = FindVisualChild<ProgressBar>(_mainWindow);
            
            // Assert
            Assert.That(progressBar, Is.Not.Null, "状态栏应该包含进度条");
            Assert.That(progressBar.Maximum, Is.EqualTo(100), "进度条最大值应该是100");
        }

        [Test]
        public async Task MainWindow_EnvironmentSelection_ShouldUpdateViewModel()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找环境选择RadioButton
            var radioButtons = FindVisualChildren<RadioButton>(_mainWindow);
            RadioButton? onlineRadioButton = null;
            
            foreach (var radioButton in radioButtons)
            {
                if (radioButton.Content?.ToString() == "在线环境")
                {
                    onlineRadioButton = radioButton;
                    break;
                }
            }
            
            Assert.That(onlineRadioButton, Is.Not.Null, "应该找到在线环境RadioButton");
            
            // Act - 选择在线环境
            onlineRadioButton.IsChecked = true;
            
            // 等待数据绑定更新
            await Task.Delay(100);
            
            // Assert
            Assert.That(_viewModel.IsOnlineEnvironment, Is.True, "ViewModel应该反映在线环境选择");
            Assert.That(_viewModel.IsOfflineEnvironment, Is.False, "离线环境应该被取消选择");
        }

        [Test]
        public async Task MainWindow_RefreshButton_ShouldTriggerCommand()
        {
            // 显示窗口
            _mainWindow.Show();

            // 查找刷新按钮
            var buttons = FindVisualChildren<Button>(_mainWindow);
            Button? refreshButton = null;
            
            foreach (var button in buttons)
            {
                if (button.Content?.ToString() == "刷新状态")
                {
                    refreshButton = button;
                    break;
                }
            }
            
            Assert.That(refreshButton, Is.Not.Null, "应该找到刷新状态按钮");
            Assert.That(refreshButton.Command, Is.Not.Null, "刷新按钮应该绑定命令");
            
            // Act - 点击刷新按钮
            refreshButton.Command.Execute(null);
            
            // 等待异步操作完成
            await Task.Delay(200);
            
            // Assert - 验证服务方法被调用
            _mockConfigurationManager.Verify(x => x.LoadConfigurationAsync(), Times.AtLeastOnce);
            _mockGitOperationsService.Verify(x => x.GetRepositoryStatusAsync(It.IsAny<string>()), Times.AtLeastOnce);
        }

        #region Helper Methods

        /// <summary>
        /// 查找指定类型的第一个子控件
        /// </summary>
        private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
        {
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                {
                    return result;
                }
                
                var childOfChild = FindVisualChild<T>(child);
                if (childOfChild != null)
                {
                    return childOfChild;
                }
            }
            return null;
        }

        /// <summary>
        /// 查找指定类型的所有子控件
        /// </summary>
        private static System.Collections.Generic.List<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
        {
            var children = new System.Collections.Generic.List<T>();
            
            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                if (child is T result)
                {
                    children.Add(result);
                }
                
                children.AddRange(FindVisualChildren<T>(child));
            }
            
            return children;
        }

        #endregion
    }
}