<template>
  <section class="card" aria-labelledby="avg-title">
    <div class="top">
      <div class="title">
        <h2 id="avg-title">Average calories</h2>
        <div class="seg" role="group" aria-label="Period">
          <button v-for="m in modes" :key="m.value" type="button" :aria-pressed="mode === m.value" @click="mode = m.value">{{ m.label }}</button>
        </div>
      </div>
      <ul class="legend">
        <li><i :style="{ background: STATUS_COLORS.under.solid }" />Under target</li>
        <li><i :style="{ background: STATUS_COLORS.balanced.solid }" />Over, paid back</li>
        <li><i :style="{ background: STATUS_COLORS.over.solid }" />Over, owed</li>
        <li v-for="n in goalNumbers" :key="n"><i class="gl" :style="{ background: goalColor(n) }" />Goal {{ n }}</li>
      </ul>
    </div>

    <ErrorNote v-if="error" :message="error" :retry="reload" />
    <div v-else-if="!data" class="scroll" data-test="skeleton" aria-busy="true" aria-label="Loading the averages">
      <div class="bars" :style="{ minWidth: count * 54 + 'px', gridTemplateColumns: `repeat(${count}, minmax(0, 1fr))` }">
        <div v-for="i in count" :key="i" class="col">
          <div class="half up"><Skeleton v-if="i % 3" width="24px" :height="`${24 + ((i * 17) % 40)}px`" radius="4px 4px 0 0" /></div>
          <div class="half down"><Skeleton v-if="!(i % 3)" width="24px" :height="`${24 + ((i * 13) % 40)}px`" radius="0 0 4px 4px" /></div>
          <div class="texts"><Skeleton width="36px" height="18px" /><Skeleton width="28px" height="12px" /><Skeleton width="44px" height="12px" /></div>
        </div>
      </div>
    </div>
    <p v-else-if="bars.length === 0" class="empty">Nothing logged yet.</p>

    <div v-else class="scroll">
      <div class="chart" :style="{ minWidth: bars.length * 58 + 52 + 'px' }">
        <!-- The zero line -->
        <span class="zero">Target</span>
        <div class="bars" :style="{ gridTemplateColumns: `repeat(${bars.length}, minmax(0, 1fr))` }">
          <!-- A week or a month opens its summary. -->
          <button
            v-for="b in bars" :key="b.from" type="button" class="col" :aria-label="b.tip" v-on="b.month ? {} : on(b.from)"
            @click="b.month ? $emit('month-summary', b.month) : $emit('week-summary', b.from)"
          >
            <span class="half up"><span class="lbl">{{ b.upLabel }}</span><span class="bar top" :style="{ height: b.up + 'px', background: b.color }" /></span>
            <span class="half down"><span class="bar bottom" :style="{ height: b.down + 'px', background: b.color }" /><span class="lbl">{{ b.downLabel }}</span></span>
            <span class="avg">{{ b.avg }}<small v-if="b.target != null" :class="{ changed: b.changed }">/ {{ b.target }}</small></span>
            <span class="name">{{ b.name }}</span>
            <span class="wt">{{ b.weight }}</span>
            <span class="wt" :style="{ color: b.tone }">{{ b.change }}</span>
            <span class="goal" :style="{ background: b.band }" />
          </button>
        </div>
      </div>
    </div>
    <HoverCard v-if="card && hovered" :anchor="card.anchor">
      <WeekCard :week="isoWeek(hovered.from)" :current="hovered.from === mondayOf(app.today)" :figures="hovered" :goals="[]" :unit="app.unit" />
    </HoverCard>
  </section>
</template>

<script setup lang="ts">
import { computed, ref } from 'vue'
import ErrorNote from '../ui/ErrorNote.vue'
import Skeleton from '../ui/Skeleton.vue'
import HoverCard from '../ui/HoverCard.vue'
import WeekCard from '../cards/WeekCard.vue'
import { useHoverCard } from '../../composables/useHoverCard'
import { useAppStore } from '../../stores/app'
import { useAsyncData } from '../../composables/useAsyncData'
import * as statsApi from '../../api/stats'
import { isoWeek, mondayOf } from '../../utils/dates'
import { goalColor, kcal, monthTitle, STATUS_COLORS, weight, weightChange } from '../../utils/format'
import { goalBand } from '../../utils/goals'

defineEmits<{ 'month-summary': [month: string]; 'week-summary': [monday: string] }>()

const app = useAppStore()
const modes = [{ value: 'week', label: 'Weekly' }, { value: 'month', label: 'Monthly' }] as const
const mode = ref<'week' | 'month'>('week')

const count = computed(() => (mode.value === 'week' ? 14 : 6))
const { data: loaded, error, reload } = useAsyncData(async () => {
  const asked = mode.value
  return { mode: asked, periods: await statsApi.getPeriods(asked, count.value) }
}, [mode])
// Weeks must not be drawn as months while the months load, or the other way round.
const data = computed(() => (loaded.value?.mode === mode.value ? loaded.value.periods : null))

