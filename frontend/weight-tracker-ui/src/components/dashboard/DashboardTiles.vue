<template>
  <div class="grid">
    <!-- Today -->
    <Tile title="Today">
      <template v-if="!s.day" #sub><p class="tile-sub">No calorie target. Set one on the Goals page to get a recommendation.</p></template>
      <template v-if="today" #value>
        <div class="big" :style="{ color: today.color }">{{ today.number }} <span class="unit" :class="{ long: overTarget }">{{ today.text }}</span></div>
      </template>
      <template v-if="s.day" #sub>
        <Meter :eaten="s.day.eaten" :recommended="s.day.recommended" :target="s.day.target" :paid-back="s.day.paidBack" :owed="s.day.owed" :show-target="overTarget" />
      </template>
      <template v-if="s.day">
        <TileRow label="Eaten" :value="s.day.eaten == null ? '–' : kcal(s.day.eaten)" />
        <TileRow label="Recommended" :value="kcal(s.day.recommended)" />
        <TileRow v-if="overTarget" label="Target" :value="kcal(s.day.target)" />
      </template>
    </Tile>

    <OwedTile :paying-back="s.payingBack" />

    <!-- Weight -->
    <Tile title="Weight">
      <template v-if="s.weight.kg != null" #value>
        <div class="big">{{ weight(s.weight.kg, unit) }} <span class="unit">{{ unit }}, {{ s.weight.isAverage ? '7-day average' : 'last weigh-in' + (s.weight.date ? ', ' + shortDate(s.weight.date) : '') }}</span></div>
      </template>
      <template #sub>
        <p class="tile-sub">{{ s.weight.kg == null ? 'No weigh-ins yet. Log your weight to see your average and pace.' : s.weight.paceKgPerWeek == null ? 'Not enough weigh-ins' : `From ${s.weight.paceWeighIns} weigh-ins over 28 days` }}</p>
      </template>
      <template v-if="s.weight.kg != null">
        <TileRow>
          <template #label><InfoTip label="Pace" text="Trend of your weigh-ins over the last 28 days." /></template>
          <span v-if="s.weight.paceKgPerWeek != null" :style="{ color: paceColor }">{{ weightChange(s.weight.paceKgPerWeek, unit, 2) }} {{ unit }} a week</span>
          <span v-else>–</span>
        </TileRow>
        <TileRow v-if="s.weight.bmi != null" label="BMI" :value="s.weight.bmi" />
      </template>
    </Tile>

    <!-- Streak -->
    <Tile>
      <template #title><InfoTip label="🔥 On Target Streak 🔥" text="The longest recent period that averages on target." /></template>
      <template #value>
        <div class="big" :style="{ color: s.streak.days > 0 ? UNDER : undefined }">{{ s.streak.days }} <span class="unit">{{ s.streak.days === 1 ? 'day' : 'days' }} your average reaches the target</span></div>
      </template>
      <template #sub><p class="tile-sub" :class="{ blocked: s.streak.blockedBy }">{{ streakLine }}</p></template>
      <div v-for="r in s.streak.rows" :key="r.days" class="srow">
        <span class="muted">Last {{ r.days }} days</span>
        <strong class="r">{{ kcal(r.avgCalories) }}</strong>
        <strong class="r" :style="{ color: r.avgGap == null ? undefined : r.avgGap > 0 ? OVER : UNDER }">{{ r.avgGap == null ? '–' : signed(r.avgGap) }}</strong>
      </div>
    </Tile>

    <!-- Weekly deficit -->
    <Tile title="Weekly deficit">
      <template v-if="s.deficits.weekly.loggedDays > 0" #value>
        <div class="big" :style="{ color: s.deficits.weekly.kcal >= 0 ? UNDER : OVER }">{{ kcal(Math.abs(s.deficits.weekly.kcal)) }} <span class="unit"><InfoTip :label="s.deficits.weekly.kcal >= 0 ? 'kcal below TDEE' : 'kcal above TDEE'" text="What you burned minus what you ate." /></span></div>
      </template>
      <template #sub><p class="tile-sub">{{ s.deficits.weekly.loggedDays === 0 ? 'No days logged this week yet' : `${s.deficits.weekly.loggedDays} ${s.deficits.weekly.loggedDays === 1 ? 'day' : 'days'} logged` }}</p></template>
      <template v-if="s.deficits.weekly.loggedDays > 0">
        <TileRow>
          <template #label><InfoTip label="Worth about" text="7700 kcal is about 1 kg." /></template>
          {{ toUnit(Math.abs(s.deficits.weekly.kg), unit).toFixed(2) }} {{ unit }} {{ s.deficits.weekly.kg >= 0 ? 'lost' : 'gained' }}
        </TileRow>
        <TileRow v-if="s.deficits.weekly.expectedKcal != null">
          <template #label><InfoTip label="Expected by end of this week" text="If you eat what is recommended every day." /></template>
          {{ kcal(s.deficits.weekly.expectedKcal) }}
        </TileRow>
        <TileRow>
          <template #label><InfoTip label="Against target" text="Compared with your calorie target." /></template>
          <span :style="{ color: s.week.gap > 0 ? OVER : UNDER }">{{ Math.abs(s.week.gap) }} {{ s.week.gap > 0 ? 'over' : 'under' }}</span>
        </TileRow>
      </template>
    </Tile>

    <!-- Overall deficit -->
    <Tile title="Overall deficit">
      <template v-if="o.loggedDays > 0" #value>
        <div class="big" :style="{ color: o.kcal >= 0 ? UNDER : OVER }">{{ kcal(Math.abs(o.kcal)) }} <span class="unit">{{ o.kcal >= 0 ? 'kcal below TDEE' : 'kcal above TDEE' }}</span></div>
      </template>
      <template #sub>
        <p class="tile-sub">{{ o.loggedDays === 0 ? `No logged days ${o.sinceGoalStart ? 'since the goal started' : 'in the last four full weeks'}` : o.sinceGoalStart ? `${o.loggedDays} / ${o.totalDays} days logged since ${shortDate(o.since, o.since.slice(0, 4) !== s.today.slice(0, 4))}` : `${o.loggedDays} / ${o.totalDays} days logged, last four full weeks` }}</p>
      </template>
      <template v-if="o.loggedDays > 0">
        <TileRow>
          <template #label><InfoTip label="Worth about" text="7700 kcal is about 1 kg." /></template>
          {{ toUnit(Math.abs(o.kg), unit).toFixed(2) }} {{ unit }} {{ o.kg >= 0 ? 'lost' : 'gained' }}
        </TileRow>
        <TileRow>
          <template #label><InfoTip label="Against target" text="Compared with your calorie target." /></template>
          <span :style="{ color: o.gapKcal > 0 ? OVER : UNDER }">{{ Math.abs(o.gapKcal) }} {{ o.gapKcal > 0 ? 'over' : 'under' }}</span>
        </TileRow>
      </template>
    </Tile>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import Tile from '../ui/Tile.vue'
