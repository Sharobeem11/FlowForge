using FlowForge.Api.Models;

namespace FlowForge.Api.Services;

public interface IExecutionQueue {
    Task EnqueueAsync(ExecutionMessage message);
}