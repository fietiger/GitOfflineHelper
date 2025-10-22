using System;
using System.Collections.Generic;

namespace GitLabOfflineSync.Models
{
    public class RepositoryInfo
    {
        public string Path { get; set; } = string.Empty;
        public bool IsValid { get; set; }
        public bool HasUncommittedChanges { get; set; }
        public int UncommittedFilesCount { get; set; }
        public int UnpushedCommitsCount { get; set; }
        public string CurrentBranch { get; set; } = string.Empty;
        public DateTime LastSyncTime { get; set; }
    }

    public class CommitInfo
    {
        public string Sha { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string Author { get; set; } = string.Empty;
        public DateTime CommitTime { get; set; }
        public IEnumerable<string> ModifiedFiles { get; set; } = new List<string>();
    }

    public class SyncFileInfo
    {
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime CreatedTime { get; set; }
        public SyncFileType FileType { get; set; }
        public bool IsValid { get; set; }
    }

    public enum SyncFileType
    {
        Patch,
        Bundle
    }

    public class SyncResult
    {
        public bool IsSuccess { get; set; }
        public string Message { get; set; } = string.Empty;
        public string GeneratedFilePath { get; set; } = string.Empty;
        public IEnumerable<string> ConflictFiles { get; set; } = new List<string>();
        public TimeSpan Duration { get; set; }
    }

    public class MediaInfo
    {
        public string DriveLetter { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public long TotalSpace { get; set; }
        public long FreeSpace { get; set; }
        public bool IsWritable { get; set; }
    }

    public class LogEntry
    {
        public DateTime Timestamp { get; set; }
        public string OperationType { get; set; } = string.Empty;
        public string OperationObject { get; set; } = string.Empty;
        public string Result { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public LogLevel Level { get; set; }
    }

    public enum LogLevel
    {
        Info,
        Warning,
        Error
    }

    public class MediaEventArgs : EventArgs
    {
        public MediaInfo MediaInfo { get; set; } = new MediaInfo();
    }

    public class ProgressInfo
    {
        public string Operation { get; set; } = string.Empty;
        public int PercentComplete { get; set; }
        public string CurrentStep { get; set; } = string.Empty;
    }

    public class ValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; } = string.Empty;

        public ValidationResult(bool isValid, string errorMessage = "")
        {
            IsValid = isValid;
            ErrorMessage = errorMessage;
        }

        public static ValidationResult Success(string message = "验证成功")
        {
            return new ValidationResult(true, message);
        }

        public static ValidationResult Failure(string errorMessage)
        {
            return new ValidationResult(false, errorMessage);
        }
    }

    public enum SyncDirection
    {
        OfflineToOnline,
        OnlineToOffline
    }

    public enum WizardStep
    {
        SelectDirection,
        SelectFiles,
        Preview,
        Execute,
        Complete
    }

    public class WizardStepInfo
    {
        public WizardStep Step { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsCompleted { get; set; }
        public bool IsActive { get; set; }
        public bool IsEnabled { get; set; } = true;
    }

    public class SyncOperation
    {
        public SyncDirection Direction { get; set; }
        public string SourceRepository { get; set; } = string.Empty;
        public string TargetRepository { get; set; } = string.Empty;
        public MediaInfo? SelectedMedia { get; set; }
        public List<SyncFileInfo> SelectedFiles { get; set; } = new List<SyncFileInfo>();
        public SyncFileType FileType { get; set; } = SyncFileType.Bundle;
        public string OutputPath { get; set; } = string.Empty;
    }
}