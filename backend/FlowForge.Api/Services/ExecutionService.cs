using FlowForge.Api.Data;
using FlowForge.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FlowForge.Api.Services;

public class ExecutionService {
    private readonly AppDbContext _db;
    private readonly IExecutionQueue _queue;

    public ExecutionService(AppDbContext db, IExecutionQueue queue) {
        _db = db;
        _queue = queue;
    }

    public async Task<Execution?> RetryAsync(Guid executionId) {
        var execution = await _db.Executions.FirstOrDefaultAsync(e => e.Id == executionId);
        if (execution is null) {
            return null;
        }

        if (execution.Status != ExecutionStatus.Failed) {
            throw new InvalidOperationException("Only failed executions can be retried.");
        }

        var retryExecution = new Execution
        {
            Id = Guid.NewGuid(),
            WorkflowId = execution.WorkflowId,
            Input = execution.Input,
            Status = ExecutionStatus.Pending,
            StartedAt = DateTime.UtcNow
        };

        _db.Executions.Add(retryExecution);

        await _db.SaveChangesAsync();

        await _queue.EnqueueAsync(new ExecutionMessage
        {
            ExecutionId = retryExecution.Id
        });

        return retryExecution;
    }
}