using Wafa.Services;

namespace Wafa.Web.Mvc.Services;

public class OverdueAndStockMonitorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OverdueAndStockMonitorService> _logger;

    public OverdueAndStockMonitorService(
        IServiceScopeFactory scopeFactory,
        ILogger<OverdueAndStockMonitorService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial short delay after startup
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var inventory = scope.ServiceProvider.GetRequiredService<IInventoryService>();
                var credit = scope.ServiceProvider.GetRequiredService<ICreditService>();

                await inventory.CheckLowStockAsync();
                await credit.CheckOverdueCreditsAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during scheduled low-stock and overdue-credit check.");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }
}
