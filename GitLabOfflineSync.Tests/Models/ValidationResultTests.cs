using NUnit.Framework;
using GitLabOfflineSync.Models;

namespace GitLabOfflineSync.Tests.Models
{
    [TestFixture]
    public class ValidationResultTests
    {
        [Test]
        public void Constructor_WithValidParameters_SetsPropertiesCorrectly()
        {
            // Arrange
            var isValid = true;
            var errorMessage = "Test message";

            // Act
            var result = new ValidationResult(isValid, errorMessage);

            // Assert
            Assert.AreEqual(isValid, result.IsValid);
            Assert.AreEqual(errorMessage, result.ErrorMessage);
        }

        [Test]
        public void Constructor_WithDefaultErrorMessage_SetsEmptyString()
        {
            // Arrange
            var isValid = false;

            // Act
            var result = new ValidationResult(isValid);

            // Assert
            Assert.AreEqual(isValid, result.IsValid);
            Assert.AreEqual(string.Empty, result.ErrorMessage);
        }

        [Test]
        public void Success_WithDefaultMessage_ReturnsValidResult()
        {
            // Act
            var result = ValidationResult.Success();

            // Assert
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual("验证成功", result.ErrorMessage);
        }

        [Test]
        public void Success_WithCustomMessage_ReturnsValidResultWithMessage()
        {
            // Arrange
            var customMessage = "Custom success message";

            // Act
            var result = ValidationResult.Success(customMessage);

            // Assert
            Assert.IsTrue(result.IsValid);
            Assert.AreEqual(customMessage, result.ErrorMessage);
        }

        [Test]
        public void Failure_WithErrorMessage_ReturnsInvalidResult()
        {
            // Arrange
            var errorMessage = "Validation failed";

            // Act
            var result = ValidationResult.Failure(errorMessage);

            // Assert
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual(errorMessage, result.ErrorMessage);
        }
    }
}