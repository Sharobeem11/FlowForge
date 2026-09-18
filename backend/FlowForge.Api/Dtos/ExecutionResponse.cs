using FlowForge.Api.Models;
namespace FlowForge.Api.Dtos;

public class ExecutionResponse
{
    public Guid Id { get; set; }
    public Guid WorkflowId { get; set; }
    public ExecutionStatus Status { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
}