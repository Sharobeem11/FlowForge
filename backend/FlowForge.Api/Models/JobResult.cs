namespace FlowForge.Api.Models;

public class JobResult
{
    public Guid Id { get; set; }
    public Guid JobId { get; set; }
    public Job Job { get; set; } = null!;
    public string? Output { get; set; }
    public DateTime CreatedAt { get; set; }
}