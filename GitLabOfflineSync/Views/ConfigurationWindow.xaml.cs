using System;
using System.ComponentModel;
using System.Windows;
using GitLabOfflineSync.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace GitLabOfflineSync.Views
{
    /// <summary>
    /// ConfigurationWindow.xaml 的交互逻辑
    /// </summary>
    public partial class ConfigurationWindow : Window
    {
        private readonly ConfigurationViewModel _viewModel;
        private readonly ILogger<ConfigurationWindow> _logger;

        public ConfigurationWindow(ConfigurationViewModel viewModel, ILogger<ConfigurationWindow> logger)
        {
            InitializeComponent();
            
            _viewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            
            DataContext = _viewModel;
            
            // 订阅窗口事件
            Loaded += OnWindowLoaded;
            Closing += OnWindowClosing;
            
            _logger.LogDebug("配置窗口已初始化");
        }

        private async void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            try
            {
                _logger.LogInformation("配置窗口已加载，开始加载配置");
                
                // 自动加载配置
                await _viewModel.LoadConfigurationAsync();
                
                // 设置焦点到第一个输入框
                OfflinePathTextBox.Focus();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "窗口加载时发生错误");
                MessageBox.Show(
                    $"加载配置时发生错误：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            try
            {
                // 检查是否有未保存的更改
                if (_viewModel.HasChanges)
                {
                    var result = MessageBox.Show(
                        "您有未保存的更改，是否要保存？\n\n点击\"是\"保存更改\n点击\"否\"放弃更改\n点击\"取消\"继续编辑",
                        "未保存的更改",
                        MessageBoxButton.YesNoCancel,
                        MessageBoxImage.Question);

                    switch (result)
                    {
                        case MessageBoxResult.Yes:
                            // 尝试保存配置
                            try
                            {
                                _viewModel.SaveConfigurationAsync().Wait();
                                if (_viewModel.HasChanges) // 如果保存失败，HasChanges仍为true
                                {
                                    MessageBox.Show(
                                        "保存配置失败，请检查配置是否正确",
                                        "保存失败",
                                        MessageBoxButton.OK,
                                        MessageBoxImage.Warning);
                                    e.Cancel = true; // 取消关闭
                                }
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "保存配置时发生错误");
                                MessageBox.Show(
                                    $"保存配置时发生错误：{ex.Message}",
                                    "保存失败",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                                e.Cancel = true; // 取消关闭
                            }
                            break;

                        case MessageBoxResult.No:
                            // 放弃更改，直接关闭
                            break;

                        case MessageBoxResult.Cancel:
                            // 取消关闭操作
                            e.Cancel = true;
                            break;
                    }
                }

                if (!e.Cancel)
                {
                    _logger.LogInformation("配置窗口正在关闭");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "窗口关闭时发生错误");
                // 不阻止窗口关闭，但记录错误
            }
        }

        /// <summary>
        /// 显示配置窗口的静态方法
        /// </summary>
        /// <param name="serviceProvider">服务提供者</param>
        /// <param name="owner">父窗口</param>
        /// <returns>对话框结果</returns>
        public static bool? ShowConfigurationDialog(IServiceProvider serviceProvider, Window? owner = null)
        {
            try
            {
                var logger = serviceProvider.GetRequiredService<ILogger<ConfigurationWindow>>();
                var viewModel = serviceProvider.GetRequiredService<ConfigurationViewModel>();
                
                var window = new ConfigurationWindow(viewModel, logger);
                
                if (owner != null)
                {
                    window.Owner = owner;
                    window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }

                logger.LogInformation("显示配置对话框");
                return window.ShowDialog();
            }
            catch (Exception ex)
            {
                var logger = serviceProvider.GetService<ILogger<ConfigurationWindow>>();
                logger?.LogError(ex, "显示配置对话框时发生错误");
                
                MessageBox.Show(
                    $"无法打开配置窗口：{ex.Message}",
                    "错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                
                return false;
            }
        }

        /// <summary>
        /// 验证输入的快捷键处理
        /// </summary>
        protected override void OnKeyDown(System.Windows.Input.KeyEventArgs e)
        {
            try
            {
                // Ctrl+S 保存配置
                if (e.Key == System.Windows.Input.Key.S && 
                    (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
                {
                    if (_viewModel.SaveConfigurationCommand.CanExecute(null))
                    {
                        _viewModel.SaveConfigurationCommand.Execute(null);
                    }
                    e.Handled = true;
                    return;
                }

                // F5 重新加载配置
                if (e.Key == System.Windows.Input.Key.F5)
                {
                    if (_viewModel.LoadConfigurationCommand.CanExecute(null))
                    {
                        _viewModel.LoadConfigurationCommand.Execute(null);
                    }
                    e.Handled = true;
                    return;
                }

                // Ctrl+R 重置配置
                if (e.Key == System.Windows.Input.Key.R && 
                    (System.Windows.Input.Keyboard.Modifiers & System.Windows.Input.ModifierKeys.Control) == System.Windows.Input.ModifierKeys.Control)
                {
                    if (_viewModel.ResetToDefaultCommand.CanExecute(null))
                    {
                        var result = MessageBox.Show(
                            "确定要重置所有配置到默认值吗？这将清除所有当前设置。",
                            "确认重置",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result == MessageBoxResult.Yes)
                        {
                            _viewModel.ResetToDefaultCommand.Execute(null);
                        }
                    }
                    e.Handled = true;
                    return;
                }

                base.OnKeyDown(e);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "处理键盘事件时发生错误");
            }
        }
    }
}