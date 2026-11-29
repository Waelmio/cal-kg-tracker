import type { GoalSpan, WeightUnit } from '../types'
import { goalColor, shortDate, weight } from './format'

/** One color, or the two (or more) goals of a period in equal parts. Undefined without a goal. */
export function goalBand(numbers: readonly number[], direction: '90deg' | '180deg' = '180deg'): string | undefined {
  if (numbers.length === 0) return undefined
  const part = 100 / numbers.length
  const stops = numbers.map((n, i) => `${goalColor(n)} ${i * part}% ${(i + 1) * part}%`)
  return numbers.length === 1 ? goalColor(numbers[0]) : `linear-gradient(${direction}, ${stops.join(', ')})`
}

/** What a day means for the goals, as the hover card says it. */
export function goalEvents(date: string, goals: readonly GoalSpan[], unit: WeightUnit): { text: string; goal: number }[] {
  return goals.flatMap((g) => {
    const aim = `${g.kind === 'Maintain' ? 'keep' : 'reach'} ${weight(g.targetWeightKg, unit, true)}`
    const out: { text: string; goal: number }[] = []
    if (g.start === date) out.push({ goal: g.number, text: `🚩 First day of goal ${g.number}: ${aim}${g.goalDate ? ` by ${shortDate(g.goalDate)}` : ''}` })
    if (g.end === date) out.push({ goal: g.number, text: `🏁 Last day of goal ${g.number}` })
    if (g.goalDate === date) out.push({ goal: g.number, text: `🏁 Date of goal ${g.number}: ${aim}` })
    return out
  })
}

/** A weight change is green toward the goal of that time and red away from it; undefined without one. */
export function weightTone(kg: number | null, changeKg: number | null, date: string, goals: readonly GoalSpan[]): string | undefined {
  const goal = [...goals].reverse().find((g) => g.start <= date)
  if (!goal || kg == null || changeKg == null || changeKg === 0) return undefined
  return Math.abs(kg - goal.targetWeightKg) < Math.abs(kg - changeKg - goal.targetWeightKg) ? '#007a55' : '#c70036'
}
