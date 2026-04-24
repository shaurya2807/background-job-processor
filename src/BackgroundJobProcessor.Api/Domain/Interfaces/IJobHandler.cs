using BackgroundJobProcessor.Domain.Models;

namespace BackgroundJobProcessor.Domain.Interfaces;

public interface IJobHandler
{
    string JobType { get; }
    Task HandleAsync(Job job, CancellationToken cancellationToken);
}
