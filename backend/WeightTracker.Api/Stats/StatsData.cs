namespace WeightTracker.Api.Stats;

public sealed record DayData(DateOnly Date, double? WeightKg, int? Calories, DateOnly? CaloriesSetOn, bool IsCheatDay, string? Notes = null);

/// <summary>The goal's span on the calendar, used only for the "lighter shade" outside the goal.</summary>
public sealed record GoalSpan(DateOnly Start, DateOnly? End);

/// <summary>A weight goal's dates: saving days never crosses the start of one.</summary>
public sealed record GoalDates(DateOnly Start, DateOnly? EndedOn);

/// <summary>Everything the calculations need, in memory. The calculator never touches the database.</summary>
public sealed class StatsData
{
    public required DateOnly Today { get; init; }

    /// <summary>Recommendations never go below this (unless the target itself does).</summary>
    public int MinimumKcal { get; init; } = Models.UserSettings.DefaultMinimumKcal;

    public required IReadOnlyDictionary<DateOnly, DayData> Days { get; init; }

    /// <summary>Calorie targets by the day they take effect, ascending. A null value turns the target off.</summary>
    public IReadOnlyList<(DateOnly From, int? Kcal)> Targets { get; init; } = [];

    /// <summary>TDEE values by the day they take effect, ascending.</summary>
    public IReadOnlyList<(DateOnly From, int Kcal)> Tdees { get; init; } = [];

    /// <summary>The current goal.</summary>
    public GoalSpan? Goal { get; init; }

    /// <summary>All goals.</summary>
    public IReadOnlyList<GoalDates> Goals { get; init; } = [];

    public StatsData WithDays(IReadOnlyDictionary<DateOnly, DayData> days) => new()
    {
        Today = Today, MinimumKcal = MinimumKcal, Days = days, Targets = Targets, Tdees = Tdees, Goal = Goal, Goals = Goals,
    };
}
