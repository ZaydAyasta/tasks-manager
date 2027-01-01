<script setup>
import { computed, nextTick, ref, watch } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from '../../app/stores/auth.store'
import { completionRequirementLabels, requiresEvidence, requiresReview, tasksService, workflowActions } from './tasks.service'
import { commentsService } from './comments.service'
import { attachmentsService } from './attachments.service'
import { projectsService } from '../projects/projects.service'
import { adminErrorMessage, taskPayload } from '../../app/services/admin-ui'
import { appendUnique, blockerLabels } from '../../shared/presentation'
import AsyncState from '../../shared/components/AsyncState.vue'
import Badges from '../../shared/components/Badges.vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import TaskForm from './TaskForm.vue'
import TaskChangesPanel from './TaskChangesPanel.vue'
import TaskChangeDetails from './TaskChangeDetails.vue'
import TaskActivityLog from './TaskActivityLog.vue'
import MemberSelector from '../projects/MemberSelector.vue'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'
import PersonBadges from '../../shared/components/PersonBadges.vue'
import InfoTip from '../../shared/components/InfoTip.vue'

const props = defineProps({ taskId: String })
const auth = useAuthStore()
const route = useRoute()
const task = ref(null)
const project = ref(null)
const subtasks = ref([])
const blockers = ref([])
const dependencies = ref([])
const dependents = ref([])
const activity = ref([])
const comments = ref([])
const attachments = ref([])
const members = ref([])
const stages = ref([])
const projectTasks = ref([])
const loading = ref(true)
const error = ref('')
const feedback = ref('')
const subtaskFeedback = ref('')
const busy = ref(false)
const uploading = ref(false)
const paging = ref('')
const activityCursor = ref(null)
const commentCursor = ref(null)
const subtaskTitle = ref('')
const addingSubtask = ref(false)
const subtaskInput = ref(null)
const addSubtaskButton = ref(null)
const editingSubtask = ref(null)
const blockerType = ref('TechnicalIssue')
const blockerDescription = ref('')
const commentContent = ref('')
const editingComment = ref(null)
const selectedFile = ref(null)
const fileInput = ref(null)
const editModal = ref(false)
const moveStageId = ref('')
const dependencyTaskId = ref('')
const changes = ref([])
const changesCursor = ref(null)
const changesError = ref('')
const loadingChanges = ref(false)
const panelOpen = ref(false)
const selectedChange = ref(null)
const requirementsCard = ref(null)
const changesToggle = ref(null)
const correctionModal = ref(false)
const correction = ref('')
const correctionError = ref('')
let handledChangeId = null
let cardHighlight
const projectClosed = computed(() => ['Completed', 'Cancelled'].includes(project.value?.status))
const canManage = computed(() => auth.isAdmin && !projectClosed.value)
const canWork = computed(() => !projectClosed.value && (canManage.value || task.value?.assignees?.some(person => person.id === auth.user?.id)))
const editable = computed(() => ['Pending', 'InProgress', 'Blocked'].includes(task.value?.status))
const mutable = computed(() => canWork.value && editable.value)
const terminal = computed(() => ['Completed', 'Cancelled'].includes(task.value?.status))
const activeBlockers = computed(() => blockers.value.filter(item => !item.isResolved))
const availableAssigneeMembers = computed(() => members.value.map(member => ({ ...member, id: member.userId, isActive: true })))
const activeStages = computed(() => stages.value.filter(stage => stage.isActive && stage.id !== task.value?.stageId))
const requirement = computed(() => task.value?.completionRequirement || 'Review')
const needsEvidence = computed(() => requiresEvidence(requirement.value))
const missingEvidence = computed(() => needsEvidence.value && !attachments.value.length)
const actions = computed(() => canWork.value ? workflowActions(task.value?.status, canManage.value, requirement.value) : [])
const latestCorrection = computed(() => changes.value.find(event => event.activityType === 'TaskChangesRequested'))
const pendingCorrection = computed(() => {
  const status = task.value?.status === 'Blocked' ? task.value.statusBeforeBlocked : task.value?.status
  return status === 'InProgress' ? latestCorrection.value : null
})
const displayedCorrection = computed(() => selectedChange.value?.activityType === 'TaskChangesRequested' ? selectedChange.value : pendingCorrection.value)
const displayedEdit = computed(() => selectedChange.value?.activityType === 'TaskCompletionRequirementsUpdated' ? selectedChange.value : null)
const showingHistoricalChange = computed(() => selectedChange.value && selectedChange.value.id !== pendingCorrection.value?.id)
const availableDependencies = computed(() => projectTasks.value.filter(item => item.id !== task.value?.id && !dependencies.value.some(dependency => dependency.dependsOnTask.id === item.id)))
const canDeleteComment = comment => !projectClosed.value && (comment.author.id === auth.user?.id || canManage.value)
const canDeleteAttachment = attachment => !projectClosed.value &&
  !(task.value?.status === 'Completed' && needsEvidence.value && attachments.value.length === 1) &&
  (attachment.uploadedBy.id === auth.user?.id || canManage.value)
