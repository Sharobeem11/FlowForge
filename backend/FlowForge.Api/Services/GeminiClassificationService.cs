using FlowForge.Api.Models;
using Google.GenAI;
using Google.GenAI.Types;
using System.Text.Json;

namespace FlowForge.Api.Services;


public class GeminiClassificationService : IGeminiClassificationService
{
    private readonly Client _client;

    public GeminiClassificationService()
    {
        var apiKey = System.Environment.GetEnvironmentVariable("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Gemini API key is not configured.");
        }
        _client = new Client(apiKey: apiKey);
    }
    public async Task<SupportTicketClassification> ClassifyAsync(string ticketMessage)
    {
        var prompt = $"""
            Classify the following customer support ticket.
            
            Customer ticket:
            {ticketMessage}

            Return a classification containing:
            - Category
            - Priority
            - Summary
            - Recommended Action
            
            Category must be one of:
            Billing, Technical, Shipping, Account, Other
            
            Priority must be one of:
            Low, Medium, High
            """;

        var response = await _client.Models.GenerateContentAsync(
            model: "gemini-3.6-flash",
            contents: prompt);
            
        var text = response.Candidates?[0].Content?.Parts?[0]?.Text;
        
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Gemini returned an empty response.");
        
        }
        
        return new SupportTicketClassification
        {
            Category = "RAW_RESPONSE",
            Priority = "RAW_RESPONSE",
            Summary = text,
            RecommendedAction = "Temporary test"
        };
    }
}