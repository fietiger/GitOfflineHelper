using System;
using System.Threading.Tasks;
using NUnit.Framework;
using Moq;
using GitLabOfflineSync.Services;

namespace GitLabOfflineSync.Tests.Services
{
    [TestFixture]
    public class NetworkErrorRecoveryServiceTests
    {
        private Mock<ILoggingService> _mockLoggingService;
        private NetworkErrorRecoveryService _networkErrorRecoveryService;

        [SetUp]
        public void SetUp()
        {
            _mockLoggingService = new Mock<ILoggingService>();
            _networkErrorRecoveryService = new NetworkErrorRecoveryService(_mockLoggingService.Object);
        }

        [TearDown]
        public void TearDown()
        {
            _networkErrorRecoveryService?.Dispose();
        }

        [Test]
        public void Constructor_WithNullLoggingService_ShouldThrowArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new NetworkErrorRecoveryService(null));
        }

        [Test]
        public async Task TestNetworkConnectivityAsync_ShouldLogOperation()
        {
            // Act
            var result = await _networkErrorRecoveryService.TestNetworkConnectivityAsync();

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "NetworkErrorRecovery", 
                "TestNetworkConnectivity", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task TestHostConnectivityAsync_WithValidHost_ShouldLogOperation()
        {
            // Arrange
            var host = "8.8.8.8";
            var timeout = 3000;

            // Act
            var result = await _networkErrorRecoveryService.TestHostConnectivityAsync(host, timeout);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "NetworkErrorRecovery", 
                "TestHostConnectivity", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task ExecuteWithRetryAsync_WithSuccessfulOperation_ShouldReturnResult()
        {
            // Arrange
            var expectedResult = "success";
            var operation = new Func<Task<string>>(() => Task.FromResult(expectedResult));

            // Act
            var result = await _networkErrorRecoveryService.ExecuteWithRetryAsync(operation, 3, 100);

            // Assert
            Assert.That(result, Is.EqualTo(expectedResult));
        }

        [Test]
        public async Task ExecuteWithRetryAsync_WithFailingOperation_ShouldRetryAndThrow()
        {
            // Arrange
            var operation = new Func<Task<string>>(() => throw new InvalidOperationException("Test exception"));

            // Act & Assert
            Assert.ThrowsAsync<InvalidOperationException>(async () => 
                await _networkErrorRecoveryService.ExecuteWithRetryAsync(operation, 2, 100));

            // Verify logging
            _mockLoggingService.Verify(x => x.LogErrorAsync(
                "NetworkErrorRecovery", 
                "ExecuteWithRetry", 
                It.IsAny<Exception>()), Times.AtLeast(2));
        }

        [Test]
        public async Task ExecuteWithRetryAsync_VoidOperation_WithSuccessfulOperation_ShouldReturnTrue()
        {
            // Arrange
            var operation = new Func<Task>(() => Task.CompletedTask);

            // Act
            var result = await _networkErrorRecoveryService.ExecuteWithRetryAsync(operation, 3, 100);

            // Assert
            Assert.That(result, Is.True);
        }

        [Test]
        public async Task ExecuteWithRetryAsync_VoidOperation_WithFailingOperation_ShouldReturnFalse()
        {
            // Arrange
            var operation = new Func<Task>(() => throw new InvalidOperationException("Test exception"));

            // Act
            var result = await _networkErrorRecoveryService.ExecuteWithRetryAsync(operation, 2, 100);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TestGitLabConnectivityAsync_WithEmptyUrl_ShouldReturnFalse()
        {
            // Arrange
            var gitLabUrl = "";

            // Act
            var result = await _networkErrorRecoveryService.TestGitLabConnectivityAsync(gitLabUrl);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TestGitLabConnectivityAsync_WithInvalidUrl_ShouldReturnFalse()
        {
            // Arrange
            var gitLabUrl = "invalid-url";

            // Act
            var result = await _networkErrorRecoveryService.TestGitLabConnectivityAsync(gitLabUrl);

            // Assert
            Assert.That(result, Is.False);
        }

        [Test]
        public async Task TestGitLabConnectivityAsync_WithValidUrl_ShouldLogOperation()
        {
            // Arrange
            var gitLabUrl = "https://gitlab.example.com";

            // Act
            var result = await _networkErrorRecoveryService.TestGitLabConnectivityAsync(gitLabUrl);

            // Assert
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "NetworkErrorRecovery", 
                "TestGitLabConnectivity", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task GetNetworkStatusAsync_ShouldReturnNetworkStatus()
        {
            // Act
            var status = await _networkErrorRecoveryService.GetNetworkStatusAsync();

            // Assert
            Assert.That(status, Is.Not.Null);
            Assert.That(status.LastChecked, Is.Not.EqualTo(default(DateTime)));
            
            _mockLoggingService.Verify(x => x.LogOperationAsync(
                "NetworkErrorRecovery", 
                "GetNetworkStatus", 
                It.IsAny<string>(), 
                It.IsAny<string>()), Times.AtLeastOnce);
        }

        [Test]
        public async Task GetNetworkStatusAsync_ShouldIncludeConnectionType()
        {
            // Act
            var status = await _networkErrorRecoveryService.GetNetworkStatusAsync();

            // Assert
            Assert.That(status.ConnectionType, Is.Not.Null);
        }

        [Test]
        public async Task ExecuteWithRetryAsync_WithPartialFailure_ShouldEventuallySucceed()
        {
            // Arrange
            var attemptCount = 0;
            var operation = new Func<Task<string>>(() =>
            {
                attemptCount++;
                if (attemptCount < 3)
                {
                    throw new InvalidOperationException($"Attempt {attemptCount} failed");
                }
                return Task.FromResult("success");
            });

            // Act
            var result = await _networkErrorRecoveryService.ExecuteWithRetryAsync(operation, 3, 50);

            // Assert
            Assert.That(result, Is.EqualTo("success"));
            Assert.That(attemptCount, Is.EqualTo(3));
        }

        [Test]
        public async Task TestHostConnectivityAsync_WithInvalidHost_ShouldReturnFalse()
        {
            // Arrange
            var host = "invalid.host.that.does.not.exist.12345";
            var timeout = 1000;

            // Act
            var result = await _networkErrorRecoveryService.TestHostConnectivityAsync(host, timeout);

            // Assert
            Assert.That(result, Is.False);
        }
    }
}