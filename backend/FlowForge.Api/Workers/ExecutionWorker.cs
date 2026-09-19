using StackExchange.Redis;
using FlowForge.Api.Models;
using FlowForge.Api.Services;
using System.Text.Json;

namespace FlowForge.Api.Workers;

public class ExecutionWorker : BackgroundService
{
    private readonly ILogger<ExecutionWorker> _logger;
    private readonly IConnectionMultiplexer _redis;

    public ExecutionWorker(ILogger<ExecutionWorker> logger, IConnectionMultiplexer redis)
    {
        _logger = logger;
        _redis = redis;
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
        }
    }
}