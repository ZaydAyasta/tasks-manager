<script setup>
import { computed, ref, useId } from 'vue'
import { useRouter } from 'vue-router'
import { apiMessage } from '../../app/services/api'
import { businessInputNow, businessInstant, businessTime, mailPath } from './mail-ui'
import { mailService } from './mail.service'
import MailFilesInput from './MailFilesInput.vue'

const props = defineProps({ projectId: String, context: Object })
const router = useRouter()
const fields = useId()
const files = ref(null)
const busy = ref(false)
const savedId = ref('')
const error = ref('')
const requestId = crypto.randomUUID()
const form = ref({
  receivedAt: businessInputNow(), senderName: '', senderEmail: '', subject: '', summary: '', area: '',
  externalReference: '', responsibleId: props.context.owner?.id || '', requiresResponse: false, dueDate: '', dueTime: ''
})
const canSave = computed(() => !!props.context.owner || (props.context.canChooseWithoutOwner && props.context.candidates.length > 0))

async function register() {
  if (busy.value || savedId.value) return
  error.value = ''
  busy.value = true
  try {
    const { receivedAt, dueDate, dueTime, requiresResponse, ...values } = form.value
    const result = await mailService.register(props.projectId, {
      ...values, id: requestId, receivedAt: businessInstant(receivedAt), requiresResponse,
      dueDate: requiresResponse ? dueDate : null, dueTime: requiresResponse ? businessTime(dueTime) : null
    })
    savedId.value = result.id
    const uploaded = await files.value.upload(result.id)
    if (uploaded) await router.replace(mailPath(props.projectId, result.id))
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <p v-if="context.isProjectClosed" class="state-card">Proyecto cerrado. Puedes consultar los correos registrados.</p>
  <p v-else-if="!context.canRegister" class="state-card">Pide a jefatura que habilite el registro de correos para tu cuenta.</p>
  <form v-else class="detail-section admin-form mail-editor" @submit.prevent="register">
    <p v-if="!savedId" class="muted mail-register-intro">Copia los datos del correo que ya recibiste en tu buzón de trabajo.</p>
    <fieldset v-if="!savedId" :disabled="busy || !canSave" class="mail-fields">
      <legend>Datos del correo</legend>
      <label>Recepción (UTC−5)<input v-model="form.receivedAt" type="datetime-local" required /></label>
      <label>Remitente<input v-model="form.senderName" type="text" maxlength="160" required /></label>
      <label class="mail-full">Asunto<input v-model="form.subject" type="text" maxlength="250" required /></label>
      <label class="mail-full">Resumen<textarea v-model="form.summary" rows="3" maxlength="4000" required /></label>
      <div class="mail-field">
        <label :for="`${fields}-area`">Área</label>
        <select :id="`${fields}-area`" v-model="form.area" required>
          <option disabled value="">Selecciona un área</option>
          <option v-for="area in context.areas" :key="area">{{ area }}</option>
        </select>
      </div>
      <div v-if="context.owner" class="mail-datum"><strong>Responsable</strong><span>{{ context.owner.fullName }} · Jefatura</span></div>
      <div v-else class="mail-field">
        <label :for="`${fields}-responsible`">Responsable</label>
        <select :id="`${fields}-responsible`" v-model="form.responsibleId" required>
          <option disabled value="">Selecciona una persona activa</option>
          <option v-for="person in context.candidates" :key="person.id" :value="person.id">{{ person.fullName }}</option>
        </select>
      </div>
      <label>Correo del remitente (opcional)<input v-model="form.senderEmail" type="email" maxlength="254" /></label>
      <label>Referencia externa (opcional)<input v-model="form.externalReference" type="text" maxlength="160" /></label>
      <label class="mail-checkbox mail-full"><input v-model="form.requiresResponse" type="checkbox" />Requiere respuesta</label>
      <template v-if="form.requiresResponse">
        <label>Fecha límite (UTC−5)<input v-model="form.dueDate" type="date" required /></label>
        <label>Hora límite (opcional)<input v-model="form.dueTime" type="time" /></label>
        <p class="muted mail-full">Sin hora, se puede responder hasta el final del día indicado.</p>
      </template>
    </fieldset>
    <p v-if="!canSave && !savedId" class="state-card" role="status">
      Sin jefatura activa. Pide a una persona autorizada que designe a quien responderá.
    </p>
    <p v-if="savedId" class="feedback-message" role="status">Correo guardado. Revisa el resultado de cada archivo.</p>
    <MailFilesInput ref="files" :project-id="projectId" :mail-id="savedId || undefined" :max-size="context.maxFileSizeBytes"
      :busy="busy || !canSave" />
    <p v-if="error" class="form-error" role="alert">{{ error }}</p>
    <div class="action-row">
      <RouterLink v-if="savedId" class="button primary" :to="mailPath(projectId, savedId)">Abrir correo</RouterLink>
      <template v-else>
        <button class="button primary" :disabled="busy || !canSave">{{ busy ? 'Guardando…' : 'Guardar correo' }}</button>
        <RouterLink class="button secondary" :to="mailPath(projectId)">Cancelar</RouterLink>
      </template>
    </div>
  </form>
</template>
