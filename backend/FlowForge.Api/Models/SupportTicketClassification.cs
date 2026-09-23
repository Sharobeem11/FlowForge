using System.Text.Json.Serialization;

namespace FlowForge.Api.Models;

public class SupportTicketClassification
{
    [JsonPropertyName("category")]
    public string Category { get; set; } = string.Empty;
    [JsonPropertyName("priority")]
    public string Priority { get; set; } = string.Empty;
    [JsonPropertyName("summary")]
    public string Summary { get; set; } = string.Empty;
    [JsonPropertyName("recommendedAction")]
    public string RecommendedAction { get; set; } = string.Empty;

    public bool IsValid() {
        var validCategories = new[]
        {
            "Billing",
            "Technical",
            "Shipping",
            "Account",
            "Other"
        };

        var validPriorities = new[]
        {
            "Low",
            "Medium",
            "High"
        };

        return validCategories.Contains(Category)
            && validPriorities.Contains(Priority)
            && !string.IsNullOrWhiteSpace(Summary)
            && !string.IsNullOrWhiteSpace(RecommendedAction);
    }
}