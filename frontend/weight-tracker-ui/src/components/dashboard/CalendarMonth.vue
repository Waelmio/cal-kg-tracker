<template>
  <section class="cal" aria-labelledby="cal-title">
    <header class="head">
      <div class="title-row">
        <button type="button" class="nav" aria-label="Previous month" @click="move(-1)">‹</button>
        <h2 id="cal-title"><button type="button" class="month" :style="{ color: titleColor }" :title="`${monthTip}. Open the month summary`" @click="$emit('month-summary', month)">{{ monthTitle(month) }}</button></h2>
        <button type="button" class="nav" aria-label="Next month" @click="move(1)">›</button>
      </div>
      <div class="actions">
        <button type="button" :class="{ away: month !== monthOf(app.today) }" :style="todayStyle" :title="todayTitle" @click="month = monthOf(app.today)">Today</button>
        <button type="button" :style="weekButtonStyle" @click="$emit('week-summary', mondayOf(app.today))">Week summary</button>
        <button type="button" :style="monthStyle" :title="monthTip" @click="$emit('month-summary', month)">Month summary</button>
      </div>
    </header>

    <ErrorNote v-if="error && !data" :message="error" :retry="() => store.show(month)" />

    <div class="grid" :aria-busy="!data">
      <div v-for="h in ['Week avg', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa', 'Su']" :key="h" class="h">{{ h }}</div>

      <template v-for="w in rows" :key="w.monday">
        <button type="button" class="cell wk" :style="w.style" :aria-label="w.label" v-on="on(w.monday)" @click="$emit('week-summary', w.monday)">
          <span v-if="w.band" class="band left" :style="{ background: w.band }" />
          <span class="top">{{ w.top }}<span v-if="w.current" class="wide"> planned</span></span>
          <Skeleton v-if="!data" width="60%" height="16px" style="margin-top: 4px" />
          <span class="mid">{{ w.avg }}<small v-if="w.target"> / {{ w.target }}</small></span>
          <span class="sub">{{ w.weightText }}</span>
        </button>
        <button
          v-for="d in w.days" :key="d.date" type="button" class="cell day" :class="{ ahead: d.ahead }"
          :style="d.style" :aria-label="d.label" v-on="on(d.date)" @click="sheet.open(d.date)"
        >
          <span v-if="d.startColor" class="band left" :style="{ background: d.startColor }" />
          <span v-if="d.endColor" class="band right" :class="{ dashed: d.dashed }" :style="d.dashed ? { borderColor: d.endColor } : { background: d.endColor }" />
          <span class="top" :style="{ fontSize: d.inMonth ? '14px' : '12px' }">{{ d.number }}<span v-if="d.of" class="wide of">{{ d.of }}</span></span>
          <Skeleton v-if="!data" width="50%" height="12px" style="margin-top: 4px" />
          <span class="mid">{{ d.mid }}</span>
          <!-- The sign hangs left, so the digits stay centered under the calories. -->
          <span class="sub"><span class="num"><i v-if="d.sign" class="sign">{{ d.sign }}</i>{{ d.sub }}</span><span v-if="d.suffix" class="wide suffix">{{ d.suffix }}</span><template v-if="d.recommended"><span class="wide">Recommended</span><span class="narrow">Rec.</span></template></span>
          <span v-if="d.bar != null" class="paid"><i :style="{ width: d.bar + '%' }" /></span>
        </button>
      </template>
    </div>

    <HoverCard v-if="card && hovered" :anchor="card.anchor">
      <DayCard v-if="hovered.day" :day="hovered.day" :goals="goals" :unit="app.unit" />
      <WeekCard v-else-if="hovered.week" :week="hovered.week.isoWeek" :current="hovered.week.monday === mondayOf(app.today)" :figures="hovered.week.figures" :goals="goals" :unit="app.unit" />
    </HoverCard>

    <ul class="legend">
      <li><i :style="{ background: STATUS_COLORS.under.solid }" />Under target</li>
      <li><i :style="{ background: STATUS_COLORS.balanced.solid }" />Over, paid back</li>
      <li><i :style="{ background: STATUS_COLORS.over.solid }" />Over, owed</li>
      <li><i class="stripes" />Logged ahead</li>
      <li><i class="dash" />Recommended</li>
      <li v-for="g in shownGoals" :key="g.number"><i class="gl" :style="{ background: goalColor(g.number) }" />Goal {{ g.number }}</li>
    </ul>
  </section>
</template>

