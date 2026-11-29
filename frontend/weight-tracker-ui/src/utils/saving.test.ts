import { describe, it, expect } from 'vitest'
import { saveDays } from './saving'
import type { LedgerDay } from '../types'

const day = (date: string, calories: number, target = 1600, span = 1): LedgerDay => ({ date, calories, target, span })

/** The worked example of redesign2/PLAN.md section 4, as in `SavingDaysTests`. */
const example = [
  day('2026-11-22', 1633, 1800), day('2026-11-23', 0), day('2026-11-24', 1508), day('2026-11-25', 1660),
  day('2026-11-26', 1400), day('2026-11-27', 2961), day('2026-11-28', 3944),
]

describe('saveDays', () => {
  it('covers days over from the spare calories, and owes the rest', () => {
    const s = saveDays(example)
    expect(s.get('2026-11-25')).toEqual({ gap: 60, paidBack: 60, owed: 0 })
    expect(s.get('2026-11-27')).toEqual({ gap: 1361, paidBack: 1361, owed: 0 })
    expect(s.get('2026-11-28')).toEqual({ gap: 2344, paidBack: 638, owed: 1706 })
  })

  it('pays through the spare calories when a value is added before the day owing', () => {
    expect(saveDays([...example, day('2026-11-29', 1200)]).get('2026-11-28')).toEqual({ gap: 2344, paidBack: 1038, owed: 1306 })
  })

  it('pays the newest day owing first', () => {
    const s = saveDays([day('2026-11-01', 1900), day('2026-11-02', 2400), day('2026-11-03', 700)])
    expect(s.get('2026-11-02')!.owed).toBe(0)
    expect(s.get('2026-11-01')!.owed).toBe(200)
  })

  it('finishes the day partly paid before a newer one', () => {
    // 800 over, 300 under, 600 over, 400 over, 700 under, then 300 under: as in `SavingDaysTests`.
    const days = [2400, 1300, 2200, 2000, 900, 1300].map((kcal, i) => day(`2026-11-0${i + 1}`, kcal))
    const owed = (logged: number) => {
      const s = saveDays(days.slice(0, logged))
      return ['2026-11-01', '2026-11-03', '2026-11-04'].map((d) => s.get(d)?.owed)
    }
    expect(owed(5)).toEqual([0, 600, 200])
    expect(owed(6)).toEqual([0, 500, 0])
  })

  it('never saves across goals', () => {
    const s = saveDays([day('2026-11-01', 2400, 1600, 0), day('2026-11-02', 0, 1600, 1), day('2026-11-03', 2000, 1600, 0)])
    expect(s.get('2026-11-01')!.owed).toBe(800)
  })
})
