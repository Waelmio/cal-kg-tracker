import { describe, it, expect, vi, afterEach } from 'vitest'
import { mount } from '@vue/test-utils'
import OwedTile from './OwedTile.vue'

const owing = { owed: 1706, owedDays: 1, paidBack: 2059, spare: 0, spareDays: 0, next: { date: '2026-11-28', paidBack: 638, over: 2344 } }
const clear = { owed: 0, owedDays: 0, paidBack: 3765, spare: 36, spareDays: 1, next: null }

afterEach(() => { vi.useRealTimers() })

describe('OwedTile', () => {
  it('shows what is owed, and the next day to save', () => {
    const text = mount(OwedTile, { props: { payingBack: owing } }).text()
    expect(text).toContain('Owed')
    expect(text).toContain('1706 kcal owed in 1 day')
    expect(text).toContain('Next day to save · Sat 28')
    expect(text).toContain('638 / 2344')
  })

  it('is "Spared" when nothing is owed, with an egg that hatches', async () => {
    const w = mount(OwedTile, { props: { payingBack: clear } })
    expect(w.get('h2').text()).toBe('Spared')
    expect(w.text()).toContain('36 kcal in 1 day')
    const icons = []
    for (let i = 0; i < 4; i++) {
      icons.push(w.get('.egg').text())
      await w.get('.egg').trigger('click')
    }
    expect(icons).toEqual(['🥚', '🐣', '🐥', '🥚'])
  })

  it('shows what a save added for a moment', async () => {
    vi.useFakeTimers()
    const w = mount(OwedTile, { props: { payingBack: owing } })
    await w.setProps({ payingBack: { ...owing, owed: 1506, paidBack: 2259, next: { ...owing.next, paidBack: 838 } } })
    expect(w.text()).toContain('+200')
    expect(w.findAll('.added')).toHaveLength(2)
    vi.advanceTimersByTime(6000)
    await w.vm.$nextTick()
    expect(w.text()).not.toContain('+200')
    expect(w.find('.added').exists()).toBe(false)
  })

  it('marks the tile when a save clears everything owed', async () => {
    const w = mount(OwedTile, { props: { payingBack: owing } })
    await w.setProps({ payingBack: clear })
    expect(w.get('section').classes()).toContain('cleared')
  })
})
