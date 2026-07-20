using IsEmri.Application.Services;

namespace IsEmri.Api.Background;

public class DisputeEscalationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DisputeEscalationService> _logger;

    public DisputeEscalationService(IServiceScopeFactory scopeFactory, ILogger<DisputeEscalationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var admin = scope.ServiceProvider.GetRequiredService<AdminService>();
                await admin.AutoEscalateDisputesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Dispute escalation tick failed");
            }

            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }
}
