<template>
  <SummaryFrame
    :title="title" unit="month" :can-previous="canPrevious" :can-next="canNext"
    @close="$emit('close')" @move="(by) => $emit('change', addMonths(month, by))"
  >
    <ErrorNote v-if="error" :message="error" :retry="reload" />

    <div v-else-if="!data" class="loading" data-test="skeleton" aria-busy="true" :aria-label="`Loading ${title}`">
      <Skeleton height="150px" />
      <Skeleton height="240px" />
      <Skeleton v-for="i in 6" :key="i" height="30px" />
    </div>

    <template v-else>
      <p v-if="data.figures.loggedDays === 0" class="muted">Nothing logged in {{ title }}.</p>
      <SummaryCards :summary="data" :unit="app.unit" :previous="monthName(addMonths(month, -1))" />

      <section class="perday">
        <div class="head">
          <h2>{{ mode === 'days' ? "Calories per day, with each day's target" : "Average calories per week, with each week's target" }}</h2>
          <div class="seg" role="group" aria-label="Chart">
            <button type="button" :aria-pressed="mode === 'days'" @click="mode = 'days'">Days</button>
            <button type="button" :aria-pressed="mode === 'weeks'" @click="mode = 'weeks'">Weeks</button>
          </div>
        </div>
        <SummaryChart :bars="bars" />
      </section>

      <div class="table">
        <table>
          <thead><tr><th class="l">Week</th><th>Average</th><th>Target</th><th>Gap</th><th>Owed</th><th>Deficit</th><th>Weight</th><th /></tr></thead>
          <tbody>
            <tr v-for="w in rows" :key="w.monday" class="open" @click="$emit('week', w.monday)">
              <td class="l"><span class="band" :style="{ background: w.band }" /><span class="dot" :style="{ background: w.dot }" /><strong>W{{ w.isoWeek }}</strong> <span class="muted">{{ shortDate(w.monday) }}</span></td>
              <td><strong>{{ kcal(w.figures.avgCalories) }}</strong></td>
              <td>{{ kcal(w.figures.avgTarget) }}</td>
              <td :style="{ color: w.figures.gap > 0 ? OVER : UNDER }">{{ w.figures.loggedDays ? signed(w.figures.gap) : '–' }}</td>
              <td :style="{ color: OVER }">{{ w.owed || '' }}</td>
              <td>{{ w.figures.loggedDays ? w.figures.deficitKcal : '–' }}</td>
              <td>{{ weight(w.figures.avgWeightKg, app.unit) }} <strong :style="{ color: w.tone }">{{ weightChange(w.figures.weightChangeKg, app.unit) }}</strong></td>
              <td><button type="button" class="go" :aria-label="`Week ${w.isoWeek} summary`" @click.stop="$emit('week', w.monday)">›</button></td>
            </tr>
          </tbody>
        </table>
      </div>
      <!-- Phone: the weeks as a list -->
      <ul class="list">
        <li v-for="w in rows" :key="w.monday">
          <button type="button" @click="$emit('week', w.monday)">
            <span class="band" :style="{ background: w.band }" />
            <span><strong><span class="dot" :style="{ background: w.dot }" />W{{ w.isoWeek }}</strong><small>{{ shortDate(w.monday) }}</small></span>
            <span><strong>{{ kcal(w.figures.avgCalories) }}</strong> <small class="in">/ {{ kcal(w.figures.avgTarget) }}</small><small v-if="w.owed" :style="{ color: OVER }">{{ w.owed }} owed</small></span>
            <span class="r">{{ weight(w.figures.avgWeightKg, app.unit) }}<small :style="{ color: w.tone }">{{ weightChange(w.figures.weightChangeKg, app.unit) }}</small></span>
            <span aria-hidden="true">›</span>
          </button>
        </li>
      </ul>
      <p class="muted">Weeks are full weeks, as in the calendar. The cards count {{ monthName(month) }} only.</p>
    </template>
  </SummaryFrame>
</template>

<script setup lang="ts">
import { computed, ref, toRef } from 'vue'
import SummaryFrame from './SummaryFrame.vue'
import SummaryCards from './SummaryCards.vue'
import SummaryChart from './SummaryChart.vue'
import ErrorNote from '../ui/ErrorNote.vue'
import Skeleton from '../ui/Skeleton.vue'
import { dayBars, weekBars } from './chart'
import { useAppStore } from '../../stores/app'
import { useAsyncData } from '../../composables/useAsyncData'
import * as statsApi from '../../api/stats'
import { addMonths, monthOf } from '../../utils/dates'
import { kcal, monthTitle, shortDate, signed, STATUS_COLORS, weight, weightChange } from '../../utils/format'
import { goalBand, weightTone } from '../../utils/goals'

