<script setup>
import { computed } from 'vue'
import { completionRequirementLabels } from './tasks.service'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'

const props = defineProps({ event: { type: Object, required: true }, projectId: String, pending: Boolean })
const isCorrection = computed(() => props.event.activityType === 'TaskChangesRequested')
const before = computed(() => props.event.metadata?.before)
const after = computed(() => props.event.metadata?.after)
const requirementLabel = value => value === 'None' ? 'Cierre directo' : completionRequirementLabels[value]
const date = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' })
</script>

<template>
  <div class="task-change-details" :class="{ pending }">
    <header>
      <strong>{{ isCorrection ? (pending ? 'Por corregir' : 'Corrección solicitada') : 'Editado' }}</strong>
      <span class="change-author">
        <PersonAvatar :person="event.actor" :project-id="projectId" :size="24" />
        {{ event.actor.fullName }}
      </span>
      <time :datetime="event.occurredAt">{{ date.format(new Date(event.occurredAt)) }}</time>
    </header>
    <p v-if="isCorrection">{{ event.metadata?.correction || 'La solicitud original no incluye una indicación.' }}</p>
    <dl v-else-if="before && after">
      <div v-if="before.requirement !== after.requirement">
        <dt>Tipo de requisito</dt>
        <dd>Antes <del>{{ requirementLabel(before.requirement) }}</del></dd>
        <dd>Después <ins>{{ requirementLabel(after.requirement) }}</ins></dd>
      </div>
      <div v-if="before.instructions !== after.instructions">
        <dt>Instrucciones de cierre</dt>
        <dd>Antes <del>{{ before.instructions || 'Sin instrucciones' }}</del></dd>
        <dd>Después <ins>{{ after.instructions || 'Sin instrucciones' }}</ins></dd>
      </div>
    </dl>
    <slot />
  </div>
</template>

<style scoped>
.task-change-details { margin-top: 14px; padding: 12px; border: 1px solid var(--line); border-radius: 8px; background: var(--inset); overflow-wrap: anywhere; }
.task-change-details.pending { background: var(--yellow-soft); }
.task-change-details header { display: flex; justify-content: start; align-items: center; flex-wrap: wrap; gap: 6px 10px; margin-block: 0 8px; }
.change-author { display: inline-flex; gap: 5px; align-items: center; }
.task-change-details time { font-size: .8rem; color: var(--muted); }
.task-change-details p, .task-change-details dl { margin: 0; white-space: pre-wrap; }
.task-change-details :slotted(p) { margin-top: 8px; }
.task-change-details dl > div + div { margin-top: 8px; }
.task-change-details dt { font-weight: 650; }
.task-change-details dd { margin-inline-start: 0; }
.task-change-details ins { text-decoration: none; font-weight: 650; }
</style>
