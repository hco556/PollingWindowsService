using Microsoft.EntityFrameworkCore;
using PollingWindowsService;
using PollingWindowsService.Data;
using PollingWindowsService.Services;

IHost host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        // Add DbContext
        services.AddDbContext<BarCodeDbContext>(options =>
            options.UseSqlServer(context.Configuration.GetConnectionString("BarCodesDb")));

        // Add HttpClient with configuration
        services.AddHttpClient<IBarcodeService, BarcodeService>()
            .ConfigureHttpClient(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(30);
            });

        // Add the hosted service
        services.AddHostedService<Worker>();
    })
    .Build();

// Run migrations or ensure database is created
using (var scope = host.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BarCodeDbContext>();
    dbContext.Database.Migrate();
}

host.Run();
