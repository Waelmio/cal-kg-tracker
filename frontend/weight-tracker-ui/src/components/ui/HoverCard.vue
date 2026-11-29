<template>
  <Teleport to="body">
    <div ref="el" class="hover-card" role="tooltip" :style="style"><slot /></div>
  </Teleport>
</template>

<script setup lang="ts">
import { nextTick, onMounted, reactive, ref, watch } from 'vue'

const props = defineProps<{ anchor: HTMLElement }>()
const el = ref<HTMLElement | null>(null)
const style = reactive({ left: '0px', top: '0px', visibility: 'hidden' as 'hidden' | 'visible' })

// Under what it describes, or above when there is no room, and always inside the window.
async function place() {
  await nextTick()
  const box = el.value
  if (!box) return
  const a = props.anchor.getBoundingClientRect()
  const width = document.documentElement.clientWidth
  const height = document.documentElement.clientHeight
  const below = a.bottom + 6
  const top = below + box.offsetHeight <= height - 8 ? below : Math.max(8, a.top - box.offsetHeight - 6)
  style.left = `${Math.max(8, Math.min(a.left + a.width / 2 - box.offsetWidth / 2, width - box.offsetWidth - 8))}px`
  style.top = `${top}px`
  style.visibility = 'visible'
}
onMounted(place)
watch(() => props.anchor, place)
</script>

<style scoped>
.hover-card {
  position: fixed; z-index: 60; width: 256px; box-sizing: border-box; pointer-events: none; display: flex; flex-direction: column; gap: 8px;
  padding: 12px 14px; background: #fff; border: 1px solid #e5e7eb; border-radius: 10px; box-shadow: 0 14px 30px -12px rgb(15 23 42 / 0.45);
  color: #1f2937; font-size: 13px; line-height: 1.4; font-variant-numeric: tabular-nums;
}
</style>
