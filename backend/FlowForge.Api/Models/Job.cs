namespace FlowForge.Api.Models;

public class Job
{
    public Guid Id { get; set; }
    public Guid ExecutionId { get; set; }
    public Execution Execution { get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public JobStatus Status { get; set; } = JobStatus.Pending;
    public DateTime CreatedAt { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}