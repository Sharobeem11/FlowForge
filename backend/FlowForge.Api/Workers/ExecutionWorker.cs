using StackExchange.Redis;
using FlowForge.Api.Data;
using FlowForge.Api.Models;
using FlowForge.Api.Services;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace FlowForge.Api.Workers;

public class ExecutionWorker : BackgroundService
{
    private readonly ILogger<ExecutionWorker> _logger;
    private readonly IConnectionMultiplexer _redis;
    private readonly IServiceScopeFactory _scopeFactory;

    public ExecutionWorker(ILogger<ExecutionWorker> logger, IConnectionMultiplexer redis, IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _redis = redis;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Execution worker started.");

        var database = _redis.GetDatabase();

        while (!stoppingToken.IsCancellationRequested)
        {
            var message = await database.ListLeftPopAsync(ExecutionQueue.QueueName);
            if (message.IsNull)
            {
                await Task.Delay(1000, stoppingToken);
                continue;
            }

            var executionMessage = JsonSerializer.Deserialize<ExecutionMessage>(message.ToString());
            if (executionMessage is null)
            {
                _logger.LogWarning("Received invalid execution message.");
                continue;
            }
            _logger.LogInformation("Processing execution {ExecutionId}", executionMessage.ExecutionId);

            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var geminiService = scope.ServiceProvider.GetRequiredService<IGeminiClassificationService>();

            var execution = await db.Executions.FirstOrDefaultAsync(e => e.Id == executionMessage.ExecutionId, stoppingToken);
            if (execution is null)
            {
                _logger.LogWarning("Execution {ExecutionId} not found.", executionMessage.ExecutionId);
                continue;
            }

            Job? job = null;

            try {
                execution.Status = ExecutionStatus.Running;

                job = new Job
                {
                    Id = Guid.NewGuid(),
                    ExecutionId = execution.Id,
                    Name = "Process Workflow",
                    Status = JobStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                db.Jobs.Add(job);
                await db.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Execution {ExecutionId} is now running.", execution.Id);
                _logger.LogInformation("Created job {JobId} for execution {ExecutionId}.", job.Id, execution.Id);

                job.Status = JobStatus.Running;
                job.StartedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Job {JobId} is now running.", job.Id);

                await Task.Delay(2000, stoppingToken);

                var classification = await geminiService.ClassifyAsync(execution.Input ?? string.Empty);
                var output = JsonSerializer.Serialize(classification);

                job.Status = JobStatus.Completed;
                job.CompletedAt = DateTime.UtcNow;

                var jobResult = new JobResult
                {
                    Id = Guid.NewGuid(),
                    JobId = job.Id,
                    Output = output,
                    CreatedAt = DateTime.UtcNow
                };

                db.JobResults.Add(jobResult);

                await db.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Job {JobId} completed.", job.Id);
                _logger.LogInformation("Created result {JobResultId} for job {JobId}.", jobResult.Id, job.Id);

                execution.Status = ExecutionStatus.Completed;
                execution.CompletedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(stoppingToken);

                _logger.LogInformation("Execution {ExecutionId} completed.", execution.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Execution {ExecutionId} failed.", execution.Id);

                if (job is not null)
                {
                    job.Status = JobStatus.Failed;
                    job.CompletedAt = DateTime.UtcNow;
                    job.ErrorMessage = ex.Message;
                }
                execution.Status = ExecutionStatus.Failed;
                execution.ErrorMessage = ex.Message;
                execution.CompletedAt = DateTime.UtcNow;

                await db.SaveChangesAsync(stoppingToken);
            }
        }
    }
}