using System;

namespace GitLabOfflineSync.Models
{
    /// <summary>
    /// 定义系统中所有错误类型的枚举
    /// </summary>
    public enum ErrorType
    {
        // 配置相关错误
        InvalidRepositoryPath,
        InvalidGitLabUrl,
        ConfigurationFileCorrupted,
        ConfigurationLoadFailed,
        ConfigurationSaveFailed,

        // Git操作错误
        RepositoryNotFound,
        UncommittedChanges,
        NetworkTimeout,
        MergeConflict,
        GitCommandFailed,
        InvalidGitRepository,
        PushFailed,
        PullFailed,
        CommitFailed,

        // 介质操作错误
        MediaNotAccessible,
        InsufficientSpace,
        FileCorrupted,
        PermissionDenied,
        MediaNotFound,
        CopyFailed,
        DeleteFailed,

        // 同步操作错误
        SyncFileGenerationFailed,
        SyncFileApplicationFailed,
        PatchValidationFailed,
        BundleValidationFailed,
        ConflictResolutionRequired,
        VersionIncompatible,

        // 系统错误
        UnexpectedError,
        ServiceUnavailable,
        TimeoutError,
        CancellationRequested
    }

    /// <summary>
    /// 错误严重程度级别
    /// </summary>
    public enum ErrorSeverity
    {
        Info,
        Warning,
        Error,
        Critical
    }

    /// <summary>
    /// 错误恢复策略类型
    /// </summary>
    public enum RecoveryStrategy
    {
        None,
        Retry,
        UserIntervention,
        AutoRecover,
        Fallback
    }
}