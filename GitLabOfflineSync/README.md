# GitLab 离在线环境同步管理软件

## 项目结构

```
GitLabOfflineSync/
├── Models/                     # 数据模型
│   ├── AppConfiguration.cs     # 应用配置模型
│   └── DataModels.cs          # 核心数据模型
├── Services/                   # 服务接口
│   ├── IConfigurationManager.cs      # 配置管理接口
│   ├── IGitOperationsService.cs      # Git操作服务接口
│   ├── IRemovableMediaManager.cs     # 可移动介质管理接口
│   ├── ISynchronizationService.cs    # 同步服务接口
│   └── ILoggingService.cs            # 日志服务接口
├── ViewModels/                 # 视图模型
│   ├── ViewModelBase.cs        # 视图模型基类
│   └── MainViewModel.cs        # 主窗口视图模型
├── Views/                      # 视图
│   ├── MainWindow.xaml         # 主窗口
│   └── MainWindow.xaml.cs      # 主窗口代码后置
├── App.xaml                    # 应用程序定义
├── App.xaml.cs                 # 应用程序启动逻辑
├── appsettings.json           # 应用程序配置
└── GitLabOfflineSync.csproj   # 项目文件
```

## 核心接口

### IConfigurationManager
负责应用程序配置的加载、保存和验证。

### IGitOperationsService  
提供Git仓库操作功能，包括状态检测、提交管理、补丁生成等。

### IRemovableMediaManager
管理可移动介质设备的检测、文件操作和完整性验证。

### ISynchronizationService
协调离线和在线环境之间的同步操作。

### ILoggingService
提供结构化的日志记录和查询功能。

## 技术栈

- .NET 6.0 WPF
- LibGit2Sharp (Git操作)
- Microsoft.Extensions.DependencyInjection (依赖注入)
- Microsoft.Extensions.Hosting (应用程序主机)
- CommunityToolkit.Mvvm (MVVM框架)
- Newtonsoft.Json (JSON序列化)

## 构建和运行

```bash
dotnet build
dotnet run
```