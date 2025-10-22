using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using GitLabOfflineSync.Models;
using System.Text.Json;

namespace GitLabOfflineSync.Services
{
    public class LoggingService : ILoggingService
    {
        private readonly string _logDirectory;
        private readonly SemaphoreSlim _logSemaphore;
        private readonly int _maxLogFileSize;
        private readonly Encoding _encoding;

        public LoggingService(string? logDirectory = null)
        {
            _logDirectory = logDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GitLabOfflineSync", "Logs");
            _logSemaphore = new SemaphoreSlim(1, 1);
            _maxLogFileSize = 10 * 1024 * 1024; // 10MB
            _encoding = Encoding.UTF8;

            // 确保日志目录存在
            Directory.CreateDirectory(_logDirectory);
        }

        public async Task LogOperationAsync(string operationType, string operationObject, string result, string? details = null)
        {
            var logEntry = new LogEntry
            {
                Timestamp = DateTime.Now,
                OperationType = operationType ?? string.Empty,
                OperationObject = operationObject ?? string.Empty,
                Result = result ?? string.Empty,
                Details = details ?? string.Empty,
                Level = LogLevel.Info
            };

            await WriteLogEntryAsync(logEntry);
        }

        public async Task LogErrorAsync(string operationType, string operationObject, Exception exception)
        {
            var logEntry = new LogEntry
            {
                Timestamp = DateTime.Now,
                OperationType = operationType ?? string.Empty,
                OperationObject = operationObject ?? string.Empty,
                Result = "错误",
                Details = exception?.ToString() ?? string.Empty,
                Level = LogLevel.Error
            };

            await WriteLogEntryAsync(logEntry);
        }

        public async Task LogWarningAsync(string operationType, string operationObject, string warning)
        {
            var logEntry = new LogEntry
            {
                Timestamp = DateTime.Now,
                OperationType = operationType ?? string.Empty,
                OperationObject = operationObject ?? string.Empty,
                Result = "警告",
                Details = warning ?? string.Empty,
                Level = LogLevel.Warning
            };

            await WriteLogEntryAsync(logEntry);
        }

        public async Task<IEnumerable<LogEntry>> GetRecentLogsAsync(int count = 100)
        {
            var allLogs = new List<LogEntry>();
            var logFiles = GetLogFiles().OrderByDescending(f => f.CreationTime).Take(5); // 最近5个日志文件

            foreach (var logFile in logFiles)
            {
                var logs = await ReadLogEntriesFromFileAsync(logFile.FullName);
                allLogs.AddRange(logs);
                
                if (allLogs.Count >= count * 2) // 获取更多日志以便正确排序
                    break;
            }

            return allLogs.OrderByDescending(l => l.Timestamp).Take(count);
        }

        public async Task<IEnumerable<LogEntry>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var allLogs = new List<LogEntry>();
            var logFiles = GetLogFilesInDateRange(startDate, endDate);

            foreach (var logFile in logFiles)
            {
                var logs = await ReadLogEntriesFromFileAsync(logFile.FullName);
                allLogs.AddRange(logs.Where(l => l.Timestamp >= startDate && l.Timestamp <= endDate));
            }

            return allLogs.OrderByDescending(l => l.Timestamp);
        }

        public async Task<IEnumerable<LogEntry>> GetLogsByLevelAsync(LogLevel level, int count = 100)
        {
            var recentLogs = await GetRecentLogsAsync(count * 2); // 获取更多日志以便过滤
            return recentLogs.Where(l => l.Level == level).Take(count);
        }

        public async Task<IEnumerable<LogEntry>> SearchLogsAsync(string keyword, int count = 100)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return new List<LogEntry>();

            var recentLogs = await GetRecentLogsAsync(count * 3); // 获取更多日志以便搜索
            var searchKeyword = keyword.ToLowerInvariant();

