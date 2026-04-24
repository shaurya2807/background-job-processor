using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;

namespace BackgroundJobProcessor.Infrastructure.Handlers;

public class ReportJobHandler : IJobHandler
{
    private readonly ILogger<ReportJobHandler> _logger;

    public ReportJobHandler(ILogger<ReportJobHandler> logger) => _logger = logger;

    public string JobType => "report";

    public async Task HandleAsync(Job job, CancellationToken cancellationToken)
    {
        var reportType = job.Payload.GetValueOrDefault("reportType")?.ToString();
        var fromDate = job.Payload.GetValueOrDefault("fromDate")?.ToString();
        var toDate = job.Payload.GetValueOrDefault("toDate")?.ToString();

        _logger.LogInformation("Generating {ReportType} report from {FromDate} to {ToDate}", reportType, fromDate, toDate);
        await Task.Delay(1000, cancellationToken);
    }
}
