using System.Collections.Generic;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public interface IGitOperationsService
    {
        Task<bool> IsValidRepositoryAsync(string path);
        Task<RepositoryInfo> GetRepositoryStatusAsync(string path);
        Task<IEnumerable<CommitInfo>> GetUnpushedCommitsAsync(string path);
        Task<string> CreateCommitAsync(string path, IEnumerable<string> files, string message);
        Task<bool> UndoLastCommitAsync(string path);
        Task<string> GeneratePatchAsync(string path, string outputPath);
        Task<string> GenerateBundleAsync(string path, string outputPath);
        Task<bool> ValidatePatchFileAsync(string patchFilePath);
        Task<bool> ValidateBundleFileAsync(string bundleFilePath);
        Task<IEnumerable<string>> DetectConflictsAsync(string path, string syncFile);
        Task<bool> ApplyPatchAsync(string path, string patchFile);
        Task<bool> ApplyBundleAsync(string path, string bundleFile);
        Task<bool> PushToRemoteAsync(string path, string remoteName, string branchName);
        Task<bool> PullFromRemoteAsync(string path, string remoteName, string branchName);
    }
}