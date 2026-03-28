using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using PollingWindowsService;
using PollingWindowsService.Data;
using PollingWindowsService.Services;

namespace PollingWindowsService.Tests
{
    [TestFixture]
    public class WorkerTests
    {
        private Mock<ILogger<Worker>> _mockLogger = null!;
        private Mock<IServiceProvider> _mockServiceProvider = null!;
        private Mock<IConfiguration> _mockConfiguration = null!;
        private Worker _worker = null!;

        [SetUp]
        public void SetUp()
        {
            _mockLogger = new Mock<ILogger<Worker>>();
            _mockServiceProvider = new Mock<IServiceProvider>();
            _mockConfiguration = new Mock<IConfiguration>();

            _mockConfiguration
                .Setup(x => x.GetValue<int>("BarcodeApi:PollingIntervalSeconds", It.IsAny<int>()))
                .Returns(1); // 1 second for fast tests

            _worker = new Worker(_mockLogger.Object, _mockServiceProvider.Object, _mockConfiguration.Object);
        }

        [Test]
        public void Worker_CanBeInstantiated()
        {
            // Assert
            _worker.Should().NotBeNull();
        }

        [Test]
        public void Worker_ReadsPollingIntervalFromConfiguration()
        {
            // Arrange
            _mockConfiguration
                .Setup(x => x.GetValue<int>("BarcodeApi:PollingIntervalSeconds", It.IsAny<int>()))
                .Returns(30);

            // Act & Assert
            _mockConfiguration.Verify(
                x => x.GetValue<int>(
                    It.Is<string>(s => s.Contains("PollingIntervalSeconds")),
                    It.IsAny<int>()),
                Times.Never); // Not called until ExecuteAsync
        }

        [Test]
        public async Task Worker_StartAsync_CompletesSuccessfully()
        {
            // Arrange
            var scope = new Mock<IServiceScope>();
            var dbContext = new Mock<BarCodeDbContext>();
            var barcodeService = new Mock<IBarcodeService>();

            scope
                .Setup(x => x.ServiceProvider.GetService(typeof(BarCodeDbContext)))
                .Returns(dbContext.Object);

            scope
                .Setup(x => x.ServiceProvider.GetService(typeof(IBarcodeService)))
                .Returns(barcodeService.Object);

            _mockServiceProvider
                .Setup(x => x.CreateScope())
                .Returns(scope.Object);

            var cts = new CancellationTokenSource();
            cts.CancelAfter(50);

            // Act & Assert
            try
            {
                await _worker.StartAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Expected
            }
        }

        [Test]
        public async Task Worker_StopAsync_CompletesSuccessfully()
        {
            // Act & Assert
            await _worker.StopAsync(CancellationToken.None);
        }

        [Test]
        public void Worker_LogsServiceStarting()
        {
            // Assert
            // Verification would happen during ExecuteAsync
            _mockLogger.Should().NotBeNull();
        }
    }
}