const formatFileSize = bytes => bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / (1024 * 1024)).toFixed(1)} MB`
const activityDate = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' })

async function load() {
  const requestedTaskId = props.taskId
  loading.value = true
  try {
    const data = await Promise.all([
      tasksService.get(requestedTaskId), tasksService.subtasks(requestedTaskId), tasksService.blockers(requestedTaskId),
      tasksService.dependencies(requestedTaskId), tasksService.dependents(requestedTaskId), tasksService.activity(requestedTaskId),
      commentsService.list(requestedTaskId), attachmentsService.list(requestedTaskId),
      tasksService.changes(requestedTaskId).catch(cause => ({ error: cause.message }))
    ])
    if (requestedTaskId !== props.taskId) return
    ;[task.value, subtasks.value, blockers.value, dependencies.value, dependents.value] = data
    activity.value = data[5].items || []; activityCursor.value = data[5].nextCursor
    comments.value = data[6].items || []; commentCursor.value = data[6].nextCursor
    attachments.value = data[7] || []
    if (data[8].error) changesError.value = data[8].error
    else applyChanges(data[8])
    const detail = await projectsService.get(task.value.projectId)
    if (requestedTaskId !== props.taskId) return
    project.value = detail
    if (canManage.value) [members.value, stages.value] = await Promise.all([
      projectsService.members(task.value.projectId), projectsService.stages(task.value.projectId)
    ])
    if (canWork.value) projectTasks.value = await projectsService.tasks(task.value.projectId)
  } catch (cause) {
    if (requestedTaskId !== props.taskId) return
    if (cause.status === 403) {
      task.value = null
      error.value = 'Ya no tienes permiso para ver esta tarea.'
    } else {
      error.value = cause.message
    }
  }
  finally { if (requestedTaskId === props.taskId) loading.value = false }
}
async function run(operation, { success, onError = message => { error.value = message } } = {}) {
  if (busy.value) return
  busy.value = true; error.value = ''; feedback.value = ''
  try {
    await operation()
    await load()
    if (task.value && success) feedback.value = success
    return true
  } catch (cause) {
    onError(adminErrorMessage(cause))
    if ([403, 409].includes(cause.status)) await load()
  }
  finally { busy.value = false }
}
function applyChanges(feed, append = false) {
  changes.value = append ? appendUnique(changes.value, feed.items) : feed.items
  changesCursor.value = feed.nextCursor
  changesError.value = ''
}
async function loadChanges(cursor) {
  if (loadingChanges.value) return
  const taskId = props.taskId
  loadingChanges.value = true
  try {
    const feed = await tasksService.changes(taskId, { cursor })
    if (taskId === props.taskId) applyChanges(feed, Boolean(cursor))
  } catch (cause) {
    if (taskId === props.taskId) changesError.value = cause.message
  } finally { if (taskId === props.taskId) loadingChanges.value = false }
}
async function selectChange(event) {
  selectedChange.value = event
  await nextTick()
  const card = requirementsCard.value
  if (!card) return
  const reduceMotion = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
  card.focus({ preventScroll: true })
  card.scrollIntoView?.({ behavior: reduceMotion ? 'instant' : 'smooth', block: 'start' })
  if (!reduceMotion) {
    cardHighlight?.cancel()
    cardHighlight = card.animate?.([{ backgroundColor: 'var(--yellow-soft)' }, { backgroundColor: 'var(--paper)' }], { duration: 1100, easing: 'ease-out' })
  }
}
async function focusLinkedChange(changeId) {
  const taskId = props.taskId
  const stillCurrent = () => props.taskId === taskId && route.query.change === changeId
  panelOpen.value = true
  try {
    const found = changes.value.find(event => event.id === changeId)
    const event = found || (await tasksService.changes(taskId, { changeId })).items[0]
    if (!stillCurrent()) return
    if (event) await selectChange(event)
    else changesError.value = 'El cambio de esta notificación ya no está disponible en esta tarea.'
  } catch (cause) {
    if (stillCurrent()) changesError.value = cause.message
  }
}
function closeChanges() {
  panelOpen.value = false
  selectedChange.value = null
  changesToggle.value?.focus()
}
function workflow(action) {
  if (action === 'request-changes') {
    correction.value = ''
    correctionError.value = ''
    correctionModal.value = true
    return
  }
  const success = {
    start: 'Tarea iniciada. Su estado es En progreso.',
    'submit-review': 'Tarea enviada a revisión. Administración puede aprobarla o pedir cambios.',
    complete: 'Tarea completada.'
  }[action]
  return run(async () => {
    await tasksService.workflow(task.value.id, action, task.value.version)
    if (action === 'submit-review' || action === 'complete') selectedChange.value = null
  }, { success })
}
async function sendCorrection() {
  const indication = correction.value.trim()
  if (!indication) return
  correctionError.value = ''
  await run(async () => {
    await tasksService.requestChanges(task.value.id, task.value.version, indication)
    correctionModal.value = false
  }, { success: 'Solicitud enviada. La indicación está visible en Requisitos de cierre.', onError: message => { correctionError.value = message } })
}
function assignResponsible(userId) {
  const name = availableAssigneeMembers.value.find(member => member.id === userId)?.fullName
  return run(() => tasksService.addAssignee(task.value.id, userId, task.value.version), {
    success: name ? `${name} quedó asignado a esta tarea.` : 'Responsable asignado.'
  })
}
async function addSubtask() {
  const title = subtaskTitle.value.trim()
  if (!title) return
  subtaskFeedback.value = ''
  if (await run(() => tasksService.createSubtask(task.value.id, title, task.value.version))) {
    subtaskFeedback.value = `Subtarea añadida: ${title}.`
    await closeSubtaskForm()
  }
}
async function openSubtaskForm() {
  addingSubtask.value = true
  subtaskFeedback.value = ''
  await nextTick()
  subtaskInput.value?.focus()
}
async function closeSubtaskForm() {
  addingSubtask.value = false
  subtaskTitle.value = ''
  await nextTick()
  addSubtaskButton.value?.focus()
}
async function saveSubtask() {
  const draft = editingSubtask.value
  const title = draft.title.trim()
  if (!title) return
  subtaskFeedback.value = ''
  if (await run(() => tasksService.updateSubtask(task.value.id, draft.id, title, task.value.version))) {
    editingSubtask.value = null
    subtaskFeedback.value = `Subtarea actualizada: ${title}.`
  }
}
async function setSubtaskCompleted(item, completed) {
  if (busy.value || !mutable.value || item.isCompleted === completed) return
  subtaskFeedback.value = ''
  const action = completed ? 'complete' : 'reopen'
  if (await run(() => tasksService.subtaskAction(task.value.id, item.id, action, task.value.version))) {
    subtaskFeedback.value = completed ? `Paso completado: ${item.title}.` : `Paso reabierto: ${item.title}.`
  }
}
async function loadMore(kind) {
  if (paging.value) return
  paging.value = kind; error.value = ''
  try {
    if (kind === 'activity') {
      const feed = await tasksService.activity(task.value.id, activityCursor.value)
      activity.value = appendUnique(activity.value, feed.items); activityCursor.value = feed.nextCursor
    } else {
      const feed = await commentsService.list(task.value.id, commentCursor.value)
      comments.value = appendUnique(comments.value, feed.items); commentCursor.value = feed.nextCursor
    }
  } catch (cause) { error.value = cause.message }
  finally { paging.value = '' }
}
async function comment() {
  if (commentContent.value.trim()) await run(async () => { await commentsService.create(task.value.id, commentContent.value); commentContent.value = '' })
}
async function updateComment(comment) {
  await run(async () => { await commentsService.update(task.value.id, comment.id, editingComment.value.content); editingComment.value = null })
}
async function upload() {
  if (!selectedFile.value || busy.value) return
  uploading.value = true
  try { await run(async () => { await attachmentsService.upload(task.value.id, selectedFile.value); selectedFile.value = null; if (fileInput.value) fileInput.value.value = '' }) }
  finally { uploading.value = false }
}
async function download(attachment) {
  try {
    const blob = await attachmentsService.download(`/api/tasks/${task.value.id}/attachments/${attachment.id}/download`)
    const url = URL.createObjectURL(blob); const link = document.createElement('a')
    link.href = url; link.download = attachment.fileName; link.click(); URL.revokeObjectURL(url)
  } catch (cause) { error.value = cause.message }
}
async function cancel() {
  if (window.confirm('¿Cancelar esta tarea? No podrá continuar su flujo de trabajo.'))
    await run(() => tasksService.workflow(task.value.id, 'cancel', task.value.version))
}
async function addDependency() {
  await run(async () => { await tasksService.addDependency(task.value.id, dependencyTaskId.value, task.value.version); dependencyTaskId.value = '' })
}
function removeDependency(item) {
  if (window.confirm('¿Quitar esta dependencia?'))
    run(() => tasksService.removeDependency(task.value.id, item.id, task.value.version))
}
watch(() => props.taskId, () => {
  task.value = null; error.value = ''; editModal.value = false; editingComment.value = null
  selectedFile.value = null; moveStageId.value = ''; dependencyTaskId.value = ''; commentContent.value = ''; subtaskTitle.value = ''; blockerDescription.value = ''
  changes.value = []; changesCursor.value = null; changesError.value = ''; loadingChanges.value = false
  feedback.value = ''; subtaskFeedback.value = ''; editingSubtask.value = null; addingSubtask.value = false
  panelOpen.value = false; selectedChange.value = null; handledChangeId = null; correctionModal.value = false
  load()
}, { immediate: true })
watch([() => route?.query.change, loading], ([changeId, isLoading]) => {
  if (isLoading || !task.value || typeof changeId !== 'string' || handledChangeId === changeId ||
    !/^[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(changeId)) return
  handledChangeId = changeId
  focusLinkedChange(changeId)
}, { flush: 'post', immediate: true })
</script>

<template>
  <section class="page task-page">
    <AsyncState :loading="loading && !task" :error="!task ? error : ''" :empty="false">
      <header class="page-header task-header">
        <div><RouterLink :to="`/projects/${task.projectId}`" class="back-link">Volver al tablero</RouterLink><h1>{{ task.title }}</h1><div class="inline-badges"><Badges :value="task.status" /><Badges :value="task.priority" type="priority" /></div></div>
        <div class="action-row">
          <button ref="changesToggle" type="button" class="button secondary" :class="{ 'task-changes-available': changes.length }"
            :aria-expanded="panelOpen" :aria-controls="panelOpen ? 'task-changes-panel' : undefined" @click="panelOpen = !panelOpen">Cambios<template v-if="changes.length"> · {{ changes.length }}{{ changesCursor ? '+' : '' }}</template></button>
          <button v-if="canManage" class="button secondary" :disabled="busy" @click="editModal = true">Editar</button>
          <button v-for="action in actions" :key="action.id" :class="['button', action.secondary ? 'secondary' : 'primary']" :disabled="busy || (missingEvidence && ['submit-review', 'complete'].includes(action.id))" @click="workflow(action.id)">{{ action.label }}</button>
          <button v-if="canManage && !terminal" class="danger-button" :disabled="busy" @click="cancel">Cancelar tarea</button>
        </div>
      </header>
      <p class="description">{{ task.description || 'Esta tarea no tiene descripción.' }}</p>
      <p v-if="!canWork" class="muted">Puedes consultar y colaborar. Para gestionar el trabajo debes estar asignado a esta tarea.</p>
      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      <p v-if="feedback" class="task-action-feedback" role="status">{{ feedback }}</p>
      <p v-if="busy && !uploading" class="muted" role="status">Guardando cambios...</p>
      <section v-if="task.status === 'Blocked'" class="blocked-task-surface task-blocked-callout" aria-labelledby="task-paused-title">
        <div><h2 id="task-paused-title">Trabajo en pausa</h2><p>Revisa qué impide avanzar en esta tarea.</p></div>
        <a href="#task-blockers" class="button secondary">Ver bloqueos<template v-if="activeBlockers.length"> · {{ activeBlockers.length }}</template></a>
      </section>
      <section v-if="pendingCorrection" class="task-correction-callout" aria-labelledby="task-correction-title">
        <div>
          <h2 id="task-correction-title">Cambios solicitados</h2>
          <p>{{ pendingCorrection.metadata?.correction || 'Consulta la solicitud de corrección de esta tarea.' }}</p>
        </div>
        <button type="button" class="button secondary" @click="selectChange(pendingCorrection)">Ver corrección</button>
      </section>
      <div class="task-detail-layout" :class="{ 'with-changes': panelOpen }">
      <div class="detail-grid">
        <section ref="requirementsCard" class="detail-section task-requirements-card" tabindex="-1" aria-labelledby="task-requirements-title">
          <header><h2 id="task-requirements-title">Requisitos de cierre</h2></header>
          <p v-if="requirement === 'None'">Cierre directo disponible para administración después de iniciar la tarea.</p>
          <p v-else><strong>{{ completionRequirementLabels[requirement] }}</strong></p>
          <p v-if="task.completionInstructions">{{ task.completionInstructions }}</p>
          <ul v-if="!terminal && requirement !== 'None'">
            <li v-if="requiresReview(requirement) && !pendingCorrection">{{ task.status === 'InReview' ? 'Pendiente de aprobación por administración.' : 'Envía la tarea a revisión cuando termines el trabajo.' }}</li>
            <li v-if="needsEvidence">{{ missingEvidence ? 'Falta adjuntar al menos un archivo de evidencia.' : 'Evidencia adjunta.' }}</li>
          </ul>
          <TaskChangeDetails v-if="displayedCorrection" :event="displayedCorrection" :project-id="task.projectId" :pending="displayedCorrection.id === pendingCorrection?.id">
            <p v-if="canWork && displayedCorrection.id === pendingCorrection?.id" class="muted">Haz la corrección y pulsa <strong>Enviar a revisión</strong> cuando la tarea esté lista.</p>
          </TaskChangeDetails>
          <TaskChangeDetails v-if="displayedEdit" :event="displayedEdit" :project-id="task.projectId" />
          <button v-if="showingHistoricalChange" type="button" class="text-button return-current-requirements" @click="selectedChange = null; requirementsCard?.focus()">Volver a los requisitos actuales</button>
        </section>
        <section class="detail-section">
          <header><h2>{{ canManage ? 'Administración' : 'Responsables de la tarea' }}</h2></header>
          <template v-if="canManage">
            <label class="move-select">Mover a etapa<select v-model="moveStageId"><option value="">Selecciona una etapa</option><option v-for="stage in activeStages" :key="stage.id" :value="stage.id">{{ stage.name }}</option></select></label>
            <button class="button secondary" :disabled="busy || !moveStageId" @click="run(async () => { await tasksService.move(task.id, moveStageId, task.version); moveStageId = '' })">Mover tarea</button>
            <h3>Responsables de la tarea</h3>
            <p class="muted">Las personas asignadas pueden trabajar en esta tarea. Administración se encarga de aprobarla.</p>
          </template>
          <ul v-if="task.assignees.length" class="task-assignees">
            <li v-for="person in task.assignees" :key="person.id">
              <span class="task-assignee-person"><PersonAvatar :person="person" :project-id="task.projectId" /> <strong>{{ person.fullName }}</strong></span>
              <PersonBadges :areas="person.areas" role="Responsable" />
              <button v-if="canManage" type="button" class="text-button danger" :aria-label="`Quitar asignación de ${person.fullName}`" :disabled="busy" @click="run(() => tasksService.removeAssignee(task.id, person.id, task.version))">Quitar</button>
            </li>
          </ul>
          <p v-else class="muted">Sin responsables asignados.</p>
          <MemberSelector v-if="canManage" :users="availableAssigneeMembers" :members="task.assignees.map(item => ({ ...item, userId: item.id }))" :submitting="busy" action-label="Asignar responsable" @add="assignResponsible" />
        </section>
        <section class="detail-section task-subtasks">
          <header class="task-help-heading">
            <h2>Subtareas</h2>
            <InfoTip label="¿Para qué sirven las subtareas?" text="Úsalas como lista de pasos cuando una tarea tiene varias partes."
              example="En «Preparar informe», revisa las cifras y comprueba las firmas."
              note="Marcar un paso no cierra la tarea." />
          </header>
          <p class="muted subtask-purpose">Divide el trabajo en pasos para saber qué falta antes de dar por terminada la tarea.</p>
          <div v-if="task.subtaskProgress.total" class="subtask-progress">
            <span>{{ task.subtaskProgress.completed }} de {{ task.subtaskProgress.total }} pasos completados</span>
            <progress aria-label="Progreso de subtareas" :value="task.subtaskProgress.completed" :max="task.subtaskProgress.total" />
          </div>
          <p v-if="subtaskFeedback" class="task-action-feedback" role="status">{{ subtaskFeedback }}</p>
          <ul v-if="subtasks.length" class="check-list subtask-notes">
            <li v-for="item in subtasks" :key="item.id" :class="{ 'step-done': item.isCompleted }">
              <input v-if="mutable && !item.isCompleted" class="subtask-check" type="checkbox" :aria-label="`Completar subtarea ${item.title}`" :disabled="busy" @click.prevent="setSubtaskCompleted(item, true)" />
              <span v-else class="subtask-state" aria-hidden="true">{{ item.isCompleted ? '✓' : '○' }}</span>
              <form v-if="mutable && editingSubtask?.id === item.id" class="compact-form subtask-editor" @submit.prevent="saveSubtask">
                <input v-model="editingSubtask.title" aria-label="Editar título de subtarea" maxlength="300" required />
                <button class="text-button" :disabled="busy || !editingSubtask.title.trim()">Guardar</button>
                <button type="button" class="text-button" :disabled="busy" @click="editingSubtask = null">Cancelar</button>
              </form>
              <template v-else>
                <div class="subtask-note"><strong>{{ item.title }}</strong><small v-if="item.isCompleted">Completada</small></div>
                <div v-if="mutable" class="subtask-actions">
                  <button v-if="item.isCompleted" type="button" class="text-button" :aria-label="`Reabrir subtarea ${item.title}`" :disabled="busy" @click="setSubtaskCompleted(item, false)">Reabrir</button>
                  <button type="button" class="text-button" :aria-label="`Editar subtarea ${item.title}`" :disabled="busy" @click="editingSubtask = { id: item.id, title: item.title }">Editar</button>
                  <button type="button" class="text-button danger" :aria-label="`Eliminar subtarea ${item.title}`" :disabled="busy" @click="run(() => tasksService.deleteSubtask(task.id, item.id, task.version))">Eliminar</button>
                </div>
              </template>
            </li>
          </ul>
          <p v-else class="muted">Sin subtareas.</p>
          <form v-if="mutable && addingSubtask" class="compact-form subtask-add-form" @submit.prevent="addSubtask">
            <input ref="subtaskInput" v-model="subtaskTitle" aria-label="Nueva subtarea" maxlength="300" placeholder="Título de la subtarea" required />
            <button class="button primary" :disabled="busy || !subtaskTitle.trim()">Añadir</button>
            <button type="button" class="button secondary" :disabled="busy" @click="closeSubtaskForm">Cancelar</button>
          </form>
          <button v-else-if="mutable" ref="addSubtaskButton" type="button" class="button secondary subtask-add-button" :disabled="busy" @click="openSubtaskForm">+ Añadir subtarea</button>
        </section>
        <section id="task-blockers" class="detail-section" :class="{ 'blocked-task-surface': task.status === 'Blocked' }">
          <header class="task-help-heading"><h2>Bloqueos</h2><InfoTip label="¿Qué es un bloqueo?" text="Reporta aquí algo que te impide avanzar, como un archivo que falta." /></header>
          <div v-if="activeBlockers.length" class="blocker-list"><article v-for="blocker in activeBlockers" :key="blocker.id"><b>{{ blockerLabels[blocker.type] || 'Otro' }}</b><p>{{ blocker.description }}</p><button v-if="mutable" class="text-button" :disabled="busy" @click="run(() => tasksService.resolveBlocker(task.id, blocker.id, task.version))">Resolver</button></article></div>
          <p v-else class="muted">No hay bloqueos activos.</p>
          <form v-if="mutable" class="blocker-form" @submit.prevent="run(async () => { await tasksService.reportBlocker(task.id, blockerType, blockerDescription, task.version); blockerDescription = '' })">
            <label class="move-select">Tipo de bloqueo<select v-model="blockerType"><option v-for="(label, value) in blockerLabels" :key="value" :value="value">{{ label }}</option></select></label>
            <textarea v-model="blockerDescription" aria-label="Descripción del bloqueo" placeholder="Describe el bloqueo" required /><button class="button secondary" :disabled="busy">Reportar bloqueo</button>
          </form>
        </section>
        <section class="detail-section">
          <header class="task-help-heading"><h2>Dependencias</h2><InfoTip label="¿Qué es una dependencia?" text="Es otra tarea que debe completarse primero para poder iniciar, enviar a revisión o completar esta tarea." /></header>
          <ul class="link-list"><li v-for="item in dependencies" :key="item.id"><RouterLink :to="`/tasks/${item.dependsOnTask.id}`">{{ item.dependsOnTask.title }}</RouterLink><Badges :value="item.dependsOnTask.status" /><button v-if="mutable" class="text-button danger" :disabled="busy" @click="removeDependency(item)">Quitar</button></li><li v-if="!dependencies.length" class="muted">No depende de otras tareas.</li></ul>
          <form v-if="mutable" class="admin-form" @submit.prevent="addDependency">
            <label>Tarea que debe terminar primero<select v-model="dependencyTaskId" required><option value="">Selecciona una tarea</option><option v-for="item in availableDependencies" :key="item.id" :value="item.id">{{ item.title }}</option></select></label>
            <button class="button secondary" :disabled="busy || !dependencyTaskId">Agregar dependencia</button>
          </form>
          <h3 v-if="dependents.length">Tareas que dependen de esta</h3>
          <ul v-if="dependents.length" class="link-list"><li v-for="item in dependents" :key="item.dependencyId"><RouterLink :to="`/tasks/${item.task.id}`">{{ item.task.title }}</RouterLink></li></ul>
        </section>
        <section class="detail-section attachments">
          <header><h2>Archivos</h2></header>
          <label v-if="!projectClosed" class="file-picker">Adjuntar archivo<input ref="fileInput" type="file" @change="selectedFile = $event.target.files?.[0] || null" /></label>
          <button v-if="!projectClosed" class="button secondary" :disabled="busy || !selectedFile" @click="upload">{{ uploading ? 'Subiendo archivo...' : 'Subir archivo' }}</button>
          <p v-if="selectedFile" class="muted">{{ selectedFile.name }}</p>
          <ul class="attachment-list"><li v-for="attachment in attachments" :key="attachment.id"><div><b>{{ attachment.fileName }}</b><small>{{ attachment.contentType }} · {{ formatFileSize(attachment.sizeBytes) }} · {{ attachment.uploadedBy.fullName }}</small></div><button class="text-button" @click="download(attachment)">Descargar</button><button v-if="canDeleteAttachment(attachment)" class="text-button danger" :disabled="busy" @click="run(() => attachmentsService.remove(task.id, attachment.id))">Eliminar</button></li><li v-if="!attachments.length" class="muted">No hay archivos adjuntos.</li></ul>
        </section>
        <section class="detail-section comments">
          <header><h2>Comentarios</h2></header>
          <form v-if="!projectClosed" class="comment-form" @submit.prevent="comment"><textarea v-model="commentContent" maxlength="4000" aria-label="Nuevo comentario" placeholder="Escribe una actualización para el equipo" required /><button class="button primary" :disabled="busy">Comentar</button></form>
          <ol class="comment-list">
            <li v-for="item in comments" :key="item.id">
              <header class="comment-author">
                <PersonAvatar :person="item.author" :project-id="task.projectId" />
                <div><strong>{{ item.author.fullName }}</strong><p class="comment-meta"><time :datetime="item.createdAt">{{ activityDate.format(new Date(item.createdAt)) }}</time><span v-if="item.isEdited">Editado</span></p></div>
              </header>
              <textarea v-if="editingComment?.id === item.id" v-model="editingComment.content" aria-label="Editar comentario" maxlength="4000" />
              <p v-else>{{ item.content }}</p>
              <div v-if="canDeleteComment(item)" class="comment-actions">
                <template v-if="editingComment?.id === item.id">
                  <button type="button" class="button secondary" :disabled="busy || !editingComment.content.trim()" @click="updateComment(item)">Guardar</button>
                  <button type="button" class="button secondary" :disabled="busy" @click="editingComment = null">Cancelar</button>
                </template>
                <template v-else>
                  <button v-if="item.author.id === auth.user?.id" type="button" class="button secondary" :disabled="busy" @click="editingComment = { ...item }">Editar</button>
                  <button type="button" class="button secondary danger" :disabled="busy" @click="run(() => commentsService.remove(task.id, item.id))">Eliminar</button>
                </template>
              </div>
            </li>
            <li v-if="!comments.length" class="muted">Aún no hay comentarios.</li>
          </ol>
          <button v-if="commentCursor" class="button secondary" :disabled="Boolean(paging)" @click="loadMore('comments')">{{ paging === 'comments' ? 'Cargando...' : 'Cargar más comentarios' }}</button>
        </section>
        <section class="detail-section activity">
          <header><h2>Historial de la tarea</h2></header>
          <TaskActivityLog :activity="activity" :subtasks="subtasks" :project-id="task.projectId" />
          <button v-if="activityCursor" class="button secondary" :disabled="Boolean(paging)" @click="loadMore('activity')">{{ paging === 'activity' ? 'Cargando...' : 'Cargar más actividad' }}</button>
        </section>
      </div>
      <TaskChangesPanel v-if="panelOpen" :items="changes" :project-id="task.projectId" :selected-id="selectedChange?.id" :error="changesError"
        :has-more="Boolean(changesCursor)" :loading="loadingChanges" @close="closeChanges" @select="selectChange"
        @load-more="loadChanges(changesCursor)" @retry="loadChanges()" />
      </div>
      <BaseModal v-model="correctionModal" title="Solicitar cambios">
        <form class="admin-form" @submit.prevent="sendCorrection">
          <label>¿Qué se debe corregir?<textarea v-model="correction" maxlength="1000" required /></label>
          <p v-if="correctionError" class="form-error" role="alert">{{ correctionError }}</p>
          <button class="button primary" :disabled="busy || !correction.trim()">Enviar solicitud</button>
        </form>
      </BaseModal>
      <BaseModal v-model="editModal" title="Editar tarea"><TaskForm :task="task" :submitting="busy" @submit="form => run(async () => { await tasksService.update(task.id, taskPayload(form, task.version)); editModal = false })" /></BaseModal>
    </AsyncState>
  </section>
</template>

<style scoped>
.task-detail-layout { margin-top: 28px; }
.task-detail-layout .detail-grid { margin-top: 0; min-width: 0; }
.task-detail-layout.with-changes { display: grid; gap: 16px; align-items: start; }
.task-requirements-card { scroll-margin-top: 88px; }
.task-requirements-card:focus-visible { outline: 2px solid var(--focus); outline-offset: 2px; }
.return-current-requirements { margin-top: 10px; min-height: 36px; }
.task-action-feedback { padding: 8px 12px; margin-block: 8px; border-radius: 8px; background: var(--inset); color: var(--heading); }
.subtask-editor { flex: 1; flex-wrap: wrap; }
.task-subtasks { align-self: start; }
.subtask-purpose { margin-bottom: 10px; }
.subtask-progress { display: grid; gap: 5px; margin-block: 12px; color: var(--muted); font-size: .87rem; }
.subtask-progress progress { width: 100%; height: 5px; accent-color: var(--blue); }
.subtask-notes li { align-items: center; flex-wrap: wrap; gap: 6px 10px; padding: 6px 10px; border: 1px solid var(--line); border-inline-start: 3px solid var(--blue); border-radius: 8px; background: var(--inset); }
.subtask-notes li.step-done { border-inline-start-color: var(--green); }
.subtask-note { display: grid; flex: 1 1 12ch; min-width: 0; overflow-wrap: anywhere; }
.subtask-note small { color: var(--muted); }
.subtask-check, .subtask-notes .subtask-state { flex: 0 0 24px; width: 24px; height: 24px; margin: 0; }
.subtask-notes .subtask-state { display: grid; place-items: center; color: var(--green); font-weight: 750; }
.subtask-actions { display: flex; flex-wrap: wrap; gap: 4px 10px; }
.subtask-actions button { min-height: 40px; }
#task-blockers { scroll-margin-top: 88px; }
.task-blocked-callout { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 10px; padding: 14px 16px; border: 1px solid var(--line); border-radius: 8px; }
.task-blocked-callout p { margin: 4px 0 0; color: var(--muted); }
.task-header .task-changes-available {
  border-color: var(--status-info);
  background: var(--status-info-surface);
  color: var(--status-info);
}
.task-correction-callout {
  display: flex;
  align-items: center;
  justify-content: space-between;
  flex-wrap: wrap;
  gap: 10px 16px;
  padding: 14px 16px;
  margin-block: 12px;
  border: 1px solid var(--line);
  border-inline-start: 4px solid var(--status-review);
  border-radius: 8px;
  background: var(--status-review-surface);
}
.task-correction-callout h2 { color: var(--status-review); font-size: 1.05rem; }
.task-correction-callout p { margin: 4px 0 0; overflow-wrap: anywhere; white-space: pre-wrap; }
.detail-section .task-help-heading { position: relative; justify-content: flex-start; gap: 2px; margin-bottom: 8px; }
.subtask-add-form { flex-wrap: wrap; }
.subtask-add-form input { min-width: 12ch; }
.subtask-add-form, .subtask-add-button { margin-top: 8px; }
.comment-list .comment-author { justify-content: flex-start; align-items: center; gap: 10px; }
.comment-list .comment-author strong { overflow-wrap: anywhere; }
.comment-list .comment-meta { color: var(--muted); font-size: .875rem; line-height: 1.4; }
.comment-list .comment-meta { display: flex; flex-wrap: wrap; gap: 4px 10px; margin: 3px 0 0; }
.comment-actions { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 8px; }
.comment-actions button { min-height: 44px; }
.comment-actions .danger { color: var(--red); }
.task-assignees { list-style: none; margin: 0; padding: 0; }
.task-assignees li { display: flex; align-items: center; flex-wrap: wrap; gap: 8px; padding-block: 8px; border-bottom: 1px solid var(--line); }
.task-assignee-person { display: flex; align-items: center; gap: 8px; flex: 1; overflow-wrap: anywhere; }
@media (min-width: 1180px) {
  .task-detail-layout.with-changes { grid-template-columns: minmax(0, 1fr) minmax(250px, 300px); }
  .task-detail-layout .task-changes-panel { position: sticky; top: 88px; max-height: calc(100vh - 105px); overflow-y: auto; }
}
@media (max-width: 1179px) {
  .task-detail-layout .task-changes-panel { grid-row: 1; }
}
</style>
