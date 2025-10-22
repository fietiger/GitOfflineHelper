using System;
using System.Collections.Generic;
using NUnit.Framework;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class ExceptionsTests
    {
        [Test]
        public void GitLabSyncException_WithBasicParameters_ShouldInitializeCorrectly()
        {
            // Arrange
            var errorType = ErrorType.InvalidRepositoryPath;
            var message = "Test error message";
            var severity = ErrorSeverity.Error;
            var recoveryStrategy = RecoveryStrategy.UserIntervention;

            // Act
            var exception = new GitLabSyncException(errorType, message, severity, recoveryStrategy);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.Severity, Is.EqualTo(severity));
            Assert.That(exception.RecoveryStrategy, Is.EqualTo(recoveryStrategy));
            Assert.That(exception.Context, Is.Not.Null);
            Assert.That(exception.Context.Count, Is.EqualTo(0));
        }

        [Test]
        public void GitLabSyncException_WithInnerException_ShouldInitializeCorrectly()
        {
            // Arrange
            var errorType = ErrorType.NetworkTimeout;
            var message = "Network error";
            var innerException = new InvalidOperationException("Inner exception");
            var severity = ErrorSeverity.Warning;

            // Act
            var exception = new GitLabSyncException(errorType, message, innerException, severity);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.InnerException, Is.EqualTo(innerException));
            Assert.That(exception.Severity, Is.EqualTo(severity));
        }

        [Test]
        public void GitLabSyncException_AddContext_ShouldAddContextInformation()
        {
            // Arrange
            var exception = new GitLabSyncException(ErrorType.UnexpectedError, "Test message");
            var key = "TestKey";
            var value = "TestValue";

            // Act
            exception.AddContext(key, value);

            // Assert
            Assert.That(exception.Context.ContainsKey(key), Is.True);
            Assert.That(exception.Context[key], Is.EqualTo(value));
        }

        [Test]
        public void ConfigurationException_ShouldHaveCorrectDefaults()
        {
            // Arrange
            var errorType = ErrorType.ConfigurationFileCorrupted;
            var message = "Configuration error";

            // Act
            var exception = new ConfigurationException(errorType, message);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.Severity, Is.EqualTo(ErrorSeverity.Error));
            Assert.That(exception.RecoveryStrategy, Is.EqualTo(RecoveryStrategy.UserIntervention));
        }

        [Test]
        public void GitOperationException_ShouldIncludeRepositoryPath()
        {
            // Arrange
            var errorType = ErrorType.GitCommandFailed;
            var message = "Git operation failed";
            var repositoryPath = @"C:\TestRepo";

            // Act
            var exception = new GitOperationException(errorType, message, repositoryPath);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.RepositoryPath, Is.EqualTo(repositoryPath));
            Assert.That(exception.Context.ContainsKey("RepositoryPath"), Is.True);
            Assert.That(exception.Context["RepositoryPath"], Is.EqualTo(repositoryPath));
        }

        [Test]
        public void MediaOperationException_ShouldIncludeMediaPath()
        {
            // Arrange
            var errorType = ErrorType.MediaNotAccessible;
            var message = "Media operation failed";
            var mediaPath = @"E:\";

            // Act
            var exception = new MediaOperationException(errorType, message, mediaPath);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.MediaPath, Is.EqualTo(mediaPath));
            Assert.That(exception.Context.ContainsKey("MediaPath"), Is.True);
            Assert.That(exception.Context["MediaPath"], Is.EqualTo(mediaPath));
        }

        [Test]
        public void SynchronizationException_WithConflictFiles_ShouldIncludeConflictInformation()
        {
            // Arrange
            var errorType = ErrorType.ConflictResolutionRequired;
            var message = "Sync conflict";
            var syncFilePath = @"C:\sync\test.patch";
            var conflictFiles = new List<string> { "file1.txt", "file2.cs" };

            // Act
            var exception = new SynchronizationException(errorType, message, syncFilePath, conflictFiles);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.SyncFilePath, Is.EqualTo(syncFilePath));
            Assert.That(exception.ConflictFiles, Is.EqualTo(conflictFiles));
            Assert.That(exception.Context.ContainsKey("SyncFilePath"), Is.True);
            Assert.That(exception.Context.ContainsKey("ConflictFiles"), Is.True);
        }

        [Test]
        public void SynchronizationException_WithNullConflictFiles_ShouldInitializeEmptyList()
        {
            // Arrange
            var errorType = ErrorType.SyncFileApplicationFailed;
            var message = "Sync failed";

            // Act
            var exception = new SynchronizationException(errorType, message, null, null);

            // Assert
            Assert.That(exception.ConflictFiles, Is.Not.Null);
            Assert.That(exception.ConflictFiles, Is.Empty);
        }

        [Test]
        public void SynchronizationException_WithInnerException_ShouldInitializeCorrectly()
        {
            // Arrange
            var errorType = ErrorType.PatchValidationFailed;
            var message = "Patch validation failed";
            var innerException = new ArgumentException("Invalid patch format");
            var syncFilePath = @"C:\sync\invalid.patch";

            // Act
            var exception = new SynchronizationException(errorType, message, innerException, syncFilePath, null);

            // Assert
            Assert.That(exception.ErrorType, Is.EqualTo(errorType));
            Assert.That(exception.Message, Is.EqualTo(message));
            Assert.That(exception.InnerException, Is.EqualTo(innerException));
            Assert.That(exception.SyncFilePath, Is.EqualTo(syncFilePath));
        }
    }
}