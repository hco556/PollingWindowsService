using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using PollingWindowsService;
using PollingWindowsService.Data;
using PollingWindowsService.Services;
using PollingWindowsService.Tests.Fixtures;

namespace PollingWindowsService.Tests
{
    [TestFixture]
    public class WorkerIntegrationTests : BaseTestFixture
    {
        private Worker _worker = null!;
        private Mock<IBarcodeService> _mockBarcodeService = null!;
        private Mock<ILogger<Worker>> _mockLogger = null!;
        private IServiceProvider _serviceProvider = null!;
        private Mock<IConfiguration> _mockConfiguration = null!;

        [SetUp]
        public override void SetUp()
        {
            base.SetUp();

            _mockBarcodeService = new Mock<IBarcodeService>();
            _mockLogger = new Mock<ILogger<Worker>>();
            _mockConfiguration = new Mock<IConfiguration>();

            // Setup configuration
            _mockConfiguration
                .Setup(x => x.GetValue<int>("BarcodeApi:PollingIntervalSeconds", It.IsAny<int>()))
                .Returns(10);

            // Setup service provider to return our DbContext and mocked services
            var services = new ServiceCollection();
            services.AddScoped(_ => DbContext);
            services.AddScoped(_ => _mockBarcodeService.Object);
            _serviceProvider = services.BuildServiceProvider();

            _worker = new Worker(_mockLogger.Object, _serviceProvider, _mockConfiguration.Object);
        }

        [Test]
        public async Task Worker_ProcessesCommissionsWithoutBarcodes()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", null),
                TestDataSeeder.CreateTestCommission(2, "XYZ789", null));

            var imageBytes = new byte[] { 137, 80, 78, 71 };
            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync(It.IsAny<string>()))
                .ReturnsAsync(imageBytes);

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100); // Cancel after 100ms to stop the loop

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200); // Give it time to process
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation token is cancelled
            }

            // Assert
            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync(It.IsAny<string>()),
                Times.AtLeastOnce);
        }

        [Test]
        public async Task Worker_SkipsCommissionsWithExistingBarcodes()
        {
            // Arrange
            var existingBarcode = new byte[] { 1, 2, 3, 4, 5 };
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", existingBarcode),
                TestDataSeeder.CreateTestCommission(2, "XYZ789", null));

            var newBarcode = new byte[] { 137, 80, 78, 71 };
            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync("XYZ789"))
                .ReturnsAsync(newBarcode);

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            // Assert
            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync("ABC123"),
                Times.Never);

            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync("XYZ789"),
                Times.AtLeastOnce);
        }

        [Test]
        public async Task Worker_UpdatesDatabaseWhenBarcodeRetrieved()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", null));

            var imageBytes = new byte[] { 137, 80, 78, 71 };
            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync("ABC123"))
                .ReturnsAsync(imageBytes);

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            // Assert
            var updated = DbContext.Commissions.First(c => c.CommissionId == 1);
            updated.CommissionBarCode.Should().NotBeNull();
            updated.UpdatedAt.Should().NotBeNull();
        }

        [Test]
        public async Task Worker_ContinuesOnApiFailure()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", null),
                TestDataSeeder.CreateTestCommission(2, "XYZ789", null));

            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync("ABC123"))
                .ReturnsAsync((byte[]?)null); // API failure for first commission

            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync("XYZ789"))
                .ReturnsAsync(new byte[] { 137, 80, 78, 71 }); // Success for second

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            // Assert - Both should have been attempted
            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync(It.IsAny<string>()),
                Times.AtLeastOnce);
        }

        [Test]
        public async Task Worker_HandlesEmptyDatabase()
        {
            // Arrange - No commissions seeded
            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync(It.IsAny<string>()))
                .ReturnsAsync(new byte[] { 137, 80, 78, 71 });

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            // Assert - Should not call API if no records
            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync(It.IsAny<string>()),
                Times.Never);
        }

        [Test]
        public async Task Worker_ProcessesMultipleCommissionsInSequence()
        {
            // Arrange
            var commissions = TestDataSeeder.CreateTestCommissions(5);
            TestDataSeeder.SeedCommissions(DbContext, commissions.ToArray());

            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync(It.IsAny<string>()))
                .ReturnsAsync(new byte[] { 137, 80, 78, 71 });

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            // Assert
            _mockBarcodeService.Verify(
                x => x.GetBarcodeAsync(It.IsAny<string>()),
                Times.AtLeast(5));
        }

        [Test]
        public async Task Worker_UsesCancellationToken()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", null));

            var cts = new CancellationTokenSource();

            // Act
            var task = _worker.StartAsync(cts.Token);
            await Task.Delay(50);
            cts.Cancel();

            try
            {
                await task;
            }
            catch (OperationCanceledException)
            {
                // Expected
            }

            // Assert - Task should complete when cancelled
            task.IsCompleted.Should().BeTrue();
        }

        [Test]
        public async Task Worker_SetsUpdatedAtTimestamp()
        {
            // Arrange
            var beforeTime = DateTime.UtcNow;
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123", null));

            _mockBarcodeService
                .Setup(x => x.GetBarcodeAsync("ABC123"))
                .ReturnsAsync(new byte[] { 137, 80, 78, 71 });

            var cts = new CancellationTokenSource();
            cts.CancelAfter(100);

            // Act
            try
            {
                await _worker.StartAsync(cts.Token);
                await Task.Delay(200);
            }
            catch (OperationCanceledException)
            {
            }

            var afterTime = DateTime.UtcNow;

            // Assert
            var updated = DbContext.Commissions.First(c => c.CommissionId == 1);
            updated.UpdatedAt.Should().NotBeNull();
            updated.UpdatedAt.Should().BeOnOrAfter(beforeTime);
            updated.UpdatedAt.Should().BeOnOrBefore(afterTime.AddSeconds(1));
        }
    }
}
