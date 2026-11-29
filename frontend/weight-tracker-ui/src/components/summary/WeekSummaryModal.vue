<template>
  <SummaryFrame
    :title="`Week ${isoWeek(monday)}`" :subtitle="subtitle" unit="week" :can-previous="canPrevious" :can-next="canNext"
    @close="$emit('close')" @move="(by) => $emit('change', addDays(monday, 7 * by))"
  >
    <!-- The month of the week's Thursday -->
    <template #actions><button type="button" class="to-month" @click="$emit('month', month)">{{ monthTitle(month).split(' ')[0] }}</button></template>

    <ErrorNote v-if="error" :message="error" :retry="reload" />

    <div v-else-if="!data" class="loading" data-test="skeleton" aria-busy="true" aria-label="Loading the week">
      <Skeleton height="150px" />
      <Skeleton height="240px" />
      <Skeleton v-for="i in 7" :key="i" height="30px" />
    </div>

    <template v-else>
      <p v-if="data.figures.loggedDays === 0" class="muted">Nothing logged in this week.</p>
      <SummaryCards :summary="data" :unit="app.unit" :previous="`W${isoWeek(addDays(monday, -7))}`" />

      <section class="perday wide">
        <h2>Calories per day, with each day's target</h2>
        <SummaryChart :bars="bars" values />
      </section>

      <div class="table wide">
        <table>
          <thead><tr><th class="l">Day</th><th>Calories</th><th>Target</th><th>Gap</th><th>Weight</th><th>Paid back</th></tr></thead>
          <tbody>
            <tr v-for="r in rows" :key="r.date" :class="{ soft: r.recommended }">
              <td class="l"><strong>{{ r.name }}</strong> <small>{{ r.tag }}</small></td>
              <td><button v-if="r.kcal != null" type="button" class="chip" :class="{ ahead: r.ahead }" :style="r.chip" :aria-label="`Edit calories of ${r.name}`" @click="sheet.open(r.date)">{{ r.kcal }}</button><button v-else type="button" class="add" :aria-label="`Log ${r.name}`" @click="sheet.open(r.date)">{{ r.date <= app.today ? 'Add' : '–' }}</button></td>
              <td>{{ kcal(r.target) }}</td>
              <td :style="{ color: r.gapColor }">{{ r.gap }}</td>
              <td><button type="button" class="kg" :class="{ add: r.weight === 'Add', none: r.weight === '–' }" :aria-label="`Edit weight of ${r.name}`" @click="sheet.open(r.date)">{{ r.weight }}</button></td>
              <td :style="{ color: r.recommended ? '#6b7280' : '#c70036' }">{{ r.paid }}</td>
            </tr>
          </tbody>
        </table>
      </div>

      <!-- Phone: one horizontal bar a day, which is also the table -->
      <ul class="days">
        <li class="dh"><span>Day</span><span class="th"><strong v-if="rows[0]?.target != null" :style="{ left: rows[0].targetPct + '%' }">{{ rows[0].target }}</strong></span><span class="r">kcal</span><span class="r">Weight</span></li>
        <li v-for="r in rows" :key="r.date">
          <button type="button" @click="sheet.open(r.date)">
            <span><strong>{{ r.name }}</strong><small :style="{ color: r.gapColor }">{{ r.gap }}</small></span>
            <span class="track">
              <span v-if="r.value != null" class="hbar" :class="{ ahead: r.ahead, rec: r.recommended }" :style="{ width: r.widthPct + '%', backgroundColor: r.recommended ? 'transparent' : r.color }"><i v-if="r.band" :style="{ left: r.band.left + '%', width: r.band.width + '%' }" /></span>
              <span v-if="r.target != null" class="mark" :style="{ left: r.targetPct + '%' }" />
              <small v-if="r.paid" :style="{ color: r.recommended ? '#6b7280' : '#c70036' }">{{ r.recommended ? r.paid : `${r.paid} paid back` }}</small>
            </span>
            <strong class="r" :style="{ color: r.textColor }">{{ r.value ?? '–' }}</strong>
            <span class="r">{{ r.weight }}</span>
          </button>
        </li>
      </ul>
    </template>
  </SummaryFrame>
</template>

<script setup lang="ts">
import { computed, toRef } from 'vue'
import SummaryFrame from './SummaryFrame.vue'
import SummaryCards from './SummaryCards.vue'
import SummaryChart from './SummaryChart.vue'
import ErrorNote from '../ui/ErrorNote.vue'
import Skeleton from '../ui/Skeleton.vue'
import { dayBars } from './chart'
import { useAppStore } from '../../stores/app'
import { useLogSheetStore } from '../../stores/logSheet'
import { useAsyncData } from '../../composables/useAsyncData'
import * as statsApi from '../../api/stats'
import { addDays, isoWeek, mondayOf, monthOf } from '../../utils/dates'
import { CALENDAR_COLORS, dayLabel, kcal, monthTitle, PENDING_COLORS, shortDate, signed, weight } from '../../utils/format'

const props = defineProps<{ monday: string }>()
defineEmits<{ close: []; change: [monday: string]; month: [month: string] }>()

const app = useAppStore()
const sheet = useLogSheetStore()
const month = computed(() => monthOf(addDays(props.monday, 3)))

const { data: loaded, error, reload } = useAsyncData(() => statsApi.getWeek(props.monday), [toRef(props, 'monday')])
// The figures of another week must not stay under this week's title while it loads.
const data = computed(() => (loaded.value?.monday === props.monday ? loaded.value : null))

