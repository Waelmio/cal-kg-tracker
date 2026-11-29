<template>
  <!-- The window both summaries share: previous, title, next, close. -->
  <Modal :title="title" sheet steady max-width="820px" @close="$emit('close')">
    <template #header="{ titleId, close }">
      <div class="nav">
        <div class="nav-l">
          <button type="button" class="step" :aria-label="`Previous ${unit}`" :disabled="!canPrevious" @click="$emit('move', -1)">‹</button>
          <div class="heading">
            <h1 :id="titleId">{{ title }}</h1>
            <p v-if="subtitle">{{ subtitle }}</p>
          </div>
          <button type="button" class="step" :aria-label="`Next ${unit}`" :disabled="!canNext" @click="$emit('move', 1)">›</button>
        </div>
        <div class="nav-r">
          <slot name="actions" />
          <button type="button" class="x" aria-label="Close" @click="close()">×</button>
        </div>
      </div>
    </template>
    <div class="content"><slot /></div>
  </Modal>
</template>

<script setup lang="ts">
import Modal from '../ui/Modal.vue'

defineProps<{ title: string; subtitle?: string; unit: 'week' | 'month'; canPrevious: boolean; canNext: boolean }>()
defineEmits<{ close: []; move: [by: number] }>()
</script>

<style scoped>
.nav { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 8px 12px; padding: 20px 24px 0; }
.nav-l, .nav-r { display: flex; align-items: center; gap: 8px; }
.nav-r { margin-left: auto; }
/* Wide enough for the longest subtitle: the next arrow must not move either. */
.heading { min-width: 230px; text-align: center; }
h1 { margin: 0; font-size: 18px; font-weight: 700; white-space: nowrap; }
.heading p { margin: 0; font-size: 13px; color: #4b5563; }
.step { width: 44px; height: 44px; border: 1px solid #d1d5db; border-radius: 8px; background: #fff; font-size: 18px; color: #374151; }
.step:hover:not(:disabled) { background: #f3f4f6; }
.step:disabled { color: #d1d5db; cursor: default; }
.x { all: unset; cursor: pointer; width: 44px; height: 44px; background: #f3f4f6; border-radius: 50%; font-size: 18px; color: #374151; display: inline-flex; align-items: center; justify-content: center; }
.x:hover { background: #e5e7eb; }
.step:focus-visible, .x:focus-visible { outline: 2px solid #0284c7; outline-offset: 2px; }
.content { display: flex; flex-direction: column; gap: 18px; color: #1f2937; font-size: 14px; line-height: 1.45; font-variant-numeric: tabular-nums; }
@media (max-width: 639px) {
  .nav { flex-wrap: nowrap; gap: 8px; padding: 12px 16px 0; }
  .nav-l { flex: 1; min-width: 0; justify-content: space-between; }
  .heading { min-width: 0; }
  h1 { font-size: 17px; }
  .heading p { font-size: 12px; }
  /* No room for more than the way out. */
  .nav-r :slotted(*) { display: none; }
}
</style>
