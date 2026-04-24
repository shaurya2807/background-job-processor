using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;
using MongoDB.Driver;

namespace BackgroundJobProcessor.Infrastructure.Repositories;

public class JobRepository : IJobRepository
{
    private readonly IMongoCollection<Job> _collection;
    private readonly ILogger<JobRepository> _logger;

    public JobRepository(IMongoCollection<Job> collection, ILogger<JobRepository> logger)
    {
        _collection = collection;
        _logger = logger;
    }

    public async Task<Job> CreateAsync(Job job)
    {
        await _collection.InsertOneAsync(job);
        return job;
    }

    public async Task<Job?> GetByIdAsync(string id)
    {
        return await _collection.Find(j => j.Id == id).FirstOrDefaultAsync();
    }

    public async Task<List<Job>> GetPendingJobsAsync(int limit = 10)
    {
        return await _collection
            .Find(j => j.Status == JobStatus.Pending)
            .SortByDescending(j => j.Priority)
            .ThenBy(j => j.ScheduledAt)
            .Limit(limit)
            .ToListAsync();
    }

    public async Task<List<Job>> GetJobsByStatusAsync(JobStatus status)
    {
        return await _collection.Find(j => j.Status == status).ToListAsync();
    }

    public async Task UpdateStatusAsync(string id, JobStatus status, string? errorMessage = null)
    {
        var update = Builders<Job>.Update
            .Set(j => j.Status, status)
            .Set(j => j.UpdatedAt, DateTime.UtcNow);

        if (status == JobStatus.Completed)
            update = update.Set(j => j.CompletedAt, DateTime.UtcNow);

        if (errorMessage != null)
            update = update.Set(j => j.ErrorMessage, errorMessage);

        await _collection.UpdateOneAsync(j => j.Id == id, update);
    }

    public async Task MarkAsRunningAsync(string id)
    {
        var update = Builders<Job>.Update
            .Set(j => j.Status, JobStatus.Running)
            .Set(j => j.StartedAt, DateTime.UtcNow)
            .Inc(j => j.Attempts, 1)
            .Set(j => j.UpdatedAt, DateTime.UtcNow);

        await _collection.UpdateOneAsync(j => j.Id == id, update);
    }
}
