using WeightTracker.Api.Stats;
using static WeightTracker.Api.Stats.StatsCalculator;

namespace WeightTracker.UTest;

/// <summary>
/// Figures of the fixture. Those of saving days and recommendations come from
/// <c>worktree/redesign2/reference.py</c> (horizon 7, minimum 1500).
/// </summary>
public class StatsCalculatorTests
{
    private static DateOnly D(string s) => DateOnly.Parse(s);
    private static readonly DateOnly Today = FixtureLoader.Today;

    private static StatsCalculator TodayLogged() =>
        FixtureLoader.Calc(days => days[Today] = new DayData(Today, null, 1240, Today, false));

    [Theory]
    [InlineData(false, 2361, 12)]
    [InlineData(true, 1751, 10)]
    public void Owed_IsTheSpansTotalOverTarget(bool todayLogged, int owed, int days)
    {
        var c = todayLogged ? TodayLogged() : FixtureLoader.Calc();
        var s = c.CurrentSaving();
        Assert.Equal((owed, days, 0), (s.Owed, s.OwedDays, s.Spare));
        Assert.Equal(owed, c.Gap(c.Logged(D("2026-09-10"), Today)));
    }

    [Theory]
    [InlineData(false, new[] { 1513, 1561, 1602, 1638, 1668, 1694, 1716 })]
    [InlineData(true, new[] { 1600, 1636, 1666, 1692, 1715, 1734, 1751 })]
    public void Recommendations(bool todayLogged, int[] expected)
    {
        var c = todayLogged ? TodayLogged() : FixtureLoader.Calc();
        var first = todayLogged ? Today.AddDays(1) : Today;
        Assert.Equal(expected, Enumerable.Range(0, 7).Select(i => c.Recommend(first.AddDays(i))!.Kcal));
    }

    [Fact]
    public void Recommend_NothingForPastOrLoggedDays_AndEveryFreeDayGetsOne()
    {
        var c = TodayLogged();
        Assert.Null(c.Recommend(Today.AddDays(-1)));
        Assert.Null(c.Recommend(Today));
        Assert.Equal(1513, c.RecommendIfFree(Today)!.Kcal);   // what it was before logging
        Assert.Equal(1850, c.Recommend(Today.AddDays(200))!.Kcal);   // all paid back: the target
    }

    [Fact]
    public void ExpectedWeekDeficit_AssumesTheRecommendationsAreFollowed() =>
        Assert.Equal(5085, FixtureLoader.Calc().ExpectedDeficit(MondayOf(Today)));

    [Fact]
    public void NextDayToSave_IsTheOnePartlyPaid()
    {
        var c = FixtureLoader.Calc();
        Assert.Equal(D("2026-11-21"), c.NextDayToSave());
        Assert.Equal((262, 162), (c.Ledger()[D("2026-11-21")].PaidBack, c.Ledger()[D("2026-11-21")].Owed));
        Assert.Equal(D("2026-11-13"), TodayLogged().NextDayToSave());
    }

    [Fact]
    public void DayStatus_20Nov_14Nov()
    {
        var c = FixtureLoader.Calc();
        Assert.Equal(WeekStatus.Over, c.DayStatus(D("2026-11-20")));       // 242 still owed
        Assert.Equal(WeekStatus.Balanced, c.DayStatus(D("2026-11-14")));   // paid back
        Assert.Equal(WeekStatus.Balanced, TodayLogged().DayStatus(D("2026-11-20")));
    }

    [Fact]
    public void Streak_NineDays_Next26()
    {
        var s = FixtureLoader.Calc().Streak();
        Assert.Equal((9, 26, null), (s.Days, s.NextGap, s.BlockedBy));
    }

    [Fact]
    public void W47_Figures()
    {
        var c = FixtureLoader.Calc();
        var monday = D("2026-11-16");
        var w = c.Week(monday);
        Assert.Equal(1847, Rnd(w.AvgCalories!.Value));
        Assert.Equal(1850, Rnd(w.AvgTarget!.Value));
        Assert.Equal(-22, w.Gap);
        Assert.Equal(-0.98, Math.Round(w.AvgWeightKg!.Value - c.Week(monday.AddDays(-7)).AvgWeightKg!.Value, 2));
        Assert.Equal(WeekStatus.Under, c.PeriodStatus(monday, monday.AddDays(6)));
    }

