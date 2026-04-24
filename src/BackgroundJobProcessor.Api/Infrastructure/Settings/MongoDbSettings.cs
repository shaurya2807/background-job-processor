namespace BackgroundJobProcessor.Infrastructure.Settings;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;
    public string JobsCollectionName { get; set; } = string.Empty;
}
