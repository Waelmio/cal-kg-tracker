using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WeightTracker.Api.Data;
using WeightTracker.Api.Models;
using static WeightTracker.Api.Stats.StatsCalculator;

namespace WeightTracker.Api.Stats;

public interface IStatsService
{
    Task<DashboardStatsDto> DashboardAsync(DateOnly today);
    Task<CalendarDto> CalendarAsync(DateOnly from, DateOnly to, DateOnly today);
    Task<List<PeriodDto>> PeriodsAsync(string unit, int count, DateOnly today);
    Task<MonthSummaryDto> MonthAsync(DateOnly firstOfMonth, DateOnly today);
    Task<TdeeStatsDto> TdeeAsync(int days, DateOnly today);
    Task<GoalStatusDto?> GoalStatusAsync(DateOnly today);
    Task<List<WeightPointDto>> WeightsAsync(DateOnly from, DateOnly today);
    Task<WeekSummaryDto> WeekAsync(DateOnly monday, DateOnly today);
    Task<LogWeekDto> LogWeekAsync(DateOnly date, DateOnly today);
}

public class StatsService(AppDbContext db) : IStatsService
{
    private sealed record Loaded(StatsCalculator Calc, UserSettings Settings, List<Goal> Goals);

    private async Task<Loaded> LoadAsync(DateOnly today)
    {
        var logs = await db.DailyLogs.AsNoTracking().ToListAsync();
        var targets = await db.CalorieGoals.AsNoTracking().OrderBy(g => g.EffectiveFrom).ThenBy(g => g.CreatedAt).ToListAsync();
        var tdees = await db.TdeeEntries.AsNoTracking().OrderBy(t => t.EffectiveFrom).ThenBy(t => t.Id).ToListAsync();
        var goals = await db.Goals.AsNoTracking().OrderByDescending(g => g.CreatedAt).ToListAsync();
        var settings = await db.UserSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Id == 1) ?? new UserSettings();

