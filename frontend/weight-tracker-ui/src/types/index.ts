export type WeightUnit = 'kg' | 'lbs'

export type Status = 'under' | 'balanced' | 'over'

export interface DailyLog {
  id: number
  date: string
  weightKg: number | null
  caloriesKcal: number | null
  notes: string | null
  isCheatDay: boolean
  createdAt: string
  updatedAt: string
  caloriesSetOn: string | null
  caloriesSource: LogSource | null
  weightSource: LogSource | null
}

/** Who wrote a value. */
export type LogSource = 'User' | 'FatSecret'

/** Body of PUT /daily-logs/{date}: a full replace of the day. */
export interface SaveDayRequest {
  weightKg: number | null
  caloriesKcal: number | null
  notes: string | null
  isCheatDay: boolean
}

export interface UserSettings {
  heightCm: number | null
  preferredUnit: WeightUnit
  /** Recommended calories never go below this. */
  minimumKcal: number
}

export interface CalorieGoal {
  id: number
  targetCalories: number | null
  createdAt: string
  effectiveFrom: string
}

export type GoalKind = 'Reach' | 'Maintain'
export type GoalEndReason = 'Ended' | 'Reached' | 'Replaced' | 'Maintain'

export interface Goal {
  id: number
  targetWeightKg: number
  targetDate: string | null
  startingWeightKg: number | null
  startDate: string
  notes: string | null
  createdAt: string
  kind: GoalKind
  endedOn: string | null
  endReason: GoalEndReason | null
  /** Ended goals: the weight around the end date minus the starting weight. */
  changeKg?: number
}

export interface CreateGoalRequest {
  targetWeightKg: number
  targetDate: string
  startDate?: string
  startingWeightKg?: number
  notes?: string
}

export interface UpdateGoalRequest {
  targetWeightKg: number
  targetDate: string | null
  startDate: string
  startingWeightKg: number | null
  notes: string | null
}

export interface TdeeEntry {
  id: number
  kcal: number
  effectiveFrom: string
  source: 'Manual' | 'Estimate'
  createdAt: string
}

// ── Stats (all computed server-side) ──────────────────────────────────────

/** What a period spared, paid back and owes, in one goal. */
export interface Saving {
  /** Everything eaten under target. */
  totalSpared: number
  /** The part of it not used to pay anything, on `spareDays` days. */
  spare: number
  spareDays: number
  paidBack: number
  owed: number
  owedDays: number
  /** False when the figures are those of an older goal. */
  currentGoal: boolean
}

export interface Period {
  from: string
  to: string
  loggedDays: number
  avgCalories: number | null
  avgTarget: number | null
  gap: number
  deficitKcal: number
  deficitKg: number
  avgWeightKg: number | null
  weightChangeKg: number | null
  weighIns: number
  status: Status | null
  inGoal: boolean
  totalCalories: number
  totalTarget: number
  saving: Saving
  /** Numbers of the goals the period touches. */
  goals: number[]
}

export interface GoalSpan {
  number: number
  start: string
  /** Its last day; null while it runs. */
  end: string | null
  goalDate: string | null
  targetWeightKg: number
  kind: GoalKind
}

export interface StreakRow {
  days: number
  avgCalories: number | null
  avgGap: number | null
}

export interface GoalStatus {
  id: number
  kind: GoalKind
  state: 'none' | 'active' | 'reached' | 'datePassed'
  pace: 'ahead' | 'onTrack' | 'behind' | null
  losing: boolean
  targetWeightKg: number
  startingWeightKg: number | null
  startDate: string
  targetDate: string | null
  endedOn: string | null
  endReason: GoalEndReason | null
  currentKg: number | null
  progressPercent: number | null
  remainingKg: number | null
  neededKgPerWeek: number | null
  paceKgPerWeek: number | null
  projectedDate: string | null
  lateWeeks: number | null
  reachedOn: string | null
  remainingAtTargetDateKg: number | null
  maintainBandKg: number
  withinBand: boolean | null
}

export interface DashboardStats {
  today: string
  /** The oldest day with anything logged. */
  firstLog: string | null
  calorieTarget: number | null
  tdee: number | null
  /** Today as its tile shows it. Null without a calorie target, like `payingBack`. */
  day: {
    eaten: number | null
    target: number
    /** Once today is logged, what it would be if it were not. */
    recommended: number
    paidBack: number
    owed: number
  } | null
  /** The current goal. */
  payingBack: {
    owed: number
    owedDays: number
    paidBack: number
    spare: number
    spareDays: number
    next: { date: string; paidBack: number; over: number } | null
  } | null
  week: Period
  streak: { days: number; nextGap: number | null; blockedBy: string | null; rows: StreakRow[] }
  deficits: {
    weekly: { kcal: number; kg: number; expectedKcal: number | null; expectedKg: number | null; loggedDays: number }
    overall: { kcal: number; kg: number; gapKcal: number; loggedDays: number; totalDays: number; since: string; sinceGoalStart: boolean }
  }
  weight: { kg: number | null; isAverage: boolean; date: string | null; paceKgPerWeek: number | null; paceWeighIns: number; bmi: number | null; bmiAtGoal: number | null }
  goal: GoalStatus | null
  weightSeries: { date: string; kg: number; avg7: number }[]
  targetComparison: {
    target: number | null; tdee: number | null
    targetDeficit: number | null; targetKgPerWeek: number | null
    last4Avg: number | null; last4Deficit: number | null; last4KgPerWeek: number | null
    onTimeKcal: number | null
  }
}

