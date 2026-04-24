using BackgroundJobProcessor.Domain.Models;

namespace BackgroundJobProcessor.Domain.Interfaces;

public interface IJobRepository
{
    Task<Job> CreateAsync(Job job);
    Task<Job?> GetByIdAsync(string id);
    Task<List<Job>> GetPendingJobsAsync(int limit = 10);
    Task<List<Job>> GetJobsByStatusAsync(JobStatus status);
    Task UpdateStatusAsync(string id, JobStatus status, string? errorMessage = null);
    Task MarkAsRunningAsync(string id);
}
