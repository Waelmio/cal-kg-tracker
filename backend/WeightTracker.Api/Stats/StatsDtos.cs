namespace WeightTracker.Api.Stats;

/// <summary>
/// What a period spared, paid back and owes, in one goal: the current one if the period touches it, otherwise the
/// latest one in the period.
/// </summary>
/// <param name="TotalSpared">Everything eaten under target.</param>
/// <param name="Spare">The part of it not used to pay anything, on <c>SpareDays</c> days.</param>
public record SavingDto(int TotalSpared, int Spare, int SpareDays, int PaidBack, int Owed, int OwedDays, bool CurrentGoal);

/// <summary>Statuses are serialized lowercase: under (green), balanced (yellow), over (red).</summary>
/// <param name="TotalTarget">The targets of the logged days that have one.</param>
/// <param name="Goals">Numbers of the goals the period touches.</param>
public record PeriodDto(
    string From,
    string To,
    int LoggedDays,
    int? AvgCalories,
    int? AvgTarget,
    int Gap,
    int DeficitKcal,
    double DeficitKg,
    double? AvgWeightKg,
    double? WeightChangeKg,
    int WeighIns,
    string? Status,
    bool InGoal,
    int TotalCalories,
    int TotalTarget,
    SavingDto Saving,
    List<int> Goals);

/// <summary>A goal as the calendar draws it, numbered by start date.</summary>
/// <param name="End">Its last day: when it ended, or the day before the next one started. Null while it runs.</param>
public record GoalSpanDto(int Number, string Start, string? End, string? GoalDate, decimal TargetWeightKg, string Kind);

/// <summary>Today as its tile shows it.</summary>
/// <param name="Recommended">Once today is logged, what it would be if it were not.</param>
public record TodayDto(int? Eaten, int Target, int Recommended, int PaidBack, int Owed);

public record NextDayDto(string Date, int PaidBack, int Over);

/// <summary>The current goal's figures.</summary>
public record PayingBackDto(int Owed, int OwedDays, int PaidBack, int Spare, int SpareDays, NextDayDto? Next);

public record StreakRowDto(int Days, int? AvgCalories, int? AvgGap);

public record StreakDto(int Days, int? NextGap, string? BlockedBy, List<StreakRowDto> Rows);

/// <param name="ExpectedKcal">By the end of the week, if the recommendations are followed.</param>
public record WeeklyDeficitDto(int Kcal, double Kg, int? ExpectedKcal, double? ExpectedKg, int LoggedDays);

public record OverallDeficitDto(int Kcal, double Kg, int GapKcal, int LoggedDays, int TotalDays, string Since, bool SinceGoalStart);

public record DeficitsDto(WeeklyDeficitDto Weekly, OverallDeficitDto Overall);

public record WeightDto(
    double? Kg,
    bool IsAverage,
    string? Date,
    double? PaceKgPerWeek,
    int PaceWeighIns,
    double? Bmi,
    double? BmiAtGoal);

/// <param name="Day">Null without a calorie target today, like <c>PayingBack</c>.</param>
public record DashboardStatsDto(
    string Today,
    string? FirstLog,        // the oldest day with anything logged
    int? CalorieTarget,
    int? Tdee,
    TodayDto? Day,
    PayingBackDto? PayingBack,
    PeriodDto Week,
    StreakDto Streak,
    DeficitsDto Deficits,
    WeightDto Weight,
    GoalStatusDto? Goal,
    List<WeightPointDto> WeightSeries,
    TargetComparisonDto TargetComparison);

/// <summary>
/// What the calorie target, the last four full weeks and the goal's schedule each mean against the TDEE in force.
/// A deficit becomes a pace the same way as everywhere else: kcal * 7 / 7700 kg a week.
/// </summary>
public record TargetComparisonDto(
    int? Target, int? Tdee,
    int? TargetDeficit, double? TargetKgPerWeek,
    int? Last4Avg, int? Last4Deficit, double? Last4KgPerWeek,
    int? OnTimeKcal);

