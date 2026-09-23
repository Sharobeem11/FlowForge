using FlowForge.Api.Models;
using Google.GenAI;
using Google.GenAI.Types;
using System.Text.Json;
using System.Text.Json.Nodes;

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
            """;

        var schema = JsonNode.Parse("""
        {
            "type": "object",
            "properties": {
                "category": {
                    "type": "string",
                    "enum": ["Billing", "Technical", "Shipping", "Account", "Other"]
                },
                "priority": {
                    "type": "string",
                    "enum": ["Low", "Medium", "High"]
                },
                "summary": {
                    "type": "string"
                },
                "recommendedAction": {
                    "type": "string"
                }
            },
            "required": ["category", "priority", "summary", "recommendedAction"]
        }
        """);

        var response = await _client.Models.GenerateContentAsync(
            model: "gemini-3.6-flash",
            contents: prompt,
            config: new GenerateContentConfig
            {
                ResponseMimeType = "application/json",
                ResponseJsonSchema = schema
            });
            
        var text = response.Candidates?[0].Content?.Parts?[0]?.Text;
        
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException("Gemini returned an empty response.");
        }

        var classification = JsonSerializer.Deserialize<SupportTicketClassification>(text);
        if (classification is null)
        {
            throw new InvalidOperationException("Gemini returned an invalid classification.");
        }
        if (!classification.IsValid())
        {
            throw new InvalidOperationException("Gemini returned a classification with invalid values.");
        }
        
        return classification;
    }
}