<script setup>
import { computed, onMounted, ref, useId } from 'vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import { apiMessage } from '../../app/services/api'
import { projectsService } from '../projects/projects.service'
import { businessInputNow, businessInstant, businessTime } from './mail-ui'
import { mailService } from './mail.service'

const props = defineProps({ projectId: String, mail: Object, context: Object, action: String })
const emit = defineEmits(['close', 'saved'])
const fields = useId()
const pending = ref(false)
const error = ref('')
const tasks = ref([])
const taskState = ref('')
const titles = {
  reassign: 'Reasignar correo', deadline: 'Cambiar plazo',
  response: 'Registrar respuesta', acknowledgement: 'Registrar acuse', observation: 'Añadir observación'
}
const dispatch = computed(() => ['response', 'acknowledgement'].includes(props.action))
const deadline = computed(() => ['deadline', 'observation'].includes(props.action))
const form = ref({
  responsibleId: props.action === 'observation' ? props.mail.responsible.id : '',
  reason: '',
  dueDate: props.mail.dueDate || '', dueTime: props.mail.dueTime?.slice(0, 5) || '',
  recipient: '', sentAt: businessInputNow(), summary: '', evidenceReference: '', evidenceAttachmentId: '',
  description: '', attachmentId: '', taskId: ''
})
const eligible = computed(() => props.context.candidates.filter(person =>
  props.action !== 'reassign' || person.id !== props.mail.responsible.id))

async function loadTasks() {
  taskState.value = 'Cargando tareas…'
  try {
    tasks.value = await projectsService.tasks(props.projectId)
    taskState.value = tasks.value.length ? '' : 'El proyecto aún no tiene tareas.'
  } catch {
    taskState.value = 'No se pudieron cargar las tareas.'
  }
}
onMounted(() => { if (props.action === 'observation') loadTasks() })

async function submit() {
  if (pending.value) return
  pending.value = true
  error.value = ''
  const { version, id } = props.mail
  const { responsibleId, reason, dueDate, dueTime, recipient, sentAt, summary, evidenceReference, evidenceAttachmentId,
    description, attachmentId, taskId } = form.value
  const dates = { dueDate, dueTime: businessTime(dueTime) }
  try {
    if (props.action === 'reassign') await mailService.reassign(props.projectId, id, { responsibleId, reason, version })
    else if (props.action === 'deadline') await mailService.deadline(props.projectId, id, { ...dates, reason, version })
    else if (props.action === 'observation')
      await mailService.observe(props.projectId, id, { ...dates, description, responsibleId,
        attachmentId: attachmentId || null, taskId: taskId || null })
    else
      await mailService.dispatch(props.projectId, id, { kind: props.action === 'response' ? 'Response' : 'Acknowledgement',
        recipient, sentAt: businessInstant(sentAt), summary, evidenceReference, evidenceAttachmentId: evidenceAttachmentId || null, version })
    emit('saved')
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    pending.value = false
  }
}
</script>

<template>
  <BaseModal :model-value="true" :title="titles[action]" @update:model-value="open => { if (!open && !pending) emit('close') }">
    <form id="mail-action-form" class="admin-form mail-editor" @submit.prevent="submit">
      <fieldset :disabled="pending" class="mail-fields">
        <legend class="mail-sr-only">{{ titles[action] }}</legend>
        <template v-if="action === 'reassign' || (action === 'observation' && mail.canReassign)">
          <div class="mail-field mail-full">
            <label :for="`${fields}-responsible`">Responsable</label>
            <select :id="`${fields}-responsible`" v-model="form.responsibleId" required>
              <option disabled value="">Selecciona a una persona activa</option>
              <option v-for="person in eligible" :key="person.id" :value="person.id">{{ person.fullName }}</option>
            </select>
          </div>
        </template>
        <p v-else-if="action === 'observation'" class="mail-full"><strong>Responsable</strong> · {{ mail.responsible.fullName }}</p>

        <label v-if="action === 'observation'" class="mail-full">
          Qué debe atenderse<textarea v-model="form.description" rows="3" maxlength="4000" required />
        </label>
        <template v-if="deadline">
          <label>Fecha límite (UTC−5)<input v-model="form.dueDate" type="date" required /></label>
          <label>Hora límite (opcional)<input v-model="form.dueTime" type="time" /></label>
          <p class="muted mail-full">Sin hora, el plazo dura hasta el final del día.</p>
        </template>
        <label v-if="['reassign', 'deadline'].includes(action)" class="mail-full">
          Motivo<textarea v-model="form.reason" rows="2" maxlength="500" required />
        </label>
        <template v-if="action === 'observation'">
          <div class="mail-field mail-full">
            <label :for="`${fields}-origin`">Origen</label>
            <select :id="`${fields}-origin`" v-model="form.attachmentId">
              <option value="">Texto del correo</option>
              <option v-for="file in mail.attachments" :key="file.id" :value="file.id">{{ file.fileName }}</option>
            </select>
          </div>
          <div v-if="tasks.length" class="mail-field mail-full">
            <label :for="`${fields}-task`">Vincular tarea (opcional)</label>
            <select :id="`${fields}-task`" v-model="form.taskId">
              <option value="">Sin tarea vinculada</option>
              <option v-for="task in tasks" :key="task.id" :value="task.id">{{ task.title }}</option>
            </select>
          </div>
          <p v-else-if="taskState" class="muted mail-full">{{ taskState }}</p>
        </template>
        <template v-if="dispatch">
          <p class="muted mail-full">{{ action === 'response' ? 'Registra la respuesta que enviaste desde tu buzón de trabajo.' : 'Registra la confirmación de recepción que enviaste desde tu buzón de trabajo.' }}</p>
          <label>Destinatario<input v-model="form.recipient" type="text" maxlength="254" required /></label>
          <label>Fecha y hora de envío (UTC−5)<input v-model="form.sentAt" type="datetime-local" required /></label>
          <label class="mail-full">Resumen<textarea v-model="form.summary" rows="3" maxlength="4000" required /></label>
          <label class="mail-full">Referencia de evidencia (opcional)<input v-model="form.evidenceReference" type="text" maxlength="500" /></label>
          <div v-if="mail.attachments.length" class="mail-field mail-full">
            <label :for="`${fields}-evidence`">Archivo de evidencia (opcional)</label>
            <select :id="`${fields}-evidence`" v-model="form.evidenceAttachmentId">
              <option value="">Sin archivo vinculado</option>
              <option v-for="file in mail.attachments" :key="file.id" :value="file.id">{{ file.fileName }}</option>
            </select>
          </div>
        </template>
      </fieldset>
      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
    </form>
    <template #actions>
      <button type="button" class="button secondary" :disabled="pending" @click="emit('close')">Cancelar</button>
      <button type="submit" class="button primary" form="mail-action-form" :disabled="pending">{{ pending ? 'Guardando…' : 'Guardar' }}</button>
    </template>
  </BaseModal>
</template>
