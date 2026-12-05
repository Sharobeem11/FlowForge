using FlowForge.Api.Data;
using FlowForge.Api.Models;
using FlowForge.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace FlowForge.Api.Tests;

public class ExecutionServiceTests
{
    [Fact]
    public async Task RetryAsync_CreatesNewPendingExecution_ForFailedExecution()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var failedExecution = new Execution
        {
            Id = Guid.NewGuid(),
            WorkflowId = Guid.NewGuid(),
            Input = "Customer was charged twice.",
            Status = ExecutionStatus.Failed,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            ErrorMessage = "Simulated failure"
        };

        db.Executions.Add(failedExecution);
        await db.SaveChangesAsync();

        var queue = new FakeExecutionQueue();
        var service = new ExecutionService(db, queue);

        var retry = await service.RetryAsync(failedExecution.Id);

        Assert.NotNull(retry);
        Assert.NotEqual(failedExecution.Id, retry.Id);
        Assert.Equal(failedExecution.WorkflowId, retry.WorkflowId);
        Assert.Equal(failedExecution.Input, retry.Input);
        Assert.Equal(ExecutionStatus.Pending, retry.Status);

        Assert.Single(queue.Messages);
        Assert.Equal(retry.Id, queue.Messages[0].ExecutionId);
    }

    [Fact]
    public async Task RetryAsync_ThrowsException_ForCompletedExecution()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var completedExecution = new Execution
        {
            Id = Guid.NewGuid(),
            WorkflowId = Guid.NewGuid(),
            Input = "Customer needs help.",
            Status = ExecutionStatus.Completed,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow
        };

        db.Executions.Add(completedExecution);
        await db.SaveChangesAsync();

        var queue = new FakeExecutionQueue();
        var service = new ExecutionService(db, queue);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.RetryAsync(completedExecution.Id));

        Assert.Equal("Only failed executions can be retried.", exception.Message);
        Assert.Empty(queue.Messages);
    }

    [Fact]
    public async Task RetryAsync_ReturnsNull_ForNonexistentExecution()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var queue = new FakeExecutionQueue();
        var service = new ExecutionService(db, queue);

        var nonexistentId = Guid.NewGuid();

        var result = await service.RetryAsync(nonexistentId);

        Assert.Null(result);
        Assert.Empty(queue.Messages);
    }

    [Fact]
    public async Task RetryAsync_PreservesOriginalFailedExecution()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var db = new AppDbContext(options);

        var originalExecution = new Execution
        {
            Id = Guid.NewGuid(),
            WorkflowId = Guid.NewGuid(),
            Input = "Customer was charged twice.",
            Status = ExecutionStatus.Failed,
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            ErrorMessage = "Original failure"
        };

        db.Executions.Add(originalExecution);
        await db.SaveChangesAsync();

        var queue = new FakeExecutionQueue();
        var service = new ExecutionService(db, queue);

        var retry = await service.RetryAsync(originalExecution.Id);

        Assert.NotNull(retry);

        var originalFromDatabase = await db.Executions
            .FirstAsync(e => e.Id == originalExecution.Id);

        Assert.Equal(ExecutionStatus.Failed, originalFromDatabase.Status);
        Assert.Equal("Original failure", originalFromDatabase.ErrorMessage);
        Assert.Equal(originalExecution.Input, originalFromDatabase.Input);
    }

    private class FakeExecutionQueue : IExecutionQueue
    {
        public List<ExecutionMessage> Messages { get; } = [];

        public Task EnqueueAsync(ExecutionMessage message)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }
}