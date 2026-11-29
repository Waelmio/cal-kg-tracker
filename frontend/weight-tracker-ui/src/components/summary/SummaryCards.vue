<template>
  <div class="cards">
    <section class="c">
      <h2>Calories</h2>
      <div class="big" :style="{ color: f.status === 'over' ? OVER : f.status === 'under' ? UNDER : undefined }">{{ kcal(f.avgCalories) }} <span class="unit">kcal average</span></div>
      <p class="short">target {{ kcal(f.avgTarget) }}</p>
      <div class="rows">
        <TileRow label="Total" :value="f.totalTarget ? `${f.totalCalories} / ${f.totalTarget}` : kcal(f.totalCalories)" />
        <TileRow label="Target" :value="kcal(f.avgTarget)" />
      </div>
    </section>

    <section class="c" data-test="paying-back">
      <h2>Paying back</h2>
      <div class="big" :style="{ color: f.saving.owed ? OVER : UNDER }">{{ f.saving.owed }}</div>
      <p class="unit">kcal owed{{ f.saving.owedDays ? ` in ${f.saving.owedDays} ${f.saving.owedDays === 1 ? 'day' : 'days'}` : '' }}</p>
      <OwedBar :spare="f.saving.spare" :paid-back="f.saving.paidBack" :owed="f.saving.owed" />
      <!-- The two spare figures also show on a phone. -->
      <div class="rows keep">
        <TileRow label="Total spared" :value="f.saving.totalSpared" :color="UNDER" />
        <TileRow label="Remaining spare" :value="f.saving.spare" :color="UNDER" />
      </div>
      <div class="rows"><TileRow label="Paid back" :value="f.saving.paidBack" color="#b45309" /></div>
    </section>

    <section class="c">
      <h2>Weight</h2>
      <div class="big">{{ weight(f.avgWeightKg, unit) }} <span class="unit">{{ unit }} average</span></div>
      <p class="short"><strong :style="{ color: tone }">{{ weightChange(f.weightChangeKg, unit) }}</strong></p>
      <div class="rows">
        <TileRow :label="`From ${previous}`">
          <span v-if="f.weightChangeKg != null" :style="{ color: tone }">{{ weightChange(f.weightChangeKg, unit) }} {{ unit }}</span><span v-else>–</span>
        </TileRow>
        <TileRow label="First → last" :value="`${weight(summary.startWeightKg, unit)} → ${weight(summary.endWeightKg, unit)}`" />
        <TileRow label="Weigh-ins" :value="f.weighIns" />
      </div>
    </section>

    <section class="c">
      <h2>Deficit</h2>
      <div class="big" :style="{ color: f.deficitKcal >= 0 ? UNDER : OVER }">{{ Math.abs(f.deficitKcal) }} <span class="unit">kcal {{ f.deficitKcal >= 0 ? 'below' : 'above' }} TDEE</span></div>
      <p class="short">{{ toUnit(Math.abs(f.deficitKg), unit).toFixed(2) }} {{ unit }} {{ f.deficitKg >= 0 ? 'lost' : 'gained' }}</p>
      <div class="rows">
        <TileRow>
          <template #label><InfoTip label="Worth about" text="7700 kcal is about 1 kg." /></template>
          {{ toUnit(Math.abs(f.deficitKg), unit).toFixed(2) }} {{ unit }} {{ f.deficitKg >= 0 ? 'lost' : 'gained' }}
        </TileRow>
        <TileRow>
          <template #label><InfoTip label="Estimated TDEE" text="From the 90 days ending with this period." /></template>
          {{ summary.tdee ? kcal(summary.tdee.kcal) : 'Not enough data' }}
        </TileRow>
        <TileRow label="Cheat days" :value="summary.cheatDays" />
      </div>
    </section>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import TileRow from '../ui/TileRow.vue'
import InfoTip from '../ui/InfoTip.vue'
import OwedBar from '../ui/OwedBar.vue'
import { kcal, weight, weightChange } from '../../utils/format'
import { weightTone } from '../../utils/goals'
import { toUnit } from '../../utils/units'
import type { Summary, WeightUnit } from '../../types'

const props = defineProps<{ summary: Summary; unit: WeightUnit; previous: string }>()
const UNDER = '#007a55'
const OVER = '#c70036'
const f = computed(() => props.summary.figures)
const tone = computed(() => weightTone(f.value.avgWeightKg, f.value.weightChangeKg, f.value.to, props.summary.goals))
</script>

<style scoped>
.cards { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 20px 24px; align-items: start; }
.c { display: flex; flex-direction: column; gap: 6px; min-width: 0; }
h2 { margin: 0; font-size: 13px; font-weight: 600; color: #4b5563; }
p { margin: 0; }
.big { font-size: 26px; font-weight: 700; line-height: 1.15; }
.unit { display: block; font-size: 13px; font-weight: 400; color: #4b5563; }
.rows { display: flex; flex-direction: column; gap: 4px; }
.rows :deep(.row) { border-top: 1px solid #f3f4f6; padding-top: 4px; font-size: 13px; flex-wrap: wrap; column-gap: 6px; gap: 0 6px; }
.short { display: none; color: #4b5563; }
@media (max-width: 799px) { .cards { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
@media (max-width: 639px) {
  .cards { gap: 12px 18px; }
  .rows { display: none; }
  .rows.keep { display: flex; }
  .short { display: block; font-size: 13px; }
}
</style>
