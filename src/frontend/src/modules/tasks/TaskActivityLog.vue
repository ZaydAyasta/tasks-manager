<script setup>
import { computed } from 'vue'
import { activityLabels } from '../../shared/presentation'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'

const props = defineProps({ activity: { type: Array, required: true }, subtasks: { type: Array, required: true }, projectId: String })
const date = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' })
const stepActions = new Set(['SubtaskCompleted', 'SubtaskReopened'])
const names = computed(() => new Map(props.subtasks.map(step => [step.id, step.title])))

const groups = computed(() => {
  const result = []
  for (const entry of props.activity) {
    const stepId = stepActions.has(entry.activityType) ? entry.metadata?.subtaskId : null
    const previous = result.at(-1)
    if (stepId && previous?.stepId === stepId && previous.latest.actor.id === entry.actor.id &&
      new Date(previous.latest.occurredAt) - new Date(entry.occurredAt) <= 2 * 60 * 1000) {
      previous.entries.push(entry)
    } else {
      result.push({ latest: entry, stepId, entries: [entry] })
    }
  }
  return result
})

function description(entry) {
  const action = activityLabels[entry.activityType] || 'actualizó el trabajo'
  const title = entry.metadata?.Title || names.value.get(entry.metadata?.subtaskId)
  return title ? `${action} · ${title}` : action
}
</script>

<template>
  <ol>
    <li v-for="group in groups" :key="group.latest.id" class="task-history-entry">
      <PersonAvatar :person="group.latest.actor" :project-id="projectId" :size="28" />
      <div>
        <b>{{ group.latest.actor.fullName }}</b>
        <template v-if="group.entries.length > 1"> cambió el estado de una subtarea{{ names.get(group.stepId) ? ` · ${names.get(group.stepId)}` : '' }}</template>
        <template v-else> {{ description(group.latest) }}</template>
        <time :datetime="group.latest.occurredAt">{{ date.format(new Date(group.latest.occurredAt)) }}</time>
        <details v-if="group.entries.length > 1">
          <summary>Ver {{ group.entries.length }} cambios</summary>
          <ol>
            <li v-for="entry in group.entries" :key="entry.id">{{ description(entry) }} <time :datetime="entry.occurredAt">{{ date.format(new Date(entry.occurredAt)) }}</time></li>
          </ol>
        </details>
      </div>
    </li>
    <li v-if="!groups.length" class="muted">Aún no hay actividad registrada.</li>
  </ol>
</template>

<style scoped>
.task-history-entry > div { min-width: 0; overflow-wrap: anywhere; }
.task-history-entry time { display: block; margin-top: 3px; color: var(--muted); font-size: .875rem; line-height: 1.4; }
.task-history-entry summary { width: fit-content; color: var(--blue); cursor: pointer; font-weight: 650; padding-block: 6px; }
.task-history-entry details ol { margin-top: 4px; padding-inline-start: 12px; border-inline-start: 2px solid var(--line); gap: 6px; }
.task-history-entry details li { display: block; }
</style>
