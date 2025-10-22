using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using Microsoft.Win32;

namespace GitLabOfflineSync.ViewModels
{
    public class LogViewerViewModel : INotifyPropertyChanged
    {
        private readonly ILoggingService _loggingService;
        private readonly IStatusMonitoringService _statusMonitoringService;
        private readonly DispatcherTimer _autoRefreshTimer;
        
        private ObservableCollection<LogEntry> _logs;
        private ObservableCollection<LogEntry> _filteredLogs;
        private LogEntry? _selectedLogEntry;
        private string _searchKeyword;
        private LogLevel? _selectedLogLevel;
        private RepositoryStatus _offlineStatus;
        private RepositoryStatus _onlineStatus;
        private DateTime _lastRefreshTime;
        private bool _autoRefreshEnabled;
        private int _autoRefreshInterval;

        public LogViewerViewModel(ILoggingService loggingService, IStatusMonitoringService statusMonitoringService)
        {
            _loggingService = loggingService ?? throw new ArgumentNullException(nameof(loggingService));
            _statusMonitoringService = statusMonitoringService ?? throw new ArgumentNullException(nameof(statusMonitoringService));

            _logs = new ObservableCollection<LogEntry>();
            _filteredLogs = new ObservableCollection<LogEntry>();
            _searchKeyword = string.Empty;
            _offlineStatus = new RepositoryStatus();
            _onlineStatus = new RepositoryStatus();
            _autoRefreshEnabled = true;
            _autoRefreshInterval = 30;

            // 初始化命令
            RefreshCommand = new LogViewerRelayCommand(async () => await RefreshLogsAsync());
            CleanupCommand = new LogViewerRelayCommand(async () => await CleanupLogsAsync());
            ExportCommand = new LogViewerRelayCommand(async () => await ExportLogsAsync());
            RefreshOfflineStatusCommand = new LogViewerRelayCommand(async () => await RefreshOfflineStatusAsync());
            RefreshOnlineStatusCommand = new LogViewerRelayCommand(async () => await RefreshOnlineStatusAsync());

            // 初始化日志级别选项
            LogLevels = new List<LogLevel?> { null, LogLevel.Info, LogLevel.Warning, LogLevel.Error };

            // 设置自动刷新定时器
            _autoRefreshTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(_autoRefreshInterval)
            };
            _autoRefreshTimer.Tick += async (s, e) => await RefreshLogsAsync();

            // 订阅状态更新事件
            _statusMonitoringService.StatusUpdated += OnStatusUpdated;

            // 初始化数据
            _ = Task.Run(async () => await InitializeAsync());
        }

        #region Properties

        public ObservableCollection<LogEntry> Logs
        {
            get => _logs;
            set => SetProperty(ref _logs, value);
        }

        public ObservableCollection<LogEntry> FilteredLogs
        {
            get => _filteredLogs;
            set => SetProperty(ref _filteredLogs, value);
        }

        public LogEntry? SelectedLogEntry
        {
            get => _selectedLogEntry;
            set => SetProperty(ref _selectedLogEntry, value);
        }

        public string SearchKeyword
        {
            get => _searchKeyword;
            set
            {
                if (SetProperty(ref _searchKeyword, value))
                {
                    ApplyFilters();
                }
            }
        }

        public LogLevel? SelectedLogLevel
        {
            get => _selectedLogLevel;
            set
            {
                if (SetProperty(ref _selectedLogLevel, value))
                {
                    ApplyFilters();
                }
            }
        }

        public List<LogLevel?> LogLevels { get; }

        public RepositoryStatus OfflineStatus
        {
            get => _offlineStatus;
            set => SetProperty(ref _offlineStatus, value);
        }

        public RepositoryStatus OnlineStatus
        {
            get => _onlineStatus;
            set => SetProperty(ref _onlineStatus, value);
        }

        public DateTime LastRefreshTime
        {
            get => _lastRefreshTime;
            set => SetProperty(ref _lastRefreshTime, value);
        }

        public bool AutoRefreshEnabled
        {
            get => _autoRefreshEnabled;
            set
            {
                if (SetProperty(ref _autoRefreshEnabled, value))
                {
                    if (value)
                        _autoRefreshTimer.Start();
                    else
                        _autoRefreshTimer.Stop();
                }
            }
        }

        public int AutoRefreshInterval
        {
            get => _autoRefreshInterval;
            set
            {
                if (SetProperty(ref _autoRefreshInterval, Math.Max(5, value)))
                {
                    _autoRefreshTimer.Interval = TimeSpan.FromSeconds(_autoRefreshInterval);
                }
            }
        }

        public int LogCount => _logs.Count;

        public int FilteredLogCount => _filteredLogs.Count;

        #endregion

        #region Commands

        public ICommand RefreshCommand { get; }
        public ICommand CleanupCommand { get; }
        public ICommand ExportCommand { get; }
        public ICommand RefreshOfflineStatusCommand { get; }
        public ICommand RefreshOnlineStatusCommand { get; }