    [Theory]
    [InlineData(7, 1853, 3)]
    [InlineData(14, 1924, 39)]
    [InlineData(21, 1953, 79)]
    public void LastNDays(int n, int avg, int avgGap)
    {
        var c = FixtureLoader.Calc();
        var days = c.Logged(Today.AddDays(-n), Today.AddDays(-1));
        Assert.Equal(avg, Rnd(days.Average(d => (double)c.Calories(d)!.Value)));
        Assert.Equal(avgGap, Rnd((double)c.Gap(days) / days.Count));
    }

    [Fact]
    public void OverallDeficit()
    {
        var c = FixtureLoader.Calc();
        var p = c.Period(D("2026-09-10"), Today.AddDays(-1));
        Assert.Equal(26839, p.Deficit);
        Assert.Equal(3.49, Math.Round(p.Deficit / KcalPerKg, 2));
        Assert.Equal(2361, p.Gap);
        Assert.Equal(67, p.LoggedDays);
        Assert.Equal(75, Today.DayNumber - D("2026-09-10").DayNumber);
    }

    [Fact]
    public void WeightAndPace()
    {
        var c = FixtureLoader.Calc();
        Assert.Equal(84.07, Math.Round(c.Weight()!.Kg, 2));
        var pace = c.Pace();
        Assert.Equal(22, pace.WeighIns);
        Assert.Equal(-0.41, Math.Round(pace.KgPerDay!.Value * 7, 2));
    }

    [Theory]
    [InlineData(30, 2357)]
    [InlineData(60, 2351)]
    [InlineData(90, 2352)]
    public void Tdee_ByPeriod(int days, int expected)
    {
        var e = FixtureLoader.Calc().TdeeEstimate(days).Estimate!;
        Assert.Equal(expected, Rnd(e.Tdee));
    }

    [Fact]
    public void Tdee90_At31Oct() =>
        Assert.Equal(2306, Rnd(FixtureLoader.Calc().TdeeEstimate(90, D("2026-10-31")).Estimate!.Tdee));

    [Fact]
    public void DietEffect_90Days()
    {
        var c = FixtureLoader.Calc();
        var e = c.TdeeEstimate(90).Estimate!;
        var d = c.DietEffect(e, 88.6)!;
        Assert.Equal(2576, Rnd(d.BurnBefore));
        Assert.Equal(77, Rnd(d.Lighter));
        Assert.Equal(61, Rnd(d.Digest));
        Assert.Equal(86, Rnd(d.Slowed));
        Assert.Equal(2474, Rnd(d.KeepWeight));
    }

    [Fact]
    public void October_Month()
    {
        var c = FixtureLoader.Calc();
        var m = c.Period(D("2026-10-01"), D("2026-10-31"));
        Assert.Equal(1978, Rnd(m.AvgCalories!.Value));
        Assert.Equal(1912, Rnd(m.AvgTarget!.Value));
        Assert.Equal(9680, m.Deficit);
        Assert.Equal(1720, m.Gap);
        Assert.Equal(26, m.LoggedDays);
    }

    // ── Edge cases ───────────────────────────────────────────────────────────

    private static StatsCalculator Empty(Action<Dictionary<DateOnly, DayData>>? edit = null, int? target = 2000, int? tdee = 2400)
    {
        var days = new Dictionary<DateOnly, DayData>();
        edit?.Invoke(days);
        return new StatsCalculator(new StatsData
        {
            Today = Today, Days = days,
            Targets = target is null ? [] : [(D("2026-01-01"), target)],
            Tdees = tdee is null ? [] : [(D("2026-01-01"), tdee.Value)],
        });
    }

    private static DayData Cal(string date, int? kcal, double? kg = null, bool cheat = false) =>
        new(D(date), kg, kcal, null, cheat);

    [Fact]
    public void EmptyDatabase_NothingThrows()
    {
        var c = Empty(target: null, tdee: null);
        Assert.Null(c.Recommend(Today));
        Assert.Empty(c.Ledger());
        Assert.Null(c.NextDayToSave());
        Assert.Null(c.Weight());
        Assert.Equal(0, c.Streak().Days);
        Assert.Null(c.Pace().KgPerDay);
        Assert.Null(c.TdeeEstimate(90).Estimate);
        Assert.Null(c.PeriodStatus(MondayOf(Today), SundayOf(Today)));
    }

