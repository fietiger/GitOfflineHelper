using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;
using Microsoft.Extensions.Logging;

namespace GitLabOfflineSync.Services
{
    public class SynchronizationService : ISynchronizationService
    {
        private readonly IGitOperationsService _gitOperationsService;
        private readonly IRemovableMediaManager _removableMediaManager;
        private readonly ILogger<SynchronizationService> _logger;

        public SynchronizationService(
            IGitOperationsService gitOperationsService,
            IRemovableMediaManager removableMediaManager,
            ILogger<SynchronizationService> logger)
        {
            _gitOperationsService = gitOperationsService ?? throw new ArgumentNullException(nameof(gitOperationsService));
            _removableMediaManager = removableMediaManager ?? throw new ArgumentNullException(nameof(removableMediaManager));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<SyncResult> GenerateOfflineToOnlineSyncAsync(string offlinePath, string mediaPath)
        {
            var startTime = DateTime.Now;
            _logger.LogInformation("Starting offline to online sync generation for repository: {OfflinePath}", offlinePath);

            try
            {
                // Validate offline repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(offlinePath);
                if (!isValidRepo)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Invalid offline repository path",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(offlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Repository has uncommitted changes. Please commit or stash changes before generating sync files.",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Check if there are unpushed commits
                if (repoStatus.UnpushedCommitsCount == 0)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "No unpushed commits found. Nothing to sync.",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Create sync directory on media
                var syncDir = Path.Combine(mediaPath, "sync_bundles");
                if (!Directory.Exists(syncDir))
                {
                    Directory.CreateDirectory(syncDir);
                }

                // Generate bundle file (preferred over patch for complete history)
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var bundleFileName = $"offline_to_online_{timestamp}.bundle";
                var bundlePath = Path.Combine(syncDir, bundleFileName);

                var generatedBundlePath = await _gitOperationsService.GenerateBundleAsync(offlinePath, bundlePath);

                // Copy bundle to media
                var copySuccess = await _removableMediaManager.CopyFileToMediaAsync(generatedBundlePath, bundlePath);
                if (!copySuccess)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Failed to copy sync file to removable media",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Validate the copied file
                var isValidFile = await _removableMediaManager.ValidateFileIntegrityAsync(bundlePath);
                if (!isValidFile)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Sync file validation failed after copying to media",
                        Duration = DateTime.Now - startTime
                    };
                }

                _logger.LogInformation("Successfully generated offline to online sync file: {BundlePath}", bundlePath);

                return new SyncResult
                {
                    IsSuccess = true,
                    Message = $"Successfully generated sync file with {repoStatus.UnpushedCommitsCount} commits",
                    GeneratedFilePath = bundlePath,
                    Duration = DateTime.Now - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating offline to online sync for repository: {OfflinePath}", offlinePath);
                return new SyncResult
                {
                    IsSuccess = false,
                    Message = $"Error generating sync file: {ex.Message}",
                    Duration = DateTime.Now - startTime
                };
            }
        }

        public async Task<SyncResult> ApplyOfflineToOnlineSyncAsync(string onlinePath, string syncFile)
        {
            var startTime = DateTime.Now;
            _logger.LogInformation("Starting offline to online sync application for repository: {OnlinePath}", onlinePath);

            try
            {
                // Validate online repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(onlinePath);
                if (!isValidRepo)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Invalid online repository path",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(onlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Repository has uncommitted changes. Please commit or stash changes before applying sync files.",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Validate sync file
                if (!File.Exists(syncFile))
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Sync file not found",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Detect potential conflicts
                var conflicts = await _gitOperationsService.DetectConflictsAsync(onlinePath, syncFile);
                if (conflicts.Any())
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Conflicts detected. Please resolve conflicts before applying sync file.",
                        ConflictFiles = conflicts,
                        Duration = DateTime.Now - startTime
                    };
                }

                // Apply sync file based on type
                bool applySuccess;
                if (syncFile.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                {
                    // Validate bundle file first
                    var isValidBundle = await _gitOperationsService.ValidateBundleFileAsync(syncFile);
                    if (!isValidBundle)
                    {
                        return new SyncResult
                        {
                            IsSuccess = false,
                            Message = "Invalid bundle file format",
                            Duration = DateTime.Now - startTime
                        };
                    }

                    applySuccess = await _gitOperationsService.ApplyBundleAsync(onlinePath, syncFile);
                }
                else if (syncFile.EndsWith(".patch", StringComparison.OrdinalIgnoreCase))
                {
                    // Validate patch file first
                    var isValidPatch = await _gitOperationsService.ValidatePatchFileAsync(syncFile);
                    if (!isValidPatch)
                    {
                        return new SyncResult
                        {
                            IsSuccess = false,
                            Message = "Invalid patch file format",
                            Duration = DateTime.Now - startTime
                        };
                    }

                    applySuccess = await _gitOperationsService.ApplyPatchAsync(onlinePath, syncFile);
                }
                else
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Unsupported sync file format. Only .bundle and .patch files are supported.",
                        Duration = DateTime.Now - startTime
                    };
                }

