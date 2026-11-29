import { STATUS_COLORS } from '../../utils/format'
import type { CalendarDay, CalendarWeek } from '../../types'

export interface ChartBar {
  key: string
  /** Under the bar. */
  label: string
  value: number | null
  target: number | null
  color: string
  /** Of a day still owing, the part paid back, and its color. */
  paidBack?: number
  bandColor?: string
  ahead?: boolean
  recommended?: boolean
  now?: boolean
  /** Read out for the bar. */
  tip: string
  goals: number[]
}

const goalsOn = (date: string, goals: { number: number; start: string; end: string | null }[]) =>
  goals.filter((g) => g.start <= date && (g.end == null || g.end >= date)).map((g) => g.number)

/** One bar a day, the days of an older goal lighter. */
export function dayBars(days: CalendarDay[], goals: Parameters<typeof goalsOn>[1], today: string, label: (date: string) => string): ChartBar[] {
  return days.map((d) => {
    const shade = d.currentGoal ? 'solid' : 'light'
    const recommended = d.calories == null && d.recommended != null
    const value = d.calories ?? d.recommended
    return {
      key: d.date, label: label(d.date), value, target: d.target,
      color: d.status ? STATUS_COLORS[d.status][shade] : '#cbd5e1',
      paidBack: d.owed ? d.paidBack : 0, bandColor: STATUS_COLORS.balanced[shade],
      ahead: d.loggedAhead, recommended, now: d.date === today,
      tip: `${d.date}: ${value == null ? 'not logged' : `${recommended ? 'recommended ' : ''}${value} kcal`}${d.target != null ? `, target ${d.target}` : ''}`,
      goals: goalsOn(d.date, goals),
    }
  })
}

/** One bar a week: its average against its average target. */
export function weekBars(weeks: CalendarWeek[], today: string): ChartBar[] {
  return weeks.map(({ monday, isoWeek, figures: f }) => ({
    key: monday, label: `W${isoWeek}`, value: f.avgCalories, target: f.avgTarget,
    color: f.status ? STATUS_COLORS[f.status][f.saving.currentGoal ? 'solid' : 'light'] : '#cbd5e1',
    now: monday <= today && f.to >= today,
    tip: `Week ${isoWeek}: ${f.avgCalories == null ? 'nothing logged' : `average ${f.avgCalories} kcal`}${f.avgTarget != null ? `, target ${f.avgTarget}` : ''}`,
    goals: f.goals,
  }))
}
