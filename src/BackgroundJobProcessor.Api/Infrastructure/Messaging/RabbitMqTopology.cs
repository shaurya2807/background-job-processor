using RabbitMQ.Client;

namespace BackgroundJobProcessor.Infrastructure.Messaging;

public static class RabbitMqTopology
{
    public static async Task SetupTopologyAsync(IChannel channel)
    {
        await channel.ExchangeDeclareAsync("jobs.exchange", ExchangeType.Direct, durable: true, autoDelete: false);
        await channel.ExchangeDeclareAsync("jobs.dlx", ExchangeType.Fanout, durable: true, autoDelete: false);

        var queueArgs = new Dictionary<string, object?>
        {
            { "x-dead-letter-exchange", "jobs.dlx" },
            { "x-message-ttl", 300000 }
        };
        await channel.QueueDeclareAsync("jobs.queue", durable: true, exclusive: false, autoDelete: false, arguments: queueArgs);
        await channel.QueueBindAsync("jobs.queue", "jobs.exchange", "job");

        await channel.QueueDeclareAsync("jobs.dlq", durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync("jobs.dlq", "jobs.dlx", string.Empty);
    }
}