<script setup lang="ts">
import { computed, ref, shallowRef, watch } from 'vue'
import ErrorNote from '../ui/ErrorNote.vue'
import Skeleton from '../ui/Skeleton.vue'
import HoverCard from '../ui/HoverCard.vue'
import DayCard from '../cards/DayCard.vue'
import WeekCard from '../cards/WeekCard.vue'
import { useHoverCard } from '../../composables/useHoverCard'
import { useAppStore } from '../../stores/app'
import { useLogSheetStore } from '../../stores/logSheet'
import { calendarStart, useCalendarMonthsStore } from '../../stores/calendarMonths'
import { addDays, addMonths, isoWeek, mondayOf, monthOf } from '../../utils/dates'
import { CALENDAR_COLORS, goalColor, kcal, longDate, monthTitle, PENDING_COLORS, STATUS_COLORS, statusText, weight, weightChange } from '../../utils/format'
import { goalBand } from '../../utils/goals'
import type { Calendar, CalendarDay, CalendarWeek } from '../../types'

defineEmits<{ 'month-summary': [month: string]; 'week-summary': [monday: string] }>()

const app = useAppStore()
const sheet = useLogSheetStore()
const month = ref(monthOf(app.today))

const range = computed(() => {
  const from = calendarStart(month.value)
  return { from, to: addDays(from, 41) }
})

const store = useCalendarMonthsStore()
const error = computed(() => store.error)
// After a change the month is loaded again: the page keeps showing what it has until then.
const last = shallowRef<{ month: string; calendar: Calendar } | null>(null)
const data = computed(() => store.get(month.value) ?? (last.value?.month === month.value ? last.value.calendar : null))
watch([month, () => app.version], () => store.show(month.value), { immediate: true })
watch(() => store.get(month.value), (calendar) => { if (calendar) last.value = { month: month.value, calendar } }, { immediate: true })

function move(by: number) { month.value = addMonths(month.value, by) }
watch(() => app.today, (t, old) => { if (month.value === monthOf(old)) month.value = monthOf(t) })

const byDate = computed(() => new Map((data.value?.days ?? []).map((d) => [d.date, d])))
const byWeek = computed(() => new Map((data.value?.weeks ?? []).map((w) => [w.monday, w])))

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']

const goals = computed(() => data.value?.goals ?? [])
const shownGoals = computed(() => goals.value.filter((g) => g.start <= range.value.to && (g.end == null || g.end >= range.value.from)))

const { card, on } = useHoverCard<string>()
const hovered = computed(() => {
  const key = card.value?.key
  if (!key || !data.value) return null
  // A Monday is both a day and a week: the week's listeners say so with its element.
  const isWeek = card.value!.anchor.classList.contains('wk')
  return isWeek ? { day: null, week: byWeek.value.get(key) ?? null } : { day: byDate.value.get(key) ?? null, week: null }
})

function dayStyle(date: string, d: CalendarDay | undefined) {
  const base = { background: '#ffffff', color: '#4b5563', border: '1px solid #e5e7eb' }
  if (!d) return base
  const isToday = date === app.today
  const todayLine = `2px solid ${PENDING_COLORS.today[2]}`
  if (d.calories != null) {
    if (d.status) {
      const [bg, fg] = CALENDAR_COLORS[d.inGoal ? 'day' : 'dayOut'][d.status]
      return { backgroundColor: bg, color: fg, border: isToday ? todayLine : d.loggedAhead ? `1.5px solid ${fg}66` : '1px solid transparent' }
    }
    const [bg, fg, line] = isToday ? PENDING_COLORS.today : PENDING_COLORS.ahead
    return { backgroundColor: bg, color: fg, border: isToday ? todayLine : `1px solid ${line}` }
  }
  const [bg, fg, line] = PENDING_COLORS.recommended
  if (isToday) return { background: bg, color: fg, border: todayLine }
  return d.recommended != null ? { background: bg, color: fg, border: `1px dashed ${line}` } : base
}

function weekStyle(w: CalendarWeek | undefined) {
  const status = w?.figures.status
  if (!status) return { background: '#f3f4f6', color: '#4b5563', border: '1px solid transparent' }
  // White text on green and yellow is low contrast, as in the mockup. Kept on request.
  const [bg, fg] = CALENDAR_COLORS[w!.figures.inGoal ? 'week' : 'weekOut'][status]
  return { background: bg, color: fg, border: '1px solid transparent' }
}