    [Fact]
    public void NoTarget_NoRecommendationNoStatus()
    {
        var c = Empty(d => d[D("2026-11-20")] = Cal("2026-11-20", 2500), target: null);
        Assert.Null(c.Recommend(Today));
        Assert.Null(c.DayStatus(D("2026-11-20")));
        Assert.Null(c.PeriodStatus(D("2026-11-16"), D("2026-11-22")));
    }

    [Fact]
    public void NoTdee_NoDeficit()
    {
        var c = Empty(d => d[D("2026-11-20")] = Cal("2026-11-20", 1800), tdee: null);
        Assert.Equal(0, c.Period(D("2026-11-16"), D("2026-11-22")).Deficit);
    }

    [Fact]
    public void ZeroKcal_IsALoggedFastingDay()
    {
        var c = Empty(d => d[D("2026-11-20")] = Cal("2026-11-20", 0));
        Assert.True(c.IsLogged(D("2026-11-20")));
        Assert.Equal(-2000, c.Gap([D("2026-11-20")]));
        Assert.Equal(WeekStatus.Under, c.DayStatus(D("2026-11-20")));
    }

    [Fact]
    public void Today_CountsAsSoonAsItIsLogged()
    {
        Assert.False(FixtureLoader.Calc().IsLogged(Today));
        Assert.Null(FixtureLoader.Calc().DayStatus(Today));

        var c = TodayLogged();
        Assert.Equal(Today, c.LastDay);
        Assert.Equal(WeekStatus.Under, c.DayStatus(Today));
        var w = c.Week(MondayOf(Today));
        Assert.Equal((2, 1465, -771, 1771), (w.LoggedDays, Rnd(w.AvgCalories!.Value), w.Gap, w.Deficit));
    }

    [Fact]
    public void ADayLoggedAhead_CountsEverywhereAtOnce()
    {
        var saturday = D("2026-11-28");
        var c = Empty(d => d[saturday] = Cal("2026-11-28", 3000));
        Assert.True(c.IsLogged(saturday));
        Assert.Equal(saturday, c.LastDay);
        Assert.Equal(1, c.Week(MondayOf(saturday)).LoggedDays);
        Assert.Equal(WeekStatus.Over, c.DayStatus(saturday));
        Assert.Equal(1000, c.CurrentSaving().Owed);
        Assert.Equal(saturday, c.Streak().BlockedBy);
        Assert.Equal(2000 - 143, c.Recommend(Today)!.Kcal);   // a seventh of 1000
    }

    [Fact]
    public void CheatDay_UsesTdee_OrTargetWithoutTdee()
    {
        var withTdee = Empty(d => d[D("2026-11-20")] = Cal("2026-11-20", 2600, cheat: true));
        Assert.Equal(2400, withTdee.Target(D("2026-11-20")));
        var without = Empty(d => d[D("2026-11-20")] = Cal("2026-11-20", 2600, cheat: true), tdee: null);
        Assert.Equal(2000, without.Target(D("2026-11-20")));
    }

    [Fact]
    public void ThreeConsecutiveWeighIns_GiveNoEstimateAndNoPace()
    {
        var c = Empty(d =>
        {
            foreach (var i in new[] { 20, 21, 22 }) d[D($"2026-11-{i}")] = Cal($"2026-11-{i}", 2000, 80 - i * 0.01);
        });
        Assert.Null(c.Pace().KgPerDay);
        Assert.NotNull(c.TdeeEstimate(30).Missing);
    }

    [Fact]
    public void TargetTurnedOff_FromADate()
    {
        var c = new StatsCalculator(new StatsData
        {
            Today = Today, Days = new Dictionary<DateOnly, DayData>(),
            Targets = [(D("2026-01-01"), 2000), (D("2026-11-10"), null)],
        });
        Assert.Equal(2000, c.Target(D("2026-11-09")));
        Assert.Null(c.Target(D("2026-11-10")));
        Assert.Null(c.Recommend(Today));
    }

    [Fact]
    public void NotEnoughLoggedDays_NoTdeeEstimate()
    {
        var c = Empty(d =>
        {
            for (var i = 0; i < 40; i++)
            {
                var day = Today.AddDays(-i - 1);
                d[day] = new DayData(day, 80 - i * 0.02, i % 2 == 0 ? 2000 : null, null, false);
            }
        });
        var r = c.TdeeEstimate(90);
        Assert.Null(r.Estimate);
        Assert.Contains("70%", r.Missing);
    }
}