        var latest = goals.FirstOrDefault();
        var data = new StatsData
        {
            Today = today,
            MinimumKcal = settings.MinimumKcal,
            Days = logs.ToDictionary(l => l.Date, l => new DayData(
                l.Date, l.WeightKg is null ? null : (double)l.WeightKg, l.CaloriesKcal, l.CaloriesSetOn, l.IsCheatDay, l.Notes)),
            Targets = targets.Select(t => (t.EffectiveFrom, t.TargetCalories)).ToList(),
            Tdees = tdees.Select(t => (t.EffectiveFrom, t.Kcal)).ToList(),
            Goal = latest is null ? null : new GoalSpan(latest.StartDate, latest.EndedOn ?? latest.TargetDate),
            Goals = goals.Select(g => new GoalDates(g.StartDate, g.EndedOn)).ToList(),
        };
        return new Loaded(new StatsCalculator(data), settings, goals);
    }

    // ── Dashboard ────────────────────────────────────────────────────────────

    public async Task<DashboardStatsDto> DashboardAsync(DateOnly today)
    {
        var (c, settings, goals) = await LoadAsync(today);
        var monday = MondayOf(today);
        var activeGoal = goals.FirstOrDefault(g => g.EndedOn is null);

        var wk = c.Week(monday);
        var numbered = NumberedGoals(goals);
        var week = ToDto(c, numbered, wk, PreviousWeekWeight(c, monday));
        var goalStatus = GoalFor(goals, c);

        // Today and what is owed
        TodayDto? day = null;
        PayingBackDto? payingBack = null;
        if (c.Target(today) is { } target)
        {
            c.Ledger().TryGetValue(today, out var saved);
            day = new TodayDto(c.Calories(today), target, c.RecommendIfFree(today)!.Kcal, saved?.PaidBack ?? 0, saved?.Owed ?? 0);

            var all = c.CurrentSaving();
            var next = c.NextDayToSave() is { } n ? new NextDayDto(Fmt(n), c.Ledger()[n].PaidBack, c.Ledger()[n].Gap) : null;
            payingBack = new PayingBackDto(all.Owed, all.OwedDays, all.PaidBack, all.Spare, all.SpareDays, next);
        }

        // Streak
        var streak = c.Streak();
        var rows = new[] { 7, 14, 21 }.Select(n =>
        {
            var days = c.Logged(c.LastDay.AddDays(1 - n), c.LastDay);
            return days.Count == 0
                ? new StreakRowDto(n, null, null)
                : new StreakRowDto(n, Rnd(days.Average(d => (double)c.Calories(d)!.Value)), Rnd((double)c.Gap(days) / days.Count));
        }).ToList();

        // Deficits
        var expectedDeficit = c.Target(today) is null ? null : c.ExpectedDeficit(monday);
        var weekly = new WeeklyDeficitDto(wk.Deficit, wk.Deficit / KcalPerKg, expectedDeficit,
            expectedDeficit is null ? null : expectedDeficit / KcalPerKg, wk.LoggedDays);
        OverallDeficitDto overall;
        // Once the goal's date has passed the app is tracking-only until the user chooses what is next.
        if (activeGoal is not null && activeGoal.StartDate <= c.LastDay && goalStatus?.State != "datePassed")
        {
            var p = c.Period(activeGoal.StartDate, c.LastDay);
            overall = new OverallDeficitDto(p.Deficit, p.Deficit / KcalPerKg, p.Gap, p.LoggedDays, c.LastDay.DayNumber - activeGoal.StartDate.DayNumber + 1, Fmt(activeGoal.StartDate), true);
        }
        else
        {
            var from = monday.AddDays(-28);
            var p = c.Period(from, monday.AddDays(-1));
            overall = new OverallDeficitDto(p.Deficit, p.Deficit / KcalPerKg, p.Gap, p.LoggedDays, 28, Fmt(from), false);
        }

        // Weight
        var weight = c.Weight();
        var pace = c.Pace();
        double? bmi = weight is not null && settings.HeightCm is > 0
            ? Math.Round(weight.Kg / Math.Pow(settings.HeightCm.Value / 100.0, 2), 1) : null;
        var weightDto = new WeightDto(weight?.Kg, weight?.IsAverage ?? false, weight?.Date is { } wd ? Fmt(wd) : null,
            pace.KgPerDay is { } kd ? kd * 7 : null, pace.WeighIns, bmi,
            activeGoal is not null && settings.HeightCm is > 0
                ? Math.Round((double)activeGoal.TargetWeightKg / Math.Pow(settings.HeightCm.Value / 100.0, 2), 1) : null);

        return new DashboardStatsDto(
            Fmt(today), FirstDate(c), c.CalorieTarget(today), c.Tdee(today), day, payingBack, week,
            new StreakDto(streak.Days, streak.NextGap, streak.BlockedBy is { } blocked ? Fmt(blocked) : null, rows),
            new DeficitsDto(weekly, overall), weightDto,
            goalStatus,
            WeightSeries(c, activeGoal?.StartDate ?? today.AddDays(-90)),
            Comparison(c, goalStatus));
    }

    private static TargetComparisonDto Comparison(StatsCalculator c, GoalStatusDto? goal)
    {
        var today = c.Today;
        var tdee = c.Tdee(today);
        var target = c.CalorieTarget(today);
        static double Pace(int deficit) => deficit * 7 / KcalPerKg;

        int? tDef = tdee is { } t && target is { } k ? t - k : null;
        var monday = MondayOf(today);
        var last4 = c.Period(monday.AddDays(-28), monday.AddDays(-1));
        int? avg = last4.AvgCalories is { } a ? Rnd(a) : null;
        int? l4Def = tdee is { } t2 && avg is { } a2 ? t2 - a2 : null;

        // Intake that reaches the goal on time: the TDEE minus the deficit the needed weekly loss takes
        // (plus the surplus, when the goal is to gain).
        int? onTime = tdee is { } t3 && goal is { State: "active", Kind: "Reach", NeededKgPerWeek: { } need }
            ? Rnd(t3 - (goal.Losing ? need : -need) * KcalPerKg / 7) : null;

        return new TargetComparisonDto(target, tdee, tDef, tDef is { } d1 ? Pace(d1) : null,
            avg, l4Def, l4Def is { } d2 ? Pace(d2) : null, onTime);
    }

    public async Task<List<WeightPointDto>> WeightsAsync(DateOnly from, DateOnly today)
    {
        var (c, _, _) = await LoadAsync(today);
        return WeightSeries(c, from);
    }

    private static List<WeightPointDto> WeightSeries(StatsCalculator c, DateOnly from) =>
        Range(from, c.Today)
            .Where(d => c.Data.Days.TryGetValue(d, out var x) && x.WeightKg is not null)
            .Select(d => new WeightPointDto(Fmt(d), c.Data.Days[d].WeightKg!.Value, c.Average7(d)!.Value))
            .ToList();

    public async Task<GoalStatusDto?> GoalStatusAsync(DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        return GoalFor(goals, c);
    }

    private static GoalStatusDto? GoalFor(List<Goal> goals, StatsCalculator c)
    {
        var active = goals.FirstOrDefault(g => g.EndedOn is null);
        return active is null ? null : GoalStatusCalculator.Compute(active, c);
    }

    // ── Calendar ─────────────────────────────────────────────────────────────

    public async Task<CalendarDto> CalendarAsync(DateOnly from, DateOnly to, DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        var numbered = NumberedGoals(goals);

        var weeks = new List<CalendarWeekDto>();
        for (var m = MondayOf(from); m <= to; m = m.AddDays(7)) weeks.Add(WeekDto(c, numbered, m));

        var months = new List<CalendarMonthDto>();
        for (var m = new DateOnly(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1))
            months.Add(new CalendarMonthDto(m.ToString("yyyy-MM", CultureInfo.InvariantCulture), MonthDto(c, numbered, m)));

        return new CalendarDto(Fmt(today), DayDto(c, today), Range(from, to).Select(d => DayDto(c, d)).ToList(), weeks, months, numbered,
            WeekDto(c, numbered, MondayOf(today)));
    }

    private static CalendarDayDto DayDto(StatsCalculator c, DateOnly d)
    {
        c.Data.Days.TryGetValue(d, out var day);
        c.Ledger().TryGetValue(d, out var saved);
        var target = c.Target(d);
        var recommended = c.Recommend(d);
        double? change = day?.WeightKg is { } kg
            && c.Data.Days.Values.Where(x => x.WeightKg is not null && x.Date < d).MaxBy(x => x.Date) is { } before
            ? kg - before.WeightKg!.Value : null;
        var previous = c.CalorieTarget(d.AddDays(-1));
        return new CalendarDayDto(
            Fmt(d), day?.Calories, target, Status(c.DayStatus(d)), c.InGoal(d),
            d > c.Today && day?.Calories is not null, saved?.Gap, saved?.PaidBack ?? 0, saved?.Owed ?? 0,
            c.Span(d) == c.Span(c.Today), recommended?.Kcal, recommended?.PaysBack, day?.WeightKg, change,
            day?.IsCheatDay ?? false, day?.Notes,
            previous is not null && c.CalorieTarget(d) is { } now && now != previous ? previous : null);
    }

    /// <summary>
    /// Goals by start date. One ends when it was ended, at the latest the day before the next one starts; a goal
    /// replaced the day it started has no days and is left out.
    /// </summary>
    private static List<GoalSpanDto> NumberedGoals(List<Goal> goals)
    {
        var ordered = goals.OrderBy(g => g.StartDate).ThenBy(g => g.CreatedAt).ToList();
        return ordered.Select((g, i) =>
            {
                var end = g.EndedOn;
                if (i + 1 < ordered.Count && (end is null || end >= ordered[i + 1].StartDate)) end = ordered[i + 1].StartDate.AddDays(-1);
                return (Goal: g, End: end);
            })
            .Where(x => x.End is null || x.End >= x.Goal.StartDate)
            .Select((x, i) => new GoalSpanDto(
                i + 1, Fmt(x.Goal.StartDate), x.End is { } end ? Fmt(end) : null,
                x.Goal.TargetDate is { } date ? Fmt(date) : null, x.Goal.TargetWeightKg, x.Goal.Kind.ToString()))
            .ToList();
    }

    // ── Log sheet ────────────────────────────────────────────────────────────

    /// <summary>The week around a date, with everything the log sheet shows and edits.</summary>
    public async Task<LogWeekDto> LogWeekAsync(DateOnly date, DateOnly today)
    {
        var (c, _, _) = await LoadAsync(today);
        var monday = MondayOf(date);
        var weighIns = c.Data.Days.Values.Where(x => x.WeightKg is not null).OrderByDescending(x => x.Date).ToList();

        var days = Range(monday, monday.AddDays(6)).Select(d =>
        {
            c.Data.Days.TryGetValue(d, out var day);
            return new LogDayDto(
                Fmt(d), day?.Calories, day?.WeightKg, day?.Notes, day?.IsCheatDay ?? false, c.Span(d),
                c.RecommendIfFree(d, asPlainDay: true)?.Kcal, c.CalorieTarget(d), c.Tdee(d),
                weighIns.FirstOrDefault(x => x.Date < d)?.WeightKg);
        }).ToList();

        var spans = days.Select(d => d.Span).ToHashSet();
        var ledger = c.Ledger().Where(p => spans.Contains(p.Value.Span)).OrderBy(p => p.Key)
            .Select(p => new LedgerDayDto(Fmt(p.Key), c.Calories(p.Key)!.Value, c.Target(p.Key)!.Value, p.Value.Span)).ToList();

        return new LogWeekDto(Fmt(monday), days, ledger);
    }

    // ── Average calories chart ───────────────────────────────────────────────

    public async Task<List<PeriodDto>> PeriodsAsync(string unit, int count, DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        var numbered = NumberedGoals(goals);
        count = Math.Clamp(count, 1, 60);
        var result = new List<PeriodDto>();

        if (unit == "month")
        {
            var current = new DateOnly(today.Year, today.Month, 1);
            for (var i = count - 1; i >= 0; i--)
                result.Add(MonthDto(c, numbered, current.AddMonths(-i)));
        }
        else
        {
            var monday = MondayOf(today);
            for (var i = count - 1; i >= 0; i--)
                result.Add(WeekDto(c, numbered, monday.AddDays(-7 * i)).Figures);
        }
        return result;
    }

    // ── Week and month summaries ─────────────────────────────────────────────

    public async Task<MonthSummaryDto> MonthAsync(DateOnly firstOfMonth, DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        var numbered = NumberedGoals(goals);
        var last = firstOfMonth.AddMonths(1).AddDays(-1);

        var weeks = new List<CalendarWeekDto>();
        for (var m = MondayOf(firstOfMonth); m <= last; m = m.AddDays(7)) weeks.Add(WeekDto(c, numbered, m));

        var (cheatDays, startKg, endKg, tdee) = SummaryFigures(c, firstOfMonth, last);
        return new MonthSummaryDto(
            firstOfMonth.ToString("yyyy-MM", CultureInfo.InvariantCulture), MonthDto(c, numbered, firstOfMonth),
            cheatDays, startKg, endKg, weeks, tdee, Range(firstOfMonth, last).Select(d => DayDto(c, d)).ToList(),
            numbered, FirstDate(c), LastDate(c));
    }

    public async Task<WeekSummaryDto> WeekAsync(DateOnly monday, DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        var numbered = NumberedGoals(goals);
        monday = MondayOf(monday);
        var last = monday.AddDays(6);
        var week = WeekDto(c, numbered, monday);

        var (cheatDays, startKg, endKg, tdee) = SummaryFigures(c, monday, last);
        return new WeekSummaryDto(
            week.Monday, week.IsoWeek, week.IsoYear, week.Figures, cheatDays, startKg, endKg, tdee,
            Range(monday, last).Select(d => DayDto(c, d)).ToList(), numbered, FirstDate(c), LastDate(c));
    }

    private static (int CheatDays, double? StartKg, double? EndKg, TdeeEstimateDto? Tdee) SummaryFigures(
        StatsCalculator c, DateOnly from, DateOnly to)
    {
        var inRange = Range(from, to).Where(c.Data.Days.ContainsKey).Select(d => c.Data.Days[d]).ToList();
        var weighed = inRange.Where(d => d.WeightKg is not null).OrderBy(d => d.Date).ToList();

        // The default period ending with this one (or today, for the running one)
        var end = to < c.Today ? to : c.Today;
        var est = c.TdeeEstimate(DefaultTdeeDays, end).Estimate;

        return (inRange.Count(d => d.IsCheatDay && c.IsLogged(d.Date)),
            weighed.FirstOrDefault()?.WeightKg, weighed.LastOrDefault()?.WeightKg, est is null ? null : ToDto(est));
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string Fmt(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string? Status(WeekStatus? s) => s?.ToString().ToLowerInvariant();

    private static string? FirstDate(StatsCalculator c) => c.Data.Days.Count > 0 ? Fmt(c.Data.Days.Keys.Min()) : null;

    private static string LastDate(StatsCalculator c) => Fmt(c.LastDay > c.Today ? c.LastDay : c.Today);

    private static double? PreviousWeekWeight(StatsCalculator c, DateOnly monday) => c.Week(monday.AddDays(-7)).AvgWeightKg;

    private static PeriodDto ToDto(StatsCalculator c, List<GoalSpanDto> goals, PeriodStats p, double? previousWeight)
    {
        var logged = c.Logged(p.From, p.To).Where(d => c.Target(d) is not null).ToList();
        var s = c.Saving(p.From, p.To);
        string from = Fmt(p.From), to = Fmt(p.To);
        return new(from, to, p.LoggedDays,
            p.AvgCalories is null ? null : Rnd(p.AvgCalories.Value),
            p.AvgTarget is null ? null : Rnd(p.AvgTarget.Value),
            p.Gap, p.Deficit, p.Deficit / KcalPerKg, p.AvgWeightKg,
            p.AvgWeightKg is { } a && previousWeight is { } b ? a - b : null,
            p.WeighIns, Status(c.PeriodStatus(p.From, p.To)), c.InGoal(p.From, p.To),
            c.Logged(p.From, p.To).Sum(d => c.Calories(d)!.Value), logged.Sum(d => c.Target(d)!.Value),
            new SavingDto(s.TotalSpared, s.Spare, s.SpareDays, s.PaidBack, s.Owed, s.OwedDays, s.CurrentGoal),
            // ISO dates compare as text.
            goals.Where(g => string.CompareOrdinal(g.Start, to) <= 0 && (g.End is null || string.CompareOrdinal(g.End, from) >= 0))
                .Select(g => g.Number).ToList());
    }

    private static CalendarWeekDto WeekDto(StatsCalculator c, List<GoalSpanDto> goals, DateOnly monday) =>
        new(Fmt(monday), ISOWeek.GetWeekOfYear(monday.ToDateTime(TimeOnly.MinValue)),
            ISOWeek.GetYear(monday.ToDateTime(TimeOnly.MinValue)),
            ToDto(c, goals, c.Week(monday), PreviousWeekWeight(c, monday)));

    private static PeriodDto MonthDto(StatsCalculator c, List<GoalSpanDto> goals, DateOnly first)
    {
        var last = first.AddMonths(1).AddDays(-1);
        var prev = c.Period(first.AddMonths(-1), first.AddDays(-1));
        return ToDto(c, goals, c.Period(first, last), prev.AvgWeightKg);
    }

    internal static TdeeEstimateDto ToDto(TdeeEstimateResult e) =>
        new(Rnd(e.Tdee), Rnd(e.AvgCalories), Math.Round(e.WeightTrendKgPerDay * 1000, 1), Rnd(e.Adjustment),
            e.WeighIns, e.LoggedDays, e.SpanDays, Fmt(e.First), Fmt(e.Last), e.PeriodDays);

    // ── TDEE (phase 3) ───────────────────────────────────────────────────────

    public async Task<TdeeStatsDto> TdeeAsync(int days, DateOnly today)
    {
        var (c, _, goals) = await LoadAsync(today);
        var attempt = c.TdeeEstimate(days);
        var current = c.Tdee(today);

        TdeeEstimateDto? dto = attempt.Estimate is null ? null : ToDto(attempt.Estimate);
        var suggest = days == DefaultTdeeDays && attempt.Estimate is { } e90 && (current is null || Math.Abs(Rnd(e90.Tdee) - current.Value) > 100);
        var note = days == 30 && dto is not null ? "Quick estimate. Can be off by 300 kcal or more." : null;

        DietEffectDto? diet = null;
        var goal = goals.FirstOrDefault(g => g.EndedOn is null && g.Kind == GoalKind.Reach);
        if (attempt.Estimate is { } est && goal?.StartingWeightKg is { } startKg && (double)goal.TargetWeightKg < (double)startKg
            && c.DietEffect(est, (double)startKg) is { } d)
        {
            diet = new DietEffectDto(d.LighterKg, [
                new("before", "Burn before the diet", Rnd(d.BurnBefore)),
                new("lighter", $"{Math.Abs(d.LighterKg).ToString("0.0", CultureInfo.InvariantCulture)} kg {(d.LighterKg >= 0 ? "lighter" : "heavier")}", -Rnd(d.Lighter)),
                new("digest", "Less food to digest", -Rnd(d.Digest)),
                new("slowed", "Metabolism slowed", -Rnd(d.Slowed)),
                new("now", "What you burn now (TDEE)", Rnd(d.BurnNow)),
                new("keep", "Calories to keep your current weight", Rnd(d.KeepWeight)),
            ], "Typical values from Hall et al. 2011, not measured on you.");
        }

        return new TdeeStatsDto(days, dto, attempt.Missing, attempt.WeighIns, attempt.SpanDays, attempt.LoggedDays,
            current, suggest, note, diet);
    }
}
