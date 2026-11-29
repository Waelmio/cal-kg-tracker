namespace WeightTracker.Api.Models;

public class UserSettings
{
    public int Id { get; set; } = 1;
    public int? HeightCm { get; set; }
    public string PreferredUnit { get; set; } = "kg";

    public const int DefaultMinimumKcal = 1500;

    /// <summary>Recommended calories never go below this.</summary>
    public int MinimumKcal { get; set; } = DefaultMinimumKcal;
}