export interface CalendarDay {
  date: string
  calories: number | null
  target: number | null
  status: Status | null
  inGoal: boolean
  loggedAhead: boolean
  /** Calories minus the day's target. */
  gap: number | null
  paidBack: number
  owed: number
  /** In today's goal: what it owes can still be paid back. */
  currentGoal: boolean
  /** Only for days from today nobody logged. */
  recommended: number | null
  /** How far under the target the recommendation is. */
  paysBack: number | null
  weightKg: number | null
  /** Against the weigh-in before it. */
  weightChangeKg: number | null
  isCheatDay: boolean
  notes: string | null
  /** Set on the day the calorie target changed. */
  previousTarget: number | null
}

/** One day as the log sheet edits it. */
export interface LogDay {
  date: string
  calories: number | null
  weightKg: number | null
  notes: string | null
  isCheatDay: boolean
  span: number
  /** From today on: what a day that isn't a cheat day gets (if free, for a day logged ahead). */
  recommended: number | null
  /** The plain target, whether or not the day is a cheat day. */
  calorieTarget: number | null
  tdee: number | null
  /** The latest weigh-in before this day, however long ago. */
  lastWeightKg: number | null
}

/** A logged day with a target, as saving days sees it. */
export interface LedgerDay {
  date: string
  calories: number
  target: number
  span: number
}

export interface LogWeek {
  monday: string
  days: LogDay[]
  /** Every logged day of the goals the week touches. */
  ledger: LedgerDay[]
}

export interface CalendarWeek {
  monday: string
  isoWeek: number
  isoYear: number
  figures: Period
}

export interface Calendar {
  today: string
  /** Today, also when it is outside the range. */
  todayDay: CalendarDay
  days: CalendarDay[]
  weeks: CalendarWeek[]
  months: { month: string; figures: Period }[]
  goals: GoalSpan[]
  /** The current week, also when it is outside the range. */
  todayWeek: CalendarWeek
}

export interface TdeeEstimate {
  kcal: number
  avgCalories: number
  weightTrendGramsPerDay: number
  adjustment: number
  weighIns: number
  loggedDays: number
  spanDays: number
  first: string
  last: string
  periodDays: number
}

export interface TdeeStats {
  days: number
  estimate: TdeeEstimate | null
  missing: string | null
  weighIns: number
  spanDays: number
  loggedDays: number
  currentTdee: number | null
  suggestUpdate: boolean
  note: string | null
  diet: { lostKg: number; rows: { key: string; label: string; kcal: number }[]; footer: string } | null
}

/** What both summaries show. */
export interface Summary {
  figures: Period
  cheatDays: number
  startWeightKg: number | null
  endWeightKg: number | null
  tdee: TdeeEstimate | null
  days: CalendarDay[]
  goals: GoalSpan[]
  /** The summaries go from the oldest log... */
  firstDate: string | null
  /** ...to today, or the latest day logged ahead. */
  lastDate: string
}

export interface MonthSummary extends Summary {
  month: string
  weeks: CalendarWeek[]
}

export interface WeekSummary extends Summary {
  monday: string
  isoWeek: number
  isoYear: number
}

// ── Integrations ──────────────────────────────────────────────────────────

export interface Integration {
  id: string
  name: string
  configured: boolean
  /** Environment variables to set when it is not configured. */
  requiredSettings: string[]
  attribution: { text: string; url: string } | null
  /** Null: not connected. */
  status: 'Connected' | 'NeedsReconnect' | null
  connectedAt: string | null
  lastSyncAt: string | null
  lastSyncStatus: 'Succeeded' | 'Failed' | null
  lastError: string | null
}

export interface FieldSyncResult {
  written: number
  unchanged: number
  /** Different, but logged by the user: left alone. */
  kept: number
}

export interface SyncResult {
  from: string
  to: string
  calories: FieldSyncResult
  weight: FieldSyncResult
}

export type SyncField = 'Calories' | 'Weight'
export type SyncChoice = 'Keep' | 'Replace'

/** One value where the app and the provider differ. */
export interface SyncRow {
  date: string
  field: SyncField
  kind: 'New' | 'Conflict'
  appValue: number | null
  value: number
  setInAdvance: boolean
  /** The app's value came from an earlier sync. */
  imported: boolean
  suggested: SyncChoice
}

export interface SyncPreview {
  previewId: string
  from: string
  to: string
  rows: SyncRow[]
  equalCount: number
  missingCount: number
}

export interface SyncDecision {
  date: string
  field: SyncField
  choice: SyncChoice
}

export interface SyncApplyResult {
  added: number
  replaced: number
  kept: number
  /** Skipped: the day changed after the comparison. */
  changed: number
}
