<script setup>
import { computed } from 'vue'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'

const props = defineProps({ projectId: String, people: { type: Array, default: () => [] }, total: { type: Number, default: 0 } })
const preview = computed(() => props.people.slice(0, 3))
const remaining = computed(() => Math.max(0, props.total - preview.value.length))
</script>

<template>
  <span class="project-participants">
    <span>{{ total }}</span>
    <span v-if="preview.length" class="participant-avatars">
      <span v-for="person in preview" :key="person.userId" :title="person.fullName">
        <PersonAvatar :person="person" :project-id="projectId" :size="24" />
        <span class="visually-hidden">{{ person.fullName }}</span>
      </span>
      <span v-if="remaining" class="participant-overflow" :aria-label="`${remaining} más`" :title="`${remaining} más`">+{{ remaining }}</span>
    </span>
  </span>
</template>

<style scoped>
.project-participants, .participant-avatars { display: inline-flex; align-items: center; gap: 6px; }
.project-participants { flex-wrap: wrap; }
.participant-avatars { gap: 3px; }
.participant-avatars > span { display: inline-flex; }
.participant-avatars > .participant-overflow {
  display: grid; width: 24px; height: 24px; place-items: center; border: 1px solid var(--line); border-radius: 50%;
  background: var(--inset); color: var(--heading); font-size: .62rem;
}
.visually-hidden { position: absolute; width: 1px; height: 1px; overflow: hidden; clip-path: inset(50%); white-space: nowrap; }
</style>