                if (!applySuccess)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Failed to apply sync file to repository",
                        Duration = DateTime.Now - startTime
                    };
                }

                _logger.LogInformation("Successfully applied offline to online sync file: {SyncFile}", syncFile);

                return new SyncResult
                {
                    IsSuccess = true,
                    Message = "Successfully applied sync file to online repository",
                    Duration = DateTime.Now - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying offline to online sync for repository: {OnlinePath}", onlinePath);
                return new SyncResult
                {
                    IsSuccess = false,
                    Message = $"Error applying sync file: {ex.Message}",
                    Duration = DateTime.Now - startTime
                };
            }
        }

        public async Task<SyncResult> GenerateOnlineToOfflineSyncAsync(string onlinePath, string mediaPath)
        {
            var startTime = DateTime.Now;
            _logger.LogInformation("Starting online to offline sync generation for repository: {OnlinePath}", onlinePath);

            try
            {
                // Validate online repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(onlinePath);
                if (!isValidRepo)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Invalid online repository path",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(onlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Repository has uncommitted changes. Please commit changes before generating sync files.",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Pull latest changes from GitLab first
                var pullSuccess = await PullChangesFromGitLabAsync(onlinePath);
                if (!pullSuccess)
                {
                    _logger.LogWarning("Failed to pull latest changes from GitLab. Proceeding with current state.");
                }

                // Create sync directory on media
                var syncDir = Path.Combine(mediaPath, "sync_bundles");
                if (!Directory.Exists(syncDir))
                {
                    Directory.CreateDirectory(syncDir);
                }

                // Generate bundle file with latest changes
                var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                var bundleFileName = $"online_to_offline_{timestamp}.bundle";
                var bundlePath = Path.Combine(syncDir, bundleFileName);

                var generatedBundlePath = await _gitOperationsService.GenerateBundleAsync(onlinePath, bundlePath);

                // Copy bundle to media
                var copySuccess = await _removableMediaManager.CopyFileToMediaAsync(generatedBundlePath, bundlePath);
                if (!copySuccess)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Failed to copy sync file to removable media",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Validate the copied file
                var isValidFile = await _removableMediaManager.ValidateFileIntegrityAsync(bundlePath);
                if (!isValidFile)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Sync file validation failed after copying to media",
                        Duration = DateTime.Now - startTime
                    };
                }

                _logger.LogInformation("Successfully generated online to offline sync file: {BundlePath}", bundlePath);

                return new SyncResult
                {
                    IsSuccess = true,
                    Message = "Successfully generated sync file with latest changes from GitLab",
                    GeneratedFilePath = bundlePath,
                    Duration = DateTime.Now - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating online to offline sync for repository: {OnlinePath}", onlinePath);
                return new SyncResult
                {
                    IsSuccess = false,
                    Message = $"Error generating sync file: {ex.Message}",
                    Duration = DateTime.Now - startTime
                };
            }
        }

        public async Task<SyncResult> ApplyOnlineToOfflineSyncAsync(string offlinePath, string syncFile)
        {
            var startTime = DateTime.Now;
            _logger.LogInformation("Starting online to offline sync application for repository: {OfflinePath}", offlinePath);

            try
            {
                // Validate offline repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(offlinePath);
                if (!isValidRepo)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Invalid offline repository path",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(offlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Repository has uncommitted changes. Please commit or stash changes before applying sync files.",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Validate sync file
                if (!File.Exists(syncFile))
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Sync file not found",
                        Duration = DateTime.Now - startTime
                    };
                }

                // Detect potential conflicts
                var conflicts = await _gitOperationsService.DetectConflictsAsync(offlinePath, syncFile);
                if (conflicts.Any())
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Conflicts detected. Please resolve conflicts before applying sync file.",
                        ConflictFiles = conflicts,
                        Duration = DateTime.Now - startTime
                    };
                }

                // Apply sync file based on type
                bool applySuccess;
                if (syncFile.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                {
                    // Validate bundle file first
                    var isValidBundle = await _gitOperationsService.ValidateBundleFileAsync(syncFile);
                    if (!isValidBundle)
                    {
                        return new SyncResult
                        {
                            IsSuccess = false,
                            Message = "Invalid bundle file format",
                            Duration = DateTime.Now - startTime
                        };
                    }

                    applySuccess = await _gitOperationsService.ApplyBundleAsync(offlinePath, syncFile);
                }
                else if (syncFile.EndsWith(".patch", StringComparison.OrdinalIgnoreCase))
                {
                    // Validate patch file first
                    var isValidPatch = await _gitOperationsService.ValidatePatchFileAsync(syncFile);
                    if (!isValidPatch)
                    {
                        return new SyncResult
                        {
                            IsSuccess = false,
                            Message = "Invalid patch file format",
                            Duration = DateTime.Now - startTime
                        };
                    }

                    applySuccess = await _gitOperationsService.ApplyPatchAsync(offlinePath, syncFile);
                }
                else
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Unsupported sync file format. Only .bundle and .patch files are supported.",
                        Duration = DateTime.Now - startTime
                    };
                }

                if (!applySuccess)
                {
                    return new SyncResult
                    {
                        IsSuccess = false,
                        Message = "Failed to apply sync file to repository",
                        Duration = DateTime.Now - startTime
                    };
                }

                _logger.LogInformation("Successfully applied online to offline sync file: {SyncFile}", syncFile);

                return new SyncResult
                {
                    IsSuccess = true,
                    Message = "Successfully applied sync file to offline repository",
                    Duration = DateTime.Now - startTime
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error applying online to offline sync for repository: {OfflinePath}", offlinePath);
                return new SyncResult
                {
                    IsSuccess = false,
                    Message = $"Error applying sync file: {ex.Message}",
                    Duration = DateTime.Now - startTime
                };
            }
        }

        public async Task<bool> PushChangesToGitLabAsync(string onlinePath)
        {
            _logger.LogInformation("Pushing changes to GitLab for repository: {OnlinePath}", onlinePath);

            try
            {
                // Validate repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(onlinePath);
                if (!isValidRepo)
                {
                    _logger.LogError("Invalid repository path: {OnlinePath}", onlinePath);
                    return false;
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(onlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    _logger.LogError("Repository has uncommitted changes. Cannot push to GitLab.");
                    return false;
                }

                if (repoStatus.UnpushedCommitsCount == 0)
                {
                    _logger.LogInformation("No unpushed commits found. Nothing to push to GitLab.");
                    return true; // Not an error, just nothing to push
                }

                // Push to remote (assuming 'origin' as remote name and current branch)
                var pushSuccess = await _gitOperationsService.PushToRemoteAsync(onlinePath, "origin", repoStatus.CurrentBranch);
                
                if (pushSuccess)
                {
                    _logger.LogInformation("Successfully pushed {CommitCount} commits to GitLab", repoStatus.UnpushedCommitsCount);
                }
                else
                {
                    _logger.LogError("Failed to push changes to GitLab");
                }

                return pushSuccess;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pushing changes to GitLab for repository: {OnlinePath}", onlinePath);
                return false;
            }
        }

        public async Task<bool> PullChangesFromGitLabAsync(string onlinePath)
        {
            _logger.LogInformation("Pulling changes from GitLab for repository: {OnlinePath}", onlinePath);

            try
            {
                // Validate repository
                var isValidRepo = await _gitOperationsService.IsValidRepositoryAsync(onlinePath);
                if (!isValidRepo)
                {
                    _logger.LogError("Invalid repository path: {OnlinePath}", onlinePath);
                    return false;
                }

                // Check repository status
                var repoStatus = await _gitOperationsService.GetRepositoryStatusAsync(onlinePath);
                if (repoStatus.HasUncommittedChanges)
                {
                    _logger.LogError("Repository has uncommitted changes. Cannot pull from GitLab.");
                    return false;
                }

                // Pull from remote (assuming 'origin' as remote name and current branch)
                var pullSuccess = await _gitOperationsService.PullFromRemoteAsync(onlinePath, "origin", repoStatus.CurrentBranch);
                
                if (pullSuccess)
                {
                    _logger.LogInformation("Successfully pulled changes from GitLab");
                }
                else
                {
                    _logger.LogError("Failed to pull changes from GitLab");
                }

                return pullSuccess;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pulling changes from GitLab for repository: {OnlinePath}", onlinePath);
                return false;
            }
        }
    }
}