using System.Text.Json;
using FlowForge.Api.Models;
using StackExchange.Redis;

namespace FlowForge.Api.Services;

public class ExecutionQueue : IExecutionQueue
{
    public const string QueueName = "flowforge:executions";
    private readonly IConnectionMultiplexer _redis;

    public ExecutionQueue(IConnectionMultiplexer redis)
    {
        _redis = redis;
    }

    public async Task EnqueueAsync(ExecutionMessage message)
    {
        var database = _redis.GetDatabase();
        var json = JsonSerializer.Serialize(message);
        await database.ListRightPushAsync(QueueName, json);
    }
}