        #endregion

        #region Methods

        private async Task InitializeAsync()
        {
            await RefreshLogsAsync();
            await RefreshStatusAsync();
            
            if (AutoRefreshEnabled)
            {
                _autoRefreshTimer.Start();
            }
        }

        private async Task RefreshLogsAsync()
        {
            try
            {
                var logs = await _loggingService.GetRecentLogsAsync(1000);
                
                try
                {
                    if (App.Current?.Dispatcher != null)
                    {
                        App.Current.Dispatcher.Invoke(() =>
                        {
                            _logs.Clear();
                            foreach (var log in logs)
                            {
                                _logs.Add(log);
                            }
                            
                            ApplyFilters();
                            LastRefreshTime = DateTime.Now;
                            OnPropertyChanged(nameof(LogCount));
                        });
                    }
                    else
                    {
                        // For unit tests where App.Current might be null
                        _logs.Clear();
                        foreach (var log in logs)
                        {
                            _logs.Add(log);
                        }
                        
                        ApplyFilters();
                        LastRefreshTime = DateTime.Now;
                        OnPropertyChanged(nameof(LogCount));
                    }
                }
                catch
                {
                    // Fallback for unit tests
                    _logs.Clear();
                    foreach (var log in logs)
                    {
                        _logs.Add(log);
                    }
                    
                    ApplyFilters();
                    LastRefreshTime = DateTime.Now;
                    OnPropertyChanged(nameof(LogCount));
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("日志查看器", "刷新日志", ex);
            }
        }

        private async Task RefreshStatusAsync()
        {
            await RefreshOfflineStatusAsync();
            await RefreshOnlineStatusAsync();
        }

        private async Task RefreshOfflineStatusAsync()
        {
            try
            {
                var status = await _statusMonitoringService.GetOfflineStatusAsync();
                try
                {
                    if (App.Current?.Dispatcher != null)
                    {
                        App.Current.Dispatcher.Invoke(() => OfflineStatus = status);
                    }
                    else
                    {
                        OfflineStatus = status;
                    }
                }
                catch
                {
                    OfflineStatus = status;
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("日志查看器", "刷新离线状态", ex);
            }
        }

        private async Task RefreshOnlineStatusAsync()
        {
            try
            {
                var status = await _statusMonitoringService.GetOnlineStatusAsync();
                try
                {
                    if (App.Current?.Dispatcher != null)
                    {
                        App.Current.Dispatcher.Invoke(() => OnlineStatus = status);
                    }
                    else
                    {
                        OnlineStatus = status;
                    }
                }
                catch
                {
                    OnlineStatus = status;
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("日志查看器", "刷新在线状态", ex);
            }
        }

        private void ApplyFilters()
        {
            if (_logs == null || _filteredLogs == null)
                return;

            var filtered = _logs.AsEnumerable();

            // 应用搜索关键词过滤
            if (!string.IsNullOrWhiteSpace(_searchKeyword))
            {
                var keyword = _searchKeyword.ToLowerInvariant();
                filtered = filtered.Where(log =>
                    log.OperationType.ToLowerInvariant().Contains(keyword) ||
                    log.OperationObject.ToLowerInvariant().Contains(keyword) ||
                    log.Result.ToLowerInvariant().Contains(keyword) ||
                    log.Details.ToLowerInvariant().Contains(keyword));
            }

            // 应用日志级别过滤
            if (_selectedLogLevel.HasValue)
            {
                filtered = filtered.Where(log => log.Level == _selectedLogLevel.Value);
            }

            try
            {
                if (App.Current?.Dispatcher != null)
                {
                    App.Current.Dispatcher.Invoke(() =>
                    {
                        _filteredLogs.Clear();
                        foreach (var log in filtered.OrderByDescending(l => l.Timestamp))
                        {
                            _filteredLogs.Add(log);
                        }
                        OnPropertyChanged(nameof(FilteredLogCount));
                    });
                }
                else
                {
                    // For unit tests where App.Current might be null
                    _filteredLogs.Clear();
                    foreach (var log in filtered.OrderByDescending(l => l.Timestamp))
                    {
                        _filteredLogs.Add(log);
                    }
                    OnPropertyChanged(nameof(FilteredLogCount));
                }
            }
            catch
            {
                // Fallback for unit tests
                _filteredLogs.Clear();
                foreach (var log in filtered.OrderByDescending(l => l.Timestamp))
                {
                    _filteredLogs.Add(log);
                }
                OnPropertyChanged(nameof(FilteredLogCount));
            }
        }

        private async Task CleanupLogsAsync()
        {
            try
            {
                await _loggingService.CleanupOldLogsAsync(30);
                await RefreshLogsAsync();
                await _loggingService.LogOperationAsync("日志查看器", "清理操作", "成功", "清理了30天前的旧日志文件");
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("日志查看器", "清理日志", ex);
            }
        }

        private async Task ExportLogsAsync()
        {
            try
            {
                var saveFileDialog = new SaveFileDialog
                {
                    Filter = "文本文件 (*.txt)|*.txt|CSV文件 (*.csv)|*.csv|所有文件 (*.*)|*.*",
                    DefaultExt = "txt",
                    FileName = $"sync_logs_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}"
                };

                if (saveFileDialog.ShowDialog() == true)
                {
                    var filePath = saveFileDialog.FileName;
                    var extension = Path.GetExtension(filePath).ToLowerInvariant();

                    if (extension == ".csv")
                    {
                        await ExportToCsvAsync(filePath);
                    }
                    else
                    {
                        await ExportToTextAsync(filePath);
                    }

                    await _loggingService.LogOperationAsync("日志查看器", "导出日志", "成功", $"导出到文件: {filePath}");
                }
            }
            catch (Exception ex)
            {
                await _loggingService.LogErrorAsync("日志查看器", "导出日志", ex);
            }
        }

        private async Task ExportToTextAsync(string filePath)
        {
            var lines = new List<string>
            {
                $"GitLab离线同步工具 - 日志导出",
                $"导出时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}",
                $"日志条数: {_filteredLogs.Count}",
                new string('=', 80),
                ""
            };

            foreach (var log in _filteredLogs)
            {
                var levelText = log.Level switch
                {
                    LogLevel.Info => "信息",
                    LogLevel.Warning => "警告",
                    LogLevel.Error => "错误",
                    _ => "未知"
                };

                lines.Add($"[{log.Timestamp:yyyy-MM-dd HH:mm:ss}] [{levelText}] [{log.OperationType}] {log.OperationObject}");
                lines.Add($"结果: {log.Result}");
                
                if (!string.IsNullOrWhiteSpace(log.Details))
                {
                    lines.Add($"详情: {log.Details}");
                }
                
                lines.Add("");
            }

            await File.WriteAllLinesAsync(filePath, lines);
        }

        private async Task ExportToCsvAsync(string filePath)
        {
            var lines = new List<string>
            {
                "时间戳,级别,操作类型,操作对象,结果,详情"
            };

            foreach (var log in _filteredLogs)
            {
                var levelText = log.Level switch
                {
                    LogLevel.Info => "信息",
                    LogLevel.Warning => "警告",
                    LogLevel.Error => "错误",
                    _ => "未知"
                };

                var csvLine = $"\"{log.Timestamp:yyyy-MM-dd HH:mm:ss}\",\"{levelText}\",\"{EscapeCsv(log.OperationType)}\",\"{EscapeCsv(log.OperationObject)}\",\"{EscapeCsv(log.Result)}\",\"{EscapeCsv(log.Details)}\"";
                lines.Add(csvLine);
            }

            await File.WriteAllLinesAsync(filePath, lines);
        }

        private string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            return value.Replace("\"", "\"\"");
        }

        private void OnStatusUpdated(object? sender, StatusUpdateEventArgs e)
        {
            try
            {
                if (App.Current?.Dispatcher != null)
                {
                    App.Current.Dispatcher.Invoke(() =>
                    {
                        if (e.OfflineStatus != null)
                            OfflineStatus = e.OfflineStatus;
                        
                        if (e.OnlineStatus != null)
                            OnlineStatus = e.OnlineStatus;
                    });
                }
                else
                {
                    // For unit tests where App.Current might be null
                    if (e.OfflineStatus != null)
                        OfflineStatus = e.OfflineStatus;
                    
                    if (e.OnlineStatus != null)
                        OnlineStatus = e.OnlineStatus;
                }
            }
            catch
            {
                // Fallback for unit tests
                if (e.OfflineStatus != null)
                    OfflineStatus = e.OfflineStatus;
                
                if (e.OnlineStatus != null)
                    OnlineStatus = e.OnlineStatus;
            }
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value))
                return false;

            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion

        #region IDisposable

        public void Dispose()
        {
            _autoRefreshTimer?.Stop();
            _statusMonitoringService.StatusUpdated -= OnStatusUpdated;
        }

        #endregion
    }

    /// <summary>
    /// 简单的命令实现
    /// </summary>
    public class LogViewerRelayCommand : ICommand
    {
        private readonly Func<Task>? _executeAsync;
        private readonly Action? _execute;
        private readonly Func<bool>? _canExecute;
        private bool _isExecuting;

        public LogViewerRelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public LogViewerRelayCommand(Func<Task> executeAsync, Func<bool>? canExecute = null)
        {
            _executeAsync = executeAsync ?? throw new ArgumentNullException(nameof(executeAsync));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object? parameter)
        {
            return !_isExecuting && (_canExecute?.Invoke() ?? true);
        }

        public async void Execute(object? parameter)
        {
            if (!CanExecute(parameter))
                return;

            try
            {
                _isExecuting = true;
                CommandManager.InvalidateRequerySuggested();

                if (_executeAsync != null)
                {
                    await _executeAsync();
                }
                else
                {
                    _execute?.Invoke();
                }
            }
            finally
            {
                _isExecuting = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }
}