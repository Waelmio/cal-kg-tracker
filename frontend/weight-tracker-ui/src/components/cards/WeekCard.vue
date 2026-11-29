<template>
  <div class="cl"><span class="ct">Week {{ week }}</span><span class="ctag">{{ current ? 'planned' : '' }}</span></div>
  <template v-if="figures.avgCalories != null">
    <div class="cl">
      <span><span class="cbig">{{ figures.avgCalories }}</span> kcal average</span>
      <span v-if="figures.avgTarget != null">🎯 {{ figures.avgTarget }}</span>
    </div>
    <div class="cl"><span>Total</span><span>{{ figures.totalCalories }}{{ figures.totalTarget ? ` / ${figures.totalTarget}` : '' }}</span></div>
    <template v-if="figures.avgTarget != null">
      <OwedBar :spare="figures.saving.spare" :paid-back="figures.saving.paidBack" :owed="figures.saving.owed" />
      <div class="nums">
        <span><b style="color: #007a55">{{ figures.saving.spare }}</b>spare</span>
        <span><b style="color: #b45309">{{ figures.saving.paidBack }}</b>paid back</span>
        <span><b style="color: #c70036">{{ figures.saving.owed }}</b>owed</span>
      </div>
    </template>
  </template>
  <div v-else>Nothing logged</div>
  <div v-if="figures.avgWeightKg != null" class="cl">
    <span>Weight</span>
    <span>{{ weight(figures.avgWeightKg, unit, true) }} <strong :style="{ color: weightTone(figures.avgWeightKg, figures.weightChangeKg, figures.to, goals) }">{{ weightChange(figures.weightChangeKg, unit) }}</strong></span>
  </div>
  <div class="cfoot">Click for the week summary</div>
</template>

<script setup lang="ts">
import OwedBar from '../ui/OwedBar.vue'
import { weight, weightChange } from '../../utils/format'
import { weightTone } from '../../utils/goals'
import type { GoalSpan, Period, WeightUnit } from '../../types'

defineProps<{ week: number; current: boolean; figures: Period; goals: GoalSpan[]; unit: WeightUnit }>()
</script>

<style scoped src="./cards.css"></style>
<style scoped>
.nums { display: grid; grid-template-columns: repeat(3, 1fr); font-size: 11.5px; color: #4b5563; }
.nums b { display: block; font-size: 14px; }
</style>
