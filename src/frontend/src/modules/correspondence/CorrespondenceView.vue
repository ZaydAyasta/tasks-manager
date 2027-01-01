<script setup>
import { computed, nextTick, onMounted, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import AsyncState from '../../shared/components/AsyncState.vue'
import { apiMessage } from '../../app/services/api'
import { projectViewLocation } from '../projects/project-view-location'
import { businessDateTime, deadlineText, mailPath, mailStates, observationsPath, reviewStates } from './mail-ui'
import { mailService } from './mail.service'
import MailDetail from './MailDetail.vue'
import MailObservations from './MailObservations.vue'
import MailRegistration from './MailRegistration.vue'
import MailPermissions from './MailPermissions.vue'
import MailValidationSettings from './MailValidationSettings.vue'
import './correspondence.css'

const props = defineProps({ projectId: String, mailId: String, view: { type: String, default: 'list' } })
const route = useRoute()
const loading = ref(true)
const error = ref('')
const loadingMore = ref(false)
const updateError = ref('')
const permissions = ref(false)
const validationSettings = ref(false)
const context = ref(null)
const mail = ref(null)
const observations = ref([])
const items = ref([])
const next = ref(null)
const title = computed(() => ({ list: 'Registro de correos', register: 'Registrar correo recibido', detail: mail.value?.subject || 'Correo', observations: 'Observaciones' })[props.view])

async function load() {
  loading.value = true
  error.value = ''
  try {
    const { projectId, view, mailId } = props
    const request = { list: () => mailService.list(projectId), detail: () => mailService.detail(projectId, mailId),
      observations: () => mailService.observations(projectId) }[view]
    const [settings, data] = await Promise.all([mailService.context(projectId), request?.()])
    context.value = settings
    if (view === 'list') {
      items.value = data.items
      next.value = data.next
    } else if (view === 'detail') mail.value = data
    else if (view === 'observations') observations.value = data
  } catch (cause) {
    error.value = cause.status === 404 ? 'El registro no está disponible o no tienes acceso al proyecto.' : apiMessage(cause)
  } finally {
    loading.value = false
    focusAnchor()
  }
}

async function refresh(reloadList = false) {
  try {
    updateError.value = ''
    const tasks = [mailService.context(props.projectId)]
    if (props.mailId) tasks.push(mailService.detail(props.projectId, props.mailId))
    else if (reloadList) tasks.push(mailService.list(props.projectId))
    const [settings, detail] = await Promise.all(tasks)
    context.value = settings
    if (detail && props.mailId) mail.value = detail
    else if (detail && reloadList) {
      items.value = detail.items
      next.value = detail.next
    }
  } catch {
    updateError.value = 'No se pudo actualizar la vista. Recarga la página para ver los datos actuales.'
  }
}

async function loadMore() {
  if (loadingMore.value || !next.value) return
  loadingMore.value = true
  updateError.value = ''
  try {
    const page = await mailService.list(props.projectId, next.value)
    const shown = new Set(items.value.map(item => item.id))
    items.value = [...items.value, ...page.items.filter(item => !shown.has(item.id))]
    next.value = page.next
  } catch (cause) {
    updateError.value = apiMessage(cause)
  } finally {
    loadingMore.value = false
  }
}

async function focusAnchor() {
  if (!route.hash || props.view !== 'detail') return
  await nextTick()
  const target = document.getElementById(route.hash.slice(1))
  if (!target) return
  target.focus({ preventScroll: true })
  target.scrollIntoView?.({ block: 'start' })
}

onMounted(load)
watch(() => route.hash, focusAnchor)
</script>

<template>
  <section class="page mail-view">
    <RouterLink class="back-link" :to="projectViewLocation(projectId, 'summary')">&larr; Portada del proyecto</RouterLink>
    <AsyncState :loading="loading" :error="error">
      <nav class="local-tabs mail-navigation" aria-label="Correspondencia del proyecto">
        <RouterLink :to="mailPath(projectId)" :class="{ active: view !== 'observations' }" :aria-current="view === 'list' ? 'page' : undefined">Registro de correos</RouterLink>
        <RouterLink :to="observationsPath(projectId)" :class="{ active: view === 'observations' }">Observaciones</RouterLink>
      </nav>
      <header class="page-header">
        <div><h1>{{ title }}</h1><p>{{ context.projectName }} · Horario UTC−5</p></div>
        <div v-if="view === 'list'" class="action-row">
          <RouterLink v-if="context.canRegister" class="button primary" :to="mailPath(projectId, 'nuevo')">Registrar correo recibido</RouterLink>
          <button v-if="context.canConfigure" class="button secondary" type="button" @click="permissions = true">Permisos de correos</button>
          <button v-if="context.canConfigure" class="button secondary" type="button" @click="validationSettings = true">Validación documentaria</button>
        </div>
      </header>
      <p v-if="updateError" class="form-error" role="alert">{{ updateError }}</p>

      <template v-if="view === 'list'">
        <div class="mail-purpose">
          <p>Guarda aquí los datos de los correos que recibiste en tu buzón de trabajo. Responde desde ese buzón y registra aquí el envío.</p>
          <p v-if="context.isProjectClosed" class="muted"><strong>Proyecto cerrado.</strong> Puedes consultar los correos registrados.</p>
          <p v-else-if="!context.canRegister" class="muted"><strong>Permiso de consulta.</strong> Pide a jefatura que habilite el registro de correos para tu cuenta.</p>
        </div>
        <p v-if="!items.length" class="state-card">Aún no hay correos registrados en este proyecto.</p>
        <ul v-else class="mail-list" aria-label="Correos por orden de recepción">
          <li v-for="item in items" :key="item.id">
            <RouterLink class="mail-list-row" :to="mailPath(projectId, item.id)">
              <div class="mail-list-title"><strong>{{ item.subject }}</strong><span>{{ item.senderName }} · {{ item.area }}</span></div>
              <div><strong>Recibido</strong><time :datetime="item.receivedAt">{{ businessDateTime(item.receivedAt) }}</time></div>
              <div><strong>Responsable</strong><span>{{ item.responsible.fullName }}</span></div>
              <div><span class="badge" :class="mailStates[item.status].className">{{ mailStates[item.status].label }}</span>
                <span v-if="item.validationStatus && item.validationStatus !== 'NotRequired'" class="badge" :class="reviewStates[item.validationStatus].className">
                  {{ reviewStates[item.validationStatus].label }}
                </span>
                <span v-if="item.dueDate" class="mail-list-deadline">{{ deadlineText(item.dueDate, item.dueTime) }}</span></div>
            </RouterLink>
          </li>
        </ul>
        <button v-if="next" type="button" class="button secondary" :disabled="loadingMore" @click="loadMore">
          {{ loadingMore ? 'Cargando…' : 'Cargar más correos' }}
        </button>
      </template>
      <MailRegistration v-else-if="view === 'register'" :project-id="projectId" :context="context" />
      <MailDetail v-else-if="view === 'detail'" :project-id="projectId" :mail="mail" :context="context"
        :active-anchor="route.hash.slice(1)" @refresh="refresh" />
      <section v-else class="detail-section">
        <MailObservations :project-id="projectId" :observations="observations" />
      </section>
      <MailPermissions v-if="permissions" :project-id="projectId" :people="context.permissions"
        @close="permissions = false" @changed="refresh" />
      <MailValidationSettings v-if="validationSettings" :project-id="projectId" :settings="context.validation"
        @close="validationSettings = false" @changed="refresh(true)" />
    </AsyncState>
  </section>
</template>
