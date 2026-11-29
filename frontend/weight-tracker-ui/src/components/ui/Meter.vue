<template>
  <!-- Calories eaten against the recommendation (dashed mark) and the target (solid mark). -->
  <div class="meter" role="img" :aria-label="label">
    <div class="track">
      <i v-for="s in segments" :key="s.color" :style="{ left: s.left, width: s.width, background: s.color }" />
    </div>
    <span v-if="recommended != null" class="mark rec" :style="{ left: pct(recommended) }" />
    <span v-if="target != null && showTarget" class="mark" :style="{ left: pct(target) }" />
    <div v-if="values" class="values">
      <span v-if="recommended != null" :style="{ right: `calc(100% - ${pct(recommended)})` }">{{ recommended }}</span>
      <strong v-if="target != null && showTarget" :style="{ left: pct(target) }">{{ target }}</strong>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { SAVING_COLORS, STATUS_COLORS } from '../../utils/format'

const props = withDefaults(defineProps<{
  eaten: number | null
  recommended?: number | null
  target?: number | null
  /** Of what is over target: the part paid back, and the part owed. */
  paidBack?: number
  owed?: number
  showTarget?: boolean
  /** Writes the two values under their marks. */
  values?: boolean
}>(), { recommended: null, target: null, paidBack: 0, owed: 0, showTarget: true, values: false })

// Room right of the target, so a day under it doesn't look full.
const max = computed(() => Math.max((props.target ?? props.recommended ?? 0) * 1.25, (props.eaten ?? 0) * 1.08, 1))
const pct = (n: number) => `${Math.min(100, (n / max.value) * 100).toFixed(2)}%`

const segments = computed(() => {
  const eaten = props.eaten ?? 0
  const upTo = props.target == null ? eaten : Math.min(eaten, props.target)
  const out = [{ left: '0%', width: pct(upTo), color: STATUS_COLORS.under.solid }]
  if (props.target != null && eaten > props.target) {
    if (props.paidBack) out.push({ left: pct(props.target), width: pct(props.paidBack), color: SAVING_COLORS.paidBack.solid })
    if (props.owed) out.push({ left: pct(props.target + props.paidBack), width: pct(props.owed), color: SAVING_COLORS.owed.solid })
  }
  return out
})

const label = computed(() => [
  props.eaten == null ? 'Nothing eaten yet' : `${props.eaten} eaten`,
  props.recommended != null ? `recommended ${props.recommended}` : '',
  props.target != null ? `target ${props.target}` : '',
].filter(Boolean).join(', '))
</script>

<style scoped>
.meter { position: relative; padding: 4px 0; }
.track { position: relative; height: 10px; border-radius: 5px; overflow: hidden; background: #f3f4f6; }
.track i { position: absolute; top: 0; bottom: 0; }
.mark { position: absolute; top: 0; height: 18px; border-left: 2px solid #1f2937; margin-left: -1px; }
.mark.rec { border-left: 2px dashed #6b7280; }
.values { position: relative; height: 16px; margin-top: 4px; font-size: 12px; color: #4b5563; }
.values span, .values strong { position: absolute; top: 0; white-space: nowrap; }
.values span { margin-right: 3px; }
.values strong { margin-left: 3px; }
</style>
