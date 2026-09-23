using FlowForge.Api.Models;

namespace FlowForge.Api.Tests;

public class SupportTicketClassificationTests
{
    [Fact]
    public void IsValid_ReturnsTrue_ForValidClassification()
    {
        var classification = new SupportTicketClassification
        {
            Category = "Billing",
            Priority = "High",
            Summary = "Customer was charged twice.",
            RecommendedAction = "Review the duplicate charge and issue a refund."
        };
        var result = classification.IsValid();
        Assert.True(result);
    }

    [Fact]
    public void IsValid_ReturnsFalse_ForInvalidCategory()
    {
        var classification = new SupportTicketClassification
        {
            Category = "RandomCategory",
            Priority = "High",
            Summary = "Customer was charged twice.",
            RecommendedAction = "Review the duplicate charge."
        };

        var result = classification.IsValid();

        Assert.False(result);
    }

    [Fact]
    public void IsValid_ReturnsFalse_WhenSummaryIsMissing()
    {
        var classification = new SupportTicketClassification
        {
            Category = "Billing",
            Priority = "High",
            Summary = "",
            RecommendedAction = "Review the duplicate charge."
        };

        var result = classification.IsValid();

        Assert.False(result);
    }
}
