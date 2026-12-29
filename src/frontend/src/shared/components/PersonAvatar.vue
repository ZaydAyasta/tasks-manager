<script setup>
import { computed, ref, watch } from 'vue'
import { apiBlob } from '../../app/services/api'

const props = defineProps({ person: { type: Object, required: true }, projectId: String, size: { type: Number, default: 32 } })
const initials = computed(() => {
  const names = props.person.fullName?.trim().split(/\s+/).filter(Boolean) ?? []
  return names.length ? [names[0], ...(names.length > 1 ? [names.at(-1)] : [])].map(name => Array.from(name)[0]).join('').toLocaleUpperCase('es') : '?'
})
const image = ref('')

watch([() => props.person.userId ?? props.person.id, () => props.person.avatarVersion, () => props.projectId], async ([id, version, projectId], _, onCleanup) => {
  image.value = ''
  if (!id || !version) return

  const controller = new AbortController()
  let objectUrl
  onCleanup(() => {
    controller.abort()
    if (objectUrl) URL.revokeObjectURL(objectUrl)
  })
  const query = new URLSearchParams({ version })
  if (projectId) query.set('projectId', projectId)
  try {
    const blob = await apiBlob(`/api/users/${encodeURIComponent(id)}/avatar?${query}`, { signal: controller.signal })
    if (controller.signal.aborted) return
    objectUrl = URL.createObjectURL(blob)
    image.value = objectUrl
  } catch { /* Initials remain visible when a photo cannot be loaded. */ }
}, { immediate: true })
</script>

<template>
  <span class="person-avatar" :style="{ '--avatar-size': `${size}px` }" aria-hidden="true">
    <img v-if="image" :src="image" alt="" @error="image = ''" />
    <span v-else>{{ initials }}</span>
  </span>
</template>

<style scoped>
.person-avatar {
  display: inline-grid; flex: 0 0 var(--avatar-size); place-items: center;
  width: var(--avatar-size); height: var(--avatar-size); border-radius: 50%; overflow: hidden;
  background: var(--inset); color: var(--heading); border: 1px solid var(--line);
  font-size: calc(var(--avatar-size) * .34); font-weight: 750;
}
.person-avatar img { width: 100%; height: 100%; object-fit: cover; }
</style>
