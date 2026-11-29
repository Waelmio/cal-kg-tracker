<template>
  <!-- Spare, paid back and owed in proportion, always in this order. `added` is the part of paid back a save just added. -->
  <div class="owed-bar" role="img" :aria-label="label">
    <i v-if="spare" :style="{ flexGrow: spare, background: SAVING_COLORS.spare.solid }" />
    <i v-if="paidBack - added > 0" :style="{ flexGrow: paidBack - added, background: SAVING_COLORS.paidBack.solid }" />
    <i v-if="added" class="added" :style="{ flexGrow: added }" />
    <i v-if="owed" :style="{ flexGrow: owed, background: SAVING_COLORS.owed.solid }" />
  </div>
</template>

<script setup lang="ts">
import { computed } from 'vue'
import { SAVING_COLORS } from '../../utils/format'

const props = withDefaults(defineProps<{ spare?: number; paidBack?: number; owed?: number; added?: number }>(), { spare: 0, paidBack: 0, owed: 0, added: 0 })

const label = computed(() =>
  [props.spare ? `${props.spare} spare` : '', props.paidBack ? `${props.paidBack} paid back` : '', props.owed ? `${props.owed} owed` : '']
    .filter(Boolean).join(', ') || 'Nothing owed')
</script>

<style scoped>
.owed-bar { display: flex; height: 10px; border-radius: 5px; overflow: hidden; background: #f3f4f6; }
i { flex-basis: 0; min-width: 0; }
.added { background: #ffdf80; animation: settle 1s ease 3s forwards; }
@keyframes settle { to { background: #ffb900; } }
</style>
