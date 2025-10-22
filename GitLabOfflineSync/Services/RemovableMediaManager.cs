using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading.Tasks;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Services
{
    public class RemovableMediaManager : IRemovableMediaManager, IDisposable
    {
        private ManagementEventWatcher? _insertWatcher;
        private ManagementEventWatcher? _removeWatcher;
        private bool _disposed = false;

        public event EventHandler<MediaEventArgs>? MediaInserted;
        public event EventHandler<MediaEventArgs>? MediaRemoved;

        // Windows API constants
        private const uint DRIVE_REMOVABLE = 2;
        private const uint DRIVE_FIXED = 3;
        private const uint DRIVE_REMOTE = 4;
        private const uint DRIVE_CDROM = 5;
        private const uint DRIVE_RAMDISK = 6;

        [DllImport("kernel32.dll")]
        private static extern uint GetDriveType(string lpRootPathName);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        private static extern bool GetDiskFreeSpaceEx(
            string lpDirectoryName,
            out ulong lpFreeBytesAvailable,
            out ulong lpTotalNumberOfBytes,
            out ulong lpTotalNumberOfFreeBytes);

        public RemovableMediaManager()
        {
            InitializeWatchers();
        }

        private void InitializeWatchers()
        {
            try
            {
                // 监控USB设备插入
                var insertQuery = new WqlEventQuery("SELECT * FROM Win32_VolumeChangeEvent WHERE EventType = 2");
                _insertWatcher = new ManagementEventWatcher(insertQuery);
                _insertWatcher.EventArrived += OnMediaInserted;
                _insertWatcher.Start();

                // 监控USB设备移除
                var removeQuery = new WqlEventQuery("SELECT * FROM Win32_VolumeChangeEvent WHERE EventType = 3");
                _removeWatcher = new ManagementEventWatcher(removeQuery);
                _removeWatcher.EventArrived += OnMediaRemoved;
                _removeWatcher.Start();
            }
            catch (Exception ex)
            {
                // 如果WMI不可用，记录错误但不抛出异常
                System.Diagnostics.Debug.WriteLine($"Failed to initialize media watchers: {ex.Message}");
            }
        }

        private async void OnMediaInserted(object sender, EventArrivedEventArgs e)
        {
            try
            {
                var driveName = e.NewEvent["DriveName"]?.ToString();
                if (!string.IsNullOrEmpty(driveName))
                {
                    await Task.Delay(1000); // 等待设备完全就绪
                    var mediaInfo = await GetMediaInfoAsync(driveName);
                    if (mediaInfo != null && IsRemovableMedia(driveName))
                    {
                        MediaInserted?.Invoke(this, new MediaEventArgs { MediaInfo = mediaInfo });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error handling media insertion: {ex.Message}");
            }
        }

        private void OnMediaRemoved(object sender, EventArrivedEventArgs e)
        {
            try
            {
                var driveName = e.NewEvent["DriveName"]?.ToString();
                if (!string.IsNullOrEmpty(driveName))
                {
                    var mediaInfo = new MediaInfo
                    {
                        DriveLetter = driveName.Replace(":", ""),
                        Path = driveName
                    };
                    MediaRemoved?.Invoke(this, new MediaEventArgs { MediaInfo = mediaInfo });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error handling media removal: {ex.Message}");
            }
        }

        public async Task<IEnumerable<MediaInfo>> GetAvailableMediaAsync()
        {
            return await Task.Run(() =>
            {
                var mediaList = new List<MediaInfo>();
                var drives = DriveInfo.GetDrives();

                foreach (var drive in drives)
                {
                    try
                    {
                        if (drive.IsReady && IsRemovableMedia(drive.Name))
                        {
                            var mediaInfo = GetMediaInfoSync(drive.Name);
                            if (mediaInfo != null)
                            {
                                mediaList.Add(mediaInfo);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Error getting info for drive {drive.Name}: {ex.Message}");
                    }
                }

                return mediaList;
            });
        }

        private bool IsRemovableMedia(string drivePath)
        {
            try
            {
                var driveType = GetDriveType(drivePath);
                return driveType == DRIVE_REMOVABLE;
            }
            catch
            {
                return false;
            }
        }

        private async Task<MediaInfo?> GetMediaInfoAsync(string drivePath)
        {
            return await Task.Run(() => GetMediaInfoSync(drivePath));
        }

        private MediaInfo? GetMediaInfoSync(string drivePath)
        {
            try
            {
                if (!Directory.Exists(drivePath))
                    return null;

                var driveInfo = new DriveInfo(drivePath);
                if (!driveInfo.IsReady)
                    return null;

                // 获取磁盘空间信息
                bool spaceResult = GetDiskFreeSpaceEx(
                    drivePath,
                    out ulong freeBytes,
                    out ulong totalBytes,
                    out ulong totalFreeBytes);

                if (!spaceResult)
                {
                    // 如果API调用失败，使用DriveInfo作为备选
                    totalBytes = (ulong)driveInfo.TotalSize;
                    freeBytes = (ulong)driveInfo.AvailableFreeSpace;
                }

                // 检查写入权限
                bool isWritable = CheckWritePermission(drivePath);

                return new MediaInfo
                {
                    DriveLetter = drivePath.Replace(":", "").Replace("\\", ""),
                    Path = drivePath,
                    TotalSpace = (long)totalBytes,
                    FreeSpace = (long)freeBytes,
                    IsWritable = isWritable
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error getting media info for {drivePath}: {ex.Message}");
                return null;
            }
        }

        private bool CheckWritePermission(string drivePath)
        {
            try
            {
                var testFile = Path.Combine(drivePath, $"test_write_{Guid.NewGuid()}.tmp");
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> CopyFileToMediaAsync(string sourceFile, string mediaPath)
        {
            try
            {
                if (!File.Exists(sourceFile))
                    return false;

                if (!Directory.Exists(mediaPath))
                    return false;

                var fileName = Path.GetFileName(sourceFile);
                var destinationPath = Path.Combine(mediaPath, fileName);

                await Task.Run(() =>
                {
                    File.Copy(sourceFile, destinationPath, overwrite: true);
                });

                // 验证复制是否成功
                return File.Exists(destinationPath) && 
                       new FileInfo(sourceFile).Length == new FileInfo(destinationPath).Length;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error copying file to media: {ex.Message}");
                return false;
            }
        }

        public async Task<IEnumerable<SyncFileInfo>> GetSyncFilesFromMediaAsync(string mediaPath)
        {
            return await Task.Run(() =>
            {
                var syncFiles = new List<SyncFileInfo>();

                try
                {
                    if (!Directory.Exists(mediaPath))
                        return (IEnumerable<SyncFileInfo>)syncFiles;

                    // 查找.patch和.bundle文件
                    var patchFiles = Directory.GetFiles(mediaPath, "*.patch", SearchOption.AllDirectories);
                    var bundleFiles = Directory.GetFiles(mediaPath, "*.bundle", SearchOption.AllDirectories);

                    foreach (var file in patchFiles)
                    {
                        var fileInfo = new FileInfo(file);
                        syncFiles.Add(new SyncFileInfo
                        {
                            FileName = fileInfo.Name,
                            FilePath = file,
                            FileSize = fileInfo.Length,
                            CreatedTime = fileInfo.CreationTime,
                            FileType = SyncFileType.Patch,
                            IsValid = ValidateFileIntegritySync(file)
                        });
                    }

                    foreach (var file in bundleFiles)
                    {
                        var fileInfo = new FileInfo(file);
                        syncFiles.Add(new SyncFileInfo
                        {
                            FileName = fileInfo.Name,
                            FilePath = file,
                            FileSize = fileInfo.Length,
                            CreatedTime = fileInfo.CreationTime,
                            FileType = SyncFileType.Bundle,
                            IsValid = ValidateFileIntegritySync(file)
                        });
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error scanning sync files: {ex.Message}");
                }

                return (IEnumerable<SyncFileInfo>)syncFiles.OrderByDescending(f => f.CreatedTime);
            });
        }

        public async Task<bool> DeleteFileFromMediaAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return false;

                await Task.Run(() =>
                {
                    File.Delete(filePath);
                });

                return !File.Exists(filePath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error deleting file from media: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> ValidateFileIntegrityAsync(string filePath)
        {
            return await Task.Run(() => ValidateFileIntegritySync(filePath));
        }

        private bool ValidateFileIntegritySync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                    return false;

                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                
                switch (extension)
                {
                    case ".patch":
                        return ValidatePatchFile(filePath);
                    case ".bundle":
                        return ValidateBundleFile(filePath);
                    default:
                        return false;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error validating file integrity: {ex.Message}");
                return false;
            }
        }

        private bool ValidatePatchFile(string filePath)
        {
            try
            {
                // 基本的patch文件格式验证
                var content = File.ReadAllText(filePath);
                
                // 检查是否包含patch文件的基本标识
                return content.Contains("diff --git") || 
                       content.Contains("--- a/") || 
                       content.Contains("+++ b/") ||
                       content.Contains("@@");
            }
            catch
            {
                return false;
            }
        }

        private bool ValidateBundleFile(string filePath)
        {
            try
            {
                // 检查bundle文件的魔术字节
                using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
                var buffer = new byte[20]; // Increased buffer size to accommodate "# v2 git bundle"
                var bytesRead = fileStream.Read(buffer, 0, 20);
                
                // Git bundle文件以特定的头部开始
                var header = System.Text.Encoding.ASCII.GetString(buffer, 0, bytesRead);
                return header.StartsWith("# v2 git bundle") || header.Contains("PACK");
            }
            catch
            {
                return false;
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                try
                {
                    _insertWatcher?.Stop();
                    _insertWatcher?.Dispose();
                    _removeWatcher?.Stop();
                    _removeWatcher?.Dispose();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error disposing watchers: {ex.Message}");
                }

                _disposed = true;
            }
        }

        ~RemovableMediaManager()
        {
            Dispose(false);
        }
    }
}