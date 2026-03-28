using Microsoft.EntityFrameworkCore;
using PollingWindowsService.Data;
using PollingWindowsService.Services;

namespace PollingWindowsService
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IServiceProvider _serviceProvider;
        private readonly IConfiguration _configuration;

        public Worker(ILogger<Worker> logger, IServiceProvider serviceProvider, IConfiguration configuration)
        {
            _logger = logger;
            _serviceProvider = serviceProvider;
            _configuration = configuration;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Barcode Polling Worker service is starting.");

            // Get polling interval from configuration (default 10 seconds)
            int pollingIntervalSeconds = _configuration.GetValue<int>("BarcodeApi:PollingIntervalSeconds", 10);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessCommissionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred while processing commissions");
                }

                // Wait for the configured interval before the next poll
                await Task.Delay(TimeSpan.FromSeconds(pollingIntervalSeconds), stoppingToken);
            }

            _logger.LogInformation("Barcode Polling Worker service is stopping.");
        }

        private async Task ProcessCommissionsAsync(CancellationToken stoppingToken)
        {
            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<BarCodeDbContext>();
                var barcodeService = scope.ServiceProvider.GetRequiredService<IBarcodeService>();

                // Query for commissions without barcodes
                var commissionsWithoutBarcodes = await dbContext.Commissions
                    .Where(c => c.CommissionBarCode == null)
                    .ToListAsync(stoppingToken);

                if (!commissionsWithoutBarcodes.Any())
                {
                    _logger.LogDebug("No commissions found without barcodes.");
                    return;
                }

                _logger.LogInformation("Found {Count} commission(s) without barcodes.", commissionsWithoutBarcodes.Count);

                foreach (var commission in commissionsWithoutBarcodes)
                {
                    if (stoppingToken.IsCancellationRequested)
                        break;

                    try
                    {
                        _logger.LogInformation("Processing commission: {CommissionName} (ID: {CommissionId})", 
                            commission.CommissionName, commission.CommissionId);

                        // Call the barcode API
                        var barcodeImage = await barcodeService.GetBarcodeAsync(commission.CommissionName);

                        if (barcodeImage != null && barcodeImage.Length > 0)
                        {
                            // Update the commission record with the barcode
                            commission.CommissionBarCode = barcodeImage;
                            commission.UpdatedAt = DateTime.UtcNow;

                            dbContext.Commissions.Update(commission);
                            await dbContext.SaveChangesAsync(stoppingToken);

                            _logger.LogInformation("Successfully updated commission {CommissionName} with barcode image. Size: {Size} bytes",
                                commission.CommissionName, barcodeImage.Length);
                        }
                        else
                        {
                            _logger.LogWarning("Failed to retrieve barcode for commission: {CommissionName}",
                                commission.CommissionName);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing commission {CommissionName} (ID: {CommissionId})",
                            commission.CommissionName, commission.CommissionId);
                    }
                }
            }
        }
    }
}
