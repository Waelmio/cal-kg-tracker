import { onBeforeUnmount, shallowRef } from 'vue'

export const HOVER_DELAY = 300

/**
 * Which hover card is open: after a short delay under the pointer, at once on keyboard focus. Never on a touch screen,
 * where a tap opens what the card would show.
 */
export function useHoverCard<T>() {
  const card = shallowRef<{ key: T; anchor: HTMLElement } | null>(null)
  let timer: ReturnType<typeof setTimeout> | undefined

  function show(key: T, anchor: HTMLElement, delay: number) {
    clearTimeout(timer)
    if (window.matchMedia?.('(hover: none)').matches) return
    if (delay === 0) card.value = { key, anchor }
    else timer = setTimeout(() => { card.value = { key, anchor } }, delay)
  }

  function hide() {
    clearTimeout(timer)
    card.value = null
  }

  /** Listeners for what opens a card: `v-on="on(key)"`. */
  const on = (key: T) => ({
    mouseenter: (e: Event) => show(key, e.currentTarget as HTMLElement, HOVER_DELAY),
    mouseleave: hide,
    focus: (e: Event) => {
      const el = e.currentTarget as HTMLElement
      // Not after a click, or when the focus comes back from a dialog the pointer opened.
      if (el.matches(':focus-visible')) show(key, el, 0)
    },
    blur: hide,
    click: hide,
    keydown: (e: Event) => { if ((e as KeyboardEvent).key === 'Escape') hide() },
  })

  window.addEventListener('scroll', hide, true)
  onBeforeUnmount(() => { hide(); window.removeEventListener('scroll', hide, true) })

  return { card, on, hide }
}
