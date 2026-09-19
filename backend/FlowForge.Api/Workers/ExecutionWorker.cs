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
            var execution = await db.Executions.FirstOrDefaultAsync(e => e.Id == executionMessage.ExecutionId, stoppingToken);
            if (execution is null)
            {
                _logger.LogWarning("Execution {ExecutionId} not found.", executionMessage.ExecutionId);
                continue;
            }

            execution.Status = ExecutionStatus.Running;
            await db.SaveChangesAsync(stoppingToken);

            _logger.LogInformation("Execution {ExecutionId} is now running.", execution.Id);
        }
    }
}