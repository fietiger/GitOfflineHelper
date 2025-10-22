using System.Globalization;
using System.Linq;
using NUnit.Framework;
using GitLabOfflineSync.Models;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class ErrorMessageServiceTests
    {
        private ErrorMessageService _errorMessageService;

        [SetUp]
        public void SetUp()
        {
            _errorMessageService = new ErrorMessageService();
        }

        [Test]
        public void GetLocalizedMessage_WithChineseCulture_ShouldReturnChineseMessage()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorType = ErrorType.InvalidRepositoryPath;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, culture);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
            Assert.That(message, Does.Contain("仓库路径无效"));
        }

        [Test]
        public void GetLocalizedMessage_WithEnglishCulture_ShouldReturnEnglishMessage()
        {
            // Arrange
            var culture = new CultureInfo("en-US");
            var errorType = ErrorType.InvalidRepositoryPath;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, culture);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
            Assert.That(message, Does.Contain("Invalid repository path"));
        }

        [Test]
        public void GetLocalizedMessage_WithUnsupportedCulture_ShouldFallbackToDefault()
        {
            // Arrange
            var culture = new CultureInfo("fr-FR");
            var errorType = ErrorType.InvalidRepositoryPath;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, culture);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
            // Should fallback to Chinese (default)
            Assert.That(message, Does.Contain("仓库路径无效"));
        }

        [Test]
        public void GetLocalizedMessage_WithNullCulture_ShouldUseCurrentCulture()
        {
            // Arrange
            var errorType = ErrorType.NetworkTimeout;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, null);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
        }

        [Test]
        public void GetLocalizedMessage_WithUnknownErrorType_ShouldReturnUnknownMessage()
        {
            // Arrange
            var culture = new CultureInfo("en-US");
            var errorType = (ErrorType)999;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, culture);

            // Assert
            Assert.That(message, Does.Contain("Unknown error"));
        }

        [Test]
        public void GetLocalizedSuggestion_WithChineseCulture_ShouldReturnChineseSuggestion()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorType = ErrorType.NetworkTimeout;

            // Act
            var suggestion = _errorMessageService.GetLocalizedSuggestion(errorType, culture);

            // Assert
            Assert.That(suggestion, Is.Not.Null);
            Assert.That(suggestion, Is.Not.Empty);
            Assert.That(suggestion, Does.Contain("检查网络连接"));
        }

        [Test]
        public void GetLocalizedSuggestion_WithEnglishCulture_ShouldReturnEnglishSuggestion()
        {
            // Arrange
            var culture = new CultureInfo("en-US");
            var errorType = ErrorType.NetworkTimeout;

            // Act
            var suggestion = _errorMessageService.GetLocalizedSuggestion(errorType, culture);

            // Assert
            Assert.That(suggestion, Is.Not.Null);
            Assert.That(suggestion, Is.Not.Empty);
            Assert.That(suggestion, Does.Contain("check network connection"));
        }

        [Test]
        public void GetLocalizedTitle_WithChineseCulture_ShouldReturnChineseTitle()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorType = ErrorType.MergeConflict;

            // Act
            var title = _errorMessageService.GetLocalizedTitle(errorType, culture);

            // Assert
            Assert.That(title, Is.Not.Null);
            Assert.That(title, Is.Not.Empty);
            Assert.That(title, Does.Contain("合并冲突"));
        }

        [Test]
        public void GetLocalizedTitle_WithEnglishCulture_ShouldReturnEnglishTitle()
        {
            // Arrange
            var culture = new CultureInfo("en-US");
            var errorType = ErrorType.MergeConflict;

            // Act
            var title = _errorMessageService.GetLocalizedTitle(errorType, culture);

            // Assert
            Assert.That(title, Is.Not.Null);
            Assert.That(title, Is.Not.Empty);
            Assert.That(title, Does.Contain("Merge Conflict"));
        }

        [Test]
        public void FormatErrorMessage_WithException_ShouldIncludeMessageAndSuggestion()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var exception = new GitLabSyncException(ErrorType.InvalidRepositoryPath, "Test error");

            // Act
            var formattedMessage = _errorMessageService.FormatErrorMessage(exception, culture);

            // Assert
            Assert.That(formattedMessage, Is.Not.Null);
            Assert.That(formattedMessage, Does.Contain("仓库路径无效"));
            Assert.That(formattedMessage, Does.Contain("建议:"));
            Assert.That(formattedMessage, Does.Contain("重新配置"));
        }

        [Test]
        public void FormatErrorMessage_WithExceptionAndContext_ShouldIncludeContextInfo()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var exception = new GitLabSyncException(ErrorType.InvalidRepositoryPath, "Test error");
            exception.AddContext("RepositoryPath", @"C:\InvalidPath");
            exception.AddContext("UserId", "TestUser");

            // Act
            var formattedMessage = _errorMessageService.FormatErrorMessage(exception, culture);

            // Assert
            Assert.That(formattedMessage, Does.Contain("详细信息:"));
            Assert.That(formattedMessage, Does.Contain("RepositoryPath: C:\\InvalidPath"));
            Assert.That(formattedMessage, Does.Contain("UserId: TestUser"));
        }

        [Test]
        public void SetCurrentCulture_WithValidCulture_ShouldUpdateCurrentCulture()
        {
            // Arrange
            var newCulture = new CultureInfo("en-US");

            // Act
            _errorMessageService.SetCurrentCulture(newCulture);
            var message = _errorMessageService.GetLocalizedMessage(ErrorType.InvalidRepositoryPath);

            // Assert
            Assert.That(message, Does.Contain("Invalid repository path"));
        }

        [Test]
        public void SetCurrentCulture_WithNullCulture_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<System.ArgumentNullException>(() => 
                _errorMessageService.SetCurrentCulture(null));
        }

        [Test]
        public void GetSupportedCultures_ShouldReturnExpectedCultures()
        {
            // Act
            var supportedCultures = _errorMessageService.GetSupportedCultures();

            // Assert
            Assert.That(supportedCultures, Is.Not.Null);
            Assert.That(supportedCultures.Length, Is.GreaterThan(0));
            Assert.That(supportedCultures.Any(c => c.Name == "zh-CN"), Is.True);
            Assert.That(supportedCultures.Any(c => c.Name == "en-US"), Is.True);
        }

        [Test]
        public void GetLocalizedMessage_WithPartialCultureMatch_ShouldMatchLanguageCode()
        {
            // Arrange
            var culture = new CultureInfo("zh-TW"); // Traditional Chinese
            var errorType = ErrorType.InvalidRepositoryPath;

            // Act
            var message = _errorMessageService.GetLocalizedMessage(errorType, culture);

            // Assert
            Assert.That(message, Is.Not.Null);
            Assert.That(message, Is.Not.Empty);
            // Should match zh-CN based on language code 'zh'
            Assert.That(message, Does.Contain("仓库路径无效"));
        }

        [Test]
        public void GetLocalizedMessage_WithAllErrorTypes_ShouldReturnValidMessages()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorTypes = System.Enum.GetValues<ErrorType>();

            // Act & Assert
            foreach (var errorType in errorTypes)
            {
                var message = _errorMessageService.GetLocalizedMessage(errorType, culture);
                Assert.That(message, Is.Not.Null, $"Message for {errorType} should not be null");
                Assert.That(message, Is.Not.Empty, $"Message for {errorType} should not be empty");
            }
        }

        [Test]
        public void GetLocalizedSuggestion_WithAllErrorTypes_ShouldReturnValidSuggestions()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorTypes = System.Enum.GetValues<ErrorType>();

            // Act & Assert
            foreach (var errorType in errorTypes)
            {
                var suggestion = _errorMessageService.GetLocalizedSuggestion(errorType, culture);
                Assert.That(suggestion, Is.Not.Null, $"Suggestion for {errorType} should not be null");
                Assert.That(suggestion, Is.Not.Empty, $"Suggestion for {errorType} should not be empty");
            }
        }

        [Test]
        public void GetLocalizedTitle_WithAllErrorTypes_ShouldReturnValidTitles()
        {
            // Arrange
            var culture = new CultureInfo("zh-CN");
            var errorTypes = System.Enum.GetValues<ErrorType>();

            // Act & Assert
            foreach (var errorType in errorTypes)
            {
                var title = _errorMessageService.GetLocalizedTitle(errorType, culture);
                Assert.That(title, Is.Not.Null, $"Title for {errorType} should not be null");
                Assert.That(title, Is.Not.Empty, $"Title for {errorType} should not be empty");
            }
        }
    }
}