/// <summary>The worked example of <c>worktree/redesign2/PLAN.md</c> section 4, today = Thu 26 Nov.</summary>
public class SavingDaysTests
{
    private static DateOnly D(string s) => DateOnly.Parse(s);
    private static readonly DateOnly Today = D("2026-11-26");

    private static StatsCalculator Example(int minimum = 1500, Action<Dictionary<DateOnly, DayData>>? edit = null)
    {
        var days = new Dictionary<DateOnly, DayData>();
        var kcal = new[] { 1633, 0, 1508, 1660, 1400, 2961, 3944 };
        for (var i = 0; i < kcal.Length; i++)
        {
            var d = D("2026-11-22").AddDays(i);
            if (d != Today) days[d] = new DayData(d, null, kcal[i], null, false);
        }
        days[Today] = new DayData(Today, null, 1400, null, false);
        edit?.Invoke(days);
        return new StatsCalculator(new StatsData
        {
            Today = Today, Days = days, MinimumKcal = minimum,
            Targets = [(D("2026-01-01"), 1800), (D("2026-11-23"), 1600)],
            Goals = [new GoalDates(D("2026-09-01"), D("2026-11-25")), new GoalDates(D("2026-11-22"), null)],
        });
    }

    [Fact]
    public void SpareCoversTheDaysOver_OldestFirst_AndTheRestIsOwed()
    {
        var c = Example();
        var l = c.Ledger();
        Assert.Equal((60, 0), (l[D("2026-11-25")].PaidBack, l[D("2026-11-25")].Owed));
        Assert.Equal((1361, 0), (l[D("2026-11-27")].PaidBack, l[D("2026-11-27")].Owed));
        Assert.Equal((638, 1706), (l[D("2026-11-28")].PaidBack, l[D("2026-11-28")].Owed));
        Assert.Equal(WeekStatus.Balanced, c.DayStatus(D("2026-11-25")));
        Assert.Equal(WeekStatus.Over, c.DayStatus(D("2026-11-28")));

        var week = c.Saving(D("2026-11-23"), D("2026-11-29"));
        Assert.Equal((1892, 0, 2059, 1706, 1, true),
            (week.TotalSpared, week.Spare, week.PaidBack, week.Owed, week.OwedDays, week.CurrentGoal));
        var all = c.CurrentSaving();
        Assert.Equal((2059, 0, 2059, 1706), (all.TotalSpared, all.Spare, all.PaidBack, all.Owed));
        Assert.Equal(D("2026-11-28"), c.NextDayToSave());
    }

    [Fact]
    public void AWeekAcrossTwoGoals_CountsTheCurrentOne()
    {
        var c = Example(edit: d => d[D("2026-11-20")] = new DayData(D("2026-11-20"), null, 2600, null, false));
        var w47 = c.Saving(D("2026-11-16"), D("2026-11-22"));
        Assert.Equal((167, 0, 0, true), (w47.TotalSpared, w47.Spare, w47.Owed, w47.CurrentGoal));
        // A week wholly in the old goal shows that goal's.
        var old = Example(edit: d => d[D("2026-11-10")] = new DayData(D("2026-11-10"), null, 2600, null, false))
            .Saving(D("2026-11-09"), D("2026-11-15"));
        Assert.Equal((800, false), (old.Owed, old.CurrentGoal));
    }

    [Fact]
    public void SavingNeverCrossesTheStartOfAGoal()
    {
        var c = Example(edit: d => d[D("2026-11-20")] = new DayData(D("2026-11-20"), null, 2600, null, false));
        Assert.Equal(800, c.Ledger()[D("2026-11-20")].Owed);     // 1600 spared on the 23rd doesn't pay it
        Assert.NotEqual(c.Span(D("2026-11-21")), c.Span(D("2026-11-22")));
        Assert.Equal(c.Span(D("2026-11-22")), c.Span(D("2026-11-26")));   // goal 2 ending inside goal 3 is no boundary
    }

