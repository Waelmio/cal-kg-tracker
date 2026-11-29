namespace WeightTracker.Api.Stats;

public enum WeekStatus { Under, Balanced, Over }

public sealed record PeriodStats(
    DateOnly From, DateOnly To,
    int LoggedDays, double? AvgCalories, double? AvgTarget, int Gap, int Deficit,
    double? AvgWeightKg, int WeighIns);

public sealed record RegressionLine(double Slope, double Intercept);

public sealed record TdeeEstimateResult(
    double Tdee, double AvgCalories, double WeightTrendKgPerDay, double Adjustment,
    int WeighIns, int LoggedDays, int SpanDays, DateOnly First, DateOnly Last, int PeriodDays);

public sealed record DietEffectResult(
    double BurnBefore, double LighterKg, double Lighter, double Digest, double Slowed, double BurnNow, double KeepWeight);

/// <summary>
/// Every statistic of the app, as pure functions of <see cref="StatsData"/>.
/// Rounding is for display only; callers round with <see cref="Rnd"/>.
/// </summary>
public sealed class StatsCalculator(StatsData data)
{
    // 7700 kcal per kg is the energy stored in the weight lost. Studies quote 8840-9100 (Hall & Chow 2011,
    // Sanghvi 2015), but that is this value divided by 0.76: it answers "how much must intake change",
    // including the 24% drop in burn when eating less. Our estimate is built from what was eaten and lost,
    // so that drop is already in the data. Using 9100 would return the burn from before the diet.
    //
    // 17 kcal per kg: burn falls as weight falls, so a period average is too high while losing. Hall et al. 2011
    // (Lancet, web appendix eq. 13) publish 22 for the same reason divided by 0.76; 22 * 0.76 = 17.
    public const double KcalPerKg = 7700;
    public const double BurnPerKg = 17;
    public const double DigestShare = 0.10;
    public const double AdaptShare = 0.14;

    public StatsData Data => data;
    public DateOnly Today => data.Today;

    public static int Rnd(double x) => (int)Math.Round(x, MidpointRounding.AwayFromZero);

    // ── Dates ────────────────────────────────────────────────────────────────

