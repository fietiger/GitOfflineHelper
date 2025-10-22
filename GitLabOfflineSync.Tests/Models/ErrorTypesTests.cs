using NUnit.Framework;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class ErrorTypesTests
    {
        [Test]
        public void ErrorType_ShouldHaveAllExpectedValues()
        {
            // Arrange & Act
            var errorTypes = System.Enum.GetValues<ErrorType>();

            // Assert
            Assert.That(errorTypes.Length, Is.GreaterThan(0), "ErrorType枚举应该包含错误类型");
            
            // 验证关键错误类型存在
            Assert.That(errorTypes, Contains.Item(ErrorType.InvalidRepositoryPath));
            Assert.That(errorTypes, Contains.Item(ErrorType.InvalidGitLabUrl));
            Assert.That(errorTypes, Contains.Item(ErrorType.UncommittedChanges));
            Assert.That(errorTypes, Contains.Item(ErrorType.NetworkTimeout));
            Assert.That(errorTypes, Contains.Item(ErrorType.MergeConflict));
            Assert.That(errorTypes, Contains.Item(ErrorType.MediaNotAccessible));
            Assert.That(errorTypes, Contains.Item(ErrorType.InsufficientSpace));
            Assert.That(errorTypes, Contains.Item(ErrorType.FileCorrupted));
        }

        [Test]
        public void ErrorSeverity_ShouldHaveAllExpectedValues()
        {
            // Arrange & Act
            var severityLevels = System.Enum.GetValues<ErrorSeverity>();

            // Assert
            Assert.That(severityLevels, Contains.Item(ErrorSeverity.Info));
            Assert.That(severityLevels, Contains.Item(ErrorSeverity.Warning));
            Assert.That(severityLevels, Contains.Item(ErrorSeverity.Error));
            Assert.That(severityLevels, Contains.Item(ErrorSeverity.Critical));
        }

        [Test]
        public void RecoveryStrategy_ShouldHaveAllExpectedValues()
        {
            // Arrange & Act
            var strategies = System.Enum.GetValues<RecoveryStrategy>();

            // Assert
            Assert.That(strategies, Contains.Item(RecoveryStrategy.None));
            Assert.That(strategies, Contains.Item(RecoveryStrategy.Retry));
            Assert.That(strategies, Contains.Item(RecoveryStrategy.UserIntervention));
            Assert.That(strategies, Contains.Item(RecoveryStrategy.AutoRecover));
            Assert.That(strategies, Contains.Item(RecoveryStrategy.Fallback));
        }
    }
}