/// <summary>A weigh-in with the 7-day average ending that day. Starts at the goal's start date (else 90 days back).</summary>
public record WeightPointDto(string Date, double Kg, double Avg7);

/// <param name="Gap">Calories minus the day's target.</param>
/// <param name="PaidBack">Of what is over target, the part paid back; <c>Owed</c> is the rest.</param>
/// <param name="CurrentGoal">Whether the day is in today's span, so what it owes can still be paid back.</param>
/// <param name="Recommended">Only for days from today nobody logged.</param>
/// <param name="WeightChangeKg">Against the weigh-in before it.</param>
/// <param name="PreviousTarget">Set on the day the calorie target changed.</param>
public record CalendarDayDto(
    string Date,
    int? Calories,
    int? Target,
    string? Status,
    bool InGoal,
    bool LoggedAhead,
    int? Gap,
    int PaidBack,
    int Owed,
    bool CurrentGoal,
    int? Recommended,
    int? PaysBack,
    double? WeightKg,
    double? WeightChangeKg,
    bool IsCheatDay,
    string? Notes,
    int? PreviousTarget);

/// <summary>One day as the log sheet edits it. Everything the sheet shows for a week comes in one response.</summary>
/// <param name="Recommended">From today on: what a day that isn't a cheat day gets (if free, for a day logged ahead).</param>
/// <param name="CalorieTarget">The calorie target in force, whether or not the day is a cheat day.</param>
/// <param name="LastWeightKg">The latest weigh-in before this day, however long ago.</param>
public record LogDayDto(
    string Date,
    int? Calories,
    double? WeightKg,
    string? Notes,
    bool IsCheatDay,
    int Span,
    int? Recommended,
    int? CalorieTarget,
    int? Tdee,
    double? LastWeightKg);

/// <summary>A logged day with a target, as saving days sees it.</summary>
public record LedgerDayDto(string Date, int Calories, int Target, int Span);

/// <param name="Ledger">
/// Every logged day of the spans the week touches, so the sheet can show the effect of a value while it is typed.
/// </param>
public record LogWeekDto(string Monday, List<LogDayDto> Days, List<LedgerDayDto> Ledger);

public record CalendarWeekDto(string Monday, int IsoWeek, int IsoYear, PeriodDto Figures);

public record CalendarMonthDto(string Month, PeriodDto Figures);

/// <param name="TodayDay">Today, also when it is outside the range.</param>
/// <param name="Months">Every month the range touches, with the figures of the whole month.</param>
/// <param name="TodayWeek">The current week, also when it is outside the range.</param>
public record CalendarDto(
    string Today, CalendarDayDto TodayDay, List<CalendarDayDto> Days, List<CalendarWeekDto> Weeks,
    List<CalendarMonthDto> Months, List<GoalSpanDto> Goals, CalendarWeekDto TodayWeek);

/// <param name="FirstDate">The oldest day with anything logged: the summaries go back no further.</param>
/// <param name="LastDate">Today, or the latest day logged ahead: the summaries go no further.</param>
public record MonthSummaryDto(
    string Month,
    PeriodDto Figures,
    int CheatDays,
    double? StartWeightKg,
    double? EndWeightKg,
    List<CalendarWeekDto> Weeks,
    TdeeEstimateDto? Tdee,
    List<CalendarDayDto> Days,
    List<GoalSpanDto> Goals,
    string? FirstDate,
    string LastDate);

public record WeekSummaryDto(
    string Monday,
    int IsoWeek,
    int IsoYear,
    PeriodDto Figures,
    int CheatDays,
    double? StartWeightKg,
    double? EndWeightKg,
    TdeeEstimateDto? Tdee,
    List<CalendarDayDto> Days,
    List<GoalSpanDto> Goals,
    string? FirstDate,
    string LastDate);
