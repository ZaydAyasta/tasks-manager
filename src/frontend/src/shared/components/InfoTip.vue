<script setup>
import { computed, ref, useId, watch } from 'vue'

defineProps({ label: { type: String, required: true }, text: { type: String, required: true }, example: String, note: String })
const descriptionId = useId()
const root = ref(null)
const tooltip = ref(null)
const above = ref(false)
const hovered = ref(false)
const focused = ref(false)
const pinned = ref(false)
const dismissed = ref(false)
const visible = computed(() => !dismissed.value && (hovered.value || focused.value || pinned.value))

function hover(event) {
  if (event.pointerType === 'touch') return
  hovered.value = true
  dismissed.value = false
}

function focus() {
  focused.value = true
  dismissed.value = false
}

function close() {
  pinned.value = false
  dismissed.value = true
}

function toggle() {
  if (pinned.value) close()
  else {
    pinned.value = true
    dismissed.value = false
  }
}

function placeTooltip() {
  if (!visible.value || !root.value || !tooltip.value) return
  const { top, bottom } = root.value.getBoundingClientRect()
  const height = tooltip.value.offsetHeight
  above.value = bottom + height > window.innerHeight && top > height
}

watch(visible, (open, _, onCleanup) => {
  if (!open) return
  const frame = window.requestAnimationFrame(placeTooltip)
  function handleEscape(event) {
    if (event.key === 'Escape') close()
  }
  function handleOutside(event) {
    if (!root.value?.contains(event.target)) close()
  }
  document.addEventListener('keydown', handleEscape)
  document.addEventListener('pointerdown', handleOutside)
  window.addEventListener('scroll', placeTooltip, true)
  window.addEventListener('resize', placeTooltip)
  onCleanup(() => {
    window.cancelAnimationFrame(frame)
    document.removeEventListener('keydown', handleEscape)
    document.removeEventListener('pointerdown', handleOutside)
    window.removeEventListener('scroll', placeTooltip, true)
    window.removeEventListener('resize', placeTooltip)
  })
}, { flush: 'post' })
</script>

<template>
  <span ref="root" class="info-tip" @pointerenter="hover" @pointerleave="hovered = false">
    <button type="button" :aria-label="label" :aria-describedby="descriptionId" :aria-expanded="visible"
      @focus="focus" @blur="focused = false; pinned = false" @click="toggle">
      <span aria-hidden="true">i</span>
    </button>
    <span v-show="visible" :id="descriptionId" ref="tooltip" class="info-tip-text" :class="{ above }" role="tooltip">
      <span>{{ text }}</span>
      <span v-if="example" class="info-tip-example"><strong>Ejemplo.</strong> {{ example }}</span>
      <span v-if="note" class="info-tip-note"><span class="info-tip-note-icon" aria-hidden="true">!</span><span>{{ note }}</span></span>
    </span>
  </span>
</template>

<style scoped>
.info-tip { display: inline-flex; }
.info-tip button { display: grid; place-items: center; width: 44px; height: 44px; padding: 0; border: 0; background: transparent; color: var(--heading); border-radius: 8px; }
.info-tip button span { display: grid; place-items: center; width: 21px; height: 21px; border: 1px solid currentColor; border-radius: 50%; font-size: .82rem; font-weight: 700; }
.info-tip button:is(:hover, [aria-expanded='true']) span { background: var(--yellow-soft); }
.info-tip-text { position: absolute; z-index: 2; inset-inline-start: 0; inset-block-start: 100%; width: max-content; max-width: min(100%, 19rem); border: 1px solid var(--line); border-radius: 8px; padding: 10px 12px; color: var(--ink); background: var(--paper); box-shadow: 0 5px 18px #10182822; font-size: .9rem; line-height: 1.5; }
.info-tip-text.above { inset-block: auto 100%; }
.info-tip-example, .info-tip-note { display: block; margin-top: 8px; }
.info-tip-note { display: flex; align-items: flex-start; gap: 7px; padding-top: 8px; border-top: 1px solid var(--line); }
.info-tip-note-icon { display: inline-grid; flex: 0 0 17px; height: 17px; margin-top: 2px; place-items: center; border: 1px solid currentColor; border-radius: 50%; color: var(--heading); background: var(--yellow-soft); font-size: .75rem; font-weight: 750; line-height: 1; }
@media (prefers-reduced-motion: no-preference) {
  .info-tip-text { transform-origin: top left; animation: info-tip-appear 150ms ease-out; }
  .info-tip-text.above { transform-origin: bottom left; }
  @keyframes info-tip-appear { from { opacity: 0; transform: scale(.98); } }
}
</style>
