using System.ComponentModel.DataAnnotations;

namespace FlowForge.Api.Dtos;

public class ExecuteWorkflowRequest
{
    [Required]
    public string Input { get; set; } = string.Empty;
}