    [Fact]
    public void ADayUnder_PaysTheNewestDayOwing_AndSpareIsOnlyWhatIsLeft()
    {
        var days = new Dictionary<DateOnly, DayData>();
        foreach (var (i, kcal) in new[] { 2300, 2800, 1100 }.Index())
            days[Today.AddDays(i - 4)] = new DayData(Today.AddDays(i - 4), null, kcal, null, false);
        var c = new StatsCalculator(new StatsData { Today = Today, Days = days, Targets = [(D("2026-01-01"), 2000)] });
        var l = c.Ledger();
        Assert.Equal(0, l[Today.AddDays(-3)].Owed);       // the newer one: 800 paid by 900
        Assert.Equal(200, l[Today.AddDays(-4)].Owed);     // the older one gets the 100 left
    }

    [Fact]
    public void ADayUnder_FinishesTheDayPartlyPaid_BeforeANewerOne()
    {
        // 800 over, 300 under, 600 over, 400 over, 700 under, then 300 under.
        var kcal = new[] { 2800, 1700, 2600, 2400, 1300, 1700 };
        StatsCalculator After(int logged)
        {
            var days = new Dictionary<DateOnly, DayData>();
            for (var i = 0; i < logged; i++)
                days[Today.AddDays(i - 6)] = new DayData(Today.AddDays(i - 6), null, kcal[i], null, false);
            return new StatsCalculator(new StatsData { Today = Today, Days = days, Targets = [(D("2026-01-01"), 2000)] });
        }
        int[] Owed(StatsCalculator c) => new[] { -6, -4, -3 }.Select(i => c.Ledger()[Today.AddDays(i)].Owed).ToArray();

        Assert.Equal(Today.AddDays(-6), After(4).NextDayToSave());     // two newer days, but this one is started
        var fifth = After(5);
        Assert.Equal(new[] { 0, 600, 200 }, Owed(fifth));              // 500 finishes it, 200 go to the newest
        Assert.Equal(Today.AddDays(-3), fifth.NextDayToSave());
        var sixth = After(6);
        Assert.Equal(new[] { 0, 500, 0 }, Owed(sixth));
        Assert.Equal(Today.AddDays(-4), sixth.NextDayToSave());
    }

    [Fact]
    public void SpareLeft_IsCountedByDay()
    {
        var days = new Dictionary<DateOnly, DayData>();
        foreach (var (i, kcal) in new[] { 1800, 1700, 2300 }.Index())
            days[Today.AddDays(i - 3)] = new DayData(Today.AddDays(i - 3), null, kcal, null, false);
        var s = new StatsCalculator(new StatsData { Today = Today, Days = days, Targets = [(D("2026-01-01"), 2000)] }).CurrentSaving();
        Assert.Equal((500, 200, 1, 300, 0), (s.TotalSpared, s.Spare, s.SpareDays, s.PaidBack, s.Owed));
    }

    [Theory]
    [InlineData(1200, new[] { 1356, 1391, 1421 })]
    [InlineData(1500, new[] { 1500, 1500, 1500 })]
    public void Recommendations_CutASeventh_NeverBelowTheMinimum(int minimum, int[] expected)
    {
        var c = Example(minimum);
        Assert.Equal(expected, Enumerable.Range(3, 3).Select(i => c.Recommend(Today.AddDays(i))!.Kcal));
    }

    [Fact]
    public void TheEndIsCutByAtLeast50_AndByNoMoreThanIsOwed()
    {
        var days = new Dictionary<DateOnly, DayData> { [Today.AddDays(-1)] = new(Today.AddDays(-1), null, 2070, null, false) };
        var c = new StatsCalculator(new StatsData { Today = Today, Days = days, Targets = [(D("2026-01-01"), 2000)] });
        Assert.Equal(new Recommendation(1950, 50), c.Recommend(Today));
        Assert.Equal(new Recommendation(1980, 20), c.Recommend(Today.AddDays(1)));
        Assert.Equal(new Recommendation(2000, 0), c.Recommend(Today.AddDays(2)));
    }

    [Fact]
    public void CheatDaysKeepTheirTarget_AndAMinimumAboveTheTargetChangesNothing()
    {
        var sunday = D("2026-11-29");
        var cheat = Example(1200, d => d[sunday] = new DayData(sunday, null, null, null, true));
        Assert.Equal(0, cheat.Recommend(sunday)!.PaysBack);
        Assert.Equal(1356, cheat.Recommend(sunday.AddDays(1))!.Kcal);
        Assert.Equal(1600, Example(1800).Recommend(sunday)!.Kcal);
    }
}
