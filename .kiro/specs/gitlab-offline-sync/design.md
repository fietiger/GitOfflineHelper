# 设计文档

## 概述

GitLab离在线环境同步管理软件是一个基于WPF的桌面应用程序，使用LibGit2Sharp库进行Git操作，通过可移动介质实现离线和在线环境之间的代码同步。该软件采用MVVM架构模式，提供直观的用户界面和可靠的同步机制。

## 架构

### 整体架构

```mermaid
graph TB
    UI[WPF用户界面层] --> VM[ViewModel层]
    VM --> SVC[服务层]
    SVC --> REPO[仓库层]
    SVC --> GIT[Git操作层]
    SVC --> MEDIA[介质管理层]
    
    GIT --> LG2S[LibGit2Sharp]
    MEDIA --> FS[文件系统API]
    REPO --> CONFIG[配置存储]
    
    subgraph "外部依赖"
        LG2S
        FS
        CONFIG[JSON配置文件]
        GITLAB[GitLab远程仓库]
    end
```

### 分层架构

1. **表示层 (Presentation Layer)**
   - WPF用户界面
   - XAML视图和用户控件
   - 数据绑定和命令绑定

2. **视图模型层 (ViewModel Layer)**
   - MVVM模式的ViewModel
   - 业务逻辑协调
   - 数据转换和验证

3. **服务层 (Service Layer)**
   - 业务逻辑实现
   - 跨领域服务协调
   - 异常处理和日志记录

4. **仓库层 (Repository Layer)**
   - 数据访问抽象
   - 配置管理
   - 文件系统操作

5. **基础设施层 (Infrastructure Layer)**
   - Git操作封装
   - 介质检测和管理
   - 系统API调用

## 组件和接口

### 核心组件

#### 1. 配置管理组件 (ConfigurationManager)

```csharp
public interface IConfigurationManager
{
    Task<AppConfiguration> LoadConfigurationAsync();
    Task SaveConfigurationAsync(AppConfiguration config);
    Task<bool> ValidateRepositoryPathAsync(string path);
    Task<bool> ValidateGitLabUrlAsync(string url);
}

public class AppConfiguration
{
    public string OfflineRepositoryPath { get; set; }
    public string OnlineRepositoryPath { get; set; }
    public string GitLabRemoteUrl { get; set; }
    public List<string> RemovableMediaPaths { get; set; }
    public string ConfigVersion { get; set; }
}
```

#### 2. Git操作组件 (GitOperationsService)

```csharp
public interface IGitOperationsService
{
    Task<bool> IsValidRepositoryAsync(string path);
    Task<RepositoryStatus> GetRepositoryStatusAsync(string path);
    Task<IEnumerable<CommitInfo>> GetUnpushedCommitsAsync(string path);
    Task<string> CreateCommitAsync(string path, IEnumerable<string> files, string message);
    Task<string> GeneratePatchAsync(string path, string outputPath);
    Task<string> GenerateBundleAsync(string path, string outputPath);
    Task<bool> ApplyPatchAsync(string path, string patchFile);
    Task<bool> ApplyBundleAsync(string path, string bundleFile);
    Task<bool> PushToRemoteAsync(string path, string remoteName, string branchName);
    Task<bool> PullFromRemoteAsync(string path, string remoteName, string branchName);
}
```

#### 3. 介质管理组件 (RemovableMediaManager)

```csharp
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

public class MediaInfo
{
    public string DriveLetter { get; set; }
    public string Path { get; set; }
    public long TotalSpace { get; set; }
    public long FreeSpace { get; set; }
    public bool IsWritable { get; set; }
}
```

#### 4. 同步服务组件 (SynchronizationService)

```csharp
public interface ISynchronizationService
{
    Task<SyncResult> GenerateOfflineToOnlineSyncAsync(string offlinePath, string mediaPath);
    Task<SyncResult> ApplyOfflineToOnlineSyncAsync(string onlinePath, string syncFile);
    Task<SyncResult> GenerateOnlineToOfflineSyncAsync(string onlinePath, string mediaPath);
    Task<SyncResult> ApplyOnlineToOfflineSyncAsync(string offlinePath, string syncFile);
    Task<bool> PushChangesToGitLabAsync(string onlinePath);
    Task<bool> PullChangesFromGitLabAsync(string onlinePath);
}
```

#### 5. 日志服务组件 (LoggingService)

