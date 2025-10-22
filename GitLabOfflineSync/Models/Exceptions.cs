using System;
using System.Collections.Generic;

namespace GitLabOfflineSync.Models
{
    /// <summary>
    /// 系统基础异常类
    /// </summary>
    public class GitLabSyncException : Exception
    {
        public ErrorType ErrorType { get; }
        public ErrorSeverity Severity { get; }
        public RecoveryStrategy RecoveryStrategy { get; }
        public Dictionary<string, object> Context { get; }

        public GitLabSyncException(ErrorType errorType, string message, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.None)
            : base(message)
        {
            ErrorType = errorType;
            Severity = severity;
            RecoveryStrategy = recoveryStrategy;
            Context = new Dictionary<string, object>();
        }

        public GitLabSyncException(ErrorType errorType, string message, Exception innerException, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.None)
            : base(message, innerException)
        {
            ErrorType = errorType;
            Severity = severity;
            RecoveryStrategy = recoveryStrategy;
            Context = new Dictionary<string, object>();
        }

        public void AddContext(string key, object value)
        {
            Context[key] = value;
        }
    }

    /// <summary>
    /// 配置相关异常
    /// </summary>
    public class ConfigurationException : GitLabSyncException
    {
        public ConfigurationException(ErrorType errorType, string message, ErrorSeverity severity = ErrorSeverity.Error)
            : base(errorType, message, severity, RecoveryStrategy.UserIntervention)
        {
        }

        public ConfigurationException(ErrorType errorType, string message, Exception innerException, ErrorSeverity severity = ErrorSeverity.Error)
            : base(errorType, message, innerException, severity, RecoveryStrategy.UserIntervention)
        {
        }
    }

    /// <summary>
    /// Git操作相关异常
    /// </summary>
    public class GitOperationException : GitLabSyncException
    {
        public string RepositoryPath { get; }

        public GitOperationException(ErrorType errorType, string message, string repositoryPath, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.Retry)
            : base(errorType, message, severity, recoveryStrategy)
        {
            RepositoryPath = repositoryPath;
            AddContext("RepositoryPath", repositoryPath);
        }

        public GitOperationException(ErrorType errorType, string message, string repositoryPath, Exception innerException, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.Retry)
            : base(errorType, message, innerException, severity, recoveryStrategy)
        {
            RepositoryPath = repositoryPath;
            AddContext("RepositoryPath", repositoryPath);
        }
    }

    /// <summary>
    /// 介质操作相关异常
    /// </summary>
    public class MediaOperationException : GitLabSyncException
    {
        public string MediaPath { get; }

        public MediaOperationException(ErrorType errorType, string message, string mediaPath, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.Retry)
            : base(errorType, message, severity, recoveryStrategy)
        {
            MediaPath = mediaPath;
            AddContext("MediaPath", mediaPath);
        }

        public MediaOperationException(ErrorType errorType, string message, string mediaPath, Exception innerException, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.Retry)
            : base(errorType, message, innerException, severity, recoveryStrategy)
        {
            MediaPath = mediaPath;
            AddContext("MediaPath", mediaPath);
        }
    }

    /// <summary>
    /// 同步操作相关异常
    /// </summary>
    public class SynchronizationException : GitLabSyncException
    {
        public string SyncFilePath { get; }
        public IEnumerable<string> ConflictFiles { get; }

        public SynchronizationException(ErrorType errorType, string message, string syncFilePath = null, IEnumerable<string> conflictFiles = null, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.UserIntervention)
            : base(errorType, message, severity, recoveryStrategy)
        {
            SyncFilePath = syncFilePath;
            ConflictFiles = conflictFiles ?? new List<string>();
            
            if (!string.IsNullOrEmpty(syncFilePath))
                AddContext("SyncFilePath", syncFilePath);
            
            if (conflictFiles != null)
                AddContext("ConflictFiles", conflictFiles);
        }

        public SynchronizationException(ErrorType errorType, string message, Exception innerException, string syncFilePath, IEnumerable<string> conflictFiles, ErrorSeverity severity = ErrorSeverity.Error, RecoveryStrategy recoveryStrategy = RecoveryStrategy.UserIntervention)
            : base(errorType, message, innerException, severity, recoveryStrategy)
        {
            SyncFilePath = syncFilePath;
            ConflictFiles = conflictFiles ?? new List<string>();
            
            if (!string.IsNullOrEmpty(syncFilePath))
                AddContext("SyncFilePath", syncFilePath);
            
            if (conflictFiles != null)
                AddContext("ConflictFiles", conflictFiles);
        }
    }
}