import TileRow from '../ui/TileRow.vue'
import InfoTip from '../ui/InfoTip.vue'
import Meter from '../ui/Meter.vue'
import OwedTile from './OwedTile.vue'
import { dayLabel, kcal, shortDate, signed, weight, weightChange } from '../../utils/format'
import { toUnit } from '../../utils/units'
import type { DashboardStats, WeightUnit } from '../../types'

const props = defineProps<{ stats: DashboardStats; unit: WeightUnit }>()
const s = computed(() => props.stats)
const o = computed(() => props.stats.deficits.overall)

// The same emerald and red the previous dashboard used for good and bad values.
const UNDER = '#10b981'
const OVER = '#ef4444'
const overTarget = computed(() => (s.value.day?.eaten ?? 0) > (s.value.day?.target ?? 0))

/** What is left of the recommendation, then how far over it. Over the target: what was eaten, with what that means. */
const today = computed(() => {
  const d = s.value.day
  if (!d) return null
  const eaten = d.eaten ?? 0
  if (eaten > d.target) {
    return d.owed
      ? { number: eaten, text: `${d.owed} owed${d.paidBack ? `, ${d.paidBack} paid back` : ''}`, color: '#c70036' }
      : { number: eaten, text: `${eaten - d.target} over target, paid back`, color: '#b45309' }
  }
  return eaten > d.recommended
    ? { number: eaten - d.recommended, text: 'over recommended', color: '#1f2937' }
    : { number: d.recommended - eaten, text: 'kcal left', color: UNDER }
})
const streakLine = computed(() => {
  const k = s.value.streak
  if (k.blockedBy) return `Blocked by ${dayLabel(k.blockedBy)}`
  return k.nextGap != null ? `−${k.nextGap} kcal for a ${k.days + 1}-day streak` : k.days === 0 ? 'No streak yet' : ''
})
const paceColor = computed(() => {
  const g = s.value.goal
  const p = s.value.weight.paceKgPerWeek
  if (!g || p == null || g.kind !== 'Reach') return undefined
  return (g.losing ? p < 0 : p > 0) ? UNDER : OVER
})
</script>

<style scoped>
.blocked { font-weight: 600; }
/* Tiles are subgrids spanning five rows each, so row N lines up across a whole row of tiles. */
.grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 290px), 1fr)); column-gap: 16px; row-gap: 0; margin-bottom: -16px; }
.big { font-size: 28px; font-weight: 700; line-height: 1.1; }
.unit { font-size: 14px; font-weight: 400; color: #4b5563; margin-left: 6px; }
.unit.long { font-size: 13px; }
.tile-sub { margin: 0; color: #4b5563; font-size: 14px; line-height: 1.3; }
.muted { color: #4b5563; }
.bar { height: 8px; background: #e5e7eb; border-radius: 4px; overflow: hidden; margin: 4px 0 6px; }
.bar > div { height: 8px; }
.srow { display: grid; grid-template-columns: minmax(0, 1fr) 56px 64px; gap: 8px; align-items: baseline; font-size: 14px; line-height: 1.3; min-height: 22px; }
.r { text-align: right; }
</style>
