namespace FlowForge.Api.Services;

using FlowForge.Api.Models;

public interface IGeminiClassificationService
{
    Task<SupportTicketClassification> ClassifyAsync(string ticketMessage);
}

