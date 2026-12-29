import { computed, shallowRef, watch } from 'vue'
import { defineStore } from 'pinia'
import { useAuthStore } from './auth.store'
import { defaultAppearance, palettes, patterns } from '../../shared/appearance'

const replacedPatterns = new Map([
  ['kumo', 'relief'],
  ['origami', 'prism']
])

const replacedPalettes = new Map([
  ['aurora', 'phosphor'],
  ['cobalt', 'mandarin'],
  ['cherry', 'arcade']
])

function normalize(value) {
  const pattern = replacedPatterns.get(value?.pattern) ?? value?.pattern
  const palette = replacedPalettes.get(value?.palette) ?? value?.palette
  return {
    pattern: patterns.some(option => option.id === pattern) ? pattern : defaultAppearance.pattern,
    palette: palettes.some(option => option.id === palette) ? palette : defaultAppearance.palette,
    mode: value?.mode === 'dark' ? 'dark' : defaultAppearance.mode
  }
}

export const useAppearanceStore = defineStore('appearance', () => {
  const auth = useAuthStore()
  const key = computed(() => auth.user?.id ? `nakama:appearance:v1:${auth.user.id}` : null)
  const current = shallowRef(defaultAppearance)

  watch(key, storageKey => {
    try {
      current.value = storageKey ? normalize(JSON.parse(localStorage.getItem(storageKey))) : defaultAppearance
    } catch {
      current.value = defaultAppearance
    }
  }, { immediate: true })

  function save(value) {
    if (!key.value) return false
    current.value = normalize(value)
    try {
      localStorage.setItem(key.value, JSON.stringify(current.value))
      return true
    } catch {
      return false
    }
  }

  return { current, save }
})
