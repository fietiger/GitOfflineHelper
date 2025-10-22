using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;
using NUnit.Framework;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class LoggingServiceTests
    {
        private LoggingService _loggingService;
        private string _testLogDirectory;

        [SetUp]
        public void Setup()
        {
            _testLogDirectory = Path.Combine(Path.GetTempPath(), "GitLabOfflineSyncTests", Guid.NewGuid().ToString());
            Directory.CreateDirectory(_testLogDirectory);
            _loggingService = new LoggingService(_testLogDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            _loggingService?.Dispose();
            
            if (Directory.Exists(_testLogDirectory))
            {
                try
                {
                    Directory.Delete(_testLogDirectory, true);
                }
                catch
                {
                    // 忽略清理错误
                }
            }
        }

        [Test]
        public async Task LogOperationAsync_ShouldCreateLogFile_WhenLoggingOperation()
        {
            // Arrange
            var operationType = "Git操作";
            var operationObject = "测试仓库";
            var result = "成功";
            var details = "提交创建成功";

            // Act
            await _loggingService.LogOperationAsync(operationType, operationObject, result, details);

            // Assert
            var logFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            Assert.That(logFiles.Length, Is.EqualTo(1));

            var logContent = await File.ReadAllTextAsync(logFiles[0]);
            Assert.That(logContent, Does.Contain(operationType));
            Assert.That(logContent, Does.Contain(operationObject));
            Assert.That(logContent, Does.Contain(result));
            Assert.That(logContent, Does.Contain(details));
            Assert.That(logContent, Does.Contain("[信息]"));
        }

        [Test]
        public async Task LogErrorAsync_ShouldCreateErrorLog_WhenLoggingException()
        {
            // Arrange
            var operationType = "文件操作";
            var operationObject = "配置文件";
            var exception = new FileNotFoundException("配置文件未找到");

            // Act
            await _loggingService.LogErrorAsync(operationType, operationObject, exception);

            // Assert
            var logFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            Assert.That(logFiles.Length, Is.EqualTo(1));

            var logContent = await File.ReadAllTextAsync(logFiles[0]);
            Assert.That(logContent, Does.Contain(operationType));
            Assert.That(logContent, Does.Contain(operationObject));
            Assert.That(logContent, Does.Contain("错误"));
            Assert.That(logContent, Does.Contain("[错误]"));
            Assert.That(logContent, Does.Contain("FileNotFoundException"));
        }

        [Test]
        public async Task LogWarningAsync_ShouldCreateWarningLog_WhenLoggingWarning()
        {
            // Arrange
            var operationType = "介质检测";
            var operationObject = "USB设备";
            var warning = "设备空间不足";

            // Act
            await _loggingService.LogWarningAsync(operationType, operationObject, warning);

            // Assert
            var logFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            Assert.That(logFiles.Length, Is.EqualTo(1));

            var logContent = await File.ReadAllTextAsync(logFiles[0]);
            Assert.That(logContent, Does.Contain(operationType));
            Assert.That(logContent, Does.Contain(operationObject));
            Assert.That(logContent, Does.Contain("警告"));
            Assert.That(logContent, Does.Contain("[警告]"));
            Assert.That(logContent, Does.Contain(warning));
        }

        [Test]
        public async Task LogFileName_ShouldFollowCorrectFormat_WhenCreatingDailyLogs()
        {
            // Arrange & Act
            await _loggingService.LogOperationAsync("测试", "对象", "结果");

            // Assert
            var logFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            Assert.That(logFiles.Length, Is.EqualTo(1));

            var fileName = Path.GetFileName(logFiles[0]);
            var expectedPattern = $"sync_log_{DateTime.Now:yyyy-MM-dd}.log";
            Assert.That(fileName, Is.EqualTo(expectedPattern));
        }

        [Test]
        public async Task GetRecentLogsAsync_ShouldReturnCorrectNumberOfLogs_WhenRequestingRecentLogs()
        {
            // Arrange
            for (int i = 0; i < 5; i++)
            {
                await _loggingService.LogOperationAsync($"操作{i}", $"对象{i}", $"结果{i}");
                await Task.Delay(10); // 确保时间戳不同
            }

            // Act
            var recentLogs = await _loggingService.GetRecentLogsAsync(3);

            // Assert
            Assert.That(recentLogs.Count(), Is.EqualTo(3));
            
            var logsList = recentLogs.ToList();
            // 验证返回的是最近的3个日志，按时间戳降序排列
            Assert.That(logsList.All(l => l.OperationType.StartsWith("操作")), Is.True);
            
            // 验证时间戳是降序排列的
            for (int i = 0; i < logsList.Count - 1; i++)
            {
                Assert.That(logsList[i].Timestamp, Is.GreaterThanOrEqualTo(logsList[i + 1].Timestamp));
            }
        }

        [Test]
        public async Task GetLogsByLevelAsync_ShouldReturnOnlySpecifiedLevel_WhenFilteringByLevel()
        {
            // Arrange
            await _loggingService.LogOperationAsync("信息操作", "对象1", "成功");
            await _loggingService.LogWarningAsync("警告操作", "对象2", "警告信息");
            await _loggingService.LogErrorAsync("错误操作", "对象3", new Exception("测试异常"));

            // Act
            var errorLogs = await _loggingService.GetLogsByLevelAsync(LogLevel.Error);
            var warningLogs = await _loggingService.GetLogsByLevelAsync(LogLevel.Warning);
            var infoLogs = await _loggingService.GetLogsByLevelAsync(LogLevel.Info);

            // Assert
            Assert.That(errorLogs.Count(), Is.EqualTo(1));
            Assert.That(errorLogs.First().Level, Is.EqualTo(LogLevel.Error));
            Assert.That(errorLogs.First().OperationType, Is.EqualTo("错误操作"));

            Assert.That(warningLogs.Count(), Is.EqualTo(1));
            Assert.That(warningLogs.First().Level, Is.EqualTo(LogLevel.Warning));
            Assert.That(warningLogs.First().OperationType, Is.EqualTo("警告操作"));

            Assert.That(infoLogs.Count(), Is.EqualTo(1));
            Assert.That(infoLogs.First().Level, Is.EqualTo(LogLevel.Info));
            Assert.That(infoLogs.First().OperationType, Is.EqualTo("信息操作"));
        }

        [Test]
        public async Task SearchLogsAsync_ShouldReturnMatchingLogs_WhenSearchingByKeyword()
        {
            // Arrange
            await _loggingService.LogOperationAsync("Git操作", "仓库A", "成功");
            await _loggingService.LogOperationAsync("文件操作", "配置文件", "失败");
            await _loggingService.LogOperationAsync("Git操作", "仓库B", "成功");

            // Act
            var gitLogs = await _loggingService.SearchLogsAsync("Git");
            var configLogs = await _loggingService.SearchLogsAsync("配置");
            var successLogs = await _loggingService.SearchLogsAsync("成功");

            // Assert
            Assert.That(gitLogs.Count(), Is.EqualTo(2));
            Assert.That(gitLogs.All(l => l.OperationType.Contains("Git")), Is.True);

            Assert.That(configLogs.Count(), Is.EqualTo(1));
            Assert.That(configLogs.First().OperationObject, Is.EqualTo("配置文件"));

            Assert.That(successLogs.Count(), Is.EqualTo(2));
            Assert.That(successLogs.All(l => l.Result.Contains("成功")), Is.True);
        }

        [Test]
        public async Task SearchLogsAsync_ShouldReturnEmptyList_WhenKeywordIsEmpty()
        {
            // Arrange
            await _loggingService.LogOperationAsync("测试操作", "测试对象", "测试结果");

            // Act
            var emptyKeywordLogs = await _loggingService.SearchLogsAsync("");
            var nullKeywordLogs = await _loggingService.SearchLogsAsync(null);
            var whitespaceKeywordLogs = await _loggingService.SearchLogsAsync("   ");

            // Assert
            Assert.That(emptyKeywordLogs.Count(), Is.EqualTo(0));
            Assert.That(nullKeywordLogs.Count(), Is.EqualTo(0));
            Assert.That(whitespaceKeywordLogs.Count(), Is.EqualTo(0));
        }

        [Test]
        public async Task GetLogsByDateRangeAsync_ShouldReturnLogsInRange_WhenFilteringByDateRange()
        {
            // Arrange
            var today = DateTime.Today;
            var yesterday = today.AddDays(-1);
            var tomorrow = today.AddDays(1);

            await _loggingService.LogOperationAsync("今日操作", "对象1", "结果1");

            // Act
            var todayLogs = await _loggingService.GetLogsByDateRangeAsync(today, today.AddDays(1));
            var yesterdayLogs = await _loggingService.GetLogsByDateRangeAsync(yesterday, yesterday.AddDays(1));
            var tomorrowLogs = await _loggingService.GetLogsByDateRangeAsync(tomorrow, tomorrow.AddDays(1));

            // Assert
            Assert.That(todayLogs.Count(), Is.EqualTo(1));
            Assert.That(yesterdayLogs.Count(), Is.EqualTo(0));
            Assert.That(tomorrowLogs.Count(), Is.EqualTo(0));
        }

        [Test]
        public async Task CleanupOldLogsAsync_ShouldDeleteOldLogFiles_WhenCleaningUp()
        {
            // Arrange
            var oldLogFile = Path.Combine(_testLogDirectory, "sync_log_2020-01-01.log");
            await File.WriteAllTextAsync(oldLogFile, "旧日志内容");
            File.SetCreationTime(oldLogFile, DateTime.Now.AddDays(-40));

            await _loggingService.LogOperationAsync("新操作", "新对象", "新结果");

            // Act
            await _loggingService.CleanupOldLogsAsync(30);

            // Assert
            var remainingFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            Assert.That(remainingFiles.Length, Is.EqualTo(1));
            Assert.That(remainingFiles[0], Does.Not.Contain("2020-01-01"));
        }

        [Test]
        public async Task LogFormatting_ShouldFollowSpecifiedFormat_WhenWritingLogs()
        {
            // Arrange
            var operationType = "Git操作";
            var operationObject = "测试仓库";
            var result = "成功";
            var details = "提交SHA: abc123";

            // Act
            await _loggingService.LogOperationAsync(operationType, operationObject, result, details);

            // Assert
            var logFiles = Directory.GetFiles(_testLogDirectory, "sync_log_*.log");
            var logContent = await File.ReadAllTextAsync(logFiles[0]);
            
            // 验证格式: [YYYY-MM-DD HH:MM:SS] [级别] [操作类型] 操作对象 - 结果: [信息]
            Assert.That(logContent, Does.Match(@"\[\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\]"));
            Assert.That(logContent, Does.Contain("[信息]"));
            Assert.That(logContent, Does.Contain($"[{operationType}]"));
            Assert.That(logContent, Does.Contain($"{operationObject} - 结果: {result} - 详情: {details}"));
        }

        [Test]
        public async Task ConcurrentLogging_ShouldHandleMultipleThreads_WhenLoggingConcurrently()
        {
            // Arrange
            var tasks = new Task[10];

            // Act
            for (int i = 0; i < 10; i++)
            {
                var index = i;
                tasks[i] = Task.Run(async () =>
                {
                    await _loggingService.LogOperationAsync($"并发操作{index}", $"对象{index}", $"结果{index}");
                });
            }

            await Task.WhenAll(tasks);

            // Assert
            var recentLogs = await _loggingService.GetRecentLogsAsync(10);
            Assert.That(recentLogs.Count(), Is.EqualTo(10));

            // 验证所有日志都被正确记录
            for (int i = 0; i < 10; i++)
            {
                Assert.That(recentLogs.Any(l => l.OperationType == $"并发操作{i}"), Is.True);
            }
        }

        [Test]
        public async Task LogParsing_ShouldCorrectlyParseLogEntries_WhenReadingFromFile()
        {
            // Arrange
            var originalOperationType = "Git操作";
            var originalOperationObject = "测试仓库";
            var originalResult = "成功";
            var originalDetails = "提交创建完成";

            await _loggingService.LogOperationAsync(originalOperationType, originalOperationObject, originalResult, originalDetails);

            // Act
            var recentLogs = await _loggingService.GetRecentLogsAsync(1);
            var parsedLog = recentLogs.First();

            // Assert
            Assert.That(parsedLog.OperationType, Is.EqualTo(originalOperationType));
            Assert.That(parsedLog.OperationObject, Is.EqualTo(originalOperationObject));
            Assert.That(parsedLog.Result, Is.EqualTo(originalResult));
            Assert.That(parsedLog.Details, Is.EqualTo(originalDetails));
            Assert.That(parsedLog.Level, Is.EqualTo(LogLevel.Info));
            Assert.That(parsedLog.Timestamp.Date, Is.EqualTo(DateTime.Today));
        }
    }
}