```csharp
public interface ILoggingService
{
    Task LogOperationAsync(string operationType, string operationObject, string result, string details = null);
    Task LogErrorAsync(string operationType, string operationObject, Exception exception);
    Task<IEnumerable<LogEntry>> GetRecentLogsAsync(int count = 100);
    Task<IEnumerable<LogEntry>> GetLogsByDateRangeAsync(DateTime startDate, DateTime endDate);
}
```

### 用户界面组件

#### 主窗口 (MainWindow)
- 环境选择 (离线/在线)
- 仓库状态显示
- 操作按钮区域
- 状态栏和进度指示

#### 配置窗口 (ConfigurationWindow)
- 仓库路径配置
- GitLab URL配置
- 介质路径管理
- 设置验证和保存

#### 同步向导 (SyncWizard)
- 步骤导航
- 文件选择和预览
- 进度显示
- 结果确认

#### 日志查看器 (LogViewer)
- 日志列表显示
- 过滤和搜索
- 导出功能

## 数据模型

### 核心数据模型

```csharp
public class RepositoryInfo
{
    public string Path { get; set; }
    public bool IsValid { get; set; }
    public bool HasUncommittedChanges { get; set; }
    public int UncommittedFilesCount { get; set; }
    public int UnpushedCommitsCount { get; set; }
    public string CurrentBranch { get; set; }
    public DateTime LastSyncTime { get; set; }
}

public class CommitInfo
{
    public string Sha { get; set; }
    public string Message { get; set; }
    public string Author { get; set; }
    public DateTime CommitTime { get; set; }
    public IEnumerable<string> ModifiedFiles { get; set; }
}

public class SyncFileInfo
{
    public string FileName { get; set; }
    public string FilePath { get; set; }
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
    public string Message { get; set; }
    public string GeneratedFilePath { get; set; }
    public IEnumerable<string> ConflictFiles { get; set; }
    public TimeSpan Duration { get; set; }
}
```

### 配置数据模型

```csharp
public class EnvironmentConfiguration
{
    public string Name { get; set; }
    public string RepositoryPath { get; set; }
    public string RemoteUrl { get; set; }
    public string DefaultBranch { get; set; }
    public bool IsOnlineEnvironment { get; set; }
}

public class SyncConfiguration
{
    public SyncFileType PreferredSyncType { get; set; }
    public bool AutoDeleteProcessedFiles { get; set; }
    public int MaxSyncFileSize { get; set; }
    public string DefaultSyncFolder { get; set; }
}
```

## 错误处理

### 错误分类和处理策略

#### 1. 配置错误
- **无效仓库路径**: 提示用户重新配置，提供路径验证
- **无效GitLab URL**: 显示连接测试结果，提供URL格式帮助
- **配置文件损坏**: 使用默认配置，提示用户重新配置

#### 2. Git操作错误
- **仓库不存在**: 提示用户检查路径或初始化仓库
- **未提交变更冲突**: 阻止操作，引导用户处理变更
- **网络连接失败**: 提供重试机制，显示网络状态
- **权限不足**: 提示用户检查文件权限

#### 3. 介质操作错误
- **介质不可访问**: 自动刷新介质列表，提示用户检查连接
- **空间不足**: 显示空间使用情况，建议清理
- **文件损坏**: 提供文件验证和修复建议

#### 4. 同步操作错误
- **合并冲突**: 列出冲突文件，提供解决指导
- **文件格式错误**: 验证文件完整性，提供重新生成选项
- **版本不兼容**: 显示版本信息，提供升级建议

### 错误恢复机制

```csharp
public class ErrorRecoveryService
{
    public async Task<bool> TryRecoverFromGitErrorAsync(GitException exception, string repositoryPath)
    {
        switch (exception.ErrorType)
        {
            case GitErrorType.UncommittedChanges:
                return await PromptUserToCommitChangesAsync(repositoryPath);
            case GitErrorType.NetworkTimeout:
                return await RetryWithBackoffAsync(() => PushToRemoteAsync(repositoryPath));
            case GitErrorType.MergeConflict:
                return await GuideUserThroughConflictResolutionAsync(repositoryPath);
            default:
                return false;
        }
    }
}
```

## 测试策略

### 单元测试

#### 测试覆盖范围
- 配置管理组件: 配置加载、保存、验证
- Git操作组件: 仓库状态检测、提交创建、补丁生成
- 介质管理组件: 介质检测、文件操作、完整性验证
- 同步服务组件: 同步文件生成、应用、冲突处理