// The buttons and the title carry the color of what they stand for: today like its day cell, the month like a
// week's average (months are only green or red).
const today = computed(() => data.value?.todayDay ?? last.value?.calendar.todayDay)
const todayStyle = computed(() => dayStyle(app.today, today.value))
const todayTitle = computed(() => {
  const d = today.value
  return d?.calories != null ? `${d.calories} kcal${d.status ? ', ' + statusText(d.status).toLowerCase() : ''}` : 'Not logged yet'
})
const weekButtonStyle = computed(() => {
  const w = data.value?.todayWeek ?? last.value?.calendar.todayWeek
  if (!w?.figures.status) return undefined
  const s = weekStyle(w)
  return { background: s.background, color: s.color, borderColor: 'transparent' }
})
const figures = computed(() => data.value?.months.find((m) => m.month === month.value)?.figures)
const monthStyle = computed(() => {
  const f = figures.value
  if (!f?.status) return undefined
  const [bg, fg] = CALENDAR_COLORS[f.inGoal ? 'week' : 'weekOut'][f.status]
  return { background: bg, color: fg, borderColor: 'transparent' }
})
const titleColor = computed(() => (figures.value?.status ? STATUS_COLORS[figures.value.status].text : undefined))
const monthTip = computed(() => (figures.value?.avgCalories != null ? `Average ${figures.value.avgCalories} kcal${figures.value.avgTarget != null ? `, target ${figures.value.avgTarget}` : ''}` : 'Nothing logged'))

function dayCell(date: string) {
  const d = byDate.value.get(date)
  const inMonth = monthOf(date) === month.value
  const n = Number(date.slice(8))
  const isToday = date === app.today
  const logged = d?.calories != null
  const past = d != null && date < app.today      // nothing is said about a day that is still loading

  // Under the calories: the gap to the day's target, or what a day of the current goal still owes.
  let sign = '', sub = '', suffix = ''
  if (logged && d!.gap != null) {
    if (d!.owed && d!.currentGoal) { sub = String(d!.owed); suffix = 'owed' }
    else { sign = d!.gap > 0 ? '+' : d!.gap < 0 ? '−' : ''; sub = String(Math.abs(d!.gap)) }
  } else if (!logged && isToday) sub = 'Today'

  const start = goals.value.find((g) => g.start === date)
  const end = goals.value.find((g) => g.end === date)
  const dated = goals.value.find((g) => g.goalDate === date)
  return {
    date, inMonth,
    // Days of the neighbouring months carry their month, where there is room: "26 Oct".
    number: n, of: inMonth ? '' : MONTHS[Number(date.slice(5, 7)) - 1],
    mid: logged ? kcal(d!.calories) : d?.recommended != null ? kcal(d.recommended) : past ? 'no log' : '',
    sign, sub, suffix,
    recommended: !logged && !isToday && d?.recommended != null,
    ahead: !!d?.loggedAhead,
    bar: logged && d!.owed && d!.paidBack ? Math.round((d!.paidBack / (d!.paidBack + d!.owed)) * 100) : null,
    startColor: start ? goalColor(start.number) : null,
    endColor: end ? goalColor(end.number) : dated ? goalColor(dated.number) : null,
    dashed: !end && !!dated,
    style: dayStyle(date, d),
    label: [
      longDate(date),
      isToday ? 'today' : '',
      logged ? `${d!.calories} kcal${d!.loggedAhead ? ', logged ahead' : ''}${d!.status ? ', ' + statusText(d!.status).toLowerCase() : ''}`
        : d?.recommended != null ? `recommended ${d.recommended} kcal` : 'not logged',
      logged && d!.owed ? `${d!.owed} owed` : '',
      d?.weightKg != null ? weight(d.weightKg, app.unit, true) : '',
      d?.isCheatDay ? 'cheat day' : '',
      d?.notes ? `note: ${d.notes}` : '',
    ].filter(Boolean).join(', '),
  }
}

const rows = computed(() => {
  const out = []
  for (let monday = range.value.from; monday <= range.value.to; monday = addDays(monday, 7)) {
    const w = byWeek.value.get(monday)
    const f = w?.figures
    const current = monday === mondayOf(app.today)
    const avg = f?.avgCalories
    out.push({
      monday, current,
      top: `W${isoWeek(monday)}`,
      avg: avg == null ? '' : kcal(avg),
      target: avg != null && f?.avgTarget != null ? f.avgTarget : null,
      weightText: f?.avgWeightKg == null ? '' : `${weight(f.avgWeightKg, app.unit)}${f.weightChangeKg != null ? ' ' + weightChange(f.weightChangeKg, app.unit) : ''}`,
      band: goalBand(f?.goals ?? []),
      label: [`Week ${isoWeek(monday)}`, avg == null ? 'nothing logged' : `average ${avg} kcal`, f?.status ? statusText(f.status).toLowerCase() : '', 'week summary'].filter(Boolean).join(', '),
      style: weekStyle(w),
      days: Array.from({ length: 7 }, (_, i) => dayCell(addDays(monday, i))),
    })
  }
  return out
})
</script>

