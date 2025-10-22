using System;
using NUnit.Framework;
using GitLabOfflineSync.Services;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.ViewModels;

namespace GitLabOfflineSync.Tests
{
    [TestFixture]
    public class ProjectStructureTests
    {
        [Test]
        public void CoreInterfaces_ShouldBeDefinedCorrectly()
        {
            // 验证核心接口是否正确定义
            Assert.IsNotNull(typeof(IConfigurationManager));
            Assert.IsNotNull(typeof(IGitOperationsService));
            Assert.IsNotNull(typeof(IRemovableMediaManager));
            Assert.IsNotNull(typeof(ISynchronizationService));
            Assert.IsNotNull(typeof(ILoggingService));
        }

        [Test]
        public void DataModels_ShouldBeDefinedCorrectly()
        {
            // 验证数据模型是否正确定义
            Assert.IsNotNull(typeof(AppConfiguration));
            Assert.IsNotNull(typeof(RepositoryInfo));
            Assert.IsNotNull(typeof(CommitInfo));
            Assert.IsNotNull(typeof(SyncFileInfo));
            Assert.IsNotNull(typeof(MediaInfo));
            Assert.IsNotNull(typeof(LogEntry));
        }

        [Test]
        public void ViewModels_ShouldBeDefinedCorrectly()
        {
            // 验证视图模型是否正确定义
            Assert.IsNotNull(typeof(ViewModelBase));
            Assert.IsNotNull(typeof(MainViewModel));
        }

        [Test]
        public void Enums_ShouldBeDefinedCorrectly()
        {
            // 验证枚举是否正确定义
            Assert.IsNotNull(typeof(SyncFileType));
            Assert.IsNotNull(typeof(LogLevel));
            
            // 验证枚举值
            Assert.AreEqual(2, Enum.GetValues(typeof(SyncFileType)).Length);
            Assert.AreEqual(3, Enum.GetValues(typeof(LogLevel)).Length);
        }
    }
}