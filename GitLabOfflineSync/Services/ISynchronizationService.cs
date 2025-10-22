using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface ISynchronizationService
    {
        Task<SyncResult> GenerateOfflineToOnlineSyncAsync(string offlinePath, string mediaPath);
        Task<SyncResult> ApplyOfflineToOnlineSyncAsync(string onlinePath, string syncFile);
        Task<SyncResult> GenerateOnlineToOfflineSyncAsync(string onlinePath, string mediaPath);
        Task<SyncResult> ApplyOnlineToOfflineSyncAsync(string offlinePath, string syncFile);
        Task<bool> PushChangesToGitLabAsync(string onlinePath);
        Task<bool> PullChangesFromGitLabAsync(string onlinePath);
    }
}