<style scoped>
.cal { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 18px; display: flex; flex-direction: column; gap: 14px; }
.head { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 8px 12px; }
.title-row { display: flex; align-items: center; gap: 8px; }
h2 { margin: 0; min-width: 150px; font-size: 16px; font-weight: 600; text-align: center; white-space: nowrap; }
.month { width: 100%; min-height: 44px; border: 0; border-radius: 8px; padding: 0 8px; background: none; font: inherit; color: #1f2937; }
.month:hover { background: #f3f4f6; }
.nav { width: 44px; height: 44px; border: 1px solid #d1d5db; border-radius: 8px; background: #fff; font-size: 18px; color: #374151; }
.nav:hover { background: #f3f4f6; }
.actions { display: flex; align-items: center; gap: 8px; }
.actions button { min-height: 44px; padding: 0 16px; border: 1px solid #d1d5db; border-radius: 8px; background: #fff; font: inherit; font-weight: 600; color: #1f2937; }
.actions button:hover { filter: brightness(0.97); }
/* On another month: today's button is the way back. */
.actions button.away { box-shadow: 0 0 0 3px #bae6fd; }
button:focus-visible { outline: 2px solid #0284c7; outline-offset: 2px; }
.grid { display: grid; grid-template-columns: minmax(80px, 1.5fr) repeat(7, minmax(0, 1fr)); gap: 4px; }
.h { text-align: center; font-size: 12px; font-weight: 600; color: #4b5563; }
.cell { position: relative; min-height: 70px; min-width: 0; box-sizing: border-box; border-radius: 8px; padding: 4px 2px 8px; display: flex; flex-direction: column; align-items: center; justify-content: center; text-align: center; font: inherit; font-weight: 400; }
.cell:hover { filter: brightness(0.97); }
.top { font-size: 12px; font-weight: 600; }
.mid { font-size: 13px; font-weight: 600; }
.sub { font-size: 12px; min-height: 16px; white-space: nowrap; }
.num { position: relative; }
.suffix, .of { margin-left: 0.28em; }
.sign { position: absolute; right: 100%; font-style: normal; }
.wk .mid { font-size: 17px; font-weight: 700; }
.wk .mid small { font-size: 12px; font-weight: 600; }
.wk .sub { font-weight: 600; font-size: 11.5px; }
.narrow { display: none; }
/* Logged ahead: stripes in the cell's text color. */
.ahead { background-image: repeating-linear-gradient(135deg, color-mix(in srgb, currentColor 22%, transparent) 0 2.5px, transparent 2.5px 7px); }
.paid { position: absolute; left: 10px; right: 10px; bottom: 4px; height: 4px; border-radius: 2px; overflow: hidden; background: #ff2056; }
.paid i { display: block; height: 100%; background: #ffb900; }
/* Goal bands, with a white gap to the cell. */
.band { position: absolute; top: -1px; bottom: -1px; width: 5px; }
.band.left { left: -1px; border-radius: 8px 0 0 8px; box-shadow: 3px 0 0 #fff; }
.band.right { right: -1px; border-radius: 0 8px 8px 0; box-shadow: -3px 0 0 #fff; }
.band.dashed { width: 0; border-right: 4px dashed; }
.legend { display: flex; flex-wrap: wrap; gap: 4px 16px; font-size: 13px; color: #4b5563; list-style: none; margin: 0; padding: 0; }
.legend li { display: inline-flex; align-items: center; gap: 6px; }
.legend i { width: 12px; height: 12px; border-radius: 3px; display: inline-block; }
.legend i.dash { background: #fff; border: 1px dashed #6b7280; }
.legend i.stripes { background: repeating-linear-gradient(135deg, #973c00 0 2px, #fef3c6 2px 5px); }
.legend i.gl { width: 5px; border-radius: 1px; }
/* Narrow screens: the same layout, a little tighter. */
@media (max-width: 639px) {
  .cal { padding: 12px; }
  .actions { width: 100%; }
  .actions button { flex: 1; padding: 0 6px; font-size: 13px; }
  .grid { grid-template-columns: minmax(50px, 1.2fr) repeat(7, minmax(0, 1fr)); gap: 3px; }
  .cell { min-height: 60px; padding: 3px 0 7px; }
  .top, .mid, .sub { font-size: 10.5px; }
  .wk .mid { font-size: 13px; line-height: 1.2; }
  .wk .mid small { display: block; font-size: 10px; }
  .wk .top { font-size: 9.5px; }
  .wk .sub { display: none; }
  .wide { display: none; }
  .narrow { display: inline; }
  .paid { left: 4px; right: 4px; bottom: 3px; height: 3px; }
  .band { width: 3px; }
}
</style>
