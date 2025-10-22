using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface IRemovableMediaManager
    {
        event EventHandler<MediaEventArgs> MediaInserted;
        event EventHandler<MediaEventArgs> MediaRemoved;
        
        Task<IEnumerable<MediaInfo>> GetAvailableMediaAsync();
        Task<bool> CopyFileToMediaAsync(string sourceFile, string mediaPath);
        Task<IEnumerable<SyncFileInfo>> GetSyncFilesFromMediaAsync(string mediaPath);
        Task<bool> DeleteFileFromMediaAsync(string filePath);
        Task<bool> ValidateFileIntegrityAsync(string filePath);
    }
}