            return recentLogs.Where(l => 
                l.OperationType.ToLowerInvariant().Contains(searchKeyword) ||
                l.OperationObject.ToLowerInvariant().Contains(searchKeyword) ||
                l.Result.ToLowerInvariant().Contains(searchKeyword) ||
                l.Details.ToLowerInvariant().Contains(searchKeyword)
            ).Take(count);
        }

        public async Task CleanupOldLogsAsync(int daysToKeep = 30)
        {
            await _logSemaphore.WaitAsync();
            try
            {
                var cutoffDate = DateTime.Now.AddDays(-daysToKeep);
                var logFiles = GetLogFiles();

                foreach (var logFile in logFiles)
                {
                    if (logFile.CreationTime < cutoffDate)
                    {
                        try
                        {
                            File.Delete(logFile.FullName);
                        }
                        catch (Exception ex)
                        {
                            // 记录删除失败，但不抛出异常
                            Console.WriteLine($"Failed to delete old log file {logFile.Name}: {ex.Message}");
                        }
                    }
                }
            }
            finally
            {
                _logSemaphore.Release();
            }
        }

        private async Task WriteLogEntryAsync(LogEntry logEntry)
        {
            await _logSemaphore.WaitAsync();
            try
            {
                var logFileName = GetLogFileName(logEntry.Timestamp);
                var logFilePath = Path.Combine(_logDirectory, logFileName);
                var logLine = FormatLogEntry(logEntry);

                // 检查文件大小，如果超过限制则创建新文件
                if (File.Exists(logFilePath) && new FileInfo(logFilePath).Length > _maxLogFileSize)
                {
                    logFileName = GetLogFileName(logEntry.Timestamp, true);
                    logFilePath = Path.Combine(_logDirectory, logFileName);
                }

                await File.AppendAllTextAsync(logFilePath, logLine + Environment.NewLine, _encoding);
            }
            finally
            {
                _logSemaphore.Release();
            }
        }

        private string GetLogFileName(DateTime date, bool withSequence = false)
        {
            var baseName = $"sync_log_{date:yyyy-MM-dd}";
            
            if (!withSequence)
                return $"{baseName}.log";

            // 如果需要序列号，找到下一个可用的序列号
            var sequence = 1;
            string fileName;
            do
            {
                fileName = $"{baseName}_{sequence:D2}.log";
                sequence++;
            } while (File.Exists(Path.Combine(_logDirectory, fileName)) && 
                     new FileInfo(Path.Combine(_logDirectory, fileName)).Length > _maxLogFileSize);

            return fileName;
        }

        private string FormatLogEntry(LogEntry logEntry)
        {
            var levelText = logEntry.Level switch
            {
                LogLevel.Info => "信息",
                LogLevel.Warning => "警告",
                LogLevel.Error => "错误",
                _ => "未知"
            };

            var result = string.IsNullOrWhiteSpace(logEntry.Details) 
                ? $"结果: {logEntry.Result}"
                : $"结果: {logEntry.Result} - 详情: {logEntry.Details}";

            return $"[{logEntry.Timestamp:yyyy-MM-dd HH:mm:ss}] [{levelText}] [{logEntry.OperationType}] {logEntry.OperationObject} - {result}";
        }

        private async Task<List<LogEntry>> ReadLogEntriesFromFileAsync(string filePath)
        {
            var logEntries = new List<LogEntry>();

            try
            {
                if (!File.Exists(filePath))
                    return logEntries;

                var lines = await File.ReadAllLinesAsync(filePath, _encoding);
                
                foreach (var line in lines)
                {
                    var logEntry = ParseLogLine(line);
                    if (logEntry != null)
                        logEntries.Add(logEntry);
                }
            }
            catch (Exception ex)
            {
                // 记录解析错误，但不抛出异常
                Console.WriteLine($"Failed to read log file {filePath}: {ex.Message}");
            }

            return logEntries;
        }

        private LogEntry ParseLogLine(string line)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(line))
                    return null;

                // 解析格式: [YYYY-MM-DD HH:MM:SS] [级别] [操作类型] 操作对象 - 结果: [信息]
                var parts = line.Split(new[] { "] [", "] " }, StringSplitOptions.RemoveEmptyEntries);
                
                if (parts.Length < 4)
                    return null;

                // 提取时间戳
                var timestampStr = parts[0].TrimStart('[');
                if (!DateTime.TryParseExact(timestampStr, "yyyy-MM-dd HH:mm:ss", null, System.Globalization.DateTimeStyles.None, out var timestamp))
                    return null;

                // 提取级别
                var levelStr = parts[1];
                var level = levelStr switch
                {
                    "信息" => LogLevel.Info,
                    "警告" => LogLevel.Warning,
                    "错误" => LogLevel.Error,
                    _ => LogLevel.Info
                };

                // 提取操作类型
                var operationType = parts[2];

                // 提取操作对象和结果
                var remaining = string.Join("] ", parts.Skip(3));
                var dashIndex = remaining.IndexOf(" - ");
                
                string operationObject, result, details = string.Empty;
                
                if (dashIndex > 0)
                {
                    operationObject = remaining.Substring(0, dashIndex);
                    var resultPart = remaining.Substring(dashIndex + 3);
                    
                    // 检查是否有详情
                    var detailsIndex = resultPart.IndexOf(" - 详情: ");
                    if (detailsIndex > 0)
                    {
                        result = resultPart.Substring(0, detailsIndex).Replace("结果: ", "");
                        details = resultPart.Substring(detailsIndex + " - 详情: ".Length);
                    }
                    else
                    {
                        result = resultPart.Replace("结果: ", "");
                    }
                }
                else
                {
                    operationObject = remaining;
                    result = string.Empty;
                }

                return new LogEntry
                {
                    Timestamp = timestamp,
                    Level = level,
                    OperationType = operationType,
                    OperationObject = operationObject,
                    Result = result,
                    Details = details
                };
            }
            catch
            {
                return null;
            }
        }

        private FileInfo[] GetLogFiles()
        {
            var directoryInfo = new DirectoryInfo(_logDirectory);
            return directoryInfo.GetFiles("sync_log_*.log", SearchOption.TopDirectoryOnly)
                               .OrderBy(f => f.CreationTime)
                               .ToArray();
        }

        private FileInfo[] GetLogFilesInDateRange(DateTime startDate, DateTime endDate)
        {
            var allLogFiles = GetLogFiles();
            var relevantFiles = new List<FileInfo>();

            foreach (var file in allLogFiles)
            {
                // 从文件名提取日期
                var fileName = Path.GetFileNameWithoutExtension(file.Name);
                var datePart = fileName.Replace("sync_log_", "").Split('_')[0]; // 获取日期部分，忽略序列号
                
                if (DateTime.TryParseExact(datePart, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var fileDate))
                {
                    if (fileDate.Date >= startDate.Date && fileDate.Date <= endDate.Date)
                    {
                        relevantFiles.Add(file);
                    }
                }
            }

            return relevantFiles.ToArray();
        }

        public void Dispose()
        {
            _logSemaphore?.Dispose();
        }
    }
}