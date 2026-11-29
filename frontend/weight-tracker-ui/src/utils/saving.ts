import type { LedgerDay } from '../types'

export interface SavedDay {
  gap: number
  /** Of the calories over target, the part covered by spare ones... */
  paidBack: number
  /** ...and the part still to pay back. */
  owed: number
}

/**
 * The server's rule for saving days (`StatsCalculator.Ledger`), for the log sheet to show what a value does while it is
 * typed. Within a goal, in date order: a day over target takes what the spare calories can give and owes the rest; a day
 * at or under target first finishes the day owing that is partly paid back, then pays the newest day owing before it,
 * then the one before; what is left is spare.
 */
export function saveDays(ledger: readonly LedgerDay[]): Map<string, SavedDay> {
  const saved = new Map<string, SavedDay>()
  const owing: SavedDay[] = []
  let spare = 0
  let span: number | null = null

  for (const d of [...ledger].sort((a, b) => a.date.localeCompare(b.date))) {
    if (d.span !== span) {
      span = d.span
      owing.length = 0
      spare = 0
    }
    const gap = d.calories - d.target
    const day: SavedDay = { gap, paidBack: 0, owed: 0 }
    saved.set(d.date, day)

    if (gap > 0) {
      day.paidBack = Math.min(spare, gap)
      day.owed = gap - day.paidBack
      spare -= day.paidBack
      if (day.owed > 0) owing.push(day)
    } else {
      let left = -gap
      while (left > 0 && owing.length > 0) {
        const started = owing.findIndex((o) => o.paidBack > 0)
        const index = started >= 0 ? started : owing.length - 1
        const next = owing[index]
        const pay = Math.min(left, next.owed)
        next.owed -= pay
        next.paidBack += pay
        left -= pay
        if (next.owed === 0) owing.splice(index, 1)
      }
      spare += left
    }
  }
  return saved
}
