using System.Text.Json;
using BackgroundJobProcessor.Domain.Interfaces;
using BackgroundJobProcessor.Domain.Models;
using BackgroundJobProcessor.Infrastructure.Messaging;
using Microsoft.AspNetCore.Mvc;

namespace BackgroundJobProcessor.Api.Controllers;

public record CreateJobRequest(
    string JobType,
    Dictionary<string, object> Payload,
    int Priority = 0,
    int MaxAttempts = 3
);

[ApiController]
[Route("api/[controller]")]
public class JobsController : ControllerBase
{
    private readonly IJobRepository _repository;
    private readonly RabbitMqPublisher _publisher;
    private readonly ILogger<JobsController> _logger;

    public JobsController(IJobRepository repository, RabbitMqPublisher publisher, ILogger<JobsController> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    private static Dictionary<string, object> NormalizePayload(Dictionary<string, object> raw) =>
        raw.ToDictionary(kvp => kvp.Key, kvp => kvp.Value is JsonElement el ? ToNative(el) : kvp.Value);

    private static object ToNative(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.String => (object)(el.GetString() ?? string.Empty),
        JsonValueKind.Number => el.TryGetInt64(out var l) ? (object)l : el.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => el.ToString()
    };

    [HttpPost]
    public async Task<IActionResult> CreateJob([FromBody] CreateJobRequest request)
    {
        var job = new Job
        {
            JobType = request.JobType,
            Payload = NormalizePayload(request.Payload),
            Priority = request.Priority,
            MaxAttempts = request.MaxAttempts,
            ScheduledAt = DateTime.UtcNow
        };

        await _repository.CreateAsync(job);
        await _publisher.PublishJobAsync(job.Id);

        _logger.LogInformation("Created and published job {JobId} [{JobType}]", job.Id, job.JobType);

        return CreatedAtAction(nameof(GetJob), new { id = job.Id }, job);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetJob(string id)
    {
        var job = await _repository.GetByIdAsync(id);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpGet]
    public async Task<IActionResult> GetJobs([FromQuery] string? status = null)
    {
        if (status is null)
            return Ok(await _repository.GetPendingJobsAsync());

        if (!Enum.TryParse<JobStatus>(status, ignoreCase: true, out var jobStatus))
            return BadRequest(new { error = $"Invalid status value: {status}" });

        return Ok(await _repository.GetJobsByStatusAsync(jobStatus));
    }

    [HttpGet("/health")]
    public IActionResult Health() =>
        Ok(new { status = "healthy", timestamp = DateTime.UtcNow });
}
