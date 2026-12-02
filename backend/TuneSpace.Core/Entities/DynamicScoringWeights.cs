namespace TuneSpace.Core.Entities;

public class DynamicScoringWeights
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }

    /// <summary>
    /// Learned weight per scoring factor (see <c>RecommendationFactors</c>). Factors missing here use the defaults.
    /// </summary>
    public Dictionary<string, double> FactorWeights { get; set; } = [];

    /// <summary>0 = familiar, 1 = adventurous. Set by the user or learned from feedback.</summary>
    public double Adventurousness { get; set; } = 0.5;

    /// <summary>True once the user picked an adventurousness themselves; learning then leaves it alone.</summary>
    public bool AdventurousnessSetByUser { get; set; }

    public double ExplorationFactor { get; set; } = 0.1;
    public double DiversityFactor { get; set; } = 0.15;
    public double LearningRate { get; set; } = 0.01;
    public int RecommendationCount { get; set; } = 0;
    public int PositiveFeedbackCount { get; set; } = 0;
    public double SuccessRate { get; set; } = 0.0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    public DateTime LastAdaptation { get; set; } = DateTime.UtcNow;

    public User User { get; set; } = null!;
}
