<script setup>
import { computed, ref } from 'vue'
import { apiMessage } from '../../app/services/api'
import { businessDateTime, deadlineText, mailEvents, mailStates, observationTarget } from './mail-ui'
import { mailService } from './mail.service'
import MailActionDialog from './MailActionDialog.vue'
import MailFilesInput from './MailFilesInput.vue'
import MailObservations from './MailObservations.vue'
import MailValidation from './MailValidation.vue'
import MailReminders from './MailReminders.vue'

const props = defineProps({ projectId: String, mail: Object, context: Object, activeAnchor: String })
const emit = defineEmits(['refresh'])
const action = ref('')
const busy = ref(false)
const error = ref('')
const fileList = computed(() => new Map(props.mail.attachments.map(file => [file.id, file])))
const responded = computed(() => props.mail.dispatches.some(dispatch => dispatch.kind === 'Response'))
const acknowledged = computed(() => props.mail.dispatches.some(dispatch => dispatch.kind === 'Acknowledgement'))

async function download(id) {
  const file = fileList.value.get(id)
  if (!file) return
  error.value = ''
  try {
    const blob = await mailService.download(props.projectId, props.mail.id, id)
    const url = URL.createObjectURL(blob)
    const link = document.createElement('a')
    link.href = url
    link.download = file.fileName
    link.click()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch (cause) {
    error.value = apiMessage(cause)
  }
}

async function resolve(id) {
  if (busy.value) return
  busy.value = true
  error.value = ''
  try {
    await mailService.resolve(props.projectId, props.mail.id, id)
    emit('refresh')
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    busy.value = false
  }
}

function show(name) {
  error.value = ''
  action.value = name
}
function saved() {
  action.value = ''
  emit('refresh')
}
</script>

<template>
  <div class="mail-detail">
    <p v-if="error" class="form-error" role="alert">{{ error }}</p>
    <section id="resumen-correo" class="detail-section mail-section"
      :class="{ 'mail-observation-highlight': activeAnchor === 'resumen-correo' }" tabindex="-1">
      <div class="mail-section-heading">
        <h2>Datos del correo</h2>
        <span class="badge" :class="mailStates[mail.status].className">{{ mailStates[mail.status].label }}</span>
      </div>
      <dl class="mail-facts">
        <div><dt>Responsable</dt><dd>{{ mail.responsible.fullName }}</dd></div>
        <div><dt>Plazo de respuesta (UTC−5)</dt><dd>{{ deadlineText(mail.dueDate, mail.dueTime) }}</dd></div>
        <div><dt>Recibido (UTC−5)</dt><dd>{{ businessDateTime(mail.receivedAt) }}</dd></div>
        <div><dt>Remitente</dt><dd>{{ mail.senderName }}<span v-if="mail.senderEmail"> · {{ mail.senderEmail }}</span></dd></div>
        <div><dt>Área</dt><dd>{{ mail.area }}</dd></div>
        <div v-if="mail.externalReference"><dt>Referencia externa</dt><dd>{{ mail.externalReference }}</dd></div>
        <div><dt>Registrado por</dt><dd>{{ mail.registeredBy.fullName }} · {{ businessDateTime(mail.registeredAt) }}</dd></div>
        <div><dt>Origen</dt><dd>{{ mail.source }}</dd></div>
      </dl>
      <p class="mail-text">{{ mail.summary }}</p>
      <div v-if="mail.canReassign || mail.canChangeDeadline" class="action-row">
        <button v-if="mail.canReassign" class="button secondary" type="button" @click="show('reassign')">Reasignar correo</button>
        <button v-if="mail.canChangeDeadline" class="button secondary" type="button" @click="show('deadline')">Cambiar plazo</button>
      </div>
    </section>

    <section v-if="mail.validation" id="validacion-correo" tabindex="-1" class="detail-section mail-section mail-anchor"
      :class="{ 'mail-observation-highlight': activeAnchor === 'validacion-correo' }">
      <MailValidation :project-id="projectId" :mail-id="mail.id" :review="mail.validation" :text="mail.summary" @reviewed="emit('refresh')" />
    </section>

    <section v-if="mail.requiresResponse && mail.reminders" id="avisos-correo" tabindex="-1" class="detail-section mail-section mail-anchor"
      :class="{ 'mail-observation-highlight': activeAnchor === 'avisos-correo' }">
      <MailReminders :project-id="projectId" :mail="mail" @updated="emit('refresh')" />
    </section>

    <section class="detail-section mail-section">
      <div class="mail-section-heading">
        <h2>Respuesta y acuse</h2>
        <div v-if="mail.canRespond" class="action-row">
          <button v-if="!responded" class="button primary" type="button" @click="show('response')">Registrar respuesta</button>
          <button v-if="!acknowledged" class="button secondary" type="button" @click="show('acknowledgement')">Registrar acuse</button>
        </div>
      </div>
      <p v-if="!mail.dispatches.length" class="muted">Todavía no hay envíos registrados.</p>
      <article v-for="dispatch in mail.dispatches" :key="dispatch.kind" class="mail-observation">
        <strong>{{ dispatch.kind === 'Response' ? 'Respuesta enviada' : 'Acuse de recepción' }}</strong>
        <dl class="mail-facts">
          <div><dt>Destinatario</dt><dd>{{ dispatch.recipient }}</dd></div>
          <div><dt>Enviado (UTC−5)</dt><dd>{{ businessDateTime(dispatch.sentAt) }}</dd></div>
          <div><dt>Registrado por</dt><dd>{{ dispatch.registeredBy.fullName }} · {{ businessDateTime(dispatch.registeredAt) }}</dd></div>
          <div v-if="dispatch.evidenceReference"><dt>Referencia de evidencia</dt><dd>{{ dispatch.evidenceReference }}</dd></div>
        </dl>
        <p class="mail-text">{{ dispatch.summary }}</p>
        <button v-if="dispatch.evidenceAttachmentId" class="button secondary" type="button" @click="download(dispatch.evidenceAttachmentId)">
          Descargar evidencia
        </button>
      </article>
    </section>

    <section class="detail-section mail-section">
      <div class="mail-section-heading"><h2>Archivos del correo</h2></div>
      <p v-if="!mail.attachments.length" class="muted">Este correo no tiene adjuntos.</p>
      <ul v-else class="mail-file-queue">
        <li v-for="file in mail.attachments" :key="file.id">
          <div><strong>{{ file.fileName }}</strong><p class="muted">{{ file.uploadedBy.fullName }} · {{ businessDateTime(file.uploadedAt) }}</p></div>
          <button class="button secondary" type="button" @click="download(file.id)">Descargar</button>
        </li>
      </ul>
      <MailFilesInput v-if="mail.canAddEvidence" :project-id="projectId" :mail-id="mail.id" :max-size="context.maxFileSizeBytes"
        @uploaded="emit('refresh')" />
    </section>

    <section class="detail-section mail-section">
      <div class="mail-section-heading">
        <h2>Observaciones</h2>
        <button v-if="mail.canAddEvidence" class="button secondary" type="button" @click="show('observation')">Añadir observación</button>
      </div>
      <MailObservations :project-id="projectId" :observations="mail.observations" in-mail :busy="busy"
        :active-anchor="activeAnchor" @download="download" @resolve="resolve" @reviewed="emit('refresh')" />
    </section>

    <section class="detail-section mail-section">
      <h2>Historial del correo</h2>
      <ol class="mail-history">
        <li v-for="(entry, index) in mail.history" :key="index">
          <p>
            <strong>{{ entry.actor.fullName }}</strong> {{ mailEvents[entry.event] }}
            <span v-if="entry.event === 'Reassigned'"> de {{ entry.details.previous }} a {{ entry.details.next }}</span>
            <span v-if="entry.event === 'AttachmentAdded'"> · {{ entry.details.fileName }}</span>
          </p>
          <time class="muted" :datetime="entry.createdAt">{{ businessDateTime(entry.createdAt) }} · UTC−5</time>
          <dl v-if="entry.event === 'DeadlineChanged'" class="mail-facts">
            <div><dt>Plazo anterior</dt><dd>{{ deadlineText(entry.details.previousDate, entry.details.previousTime) }}</dd></div>
            <div><dt>Nuevo plazo</dt><dd>{{ deadlineText(entry.details.nextDate, entry.details.nextTime) }}</dd></div>
          </dl>
          <p v-if="entry.reason" class="mail-text"><strong>Motivo</strong> · <span>{{ entry.reason }}</span></p>
          <RouterLink v-if="entry.details?.observationId" :to="observationTarget(projectId, mail.id, entry.details.observationId)">Ver observación</RouterLink>
        </li>
      </ol>
    </section>
    <MailActionDialog v-if="action" :project-id="projectId" :mail="mail" :context="context" :action="action" @close="action = ''" @saved="saved" />
  </div>
</template>
