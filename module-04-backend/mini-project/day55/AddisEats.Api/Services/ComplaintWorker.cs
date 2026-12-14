using Microsoft.Extensions.DependencyInjection;

namespace AddisEats.Api.Services;

public class ComplaintWorker : BackgroundService
{
    private readonly IComplaintQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ComplaintWorker> _logger;

    public ComplaintWorker(IComplaintQueue queue, IServiceScopeFactory scopeFactory, ILogger<ComplaintWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var complaintRaised = await _queue.ReadAsync(stoppingToken);
                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ComplaintProcessor>();
                await processor.ProcessAsync(complaintRaised.ComplaintId, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Complaint background processing failed");
            }
        }
    }
}
