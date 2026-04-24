using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace BackgroundJobProcessor.Domain.Models;

public enum JobStatus
{
    Pending,
    Running,
    Completed,
    Failed,
    DeadLettered
}

public class Job
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    public string JobType { get; set; } = string.Empty;

    public Dictionary<string, object> Payload { get; set; } = new();

    public JobStatus Status { get; set; } = JobStatus.Pending;

    public int Priority { get; set; } = 0;

    public int Attempts { get; set; } = 0;

    public int MaxAttempts { get; set; } = 3;

    public DateTime ScheduledAt { get; set; }

    public DateTime? StartedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public string? ErrorMessage { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
