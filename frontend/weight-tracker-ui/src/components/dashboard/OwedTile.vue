<template>
  <Tile :class="{ cleared }">
    <template #title>{{ !p || p.owed ? 'Owed' : 'Spared' }}</template>
    <template #value>
      <div v-if="!p" class="big">–</div>
      <div v-else-if="p.owed" class="big owed">{{ p.owed }} <span class="unit">kcal owed in {{ plural(p.owedDays) }}</span></div>
      <div v-else class="big spared">{{ p.spare }} <span class="unit">{{ p.spare ? `kcal in ${plural(p.spareDays)}` : 'kcal' }}</span></div>
    </template>
    <template #sub>
      <p v-if="!p" class="tile-sub">No calorie target. Set one on the Goals page.</p>
      <OwedBar v-else class="goal-bar" :spare="p.spare" :paid-back="p.paidBack" :owed="p.owed" :added="added" />
    </template>

    <template v-if="p">
      <template v-if="p.owed && p.next">
        <div class="next">
          <!-- The day gives way to what was just added: the tile has no room for both. -->
          <span><strong>Next day to save</strong><template v-if="!dayAdded"> · {{ dayLabel(p.next.date) }}</template></span>
          <span class="nums"><strong v-if="dayAdded" class="plus">+{{ dayAdded }}</strong> {{ p.next.paidBack }} / {{ p.next.over }}</span>
        </div>
        <OwedBar :paid-back="p.next.paidBack" :owed="p.next.over - p.next.paidBack" :added="dayAdded" />
      </template>
      <div v-else class="nest">
        <button type="button" class="egg" :aria-label="EGGS[egg].label" @click="egg = (egg + 1) % EGGS.length">{{ EGGS[egg].icon }}</button>
      </div>
    </template>
  </Tile>
</template>

<script setup lang="ts">
import { computed, onBeforeUnmount, ref, watch } from 'vue'
import Tile from '../ui/Tile.vue'
import OwedBar from '../ui/OwedBar.vue'
import { dayLabel } from '../../utils/format'
import type { DashboardStats } from '../../types'

type PayingBack = NonNullable<DashboardStats['payingBack']>

const props = defineProps<{ payingBack: PayingBack | null }>()
const p = computed(() => props.payingBack)
const plural = (n: number) => `${n} ${n === 1 ? 'day' : 'days'}`

// ── After a save: what it added shows lighter for a moment ────────────────

const added = ref(0)
const dayAdded = ref(0)
const cleared = ref(false)
let timer: ReturnType<typeof setTimeout> | undefined

watch(p, (now, before) => {
  if (!now || !before) return
  const more = now.paidBack - before.paidBack
  if (more <= 0 || now.owed >= before.owed) return
  added.value = more
  dayAdded.value = now.next && before.next?.date === now.next.date ? Math.max(0, now.next.paidBack - before.next.paidBack) : 0
  cleared.value = now.owed === 0
  clearTimeout(timer)
  timer = setTimeout(() => { added.value = 0; dayAdded.value = 0; cleared.value = false }, 5000)
})
onBeforeUnmount(() => clearTimeout(timer))

// ── Nothing owed ──────────────────────────────────────────────────────────

const EGGS = [{ icon: '🥚', label: 'An egg' }, { icon: '🐣', label: 'A hatching chick' }, { icon: '🐥', label: 'A chick' }]
const egg = ref(0)
</script>

<style scoped>
.tile.cleared { border-color: #ffb900; }
.big { font-size: 30px; font-weight: 700; line-height: 1.1; }
.owed { color: #c70036; }
.spared { color: #007a55; }
.unit { font-size: 14px; font-weight: 400; color: #4b5563; }
.goal-bar { margin-top: 4px; }
.next { display: flex; justify-content: space-between; align-items: baseline; gap: 6px; border-top: 1px solid #f3f4f6; padding-top: 6px; margin-bottom: 6px; font-size: 12.5px; line-height: 18px; white-space: nowrap; min-width: 0; overflow: hidden; }
.plus { color: #007a55; }
/* The egg takes the room of the three rows. */
.nest { grid-row: span 3; display: flex; align-items: center; justify-content: center; border-top: 1px solid #f3f4f6; }
.egg { border: 0; background: none; font-size: 44px; line-height: 1; padding: 6px 14px; transition: transform 0.15s; }
.egg:hover { transform: rotate(-12deg); }
.egg:focus-visible { outline: 2px solid #0284c7; border-radius: 8px; }
@media (prefers-reduced-motion: reduce) { .egg { transition: none; } }
</style>
