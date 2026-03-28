using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using PollingWindowsService.Services;

namespace PollingWindowsService.Tests.Services
{
    [TestFixture]
    public class BarcodeServiceTests
    {
        private BarcodeService _barcodeService = null!;
        private Mock<HttpClient> _mockHttpClient = null!;
        private Mock<ILogger<BarcodeService>> _mockLogger = null!;
        private Mock<IConfiguration> _mockConfiguration = null!;

        [SetUp]
        public void SetUp()
        {
            _mockHttpClient = new Mock<HttpClient>();
            _mockLogger = new Mock<ILogger<BarcodeService>>();
            _mockConfiguration = new Mock<IConfiguration>();

            // Setup default configuration
            _mockConfiguration
                .Setup(x => x["BarcodeApi:BaseUrl"])
                .Returns("https://barcodeapi.org/api/128");

            _barcodeService = new BarcodeService(_mockHttpClient.Object, _mockLogger.Object, _mockConfiguration.Object);
        }

        [Test]
        public async Task GetBarcodeAsync_WithValidCommissionName_ReturnsImageBytes()
        {
            // Arrange
            var commissionName = "ABC123";
            var expectedImageBytes = new byte[] { 137, 80, 78, 71 }; // PNG header bytes
            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(expectedImageBytes)
            };

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().NotBeNull();
            result.Should().Equal(expectedImageBytes);
        }

        [Test]
        public async Task GetBarcodeAsync_WithNullCommissionName_ReturnsNull()
        {
            // Arrange
            string? commissionName = null;

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName!);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WithEmptyCommissionName_ReturnsNull()
        {
            // Arrange
            var commissionName = string.Empty;

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WithWhitespaceCommissionName_ReturnsNull()
        {
            // Arrange
            var commissionName = "   ";

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WhenApiReturnsNotFound_ReturnsNull()
        {
            // Arrange
            var commissionName = "NONEXISTENT";
            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.NotFound);

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WhenApiReturnsServerError_ReturnsNull()
        {
            // Arrange
            var commissionName = "ABC123";
            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.InternalServerError);

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WhenHttpRequestThrowsException_ReturnsNull()
        {
            // Arrange
            var commissionName = "ABC123";

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new HttpRequestException("Connection failed"));

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().BeNull();
        }

        [Test]
        public async Task GetBarcodeAsync_WithSpecialCharactersInName_UrlEncodesCorrectly()
        {
            // Arrange
            var commissionName = "ABC 123-XYZ";
            var expectedImageBytes = new byte[] { 137, 80, 78, 71 };
            var capturedUrl = string.Empty;

            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(expectedImageBytes)
            };

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Callback<string, CancellationToken>((url, _) => capturedUrl = url)
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().NotBeNull();
            capturedUrl.Should().Contain(Uri.EscapeDataString(commissionName));
        }

        [Test]
        public async Task GetBarcodeAsync_WithLargeImageResponse_ReturnsCompleteImageData()
        {
            // Arrange
            var commissionName = "ABC123";
            var largeImageBytes = new byte[1024 * 100]; // 100KB image
            Random.Shared.NextBytes(largeImageBytes);

            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(largeImageBytes)
            };

            _mockHttpClient
                .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(largeImageBytes.Length);
            result.Should().Equal(largeImageBytes);
        }

        [Test]
        public async Task GetBarcodeAsync_WithValidRequest_CallsCorrectApiUrl()
        {
            // Arrange
            var commissionName = "TEST123";
            var expectedUrl = "https://barcodeapi.org/api/128/TEST123";
            var imageBytes = new byte[] { 137, 80, 78, 71 };

            var mockResponse = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(imageBytes)
            };

            _mockHttpClient
                .Setup(x => x.GetAsync(expectedUrl, It.IsAny<CancellationToken>()))
                .ReturnsAsync(mockResponse);

            // Act
            var result = await _barcodeService.GetBarcodeAsync(commissionName);

            // Assert
            _mockHttpClient.Verify(
                x => x.GetAsync(It.Is<string>(url => url.Contains(commissionName)), It.IsAny<CancellationToken>()),
                Times.Once);
        }
    }
}
