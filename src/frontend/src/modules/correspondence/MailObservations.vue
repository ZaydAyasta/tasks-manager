<script setup>
import { businessDateTime, deadlineText, mailPath, observationStates, observationTarget, reviewStates } from './mail-ui'
import MailValidation from './MailValidation.vue'
defineProps({ projectId: String, observations: Array, inMail: Boolean, busy: Boolean, activeAnchor: String })
const emit = defineEmits(['download', 'resolve', 'reviewed'])
</script>

<template>
  <p v-if="!observations.length" class="muted">Todavía no hay observaciones registradas.</p>
  <ul v-else class="mail-observations">
    <li v-for="observation in observations" :id="inMail ? `observacion-${observation.id}` : undefined"
      :key="observation.id" class="mail-observation" :tabindex="inMail ? -1 : undefined"
      :class="{ 'mail-observation-highlight': inMail && activeAnchor === `observacion-${observation.id}` }">
      <div class="mail-section-heading">
        <strong class="mail-text">{{ observation.description }}</strong>
        <div class="action-row">
          <span class="badge" :class="observationStates[observation.status].className">{{ observationStates[observation.status].label }}</span>
          <span v-if="!inMail && observation.validation?.status && observation.validation.status !== 'NotRequired'" class="badge"
            :class="reviewStates[observation.validation.status].className">{{ reviewStates[observation.validation.status].label }}</span>
        </div>
      </div>
      <p class="muted">{{ observation.responsible.fullName }} · {{ deadlineText(observation.dueDate, observation.dueTime) }}</p>
      <div class="action-row">
        <RouterLink v-if="!inMail" :to="observationTarget(projectId, observation.mailId, observation.id)">Ver en «{{ observation.mailSubject }}»</RouterLink>
        <template v-else>
          <button v-if="observation.attachmentId" class="button secondary" type="button" @click="emit('download', observation.attachmentId)">
            Descargar origen · {{ observation.fileName }}
          </button>
          <RouterLink v-else :to="`${mailPath(projectId, observation.mailId)}#resumen-correo`">Ver texto del correo</RouterLink>
          <RouterLink v-if="observation.taskId" :to="`/tasks/${observation.taskId}`">Tarea · {{ observation.taskTitle }}</RouterLink>
          <button v-if="observation.canResolve" class="button secondary" type="button" :disabled="busy"
            @click="emit('resolve', observation.id)">Marcar resuelta</button>
        </template>
      </div>
      <p v-if="inMail" class="muted">Registrada por {{ observation.registeredBy.fullName }} · {{ businessDateTime(observation.registeredAt) }}</p>
      <p v-if="inMail && observation.resolvedBy" class="muted">
        Resuelta por {{ observation.resolvedBy.fullName }} · {{ businessDateTime(observation.resolvedAt) }}
      </p>
      <MailValidation v-if="inMail && observation.validation && (observation.validation.status !== 'NotRequired' || observation.validation.history.length)"
        :project-id="projectId" :mail-id="observation.mailId" :observation-id="observation.id" :review="observation.validation"
        :text="observation.description" compact @reviewed="emit('reviewed')" />
    </li>
  </ul>
</template>
