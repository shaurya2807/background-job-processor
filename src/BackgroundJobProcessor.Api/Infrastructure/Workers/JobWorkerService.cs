using System.Text;
using System.Text.Json;
using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;
using BackgroundJobProcessor.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BackgroundJobProcessor.Infrastructure.Workers;

public class JobWorkerService : BackgroundService
{
    private readonly IChannel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IEnumerable<IJobHandler> _handlers;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<JobWorkerService> _logger;

    public JobWorkerService(
        IChannel channel,
        IServiceScopeFactory scopeFactory,
        IEnumerable<IJobHandler> handlers,
        IOptions<RabbitMqSettings> options,
        ILogger<JobWorkerService> logger)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _handlers = handlers;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, args) =>
        {
            string? jobId = null;
            try
            {
                var body = args.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                using var doc = JsonDocument.Parse(message);
                jobId = doc.RootElement.GetProperty("jobId").GetString();

                if (string.IsNullOrEmpty(jobId))
                {
                    await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IJobRepository>();

                var job = await repo.GetByIdAsync(jobId);
                if (job == null)
                {
                    _logger.LogWarning("Job {JobId} not found, skipping", jobId);
                    await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                    return;
                }

                if (job.Attempts >= job.MaxAttempts)
                {
                    _logger.LogWarning("Job {JobId} exceeded max attempts ({Attempts}), dead lettering", jobId, job.Attempts);
                    await repo.UpdateStatusAsync(jobId, JobStatus.DeadLettered);
                    await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                    return;
                }

                await repo.MarkAsRunningAsync(jobId);

                var handler = _handlers.FirstOrDefault(h =>
                    h.JobType.Equals(job.JobType, StringComparison.OrdinalIgnoreCase));

                if (handler == null)
                {
                    _logger.LogError("No handler for job type {JobType}", job.JobType);
                    await repo.UpdateStatusAsync(jobId, JobStatus.Failed, "No handler found for job type");
                    await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                    return;
                }

                _logger.LogInformation("Processing job {JobId} [{JobType}] attempt {Attempt}/{Max}",
                    jobId, job.JobType, job.Attempts + 1, job.MaxAttempts);

                await handler.HandleAsync(job, stoppingToken);
                await repo.UpdateStatusAsync(jobId, JobStatus.Completed);
                await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing job {JobId}", jobId);

                if (!string.IsNullOrEmpty(jobId))
                {
                    using var scope = _scopeFactory.CreateScope();
                    var repo = scope.ServiceProvider.GetRequiredService<IJobRepository>();
                    var job = await repo.GetByIdAsync(jobId);

                    await repo.UpdateStatusAsync(jobId, JobStatus.Failed, ex.Message);

                    if (job != null && job.Attempts < job.MaxAttempts)
                        await _channel.BasicNackAsync(args.DeliveryTag, multiple: false, requeue: true);
                    else
                        await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                }
                else
                {
                    await _channel.BasicAckAsync(args.DeliveryTag, multiple: false);
                }
            }
        };

        await _channel.BasicConsumeAsync(_settings.QueueName, autoAck: false, consumer: consumer, cancellationToken: stoppingToken);

        try
        {
            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Service stopping
        }
    }
}