// Pixels per kcal of gap. The half height is 96 px with the label on top, so a big gap scales every bar down.
const ROOM = 74
const scale = computed(() => {
  const largest = Math.max(1, ...shown.value.map((p) => Math.abs(p.avgCalories! - (p.avgTarget ?? p.avgCalories!))))
  return Math.min(mode.value === 'week' ? 0.45 : 0.34, ROOM / largest)
})
const shown = computed(() => (data.value ?? []).filter((p) => p.loggedDays > 0 && p.avgCalories != null))

const goalNumbers = computed(() => [...new Set(shown.value.flatMap((p) => p.goals))].sort((a, b) => a - b))
const { card, on } = useHoverCard<string>()
const hovered = computed(() => (mode.value === 'week' ? shown.value.find((p) => p.from === card.value?.key) : undefined))

const bars = computed(() =>
  shown.value
    .map((p, i, all) => {
      // Without a target there is no gap to draw, but the average is still worth showing.
      const gap = p.avgTarget == null ? null : p.avgCalories! - p.avgTarget
      const h = gap == null ? 0 : Math.max(2, Math.round(Math.abs(gap) * scale.value))
      const over = gap != null && gap > 0
      const c = STATUS_COLORS[p.status ?? 'under']
      const sofar = p.to >= app.today && p.from <= app.today
      const name = (mode.value === 'week' ? `W${isoWeek(p.from)}` : monthTitle(p.from.slice(0, 7)).slice(0, 3)) + (sofar ? ' so far' : '')
      return {
        from: p.from, month: mode.value === 'month' ? p.from.slice(0, 7) : null, color: p.inGoal ? c.solid : c.light,
        up: over ? h : 0, down: over ? 0 : h,
        upLabel: over ? `+${gap}` : '', downLabel: over || gap == null ? '' : gap === 0 ? '0' : `−${Math.abs(gap)}`,
        avg: kcal(p.avgCalories), name,
        target: p.avgTarget, changed: i > 0 && all[i - 1].avgTarget !== p.avgTarget,
        band: goalBand(p.goals, '90deg'),
        // Green toward the goal: here, down.
        tone: !p.weightChangeKg ? undefined : p.weightChangeKg < 0 ? '#007a55' : '#c70036',
        weight: p.avgWeightKg == null ? '' : `${weight(p.avgWeightKg, app.unit, true)}`,
        change: p.weightChangeKg == null ? '' : weightChange(p.weightChangeKg, app.unit),
        tip: `${name}: average ${p.avgCalories}, ${p.avgTarget == null ? 'no target' : `target ${p.avgTarget}`}${mode.value === 'month' ? '. Open the month summary' : '. Open the week summary'}`,
      }
    }),
)
</script>

<style scoped>
.card { background: #fff; border: 1px solid #e5e7eb; border-radius: 12px; padding: 18px; display: flex; flex-direction: column; gap: 14px; }
.top { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: baseline; gap: 4px 16px; }
.title { display: flex; flex-wrap: wrap; align-items: center; gap: 8px 16px; }
h2 { margin: 0; font-size: 16px; font-weight: 600; }
.seg { display: flex; gap: 4px; }
.seg button { min-height: 44px; padding: 0 14px; border: 1px solid #d1d5db; background: #fff; border-radius: 8px; cursor: pointer; }
.seg button[aria-pressed='true'] { background: #0369a1; color: #fff; border-color: #0369a1; }
.legend { display: flex; flex-wrap: wrap; gap: 4px 16px; font-size: 13px; color: #4b5563; list-style: none; margin: 0; padding: 0; }
.legend li { display: inline-flex; align-items: center; gap: 6px; }
.legend i { width: 10px; height: 10px; border-radius: 2px; display: inline-block; }
.legend i.light { background: linear-gradient(90deg, #a4f4cf 50%, #ffccd3 50%); }
.legend i.gl { height: 4px; }
.scroll { overflow-x: auto; }
.chart { position: relative; padding-left: 48px; }
.zero { position: absolute; left: 0; top: 88px; font-size: 12px; font-weight: 600; }
.bars { display: grid; }
.col { display: flex; flex-direction: column; align-items: center; text-align: center; border: 0; border-radius: 8px; padding: 0; background: none; font: inherit; color: inherit; }
.col:hover { background: #f3f4f6; }
.col:focus-visible { outline: 2px solid #0284c7; outline-offset: -2px; }
.half { width: 100%; height: 96px; display: flex; flex-direction: column; align-items: center; }
.half.up { justify-content: flex-end; border-bottom: 1px solid #6b7280; }
.texts { display: flex; flex-direction: column; align-items: center; gap: 5px; padding-top: 4px; height: 84px; box-sizing: border-box; }
.bar { width: 24px; }
.bar.top { border-radius: 4px 4px 0 0; }
.bar.bottom { border-radius: 0 0 4px 4px; }
.lbl { font-size: 12px; color: #374151; }
.avg { font-size: 15px; font-weight: 700; white-space: nowrap; }
.avg small { display: block; font-size: 11px; font-weight: 400; color: #6b7280; }
.avg small.changed { color: #1f2937; font-weight: 700; }
.name, .wt { font-size: 12px; color: #4b5563; min-height: 18px; }
.wt { white-space: nowrap; }
.goal { width: 100%; height: 4px; margin-top: 4px; }
.empty { color: #4b5563; margin: 0; }
</style>
