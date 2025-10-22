using System;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.ViewModels;
using GitLabOfflineSync.Views;

namespace GitLabOfflineSync
{
    public partial class App : Application
    {
        private IHost? _host;

        protected override void OnStartup(StartupEventArgs e)
        {
            _host = CreateHostBuilder().Build();
            
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            mainWindow.Show();
            
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _host?.Dispose();
            base.OnExit(e);
        }

        private static IHostBuilder CreateHostBuilder()
        {
            return Host.CreateDefaultBuilder()
                .ConfigureServices((context, services) =>
                {
                    // 注册服务接口 - 使用已实现的服务或占位符
                    services.AddSingleton<IConfigurationManager, ConfigurationManager>();
                    services.AddSingleton<IGitOperationsService, GitOperationsService>();
                    services.AddSingleton<IRemovableMediaManager, RemovableMediaManager>();
                    services.AddSingleton<ISynchronizationService, SynchronizationService>();
                    services.AddSingleton<ILoggingService, LoggingService>();
                    services.AddSingleton<IStatusMonitoringService, StatusMonitoringService>();
                    
                    // 注册ViewModels
                    services.AddTransient<MainViewModel>();
                    
                    // 注册Views
                    services.AddTransient<MainWindow>();
                })
                .ConfigureLogging(logging =>
                {
                    logging.AddConsole();
                    logging.AddDebug();
                });
        }
    }


}