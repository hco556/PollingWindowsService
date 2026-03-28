namespace PollingWindowsService.Services
{
    public interface IBarcodeService
    {
        Task<byte[]?> GetBarcodeAsync(string commissionName);
    }

    public class BarcodeService : IBarcodeService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<BarcodeService> _logger;
        private readonly string _barcodeApiBaseUrl;

        public BarcodeService(HttpClient httpClient, ILogger<BarcodeService> logger, IConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _barcodeApiBaseUrl = configuration["BarcodeApi:BaseUrl"] ?? "https://barcodeapi.org/api/128";
        }

        public async Task<byte[]?> GetBarcodeAsync(string commissionName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(commissionName))
                {
                    _logger.LogWarning("Commission name is null or empty");
                    return null;
                }

                // Encode the commission name for URL
                string encodedName = Uri.EscapeDataString(commissionName);
                string url = $"{_barcodeApiBaseUrl}/{encodedName}";

                _logger.LogInformation("Requesting barcode for commission: {CommissionName} from {Url}", commissionName, url);

                var response = await _httpClient.GetAsync(url);

                if (response.IsSuccessStatusCode)
                {
                    var imageBytes = await response.Content.ReadAsByteArrayAsync();
                    _logger.LogInformation("Successfully retrieved barcode for commission: {CommissionName}", commissionName);
                    return imageBytes;
                }
                else
                {
                    _logger.LogError("Failed to retrieve barcode for commission: {CommissionName}. Status Code: {StatusCode}", 
                        commissionName, response.StatusCode);
                    return null;
                }
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request exception occurred while retrieving barcode for commission: {CommissionName}", commissionName);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected exception occurred while retrieving barcode for commission: {CommissionName}", commissionName);
                return null;
            }
        }
    }
}
