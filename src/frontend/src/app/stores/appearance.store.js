import { computed, shallowRef, watch } from 'vue'
import { defineStore } from 'pinia'
import { useAuthStore } from './auth.store'
import { defaultAppearance, palettes, patterns } from '../../shared/appearance'

function normalize(value) {
  return {
    pattern: patterns.some(pattern => pattern.id === value?.pattern) ? value.pattern : defaultAppearance.pattern,
    palette: palettes.some(palette => palette.id === value?.palette) ? value.palette : defaultAppearance.palette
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
