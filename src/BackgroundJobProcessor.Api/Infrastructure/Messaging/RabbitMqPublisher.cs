using System.Text;
using System.Text.Json;
using BackgroundJobProcessor.Infrastructure.Settings;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace BackgroundJobProcessor.Infrastructure.Messaging;

public class RabbitMqPublisher
{
    private readonly IChannel _channel;
    private readonly RabbitMqSettings _settings;
    private readonly ILogger<RabbitMqPublisher> _logger;

    public RabbitMqPublisher(IChannel channel, IOptions<RabbitMqSettings> options, ILogger<RabbitMqPublisher> logger)
    {
        _channel = channel;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task PublishJobAsync(string jobId)
    {
        var message = JsonSerializer.Serialize(new { jobId });
        var body = Encoding.UTF8.GetBytes(message);

        var props = new BasicProperties { Persistent = true };

        await _channel.BasicPublishAsync(
            exchange: _settings.ExchangeName,
            routingKey: "job",
            mandatory: false,
            basicProperties: props,
            body: body);

        _logger.LogInformation("Published job {JobId} to exchange {Exchange}", jobId, _settings.ExchangeName);
    }
}