const subtitle = computed(() => {
  const sunday = addDays(props.monday, 6)
  const current = props.monday === mondayOf(app.today)
  return `${shortDate(props.monday)} to ${shortDate(sunday, true)}${current ? ', planned' : ''}`
})
// Back to the first log, on to the latest day logged ahead.
const canPrevious = computed(() => !!data.value?.firstDate && mondayOf(data.value.firstDate) < props.monday)
const canNext = computed(() => props.monday < mondayOf(app.today) || (!!data.value && mondayOf(data.value.lastDate) > props.monday))

const bars = computed(() => (data.value ? dayBars(data.value.days, data.value.goals, app.today, dayLabel) : []))

const rows = computed(() => {
  const days = data.value?.days ?? []
  const max = Math.max(1, ...days.map((d) => Math.max(d.calories ?? d.recommended ?? 0, d.target ?? 0))) * 1.05
  return days.map((d, i) => {
    const bar = bars.value[i]
    const recommended = d.calories == null && d.recommended != null
    const colors = d.status ? CALENDAR_COLORS.day[d.status] : PENDING_COLORS.recommended
    const value = d.calories ?? d.recommended
    return {
      date: d.date, name: dayLabel(d.date), recommended, ahead: d.loggedAhead,
      tag: d.date === app.today ? 'today' : d.loggedAhead ? 'ahead' : '',
      kcal: value, value, target: d.target,
      chip: {
        backgroundColor: colors[0], color: colors[1],
        border: d.date === app.today ? `2px solid ${PENDING_COLORS.today[2]}` : recommended ? '1px dashed #9ca3af' : '2px solid transparent',
      },
      gap: d.gap == null ? '–' : signed(d.gap),
      gapColor: d.gap == null ? '#6b7280' : d.gap > 0 ? '#c70036' : '#007a55',
      weight: d.weightKg != null ? weight(d.weightKg, app.unit) : d.date <= app.today ? 'Add' : '–',
      // Only for a day still owing, and for what a recommended day would pay.
      paid: d.owed ? `${d.paidBack} / ${d.paidBack + d.owed}` : recommended && d.paysBack ? `Recommended: pays back ${d.paysBack}` : '',
      // Phone bar
      color: bar.color, textColor: d.status ? CALENDAR_COLORS.day[d.status][1] : '#6b7280',
      widthPct: value == null ? 0 : Math.max(0.8, (value / max) * 100),
      targetPct: d.target == null ? 0 : (d.target / max) * 100,
      band: bar.paidBack && value && d.target != null ? { left: (d.target / value) * 100, width: (bar.paidBack / value) * 100 } : null,
    }
  })
})
</script>

<style scoped>
.to-month { min-height: 44px; padding: 0 14px; border: 1px solid #d1d5db; border-radius: 8px; background: #fff; font: inherit; font-weight: 600; color: #1f2937; }
.to-month:hover { background: #f3f4f6; }
.loading { display: flex; flex-direction: column; gap: 12px; }
.muted { margin: 0; color: #4b5563; }
.perday { display: flex; flex-direction: column; gap: 8px; }
h2 { margin: 0; font-size: 13px; font-weight: 600; color: #4b5563; }
.table { overflow-x: auto; }
table { width: 100%; min-width: 600px; border-collapse: collapse; text-align: right; font-size: 13px; }
th { padding: 6px 0; font-weight: 600; color: #4b5563; }
td { height: 40px; border-top: 1px solid #e5e7eb; }
.l { text-align: left; }
td small { color: #475569; }
tr.soft { color: #6b7280; }
.chip { min-width: 54px; min-height: 30px; box-sizing: border-box; padding: 2px 8px; border-radius: 6px; font: inherit; font-weight: 600; }
.ahead { background-image: repeating-linear-gradient(135deg, rgb(124 45 18 / 0.2) 0 2.5px, transparent 2.5px 7px); }
.kg, td .add { min-width: 48px; min-height: 30px; padding: 2px 8px; border: 1px solid #e5e7eb; border-radius: 6px; background: #fff; font: inherit; color: #1f2937; }
.kg.add, td .add { border-style: dashed; color: #6b7280; }
.kg.none { border-color: transparent; color: #9ca3af; }
button:focus-visible { outline: 2px solid #0284c7; outline-offset: 1px; }
.days { display: none; margin: 0; padding: 0; list-style: none; }
.days .dh, .days button { display: grid; grid-template-columns: 56px minmax(0, 1fr) 44px 46px; column-gap: 8px; align-items: center; }
.dh { font-size: 12px; font-weight: 600; color: #4b5563; }
.th { position: relative; height: 18px; }
.th strong { position: absolute; transform: translateX(-50%); color: #1f2937; }
.days button { width: 100%; height: 58px; padding: 0; border: 0; border-top: 1px solid #e5e7eb; background: none; font: inherit; color: inherit; text-align: left; }
.days small { display: block; font-size: 11.5px; }
.days button strong { font-size: 13px; white-space: nowrap; }
.track { position: relative; height: 100%; }
.hbar { position: absolute; left: 0; top: 13px; height: 18px; border-radius: 0 4px 4px 0; box-sizing: border-box; overflow: hidden; color: #7c2d12; }
.hbar.rec { border: 1.5px dashed #9ca3af; }
.hbar i { position: absolute; top: 0; bottom: 0; background: #ffb900; }
.mark { position: absolute; top: 8px; height: 28px; margin-left: -1px; border-left: 2px solid #1f2937; }
.track small { position: absolute; left: 0; bottom: 4px; white-space: nowrap; }
.r { text-align: right; }
@media (max-width: 639px) {
  .wide { display: none; }
  .days { display: block; }
}
</style>