#### 测试数据准备
```csharp
public class TestRepositoryFactory
{
    public static string CreateTestRepository(string basePath)
    {
        var repoPath = Path.Combine(basePath, Guid.NewGuid().ToString());
        Repository.Init(repoPath);
        return repoPath;
    }
    
    public static void AddTestCommits(string repoPath, int commitCount)
    {
        using var repo = new Repository(repoPath);
        for (int i = 0; i < commitCount; i++)
        {
            var fileName = $"test{i}.txt";
            var filePath = Path.Combine(repoPath, fileName);
            File.WriteAllText(filePath, $"Test content {i}");
            
            Commands.Stage(repo, fileName);
            repo.Commit($"Test commit {i}", TestSignature, TestSignature);
        }
    }
}
```

### 集成测试

#### 端到端同步测试
```csharp
[Test]
public async Task OfflineToOnlineSync_WithValidChanges_ShouldSucceed()
{
    // Arrange
    var offlineRepo = TestRepositoryFactory.CreateTestRepository(_testBasePath);
    var onlineRepo = TestRepositoryFactory.CreateTestRepository(_testBasePath);
    var mediaPath = CreateTestMedia();
    
    TestRepositoryFactory.AddTestCommits(offlineRepo, 3);
    
    // Act
    var syncResult = await _syncService.GenerateOfflineToOnlineSyncAsync(offlineRepo, mediaPath);
    var applyResult = await _syncService.ApplyOfflineToOnlineSyncAsync(onlineRepo, syncResult.GeneratedFilePath);
    
    // Assert
    Assert.IsTrue(syncResult.IsSuccess);
    Assert.IsTrue(applyResult.IsSuccess);
    
    using var repo = new Repository(onlineRepo);
    Assert.AreEqual(3, repo.Commits.Count());
}
```

### 性能测试

#### 大文件处理测试
- 测试2GB以下的Bundle文件生成和应用
- 验证内存使用情况
- 测试网络超时和重试机制

#### 并发操作测试
- 多个同步操作并发执行
- 介质插拔事件处理
- UI响应性测试

### 用户界面测试

#### 自动化UI测试
```csharp
[Test]
public void ConfigurationWindow_WithValidInputs_ShouldSaveConfiguration()
{
    // 使用WPF测试框架进行UI自动化测试
    var window = new ConfigurationWindow();
    window.OfflinePathTextBox.Text = _validOfflinePath;
    window.OnlinePathTextBox.Text = _validOnlinePath;
    window.GitLabUrlTextBox.Text = _validGitLabUrl;
    
    window.SaveButton.Command.Execute(null);
    
    Assert.IsTrue(window.DialogResult.HasValue && window.DialogResult.Value);
}
```

## 安全考虑

### 数据保护
- 配置文件中的敏感信息加密存储
- 临时文件的安全清理
- 介质传输时的数据完整性验证

### 访问控制
- 文件系统权限检查
- Git仓库访问权限验证
- 介质写入权限确认

### 输入验证
- 路径注入攻击防护
- URL格式验证
- 文件名安全性检查

```csharp
public class SecurityService
{
    public bool ValidateRepositoryPath(string path)
    {
        // 防止路径遍历攻击
        var fullPath = Path.GetFullPath(path);
        return !fullPath.Contains("..");
    }
    
    public bool ValidateGitLabUrl(string url)
    {
        // URL格式和协议验证
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) 
               && (uri.Scheme == "https" || uri.Scheme == "http");
    }
}
```

## 性能优化

### 异步操作
- 所有I/O操作使用async/await模式
- UI操作与后台任务分离
- 长时间运行的操作提供取消机制

### 内存管理
- 大文件流式处理
- 及时释放Git仓库资源
- 缓存策略优化

### 用户体验优化
- 操作进度实时反馈
- 后台任务状态显示
- 响应式UI设计

```csharp
public class ProgressReportingService
{
    public async Task<T> ExecuteWithProgressAsync<T>(
        Func<IProgress<ProgressInfo>, CancellationToken, Task<T>> operation,
        IProgress<ProgressInfo> progress,
        CancellationToken cancellationToken = default)
    {
        var progressReporter = new Progress<ProgressInfo>(info =>
        {
            Application.Current.Dispatcher.Invoke(() => progress?.Report(info));
        });
        
        return await Task.Run(() => operation(progressReporter, cancellationToken), cancellationToken);
    }
}
```

## 部署和维护

### 应用程序打包
- 使用ClickOnce或Windows Installer
- 包含所有必要的依赖项
- 支持自动更新机制

### 配置管理
- 版本化配置文件
- 配置迁移策略
- 默认配置恢复

### 日志和监控
- 结构化日志记录
- 性能指标收集
- 错误报告机制

### 更新策略
- 增量更新支持
- 回滚机制
- 兼容性检查