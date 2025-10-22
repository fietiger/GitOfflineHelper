using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface ILoggingService
    {
        /// <summary>
        /// 记录操作日志
        /// </summary>
        /// <param name="operationType">操作类型</param>
        /// <param name="operationObject">操作对象</param>
        /// <param name="result">操作结果</param>
        /// <param name="details">详细信息</param>
        Task LogOperationAsync(string operationType, string operationObject, string result, string? details = null);

        /// <summary>
        /// 记录错误日志
        /// </summary>
        /// <param name="operationType">操作类型</param>
        /// <param name="operationObject">操作对象</param>
        /// <param name="exception">异常信息</param>
        Task LogErrorAsync(string operationType, string operationObject, Exception exception);

        /// <summary>
        /// 记录警告日志
        /// </summary>
        /// <param name="operationType">操作类型</param>
        /// <param name="operationObject">操作对象</param>
        /// <param name="warning">警告信息</param>
        Task LogWarningAsync(string operationType, string operationObject, string warning);

        /// <summary>
        /// 获取最近的日志条目
        /// </summary>
        /// <param name="count">获取数量</param>
        /// <returns>日志条目列表</returns>
        Task<IEnumerable<LogEntry>> GetRecentLogsAsync(int count = 100);

        /// <summary>
        /// 根据日期范围获取日志
        /// </summary>
        /// <param name="startDate">开始日期</param>
        /// <param name="endDate">结束日期</param>
        /// <returns>日志条目列表</returns>
        Task<IEnumerable<LogEntry>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate);

        /// <summary>
        /// 根据日志级别过滤日志
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="count">获取数量</param>
        /// <returns>过滤后的日志条目列表</returns>
        Task<IEnumerable<LogEntry>> GetLogsByLevelAsync(LogLevel level, int count = 100);

        /// <summary>
        /// 搜索包含指定关键词的日志
        /// </summary>
        /// <param name="keyword">搜索关键词</param>
        /// <param name="count">获取数量</param>
        /// <returns>匹配的日志条目列表</returns>
        Task<IEnumerable<LogEntry>> SearchLogsAsync(string keyword, int count = 100);

        /// <summary>
        /// 清理过期日志文件
        /// </summary>
        /// <param name="daysToKeep">保留天数</param>
        Task CleanupOldLogsAsync(int daysToKeep = 30);
    }
}