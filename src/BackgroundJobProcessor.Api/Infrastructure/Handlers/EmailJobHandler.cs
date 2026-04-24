using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;

namespace BackgroundJobProcessor.Infrastructure.Handlers;

public class EmailJobHandler : IJobHandler
{
    private readonly ILogger<EmailJobHandler> _logger;

    public EmailJobHandler(ILogger<EmailJobHandler> logger) => _logger = logger;

    public string JobType => "email";

    public async Task HandleAsync(Job job, CancellationToken cancellationToken)
    {
        var to = job.Payload.GetValueOrDefault("to")?.ToString();
        var subject = job.Payload.GetValueOrDefault("subject")?.ToString();

        _logger.LogInformation("Sending email to {To} - Subject: {Subject}", to, subject);
        await Task.Delay(500, cancellationToken);
        _logger.LogInformation("Job {JobId} completed successfully", job.Id);
    }
}
