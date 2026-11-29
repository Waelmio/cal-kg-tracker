import { describe, it, expect } from 'vitest'
import { mount } from '@vue/test-utils'
import DashboardTiles from './DashboardTiles.vue'
import type { DashboardStats } from '../../types'

/** The Today tile only needs `day`; the rest is the empty state. */
function today(eaten: number | null, paidBack = 0, owed = 0) {
  const stats = {
    day: { eaten, target: 1600, recommended: 1500, paidBack, owed }, payingBack: null,
    streak: { days: 0, nextGap: null, blockedBy: null, rows: [] },
    deficits: { weekly: { kcal: 0, kg: 0, expectedKcal: null, expectedKg: null, loggedDays: 0 }, overall: { kcal: 0, kg: 0, gapKcal: 0, loggedDays: 0, totalDays: 0, since: '2026-11-22', sinceGoalStart: true } },
    weight: { kg: null }, week: { gap: 0 }, goal: null,
  } as unknown as DashboardStats
  return mount(DashboardTiles, { props: { stats, unit: 'kg' } }).get('section .big').text().replace(/\s+/g, ' ')
}

describe('Today tile', () => {
  it('shows what is left of the recommendation, then how far over it', () => {
    expect(today(null)).toBe('1500 kcal left')
    expect(today(1422)).toBe('78 kcal left')
    expect(today(1572)).toBe('72 over recommended')
  })

  it('over the target, shows what was eaten, with what that means', () => {
    expect(today(2961, 1361)).toBe('2961 1361 over target, paid back')
    expect(today(3600, 1799, 201)).toBe('3600 201 owed, 1799 paid back')
    expect(today(1750, 0, 150)).toBe('1750 150 owed')
  })
})
