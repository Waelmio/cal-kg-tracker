<template>
  <div class="chart">
    <div class="plots" :style="columns">
      <div v-for="(b, i) in cols" :key="b.key" class="col">
        <div
          v-if="b.height != null" class="bar" :class="{ ahead: b.ahead, rec: b.recommended }"
          :style="{ height: b.height + '%', backgroundColor: b.recommended ? 'transparent' : b.color, color: '#7c2d12' }"
        >
          <i v-if="b.band" :style="{ bottom: b.band.bottom + '%', height: b.band.height + '%', background: b.bandColor }" />
        </div>
        <template v-if="b.targetPct != null">
          <span class="tgt" :style="{ bottom: b.targetPct + '%' }" />
          <!-- The target is written where each run of it starts: in the margin for the first, then above the line. -->
          <span v-if="b.tag" class="tag" :class="b.tag" :style="{ bottom: b.targetPct + '%' }">{{ b.target }}</span>
        </template>
        <span v-if="values && b.value != null" class="val" :class="{ rec: b.recommended }" :style="{ bottom: b.height + '%' }">{{ b.value }}</span>
        <template v-if="!values">
          <button
            type="button" class="hit" :aria-label="b.tip" @mouseenter="shown = i" @mouseleave="shown = null"
            @focus="shown = i" @blur="shown = null" @click="shown = i" @keydown.esc.stop="shown = null"
          />
          <span v-if="shown === i && b.value != null" class="box" :style="{ bottom: Math.max(b.height ?? 0, b.targetPct ?? 0) + '%' }">{{ b.value }}</span>
        </template>
      </div>
    </div>
    <div class="plots under" :style="columns">
      <div v-for="(b, i) in cols" :key="b.key" class="foot">
        <span class="x" :class="{ now: b.now, sparse: cols.length > 14 && i % 7 !== 0 }">{{ b.label }}</span>
        <span class="goal" :style="{ background: goalBand(b.goals, '90deg') }" />
      </div>
    </div>
    <ul class="legend">
      <li><i :style="{ background: STATUS_COLORS.under.solid }" />Under target</li>
      <li><i :style="{ background: STATUS_COLORS.balanced.solid }" />Over, paid back</li>
      <li><i :style="{ background: STATUS_COLORS.over.solid }" />Over, owed</li>
      <li><i class="line" />Target</li>
      <li v-for="n in goalNumbers" :key="n"><i class="gl" :style="{ background: goalColor(n) }" />Goal {{ n }}</li>
    </ul>
  </div>
</template>

<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { goalColor, STATUS_COLORS } from '../../utils/format'
import { goalBand } from '../../utils/goals'
import type { ChartBar } from './chart'

const props = defineProps<{
  bars: ChartBar[]
  /** Writes each value above its bar; otherwise it shows in a box on hover, focus or tap. */
  values?: boolean
}>()

const shown = ref<number | null>(null)
watch(() => props.bars, () => { shown.value = null })

const columns = computed(() => ({ gridTemplateColumns: `repeat(${props.bars.length}, minmax(0, 1fr))` }))
const goalNumbers = computed(() => [...new Set(props.bars.flatMap((b) => b.goals))].sort((a, b) => a - b))

const cols = computed(() => {
  // Room above the tallest bar for its value.
  const max = Math.max(1, ...props.bars.map((b) => Math.max(b.value ?? 0, b.target ?? 0))) * 1.14
  const pct = (n: number) => Math.round((n / max) * 10000) / 100
  return props.bars.map((b, i) => ({
    ...b,
    height: b.value == null ? null : Math.max(1, pct(b.value)),
    targetPct: b.target == null ? null : pct(b.target),
    tag: b.target == null || (i > 0 && props.bars[i - 1].target === b.target) ? null : i === 0 ? 'margin' : 'above',
    // The part paid back of a day still owing: a band just above the target, relative to the bar.
    band: b.paidBack && b.value && b.target != null
      ? { bottom: (b.target / b.value) * 100, height: (b.paidBack / b.value) * 100 }
      : null,
  }))
})
</script>

<style scoped>
.chart { display: flex; flex-direction: column; }
.plots { display: grid; padding-left: 40px; }
.col { position: relative; height: 220px; border-bottom: 1px solid #6b7280; }
.bar { position: absolute; bottom: 0; left: 50%; transform: translateX(-50%); width: min(30px, 62%); border-radius: 4px 4px 0 0; box-sizing: border-box; overflow: hidden; }
.bar i { position: absolute; left: 0; right: 0; }
.bar.ahead { background-image: repeating-linear-gradient(135deg, color-mix(in srgb, currentColor 22%, transparent) 0 2.5px, transparent 2.5px 7px); }
.bar.rec { border: 1.5px dashed #9ca3af; }
.tgt { position: absolute; left: 0; right: 0; height: 2px; margin-bottom: -1px; background: #1f2937; z-index: 1; }
.tag { position: absolute; z-index: 3; font-size: 11.5px; font-weight: 700; line-height: 16px; white-space: nowrap; pointer-events: none; }
.tag.margin { right: calc(100% + 4px); transform: translateY(50%); }
.tag.above { left: 2px; margin-bottom: 2px; background: #fff; padding: 0 2px; }
.val { position: absolute; left: 50%; transform: translateX(-50%); z-index: 2; margin-bottom: 4px; padding: 0 3px; border-radius: 3px; background: #fff; font-size: 12px; font-weight: 600; line-height: 16px; white-space: nowrap; }
.val.rec { color: #6b7280; }
.hit { position: absolute; inset: 0; z-index: 4; width: 100%; padding: 0; border: 0; background: transparent; }
.hit:hover { background: rgb(31 41 55 / 0.05); }
.hit:focus-visible { outline: 2px solid #0284c7; }
.box { position: absolute; left: 50%; transform: translateX(-50%); z-index: 5; margin-bottom: 6px; padding: 3px 8px; border-radius: 6px; background: #1f2937; color: #fff; font-size: 13px; font-weight: 700; white-space: nowrap; pointer-events: none; }
.under .foot { display: flex; flex-direction: column; align-items: center; gap: 3px; padding-top: 4px; min-width: 0; }
.x { font-size: 11.5px; color: #4b5563; white-space: nowrap; line-height: 16px; }
.x.now { color: #0369a1; font-weight: 700; }
.goal { width: 100%; height: 4px; }
.legend { display: flex; flex-wrap: wrap; gap: 4px 16px; margin: 10px 0 0; padding: 0; list-style: none; font-size: 13px; color: #4b5563; }
.legend li { display: inline-flex; align-items: center; gap: 6px; }
.legend i { width: 12px; height: 12px; border-radius: 3px; display: inline-block; }
.legend i.line { height: 2px; border-radius: 0; background: #1f2937; }
.legend i.gl { height: 4px; border-radius: 1px; }
@media (max-width: 639px) {
  .plots { padding-left: 32px; }
  .col { height: 170px; }
  .tag { font-size: 10.5px; }
  .x.sparse { visibility: hidden; }
}
</style>
