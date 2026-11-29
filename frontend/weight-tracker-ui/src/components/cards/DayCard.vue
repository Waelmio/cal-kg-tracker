<template>
  <div class="cl"><span class="ct">{{ dayLabel(day.date) }} {{ shortDate(day.date).split(' ')[1] }}</span><span class="ctag">{{ tags }}</span></div>
  <div v-if="kcalShown != null" class="cl">
    <span><span class="cbig">{{ kcalShown }}</span> kcal</span>
    <span v-if="day.target != null">🎯 {{ day.target }}</span>
  </div>
  <template v-if="day.gap != null">
    <div v-if="day.gap <= 0" class="cl"><span>Spared</span><strong style="color: #007a55">{{ -day.gap }}</strong></div>
    <template v-else>
      <div v-if="day.owed" class="cl"><span>Owed</span><strong style="color: #c70036">{{ day.owed }}</strong></div>
      <OwedBar :paid-back="day.paidBack" :owed="day.owed" />
      <div>{{ day.paidBack }} / {{ day.gap }} paid back</div>
    </template>
  </template>
  <div v-else-if="day.paysBack">Pays back {{ day.paysBack }}</div>
  <div v-if="day.weightKg != null" class="cl">
    <span>Weight</span>
    <span>{{ weight(day.weightKg, unit, true) }} <strong :style="{ color: weightTone(day.weightKg, day.weightChangeKg, day.date, goals) }">{{ weightChange(day.weightChangeKg, unit) }}</strong></span>
  </div>
  <div v-if="day.notes" class="cnote">"{{ day.notes }}"</div>
  <div v-for="e in events" :key="e.text" class="cev" :style="{ borderColor: goalColor(e.goal) }">{{ e.text }}</div>
  <div v-if="day.previousTarget != null" class="cev" style="border-color: #0284c7">🎯 New target: {{ day.previousTarget }} → {{ day.target }}</div>
  <div class="cfoot">{{ day.calories == null && day.recommended != null ? 'Click to log it' : 'Click to edit the day' }}</div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import OwedBar from '../ui/OwedBar.vue'
import { dayLabel, goalColor, shortDate, weight, weightChange } from '../../utils/format'
import { goalEvents, weightTone } from '../../utils/goals'
import type { CalendarDay, GoalSpan, WeightUnit } from '../../types'

const props = defineProps<{ day: CalendarDay; goals: GoalSpan[]; unit: WeightUnit }>()
const kcalShown = computed(() => props.day.calories ?? props.day.recommended)
const tags = computed(() => [
  props.day.loggedAhead ? 'logged ahead' : '',
  props.day.calories == null && props.day.recommended != null ? 'recommended' : '',
  props.day.calories === 0 ? 'fasting' : '',
  props.day.isCheatDay ? 'cheat day' : '',
].filter(Boolean).join(', '))
const events = computed(() => goalEvents(props.day.date, props.goals, props.unit))
</script>

<style scoped src="./cards.css"></style>
