<script setup>
import { ref, useId } from 'vue'
import { apiMessage } from '../../app/services/api'
import BaseModal from '../../shared/components/BaseModal.vue'
import { businessDateTime, businessInstant } from './mail-ui'
import { mailService } from './mail.service'

const props = defineProps({ projectId: String, mail: Object })
const emit = defineEmits(['updated'])
const open = ref(false)
const busy = ref(false)
const error = ref('')
const date = ref('')
const formId = useId()
const labels = { Advance: 'Aviso previo', Expiry: 'Aviso de vencimiento', FollowUp: 'Aviso personal' }

function start() {
  const base = props.mail.reminders.nextAt ? Date.parse(props.mail.reminders.nextAt) : Date.now()
  date.value = new Date(Math.max(base, Date.now()) + (1 - 5) * 60 * 60 * 1000).toISOString().slice(0, 16)
  error.value = ''
  open.value = true
}

async function save() {
  if (busy.value) return
  busy.value = true
  try {
    await mailService.postpone(props.projectId, props.mail.id, businessInstant(date.value))
    open.value = false
    emit('updated')
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div class="mail-reminders">
    <h3>Avisos de respuesta</h3>
    <p v-if="mail.reminders.nextAt">
      <strong>{{ labels[mail.reminders.kind] }}</strong> · {{ businessDateTime(mail.reminders.nextAt) }} · UTC−5
      <span v-if="mail.reminders.postponed" class="badge inreview">Pospuesto</span>
    </p>
    <p v-else-if="mail.status === 'Responded'" class="muted">Respuesta registrada. Se cancelaron los avisos pendientes.</p>
    <p v-else-if="mail.reminders.canPostpone" class="muted">No tienes avisos personales pendientes.</p>
    <p v-else class="muted">Los avisos personales los gestiona el responsable vigente.</p>
    <button v-if="mail.reminders.canPostpone" class="button secondary" type="button" @click="start">
      {{ mail.reminders.nextAt ? 'Posponer recordatorio' : 'Programar aviso personal' }}
    </button>
    <BaseModal v-if="open" :model-value="true" :title="mail.reminders.nextAt ? 'Posponer recordatorio' : 'Programar aviso personal'"
      @update:model-value="value => { if (!busy) open = value }">
      <form :id="formId" class="admin-form" @submit.prevent="save">
        <p class="muted">El plazo del correo y el aviso a jefatura se mantienen.</p>
        <label>Nueva fecha y hora del aviso (UTC−5)<input v-model="date" type="datetime-local" required /></label>
        <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      </form>
      <template #actions>
        <button type="button" class="button secondary" :disabled="busy" @click="open = false">Cancelar</button>
        <button type="submit" class="button primary" :form="formId" :disabled="busy">Guardar aviso</button>
      </template>
    </BaseModal>
  </div>
</template>
<style scoped>
.mail-reminders { display: grid; justify-items: start; gap: 8px; }
h3 { margin: 0; font-size: 1.05rem; color: var(--heading); }
</style>
