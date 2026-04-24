using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;

namespace BackgroundJobProcessor.Infrastructure.Handlers;

public class DataSyncJobHandler : IJobHandler
{
    private readonly ILogger<DataSyncJobHandler> _logger;

    public DataSyncJobHandler(ILogger<DataSyncJobHandler> logger) => _logger = logger;

    public string JobType => "data_sync";

    public async Task HandleAsync(Job job, CancellationToken cancellationToken)
    {
        var sourceSystem = job.Payload.GetValueOrDefault("sourceSystem")?.ToString();
        var targetSystem = job.Payload.GetValueOrDefault("targetSystem")?.ToString();
        var recordCount = job.Payload.GetValueOrDefault("recordCount")?.ToString();

        _logger.LogInformation("Syncing {RecordCount} records from {SourceSystem} to {TargetSystem}",
            recordCount, sourceSystem, targetSystem);
        await Task.Delay(800, cancellationToken);
    }
}
