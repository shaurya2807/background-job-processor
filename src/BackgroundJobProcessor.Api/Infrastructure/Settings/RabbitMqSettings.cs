namespace BackgroundJobProcessor.Infrastructure.Settings;

public class RabbitMqSettings
{
    public string Host { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string QueueName { get; set; } = string.Empty;
    public string DeadLetterQueueName { get; set; } = string.Empty;
    public string ExchangeName { get; set; } = string.Empty;
    public int Port { get; set; } = 5672;
}