const props = defineProps<{ month: string }>()
defineEmits<{ close: []; change: [month: string]; week: [monday: string] }>()

const app = useAppStore()
const UNDER = '#007a55'
const OVER = '#c70036'
const title = computed(() => monthTitle(props.month))
const monthName = (m: string) => monthTitle(m).split(' ')[0]
const mode = ref<'days' | 'weeks'>('days')

const { data: loaded, error, reload } = useAsyncData(() => statsApi.getMonth(props.month), [toRef(props, 'month')])
// The figures of another month must not stay under this month's title while it loads.
const data = computed(() => (loaded.value?.month === props.month ? loaded.value : null))

// Back to the first log, on to the latest day logged ahead.
const canPrevious = computed(() => !!data.value?.firstDate && monthOf(data.value.firstDate) < props.month)
const canNext = computed(() => props.month < monthOf(app.today) || (!!data.value && monthOf(data.value.lastDate) > props.month))

const bars = computed(() => {
  const m = data.value
  if (!m) return []
  return mode.value === 'days' ? dayBars(m.days, m.goals, app.today, (d) => String(Number(d.slice(8)))) : weekBars(m.weeks, app.today)
})

const rows = computed(() => (data.value?.weeks ?? []).map((w) => ({
  ...w,
  band: goalBand(w.figures.goals),
  dot: w.figures.status ? STATUS_COLORS[w.figures.status].solid : 'transparent',
  // What an older goal owes can't be paid back any more: left blank.
  owed: w.figures.saving.currentGoal ? w.figures.saving.owed : 0,
  tone: weightTone(w.figures.avgWeightKg, w.figures.weightChangeKg, w.figures.to, data.value!.goals),
})))
</script>

<style scoped>
.loading { display: flex; flex-direction: column; gap: 12px; }
.muted { margin: 0; color: #4b5563; font-weight: 400; }
.perday { display: flex; flex-direction: column; gap: 8px; }
.head { display: flex; justify-content: space-between; align-items: center; gap: 8px; }
h2 { margin: 0; font-size: 13px; font-weight: 600; color: #4b5563; }
.seg { display: flex; flex: none; }
.seg button { min-height: 36px; padding: 0 14px; border: 1px solid #d1d5db; background: #fff; font: inherit; font-weight: 600; color: #1f2937; }
.seg button:first-child { border-radius: 8px 0 0 8px; }
.seg button:last-child { border-radius: 0 8px 8px 0; border-left: 0; }
.seg button[aria-pressed='true'] { background: #1f2937; border-color: #1f2937; color: #fff; }
.table { overflow-x: auto; }
table { width: 100%; min-width: 620px; border-collapse: collapse; text-align: right; }
th { padding: 6px 0; font-weight: 600; font-size: 13px; color: #4b5563; }
td { height: 36px; border-top: 1px solid #e5e7eb; }
.l { text-align: left; }
tr.open { cursor: pointer; }
tr.open:hover { background: #f9fafb; }
.band { display: inline-block; width: 5px; height: 22px; border-radius: 3px; vertical-align: middle; margin-right: 8px; }
.dot { display: inline-block; width: 9px; height: 9px; border-radius: 50%; margin-right: 6px; }
.go { width: 32px; height: 32px; border: 0; background: none; font: inherit; font-size: 18px; color: #6b7280; }
button:focus-visible { outline: 2px solid #0284c7; }
.list { display: none; margin: 0; padding: 0; list-style: none; }
.list button { display: grid; grid-template-columns: 5px 56px minmax(0, 1fr) 70px 10px; column-gap: 10px; align-items: center; width: 100%; min-height: 54px; padding: 0; border: 0; border-top: 1px solid #e5e7eb; background: none; font: inherit; color: inherit; text-align: left; }
.list .band { height: 34px; margin: 0; }
.list small { display: block; font-size: 12px; color: #6b7280; }
.list small.in { display: inline; }
.list .r { text-align: right; }
@media (max-width: 639px) {
  .table { display: none; }
  .list { display: block; }
}
</style>