    /// <summary>Monday of the ISO week containing the date.</summary>
    public static DateOnly MondayOf(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    public static DateOnly SundayOf(DateOnly d) => MondayOf(d).AddDays(6);

    public static IEnumerable<DateOnly> Range(DateOnly from, DateOnly to)
    {
        for (var d = from; d <= to; d = d.AddDays(1)) yield return d;
    }

    // ── Targets and TDEE in force ────────────────────────────────────────────

    public int? Tdee(DateOnly d)
    {
        int? result = null;
        foreach (var (from, kcal) in data.Tdees)
        {
            if (from > d) break;
            result = kcal;
        }
        return result;
    }

    public int? CalorieTarget(DateOnly d)
    {
        int? result = null;
        foreach (var (from, kcal) in data.Targets)
        {
            if (from > d) break;
            result = kcal;
        }
        return result;
    }

    /// <summary>Cheat day: the TDEE in force that day (the calorie target if there is none). Otherwise the calorie target.</summary>
    public int? Target(DateOnly d)
    {
        var target = CalorieTarget(d);
        if (target is null) return null;   // target turned off or never set
        if (data.Days.TryGetValue(d, out var day) && day.IsCheatDay) return Tdee(d) ?? target;
        return target;
    }

    // ── Logged days ──────────────────────────────────────────────────────────

    public int? Calories(DateOnly d) => data.Days.TryGetValue(d, out var x) ? x.Calories : null;

    /// <summary>
    /// Logged day: calories not null (0 counts), today and days logged ahead included. They count everywhere.
    /// </summary>
    public bool IsLogged(DateOnly d) => Calories(d) is not null;

    private DateOnly? _lastDay;

    /// <summary>The last day the figures cover: the latest logged one, and at least yesterday.</summary>
    public DateOnly LastDay => _lastDay ??= data.Days.Keys.Where(IsLogged).Append(data.Today.AddDays(-1)).Max();

    public List<DateOnly> Logged(DateOnly from, DateOnly to) => Range(from, to).Where(IsLogged).ToList();

    public int Gap(IEnumerable<DateOnly> days)
    {
        var gap = 0;
        foreach (var d in days)
            if (Target(d) is { } t) gap += Calories(d)!.Value - t;
        return gap;
    }

    // ── Week and month figures (3.2) ─────────────────────────────────────────

    public PeriodStats Period(DateOnly from, DateOnly to)
    {
        var logged = Logged(from, to);
        var withTarget = logged.Where(d => Target(d) is not null).ToList();
        var deficit = logged.Where(d => Tdee(d) is not null).Sum(d => Tdee(d)!.Value - Calories(d)!.Value);
        var weights = Range(from, to).Where(d => data.Days.TryGetValue(d, out var x) && x.WeightKg is not null)
            .Select(d => data.Days[d].WeightKg!.Value).ToList();

        return new PeriodStats(
            from, to, logged.Count,
            logged.Count > 0 ? logged.Average(d => (double)Calories(d)!.Value) : null,
            withTarget.Count > 0 ? withTarget.Average(d => (double)Target(d)!.Value) : null,
            Gap(logged), deficit,
            weights.Count > 0 ? weights.Average() : null, weights.Count);
    }

    private readonly Dictionary<DateOnly, PeriodStats> _weeks = [];

    /// <summary>Cached: the same week is asked for several times.</summary>
    public PeriodStats Week(DateOnly monday)
    {
        if (!_weeks.TryGetValue(monday, out var week))
            _weeks[monday] = week = Period(monday, monday.AddDays(6));
        return week;
    }

    // ── Spans: saving never crosses the start of a goal ──────────────────────

    private List<DateOnly>? _bounds;

    /// <summary>
    /// Every goal's start date, plus the day after a goal ended when no goal covers that day. A day belongs to the
    /// span of the latest boundary at or before it.
    /// </summary>
    private List<DateOnly> Boundaries()
    {
        if (_bounds is not null) return _bounds;
        var bounds = data.Goals.Select(g => g.Start).ToHashSet();
        foreach (var g in data.Goals)
        {
            if (g.EndedOn is not { } end) continue;
            var next = end.AddDays(1);
            if (!data.Goals.Any(o => o.Start <= next && (o.EndedOn is null || next <= o.EndedOn))) bounds.Add(next);
        }
        return _bounds = bounds.Order().ToList();
    }

    public int Span(DateOnly d) => Boundaries().Count(b => b <= d);

    // ── Saving days ──────────────────────────────────────────────────────────

    /// <param name="PaidBack">Of the calories over target, the part covered by spare ones.</param>
    /// <param name="Owed">The part still to pay back.</param>
    /// <param name="SpareLeft">Of the calories under target, the part not used to pay anything.</param>
    public sealed record SavedDay(int Span, int Gap, int PaidBack, int Owed, int SpareLeft);

    private Dictionary<DateOnly, SavedDay>? _ledger;

    /// <summary>
    /// Every logged day with a target, logged ahead included, in date order within its span. A day over target takes
    /// what the spare calories can give (oldest first) and owes the rest. A day at or under target first finishes the
    /// day owing that is partly paid back, then pays the newest day owing before it, then the one before; what is left
    /// is spare. So at most one day per span is partly paid back and still owing.
    /// <c>utils/saving.ts</c> mirrors this for the log sheet.
    /// </summary>
    public IReadOnlyDictionary<DateOnly, SavedDay> Ledger()
    {
        if (_ledger is not null) return _ledger;
        var ledger = new Dictionary<DateOnly, SavedDay>();
        var owing = new List<DateOnly>();
        var spare = new Queue<DateOnly>();
        var span = -1;

        foreach (var d in data.Days.Keys.Where(d => IsLogged(d) && Target(d) is not null).Order())
        {
            if (Span(d) != span)
            {
                span = Span(d);
                owing.Clear();
                spare.Clear();
            }

            var gap = Calories(d)!.Value - Target(d)!.Value;
            if (gap > 0)
            {
                var need = gap;
                while (need > 0 && spare.TryPeek(out var source))
                {
                    var take = Math.Min(need, ledger[source].SpareLeft);
                    ledger[source] = ledger[source] with { SpareLeft = ledger[source].SpareLeft - take };
                    need -= take;
                    if (ledger[source].SpareLeft == 0) spare.Dequeue();
                }
                ledger[d] = new SavedDay(span, gap, gap - need, need, 0);
                if (need > 0) owing.Add(d);
            }
            else
            {
                var left = -gap;
                while (left > 0 && owing.Count > 0)
                {
                    var day = NextToPay(owing, ledger);
                    var pay = Math.Min(left, ledger[day].Owed);
                    ledger[day] = ledger[day] with { Owed = ledger[day].Owed - pay, PaidBack = ledger[day].PaidBack + pay };
                    left -= pay;
                    if (ledger[day].Owed == 0) owing.Remove(day);
                }
                ledger[d] = new SavedDay(span, gap, 0, 0, left);
                if (left > 0) spare.Enqueue(d);
            }
        }
        return _ledger = ledger;
    }

    /// <summary>Of days owing, in date order: the partly paid one, otherwise the newest.</summary>
    private static DateOnly NextToPay(List<DateOnly> owing, Dictionary<DateOnly, SavedDay> ledger)
    {
        var started = owing.FindIndex(d => ledger[d].PaidBack > 0);
        return owing[started >= 0 ? started : owing.Count - 1];
    }

    /// <param name="TotalSpared">Everything eaten under target.</param>
    /// <param name="Spare">The part of it still unused, on <c>SpareDays</c> days.</param>
    /// <param name="CurrentGoal">Whether the figures are those of today's span.</param>
    public sealed record SavingFigures(
        int TotalSpared, int Spare, int SpareDays, int PaidBack, int Owed, int OwedDays, bool CurrentGoal);

    private SavingFigures Sum(IEnumerable<SavedDay> days, bool current)
    {
        var list = days.ToList();
        return new SavingFigures(
            list.Sum(x => Math.Max(0, -x.Gap)), list.Sum(x => x.SpareLeft), list.Count(x => x.SpareLeft > 0),
            list.Sum(x => x.PaidBack), list.Sum(x => x.Owed), list.Count(x => x.Owed > 0), current);
    }

    /// <summary>
    /// A period's figures count one goal: the current one if the period touches it, otherwise the latest one in the period.
    /// </summary>
    public SavingFigures Saving(DateOnly from, DateOnly to)
    {
        var current = Span(data.Today);
        var days = Range(from, to).ToList();
        var span = days.Any(d => Span(d) == current) ? current : Span(to);
        var ledger = Ledger();
        return Sum(days.Where(d => ledger.TryGetValue(d, out var x) && x.Span == span).Select(d => ledger[d]), span == current);
    }

    /// <summary>Everything in today's span.</summary>
    public SavingFigures CurrentSaving()
    {
        var current = Span(data.Today);
        return Sum(Ledger().Values.Where(x => x.Span == current), true);
    }

    /// <summary>
    /// The day the next entry under target would pay, among those owing before the first day from today nobody logged:
    /// the partly paid one, otherwise the newest. When every day owing comes after it (logged ahead), the same of those.
    /// </summary>
    public DateOnly? NextDayToSave()
    {
        var current = Span(data.Today);
        var owing = Ledger().Where(p => p.Value.Span == current && p.Value.Owed > 0).Select(p => p.Key).Order().ToList();
        if (owing.Count == 0) return null;
        var free = data.Today;
        while (Calories(free) is not null) free = free.AddDays(1);
        var before = owing.Where(d => d < free).ToList();
        return NextToPay(before.Count > 0 ? before : owing, _ledger!);
    }

    // ── Status colors ────────────────────────────────────────────────────────

    private bool HasFigures(PeriodStats p) => p.LoggedDays > 0 && p.AvgTarget is not null;

    /// <summary>Green at or under target, yellow when everything over it is paid back, red while some is owed.</summary>
    public WeekStatus? DayStatus(DateOnly d)
    {
        if (!Ledger().TryGetValue(d, out var x)) return null;
        return x.Gap <= 0 ? WeekStatus.Under : x.Owed == 0 ? WeekStatus.Balanced : WeekStatus.Over;
    }

    /// <summary>
    /// Weeks and months: green at or under target on average, yellow when every day over it is paid back, red otherwise.
    /// </summary>
    public WeekStatus? PeriodStatus(DateOnly from, DateOnly to)
    {
        var p = Period(from, to);
        if (!HasFigures(p)) return null;
        if (p.Gap <= 0) return WeekStatus.Under;
        return Range(from, to).Any(d => DayStatus(d) == WeekStatus.Over) ? WeekStatus.Over : WeekStatus.Balanced;
    }

    /// <summary>Inside the current goal (start to target date, or end date if it ended). No goal: always inside.</summary>
    public bool InGoal(DateOnly d) =>
        data.Goal is not { } g || (d >= g.Start && (g.End is null || d <= g.End));

    /// <summary>A week or month is inside the goal if more than half its days are.</summary>
    public bool InGoal(DateOnly from, DateOnly to)
    {
        if (data.Goal is null) return true;
        var days = Range(from, to).ToList();
        return days.Count(InGoal) * 2 > days.Count;
    }

    // ── Recommendations ──────────────────────────────────────────────────────

    /// <summary>What is owed is cut from the coming days a seventh at a time...</summary>
    public const int Horizon = 7;
    /// <summary>...and by at least this much a day until it is paid, so the tail ends.</summary>
    public const int MinCut = 50;
    /// <summary>Recommendations are not worked out further ahead than this.</summary>
    private const int MaxDaysAhead = 800;

    /// <param name="PaysBack">How far under the day's target the recommendation is.</param>
    public sealed record Recommendation(int Kcal, int PaysBack);

    private readonly Dictionary<DateOnly, Recommendation> _recommendations = [];
    private readonly Dictionary<int, double> _stillOwed = [];
    private DateOnly? _nextToRecommend;

    /// <summary>
    /// A day from today nobody logged: the target minus a share of what is owed, never above the target and never below
    /// the minimum. Each day assumes the ones before it were followed. Cheat days keep their target. Null for a past
    /// day, a logged one or a day without a target. Recommended days count in no statistic.
    /// </summary>
    public Recommendation? Recommend(DateOnly day)
    {
        if (day < data.Today || day.DayNumber - data.Today.DayNumber > MaxDaysAhead) return null;
        for (var d = _nextToRecommend ?? data.Today; d <= day; d = d.AddDays(1))
        {
            _nextToRecommend = d.AddDays(1);
            if (Calories(d) is not null || Target(d) is not { } target) continue;

            var span = Span(d);
            if (!_stillOwed.TryGetValue(span, out var owed))
                owed = Ledger().Values.Where(x => x.Span == span).Sum(x => x.Owed);

            double kcal = target;
            var cheat = data.Days.TryGetValue(d, out var row) && row.IsCheatDay;
            if (!cheat && data.MinimumKcal < target && owed > 0)
                kcal = Math.Min(target, Math.Max(data.MinimumKcal, target - Math.Max(owed / Horizon, Math.Min(owed, MinCut))));

            _stillOwed[span] = owed - (target - kcal);
            _recommendations[d] = new Recommendation(Rnd(kcal), Rnd(target - kcal));
        }
        return _recommendations.GetValueOrDefault(day);
    }

    /// <summary>For a day from today that is logged: what would be recommended if it were not.</summary>
    /// <param name="asPlainDay">Leaves the cheat day mark out, for the log sheet's switch.</param>
    public Recommendation? RecommendIfFree(DateOnly d, bool asPlainDay = false)
    {
        if (d < data.Today) return null;
        var cheat = data.Days.TryGetValue(d, out var row) && row.IsCheatDay;
        if (Calories(d) is null && !(asPlainDay && cheat)) return Recommend(d);
        var days = new Dictionary<DateOnly, DayData>(data.Days)
        {
            [d] = row! with { Calories = null, IsCheatDay = cheat && !asPlainDay },
        };
        return new StatsCalculator(data.WithDays(days)).Recommend(d);
    }

    /// <summary>
    /// The week's deficit if the recommendations are followed: logged days, logged ahead included, plus the days from
    /// today nobody logged. A past day nobody logged is left out. Null when a counted day has no TDEE.
    /// </summary>
    public int? ExpectedDeficit(DateOnly monday)
    {
        var total = 0;
        var counted = 0;
        foreach (var d in Range(monday, monday.AddDays(6)))
        {
            if ((Calories(d) ?? Recommend(d)?.Kcal) is not { } kcal) continue;
            if (Tdee(d) is not { } tdee) return null;
            total += tdee - kcal;
            counted++;
        }
        return counted > 0 ? total : null;
    }

    // ── Streak ───────────────────────────────────────────────────────────────

    /// <param name="BlockedBy">With no streak: the latest logged day, which is the one in the way.</param>
    public sealed record StreakResult(int Days, int? NextGap, DateOnly? BlockedBy);

    /// <summary>
    /// Longest k such that the last k logged days have a total gap at or below zero, logged ahead included.
    /// </summary>
    public StreakResult Streak()
    {
        var days = data.Days.Keys.Where(d => IsLogged(d) && Target(d) is not null).OrderByDescending(d => d).ToList();
        int best = 0, cum = 0;
        var running = new List<int>();
        for (var k = 1; k <= days.Count; k++)
        {
            cum += Calories(days[k - 1])!.Value - Target(days[k - 1])!.Value;
            running.Add(cum);
            if (cum <= 0) best = k;
        }
        return new StreakResult(best, best < running.Count ? running[best] : null,
            best == 0 && days.Count > 0 ? days[0] : null);
    }

    // ── Weight (3.7) ─────────────────────────────────────────────────────────

    private List<(DateOnly Date, double Kg)> WeighIns(DateOnly from, DateOnly to) =>
        Range(from, to)
            .Where(d => data.Days.TryGetValue(d, out var x) && x.WeightKg is not null)
            .Select(d => (d, data.Days[d].WeightKg!.Value)).ToList();

    /// <summary>Mean of the weigh-ins of the 7 days ending at the date. Null if there are none.</summary>
    public double? Average7(DateOnly d)
    {
        var w = WeighIns(d.AddDays(-6), d);
        return w.Count > 0 ? w.Average(x => x.Kg) : null;
    }

    public sealed record DisplayedWeight(double Kg, bool IsAverage, DateOnly? Date);

    /// <summary>Average of the last 7 days; if none, the last weigh-in with its date.</summary>
    public DisplayedWeight? Weight()
    {
        if (Average7(Today) is { } avg) return new DisplayedWeight(avg, true, null);
        var last = data.Days.Values.Where(x => x.WeightKg is not null && x.Date <= Today).OrderByDescending(x => x.Date).FirstOrDefault();
        return last is null ? null : new DisplayedWeight(last.WeightKg!.Value, false, last.Date);
    }

    public static RegressionLine? LeastSquares(IReadOnlyList<(double X, double Y)> points)
    {
        if (points.Count < 2) return null;
        var mx = points.Average(p => p.X);
        var my = points.Average(p => p.Y);
        var den = points.Sum(p => (p.X - mx) * (p.X - mx));
        if (den == 0) return null;
        var slope = points.Sum(p => (p.X - mx) * (p.Y - my)) / den;
        return new RegressionLine(slope, my - slope * mx);
    }

    /// <summary>The 7-day average at a date, or at the last weigh-in before it when that week has none.</summary>
    public double? LatestAverage7(DateOnly d)
    {
        if (Average7(d) is { } avg) return avg;
        var last = data.Days.Values.Where(x => x.WeightKg is not null && x.Date <= d).Select(x => (DateOnly?)x.Date).Max();
        return last is { } date ? Average7(date) : null;
    }

    private static List<(double X, double Y)> Points(IEnumerable<(DateOnly Date, double Kg)> w) =>
        w.Select(p => ((double)p.Date.DayNumber, p.Kg)).ToList();

    public sealed record PaceResult(double? KgPerDay, int WeighIns);

    /// <summary>Least-squares slope of the last 28 days. Needs 3 weigh-ins spanning 7 days.</summary>
    public PaceResult Pace()
    {
        var w = WeighIns(Today.AddDays(-27), Today);
        if (w.Count < 3 || w[^1].Date.DayNumber - w[0].Date.DayNumber < 7) return new PaceResult(null, w.Count);
        return new PaceResult(LeastSquares(Points(w))?.Slope, w.Count);
    }

    // ── TDEE estimate (3.9) and diet effect (3.10) ───────────────────────────

    /// <summary>The estimate used for suggestions, the month summary and maintaining.</summary>
    public const int DefaultTdeeDays = 90;
    public const int MinWeighIns = 6, MinSpanDays = 21;
    public const double MinLoggedShare = 0.7;

    public sealed record TdeeAttempt(TdeeEstimateResult? Estimate, string? Missing, int WeighIns, int SpanDays, int LoggedDays);

    public TdeeAttempt TdeeEstimate(int days, DateOnly? endDate = null)
    {
        var end = endDate ?? Today;
        var w = WeighIns(end.AddDays(-days), end);
        var span = w.Count > 0 ? w[^1].Date.DayNumber - w[0].Date.DayNumber : 0;

        if (w.Count < MinWeighIns || span < MinSpanDays)
            return new TdeeAttempt(null,
                $"Needs at least {MinWeighIns} weigh-ins spanning {MinSpanDays} days. You have {w.Count} spanning {span}.",
                w.Count, span, 0);

        var first = w[0].Date;
        var last = w[^1].Date;
        var logged = Logged(first, last.AddDays(-1));
        if (logged.Count < MinLoggedShare * span)
            return new TdeeAttempt(null,
                $"Needs calories logged on at least 70% of the {span} days between your first and last weigh-in. You have {logged.Count}.",
                w.Count, span, logged.Count);

        var line = LeastSquares(Points(w))!;
        var avg = logged.Average(d => (double)Calories(d)!.Value);
        var fitEnd = line.Slope * end.DayNumber + line.Intercept;
        var fitMid = line.Slope * (first.DayNumber + last.DayNumber) / 2.0 + line.Intercept;
        var adjust = BurnPerKg * (fitEnd - fitMid);
        var tdee = avg - line.Slope * KcalPerKg + adjust;

        return new TdeeAttempt(
            new TdeeEstimateResult(tdee, avg, line.Slope, adjust, w.Count, logged.Count, span, first, last, days),
            null, w.Count, span, logged.Count);
    }

    /// <summary>What the diet changed. Null when D is below 100 (nothing meaningful to show).</summary>
    public DietEffectResult? DietEffect(TdeeEstimateResult estimate, double startingWeightKg)
    {
        if (Weight()?.Kg is not { } now) return null;
        var lost = startingWeightKg - now;
        var d = estimate.Tdee - estimate.AvgCalories;
        if (d < 100) return null;

        var cut = (d + BurnPerKg * lost) / (1 - DigestShare - AdaptShare);
        return new DietEffectResult(
            estimate.AvgCalories + cut, lost, BurnPerKg * lost, DigestShare * cut, AdaptShare * cut,
            estimate.Tdee, estimate.AvgCalories + d / (1 - DigestShare - AdaptShare));
    }
}
