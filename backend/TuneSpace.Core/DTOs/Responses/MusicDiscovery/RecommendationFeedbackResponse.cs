namespace TuneSpace.Core.DTOs.Responses.MusicDiscovery;

public record RecommendationFeedbackResponse(
    string Message,
    bool Success,
    DateTime ProcessedAt
);
