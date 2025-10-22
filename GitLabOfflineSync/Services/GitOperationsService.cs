using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LibGit2Sharp;
using GitLabOfflineSync.Models;
using Microsoft.Extensions.Logging;

namespace GitLabOfflineSync.Services
{
    public class GitOperationsService : IGitOperationsService
    {
        private readonly ILogger<GitOperationsService> _logger;

        public GitOperationsService(ILogger<GitOperationsService> logger)
        {
            _logger = logger;
        }

        public async Task<bool> IsValidRepositoryAsync(string path)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                    {
                        _logger.LogDebug("Path is null, empty, or directory does not exist: {Path}", path);
                        return false;
                    }

                    using var repo = new Repository(path);
                    _logger.LogDebug("Repository validation successful for path: {Path}", path);
                    return true;
                }
                catch (RepositoryNotFoundException)
                {
                    _logger.LogDebug("Repository not found at path: {Path}", path);
                    return false;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating repository at path: {Path}", path);
                    return false;
                }
            });
        }

        public async Task<RepositoryInfo> GetRepositoryStatusAsync(string path)
        {
            return await Task.Run(() =>
            {
                var repositoryInfo = new RepositoryInfo
                {
                    Path = path,
                    IsValid = false,
                    HasUncommittedChanges = false,
                    UncommittedFilesCount = 0,
                    UnpushedCommitsCount = 0,
                    CurrentBranch = string.Empty,
                    LastSyncTime = DateTime.MinValue
                };

                try
                {
                    if (!Directory.Exists(path))
                    {
                        _logger.LogWarning("Directory does not exist: {Path}", path);
                        return repositoryInfo;
                    }

                    using var repo = new Repository(path);
                    repositoryInfo.IsValid = true;
                    repositoryInfo.CurrentBranch = repo.Head.FriendlyName;

                    // Check for uncommitted changes
                    var status = repo.RetrieveStatus();
                    repositoryInfo.HasUncommittedChanges = status.IsDirty;
                    repositoryInfo.UncommittedFilesCount = status.Modified.Count() + 
                                                          status.Added.Count() + 
                                                          status.Removed.Count() + 
                                                          status.Untracked.Count();

                    // Count unpushed commits (commits ahead of remote)
                    var remoteBranch = repo.Head.TrackedBranch;
                    if (remoteBranch != null)
                    {
                        var divergence = repo.ObjectDatabase.CalculateHistoryDivergence(repo.Head.Tip, remoteBranch.Tip);
                        repositoryInfo.UnpushedCommitsCount = divergence?.AheadBy ?? 0;
                    }
                    else
                    {
                        // If no remote tracking branch, count all commits
                        repositoryInfo.UnpushedCommitsCount = repo.Head.Commits.Count();
                    }

                    _logger.LogDebug("Repository status retrieved for {Path}: Valid={IsValid}, Uncommitted={UncommittedCount}, Unpushed={UnpushedCount}", 
                        path, repositoryInfo.IsValid, repositoryInfo.UncommittedFilesCount, repositoryInfo.UnpushedCommitsCount);

                    return repositoryInfo;
                }
                catch (RepositoryNotFoundException)
                {
                    _logger.LogWarning("Repository not found at path: {Path}", path);
                    return repositoryInfo;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting repository status for path: {Path}", path);
                    return repositoryInfo;
                }
            });
        }

        public async Task<IEnumerable<CommitInfo>> GetUnpushedCommitsAsync(string path)
        {
            return await Task.Run(() =>
            {
                var commits = new List<CommitInfo>();

                try
                {
                    if (!Directory.Exists(path))
                    {
                        _logger.LogWarning("Directory does not exist: {Path}", path);
                        return commits;
                    }

                    using var repo = new Repository(path);
                    var remoteBranch = repo.Head.TrackedBranch;

                    IEnumerable<Commit> unpushedCommits;
                    if (remoteBranch != null)
                    {
                        // Get commits that are ahead of remote
                        var filter = new CommitFilter
                        {
                            ExcludeReachableFrom = remoteBranch.Tip,
                            IncludeReachableFrom = repo.Head.Tip
                        };
                        unpushedCommits = repo.Commits.QueryBy(filter);
                    }
                    else
                    {
                        // If no remote tracking branch, get all commits
                        unpushedCommits = repo.Head.Commits;
                    }

                    foreach (var commit in unpushedCommits)
                    {
                        var modifiedFiles = new List<string>();
                        
                        // Get modified files from commit
                        if (commit.Parents.Any())
                        {
                            var parent = commit.Parents.First();
                            var changes = repo.Diff.Compare<TreeChanges>(parent.Tree, commit.Tree);
                            modifiedFiles.AddRange(changes.Select(c => c.Path));
                        }
                        else
                        {
                            // First commit - all files are new
                            modifiedFiles.AddRange(commit.Tree.Select(entry => entry.Path));
                        }

                        commits.Add(new CommitInfo
                        {
                            Sha = commit.Sha,
                            Message = commit.Message.Trim(),
                            Author = commit.Author.Name,
                            CommitTime = commit.Author.When.DateTime,
                            ModifiedFiles = modifiedFiles
                        });
                    }

                    _logger.LogDebug("Retrieved {Count} unpushed commits from {Path}", commits.Count, path);
                    return commits;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error getting unpushed commits for path: {Path}", path);
                    return commits;
                }
            });
        }

        public async Task<string> CreateCommitAsync(string path, IEnumerable<string> files, string message)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    if (string.IsNullOrWhiteSpace(message))
                    {
                        throw new ArgumentException("Commit message cannot be empty", nameof(message));
                    }

                    using var repo = new Repository(path);
                    
                    // Stage the specified files
                    foreach (var file in files)
                    {
                        Commands.Stage(repo, file);
                    }

                    // Create signature (you might want to get this from configuration)
                    var signature = new Signature("GitLab Offline Sync", "sync@localhost", DateTimeOffset.Now);
                    
                    // Create the commit
                    var commit = repo.Commit(message, signature, signature);
                    
                    _logger.LogInformation("Created commit {Sha} in repository {Path}", commit.Sha, path);
                    return commit.Sha;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error creating commit in repository {Path}", path);
                    throw;
                }
            });
        }

        public async Task<bool> UndoLastCommitAsync(string path)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    using var repo = new Repository(path);
                    
                    // Check if there are any commits to undo
                    if (!repo.Head.Commits.Any())
                    {
                        _logger.LogWarning("No commits to undo in repository {Path}", path);
                        return false;
                    }

                    // Check if repository is clean (no uncommitted changes)
                    var status = repo.RetrieveStatus();
                    if (status.IsDirty)
                    {
                        throw new InvalidOperationException("Repository has uncommitted changes. Please commit or stash changes before undoing last commit.");
                    }

                    // Use git reset to undo the last commit
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = "reset --soft HEAD~1",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        throw new InvalidOperationException("Failed to start git process for commit undo");
                    }

                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        var error = process.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Git reset failed: {error}");
                    }

                    _logger.LogInformation("Successfully undid last commit in repository {Path}", path);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error undoing last commit in repository {Path}", path);
                    return false;
                }
            });
        }

        public async Task<string> GeneratePatchAsync(string path, string outputPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    using var repo = new Repository(path);
                    var remoteBranch = repo.Head.TrackedBranch;

                    // Ensure output directory exists
                    var outputDir = Path.GetDirectoryName(outputPath);
                    if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    {
                        Directory.CreateDirectory(outputDir);
                    }

                    // Generate patch file name if not provided
                    if (string.IsNullOrEmpty(Path.GetFileName(outputPath)))
                    {
                        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        outputPath = Path.Combine(outputPath, $"sync_patch_{timestamp}.patch");
                    }

                    // Use git format-patch command for better compatibility
                    var commitCount = repo.Head.Commits.Count();
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"format-patch --stdout --root HEAD",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        throw new InvalidOperationException("Failed to start git process");
                    }

                    var patchContent = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        var error = process.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Git format-patch failed: {error}");
                    }

                    // Write patch file
                    File.WriteAllText(outputPath, patchContent);
                    
                    _logger.LogInformation("Generated patch file: {OutputPath}", outputPath);
                    return outputPath;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating patch for repository {Path}", path);
                    throw;
                }
            });
        }

        public async Task<string> GenerateBundleAsync(string path, string outputPath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    using var repo = new Repository(path);

                    // Ensure output directory exists
                    var outputDir = Path.GetDirectoryName(outputPath);
                    if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
                    {
                        Directory.CreateDirectory(outputDir);
                    }

                    // Generate bundle file name if not provided
                    if (string.IsNullOrEmpty(Path.GetFileName(outputPath)))
                    {
                        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        outputPath = Path.Combine(outputPath, $"sync_bundle_{timestamp}.bundle");
                    }

                    // Create bundle using git command (LibGit2Sharp doesn't have direct bundle support)
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"bundle create \"{outputPath}\" HEAD",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        throw new InvalidOperationException("Failed to start git process");
                    }

                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        var error = process.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Git bundle creation failed: {error}");
                    }

                    _logger.LogInformation("Generated bundle file: {OutputPath}", outputPath);
                    return outputPath;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error generating bundle for repository {Path}", path);
                    throw;
                }
            });
        }

        public async Task<bool> ValidatePatchFileAsync(string patchFilePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(patchFilePath))
                    {
                        _logger.LogWarning("Patch file not found: {PatchFilePath}", patchFilePath);
                        return false;
                    }

                    // Check file extension
                    if (!patchFilePath.EndsWith(".patch", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogWarning("Invalid patch file extension: {PatchFilePath}", patchFilePath);
                        return false;
                    }

                    // Read and validate patch content
                    var content = File.ReadAllText(patchFilePath);
                    if (string.IsNullOrWhiteSpace(content))
                    {
                        _logger.LogWarning("Patch file is empty: {PatchFilePath}", patchFilePath);
                        return false;
                    }

                    // Basic patch format validation - look for common patch headers
                    var lines = content.Split('\n');
                    bool hasValidPatchFormat = false;

                    foreach (var line in lines)
                    {
                        if (line.StartsWith("From ") || 
                            line.StartsWith("diff --git") || 
                            line.StartsWith("--- ") || 
                            line.StartsWith("+++ ") ||
                            line.StartsWith("@@"))
                        {
                            hasValidPatchFormat = true;
                            break;
                        }
                    }

                    if (!hasValidPatchFormat)
                    {
                        _logger.LogWarning("Patch file does not contain valid patch format: {PatchFilePath}", patchFilePath);
                        return false;
                    }

                    _logger.LogDebug("Patch file validation successful: {PatchFilePath}", patchFilePath);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating patch file: {PatchFilePath}", patchFilePath);
                    return false;
                }
            });
        }

        public async Task<bool> ValidateBundleFileAsync(string bundleFilePath)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!File.Exists(bundleFilePath))
                    {
                        _logger.LogWarning("Bundle file not found: {BundleFilePath}", bundleFilePath);
                        return false;
                    }

                    // Check file extension
                    if (!bundleFilePath.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                    {
                        _logger.LogWarning("Invalid bundle file extension: {BundleFilePath}", bundleFilePath);
                        return false;
                    }

                    // Check file size (bundle files should not be empty)
                    var fileInfo = new FileInfo(bundleFilePath);
                    if (fileInfo.Length == 0)
                    {
                        _logger.LogWarning("Bundle file is empty: {BundleFilePath}", bundleFilePath);
                        return false;
                    }

                    // Use git bundle verify command to validate the bundle
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"bundle verify \"{bundleFilePath}\"",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        _logger.LogWarning("Failed to start git process for bundle validation");
                        return false;
                    }

                    process.WaitForExit();
                    
                    if (process.ExitCode == 0)
                    {
                        _logger.LogDebug("Bundle file validation successful: {BundleFilePath}", bundleFilePath);
                        return true;
                    }
                    else
                    {
                        var error = process.StandardError.ReadToEnd();
                        _logger.LogWarning("Bundle file validation failed: {BundleFilePath}, Error: {Error}", bundleFilePath, error);
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error validating bundle file: {BundleFilePath}", bundleFilePath);
                    return false;
                }
            });
        }

        public async Task<IEnumerable<string>> DetectConflictsAsync(string path, string syncFile)
        {
            return await Task.Run(() =>
            {
                var conflictFiles = new List<string>();
                
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    if (!File.Exists(syncFile))
                    {
                        throw new FileNotFoundException($"Sync file not found: {syncFile}");
                    }

                    using var repo = new Repository(path);
                    
                    // Check if repository is clean
                    var status = repo.RetrieveStatus();
                    if (status.IsDirty)
                    {
                        conflictFiles.Add("Repository has uncommitted changes");
                        return conflictFiles;
                    }

                    // Determine file type and check for conflicts
                    if (syncFile.EndsWith(".patch", StringComparison.OrdinalIgnoreCase))
                    {
                        // For patch files, use git apply --check
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "git",
                            Arguments = $"apply --check \"{syncFile}\"",
                            WorkingDirectory = path,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var process = System.Diagnostics.Process.Start(startInfo);
                        if (process != null)
                        {
                            process.WaitForExit();
                            
                            if (process.ExitCode != 0)
                            {
                                var error = process.StandardError.ReadToEnd();
                                var lines = error.Split('\n', StringSplitOptions.RemoveEmptyEntries);
                                
                                foreach (var line in lines)
                                {
                                    if (line.Contains("error:") || line.Contains("failed:"))
                                    {
                                        conflictFiles.Add(line.Trim());
                                    }
                                }
                            }
                        }
                    }
                    else if (syncFile.EndsWith(".bundle", StringComparison.OrdinalIgnoreCase))
                    {
                        // For bundle files, we can't easily detect conflicts without applying
                        // So we'll do a dry-run check by examining the bundle contents
                        var startInfo = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "git",
                            Arguments = $"bundle list-heads \"{syncFile}\"",
                            WorkingDirectory = path,
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            RedirectStandardError = true,
                            CreateNoWindow = true
                        };

                        using var process = System.Diagnostics.Process.Start(startInfo);
                        if (process != null)
                        {
                            process.WaitForExit();
                            
                            if (process.ExitCode != 0)
                            {
                                var error = process.StandardError.ReadToEnd();
                                conflictFiles.Add($"Bundle validation failed: {error}");
                            }
                        }
                    }

                    _logger.LogDebug("Conflict detection completed for {SyncFile}. Found {ConflictCount} potential conflicts", 
                        syncFile, conflictFiles.Count);
                    
                    return conflictFiles;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error detecting conflicts for sync file {SyncFile}", syncFile);
                    conflictFiles.Add($"Error detecting conflicts: {ex.Message}");
                    return conflictFiles;
                }
            });
        }

        public async Task<bool> ApplyPatchAsync(string path, string patchFile)
        {
            return await Task.Run(async () =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    if (!File.Exists(patchFile))
                    {
                        throw new FileNotFoundException($"Patch file not found: {patchFile}");
                    }

                    // Validate patch file first
                    var isValidPatch = await ValidatePatchFileAsync(patchFile);
                    if (!isValidPatch)
                    {
                        throw new InvalidOperationException("Invalid patch file format");
                    }

                    // Detect conflicts before applying
                    var conflicts = await DetectConflictsAsync(path, patchFile);
                    if (conflicts.Any())
                    {
                        var conflictMessage = string.Join("; ", conflicts);
                        throw new InvalidOperationException($"Cannot apply patch due to conflicts: {conflictMessage}");
                    }

                    // Apply the patch
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"apply \"{patchFile}\"",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var applyProcess = System.Diagnostics.Process.Start(startInfo);
                    if (applyProcess == null)
                    {
                        throw new InvalidOperationException("Failed to start git process for patch apply");
                    }

                    applyProcess.WaitForExit();
                    
                    if (applyProcess.ExitCode != 0)
                    {
                        var error = applyProcess.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Patch apply failed: {error}");
                    }

                    _logger.LogInformation("Successfully applied patch {PatchFile} to repository {Path}", patchFile, path);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error applying patch {PatchFile} to repository {Path}", patchFile, path);
                    return false;
                }
            });
        }

        public async Task<bool> ApplyBundleAsync(string path, string bundleFile)
        {
            return await Task.Run(async () =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    if (!File.Exists(bundleFile))
                    {
                        throw new FileNotFoundException($"Bundle file not found: {bundleFile}");
                    }

                    // Validate bundle file first
                    var isValidBundle = await ValidateBundleFileAsync(bundleFile);
                    if (!isValidBundle)
                    {
                        throw new InvalidOperationException("Invalid bundle file format");
                    }

                    // Detect conflicts before applying
                    var conflicts = await DetectConflictsAsync(path, bundleFile);
                    if (conflicts.Any())
                    {
                        var conflictMessage = string.Join("; ", conflicts);
                        throw new InvalidOperationException($"Cannot apply bundle due to conflicts: {conflictMessage}");
                    }

                    // Pull from bundle
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"pull \"{bundleFile}\" HEAD",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var pullProcess = System.Diagnostics.Process.Start(startInfo);
                    if (pullProcess == null)
                    {
                        throw new InvalidOperationException("Failed to start git process for bundle pull");
                    }

                    pullProcess.WaitForExit();
                    
                    if (pullProcess.ExitCode != 0)
                    {
                        var error = pullProcess.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Bundle pull failed: {error}");
                    }

                    _logger.LogInformation("Successfully applied bundle {BundleFile} to repository {Path}", bundleFile, path);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error applying bundle {BundleFile} to repository {Path}", bundleFile, path);
                    return false;
                }
            });
        }

        public async Task<bool> PushToRemoteAsync(string path, string remoteName, string branchName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    using var repo = new Repository(path);
                    var remote = repo.Network.Remotes[remoteName];
                    if (remote == null)
                    {
                        throw new InvalidOperationException($"Remote '{remoteName}' not found");
                    }

                    var branch = repo.Branches[branchName];
                    if (branch == null)
                    {
                        throw new InvalidOperationException($"Branch '{branchName}' not found");
                    }

                    // Push using git command for better error handling
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"push {remoteName} {branchName}",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        throw new InvalidOperationException("Failed to start git process for push");
                    }

                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        var error = process.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Git push failed: {error}");
                    }

                    _logger.LogInformation("Successfully pushed branch {BranchName} to remote {RemoteName} in repository {Path}", 
                        branchName, remoteName, path);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error pushing to remote {RemoteName} branch {BranchName} in repository {Path}", 
                        remoteName, branchName, path);
                    return false;
                }
            });
        }

        public async Task<bool> PullFromRemoteAsync(string path, string remoteName, string branchName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (!Directory.Exists(path))
                    {
                        throw new DirectoryNotFoundException($"Repository directory not found: {path}");
                    }

                    using var repo = new Repository(path);
                    var remote = repo.Network.Remotes[remoteName];
                    if (remote == null)
                    {
                        throw new InvalidOperationException($"Remote '{remoteName}' not found");
                    }

                    // Check if repository is clean
                    var status = repo.RetrieveStatus();
                    if (status.IsDirty)
                    {
                        throw new InvalidOperationException("Repository has uncommitted changes. Please commit or stash changes before pulling.");
                    }

                    // Pull using git command
                    var startInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "git",
                        Arguments = $"pull {remoteName} {branchName}",
                        WorkingDirectory = path,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using var process = System.Diagnostics.Process.Start(startInfo);
                    if (process == null)
                    {
                        throw new InvalidOperationException("Failed to start git process for pull");
                    }

                    process.WaitForExit();
                    
                    if (process.ExitCode != 0)
                    {
                        var error = process.StandardError.ReadToEnd();
                        throw new InvalidOperationException($"Git pull failed: {error}");
                    }

                    _logger.LogInformation("Successfully pulled from remote {RemoteName} branch {BranchName} in repository {Path}", 
                        remoteName, branchName, path);
                    return true;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error pulling from remote {RemoteName} branch {BranchName} in repository {Path}", 
                        remoteName, branchName, path);
                    return false;
                }
            });
        }
    }
}