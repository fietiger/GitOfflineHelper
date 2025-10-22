using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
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
    public class LogViewerTests
    {
        private LogViewer _logViewer;
        private LogViewerViewModel _viewModel;
        private Mock<ILoggingService> _mockLoggingService;
        private Mock<IStatusMonitoringService> _mockStatusMonitoringService;
        private List<LogEntry> _testLogs;

        [SetUp]
        public void SetUp()
        {
            _mockLoggingService = new Mock<ILoggingService>();
            _mockStatusMonitoringService = new Mock<IStatusMonitoringService>();

            // 创建测试日志数据
            _testLogs = new List<LogEntry>
            {
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-10),
                    Level = LogLevel.Info,
                    OperationType = "Git操作",
                    OperationObject = "test.txt",
                    Result = "成功",
                    Details = "文件已提交"
                },
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-5),
                    Level = LogLevel.Warning,
                    OperationType = "介质操作",
                    OperationObject = "USB设备",
                    Result = "警告",
                    Details = "空间不足"
                },
                new LogEntry
                {
                    Timestamp = DateTime.Now.AddMinutes(-1),
                    Level = LogLevel.Error,
                    OperationType = "同步操作",
                    OperationObject = "bundle.git",
                    Result = "失败",
                    Details = "文件损坏"
                }
            };

            _mockLoggingService.Setup(x => x.GetRecentLogsAsync(It.IsAny<int>()))
                              .ReturnsAsync(_testLogs);

            _mockStatusMonitoringService.Setup(x => x.GetOfflineStatusAsync())
                                       .ReturnsAsync(new RepositoryStatus
                                       {
                                           RepositoryPath = "C:\\offline\\repo",
                                           IsValid = true,
                                           CurrentBranch = "main",
                                           UncommittedFilesCount = 2,
                                           UnpushedCommitsCount = 3,
                                           LastUpdateTime = DateTime.Now
                                       });

            _mockStatusMonitoringService.Setup(x => x.GetOnlineStatusAsync())
                                       .ReturnsAsync(new RepositoryStatus
                                       {
                                           RepositoryPath = "C:\\online\\repo",
                                           IsValid = true,
                                           CurrentBranch = "main",
                                           LocalAheadCount = 1,
                                           RemoteAheadCount = 0,
                                           LastUpdateTime = DateTime.Now
                                       });

            _viewModel = new LogViewerViewModel(_mockLoggingService.Object, _mockStatusMonitoringService.Object);
            _logViewer = new LogViewer
            {
                DataContext = _viewModel
            };
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel?.Dispose();
            _logViewer = null;
        }

        [Test]
        public void LogViewer_ShouldInitializeCorrectly()
        {
            // Assert
            Assert.That(_logViewer, Is.Not.Null);
            Assert.That(_logViewer.DataContext, Is.EqualTo(_viewModel));
        }

        [Test]
        public void LogViewer_ShouldHaveRequiredUIElements()
        {
            // Act
            _logViewer.ApplyTemplate();
            _logViewer.UpdateLayout();

            // Assert - 检查主要UI元素是否存在
            var refreshButton = FindChildByName<Button>(_logViewer, "RefreshButton");
            var searchTextBox = FindChildByName<TextBox>(_logViewer, "SearchTextBox");
            var logLevelComboBox = FindChildByName<ComboBox>(_logViewer, "LogLevelComboBox");
            var cleanupButton = FindChildByName<Button>(_logViewer, "CleanupButton");
            var exportButton = FindChildByName<Button>(_logViewer, "ExportButton");
            var logListView = FindChildByName<ListView>(_logViewer, "LogListView");

            // 由于XAML中没有设置Name属性，我们检查是否能找到相应类型的控件
            var buttons = FindChildrenOfType<Button>(_logViewer);
            var textBoxes = FindChildrenOfType<TextBox>(_logViewer);
            var comboBoxes = FindChildrenOfType<ComboBox>(_logViewer);
            var listViews = FindChildrenOfType<ListView>(_logViewer);

            Assert.That(buttons.Count(), Is.GreaterThanOrEqualTo(5)); // 至少5个按钮
            Assert.That(textBoxes.Count(), Is.GreaterThanOrEqualTo(1)); // 至少1个文本框
            Assert.That(comboBoxes.Count(), Is.GreaterThanOrEqualTo(1)); // 至少1个下拉框
            Assert.That(listViews.Count(), Is.GreaterThanOrEqualTo(1)); // 至少1个列表视图
        }

        [Test]
        public void SearchTextBox_ShouldBindToSearchKeyword()
        {
            // Arrange
            var searchTextBox = FindChildrenOfType<TextBox>(_logViewer).FirstOrDefault();
            Assert.That(searchTextBox, Is.Not.Null, "搜索文本框未找到");

            // Act
            searchTextBox.Text = "测试搜索";
            
            // 触发绑定更新
            var binding = BindingOperations.GetBindingExpression(searchTextBox, TextBox.TextProperty);
            binding?.UpdateSource();

            // Assert
            Assert.That(_viewModel.SearchKeyword, Is.EqualTo("测试搜索"));
        }

        [Test]
        public void LogLevelComboBox_ShouldBindToSelectedLogLevel()
        {
            // Arrange
            var comboBox = FindChildrenOfType<ComboBox>(_logViewer).FirstOrDefault();
            Assert.That(comboBox, Is.Not.Null, "日志级别下拉框未找到");

            // Act
            comboBox.SelectedItem = LogLevel.Error;
            
            // 触发绑定更新
            var binding = BindingOperations.GetBindingExpression(comboBox, ComboBox.SelectedItemProperty);
            binding?.UpdateSource();

            // Assert
            Assert.That(_viewModel.SelectedLogLevel, Is.EqualTo(LogLevel.Error));
        }

        [Test]
        public void LogListView_ShouldBindToFilteredLogs()
        {
            // Arrange
            var listView = FindChildrenOfType<ListView>(_logViewer).FirstOrDefault();
            Assert.That(listView, Is.Not.Null, "日志列表视图未找到");

            // 手动添加测试数据
            foreach (var log in _testLogs)
            {
                _viewModel.FilteredLogs.Add(log);
            }

            // Act
            _logViewer.UpdateLayout();

            // Assert
            var binding = BindingOperations.GetBinding(listView, ListView.ItemsSourceProperty);
            Assert.That(binding, Is.Not.Null);
            Assert.That(binding.Path.Path, Is.EqualTo("FilteredLogs"));
        }

        [Test]
        public void StatusPanel_ShouldDisplayRepositoryStatus()
        {
            // Arrange
            _viewModel.OfflineStatus = new RepositoryStatus
            {
                RepositoryPath = "C:\\test\\offline",
                IsValid = true,
                CurrentBranch = "main",
                UncommittedFilesCount = 5,
                UnpushedCommitsCount = 3
            };

            _viewModel.OnlineStatus = new RepositoryStatus
            {
                RepositoryPath = "C:\\test\\online",
                IsValid = true,
                CurrentBranch = "main",
                LocalAheadCount = 2,
                RemoteAheadCount = 1
            };

            // Act
            _logViewer.UpdateLayout();

            // Assert
            var textBlocks = FindChildrenOfType<TextBlock>(_logViewer);
            var statusTexts = textBlocks.Select(tb => tb.Text).Where(text => !string.IsNullOrEmpty(text));

            Assert.That(statusTexts.Any(text => text.Contains("C:\\test\\offline")), Is.True);
            Assert.That(statusTexts.Any(text => text.Contains("C:\\test\\online")), Is.True);
        }

        [Test]
        public void RefreshButton_ShouldBindToRefreshCommand()
        {
            // Arrange
            var buttons = FindChildrenOfType<Button>(_logViewer);
            var refreshButton = buttons.FirstOrDefault(b => 
            {
                var binding = BindingOperations.GetBinding(b, Button.CommandProperty);
                return binding?.Path?.Path == "RefreshCommand";
            });

            // Assert
            Assert.That(refreshButton, Is.Not.Null, "刷新按钮未找到或未正确绑定");
            Assert.That(refreshButton.Command, Is.EqualTo(_viewModel.RefreshCommand));
        }

        [Test]
        public void CleanupButton_ShouldBindToCleanupCommand()
        {
            // Arrange
            var buttons = FindChildrenOfType<Button>(_logViewer);
            var cleanupButton = buttons.FirstOrDefault(b => 
            {
                var binding = BindingOperations.GetBinding(b, Button.CommandProperty);
                return binding?.Path?.Path == "CleanupCommand";
            });

            // Assert
            Assert.That(cleanupButton, Is.Not.Null, "清理按钮未找到或未正确绑定");
            Assert.That(cleanupButton.Command, Is.EqualTo(_viewModel.CleanupCommand));
        }

        [Test]
        public void ExportButton_ShouldBindToExportCommand()
        {
            // Arrange
            var buttons = FindChildrenOfType<Button>(_logViewer);
            var exportButton = buttons.FirstOrDefault(b => 
            {
                var binding = BindingOperations.GetBinding(b, Button.CommandProperty);
                return binding?.Path?.Path == "ExportCommand";
            });

            // Assert
            Assert.That(exportButton, Is.Not.Null, "导出按钮未找到或未正确绑定");
            Assert.That(exportButton.Command, Is.EqualTo(_viewModel.ExportCommand));
        }

        [Test]
        public void StatusBar_ShouldDisplayLogCounts()
        {
            // Arrange
            foreach (var log in _testLogs)
            {
                _viewModel.Logs.Add(log);
                _viewModel.FilteredLogs.Add(log);
            }

            // Act
            _logViewer.UpdateLayout();

            // Assert
            var statusBar = FindChildrenOfType<System.Windows.Controls.Primitives.StatusBar>(_logViewer).FirstOrDefault();
            Assert.That(statusBar, Is.Not.Null, "状态栏未找到");

            var textBlocks = FindChildrenOfType<TextBlock>(statusBar);
            var statusTexts = textBlocks.Select(tb => tb.Text).Where(text => !string.IsNullOrEmpty(text));

            Assert.That(statusTexts.Any(text => text.Contains("3")), Is.True, "状态栏应显示日志数量");
        }

        [Test]
        public void AutoRefreshCheckBox_ShouldBindToAutoRefreshEnabled()
        {
            // Arrange
            var checkBox = FindChildrenOfType<CheckBox>(_logViewer).FirstOrDefault();
            Assert.That(checkBox, Is.Not.Null, "自动刷新复选框未找到");

            // Act
            checkBox.IsChecked = false;
            
            // 触发绑定更新
            var binding = BindingOperations.GetBindingExpression(checkBox, CheckBox.IsCheckedProperty);
            binding?.UpdateSource();

            // Assert
            Assert.That(_viewModel.AutoRefreshEnabled, Is.False);
        }

        #region Helper Methods

        private T FindChildByName<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            if (parent == null) return null;

            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                
                if (child is T element && element.Name == name)
                {
                    return element;
                }

                var result = FindChildByName<T>(child, name);
                if (result != null)
                {
                    return result;
                }
            }

            return null;
        }

        private IEnumerable<T> FindChildrenOfType<T>(DependencyObject parent) where T : DependencyObject
        {
            if (parent == null) yield break;

            for (int i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                
                if (child is T element)
                {
                    yield return element;
                }

                foreach (var descendant in FindChildrenOfType<T>(child))
                {
                    yield return descendant;
                }
            }
        }

        #endregion
    }
}