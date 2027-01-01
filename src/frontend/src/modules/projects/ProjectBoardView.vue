<script setup>
import { computed, onMounted, ref, watch } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useAuthStore } from '../../app/stores/auth.store'; import { projectsService } from './projects.service'; import { stagesService } from './stages.service'; import { usersService } from './users.service'; import { tasksService } from '../tasks/tasks.service'; import { adminErrorMessage, projectPayload, runAdminMutation, taskPayload } from '../../app/services/admin-ui'; import AsyncState from '../../shared/components/AsyncState.vue'; import Badges from '../../shared/components/Badges.vue'; import BaseModal from '../../shared/components/BaseModal.vue'; import ProjectForm from './ProjectForm.vue'; import StageForm from './StageForm.vue'; import TaskForm from '../tasks/TaskForm.vue'; import ProjectMembersPanel from './ProjectMembersPanel.vue'; import StageMembersPanel from './StageMembersPanel.vue'
import ProjectActivity from './ProjectActivity.vue'
import ProjectClosureDialog from './ProjectClosureDialog.vue'
import ProjectOverview from './ProjectOverview.vue'
import ProjectTeamActionDialog from './ProjectTeamActionDialog.vue'
import StageBoard from './StageBoard.vue'
import { projectViewLocation } from './project-view-location'
import { calendarDate } from '../../shared/presentation'
import { mailPath } from '../correspondence/mail-ui'
const props = defineProps({ projectId: String }); const auth = useAuthStore(); const project = ref(null); const stages = ref([]); const tasks = ref([]); const members = ref([]); const users = ref([]); const stageMembers = ref({}); const loading = ref(true); const error = ref(''); const route = useRoute(); const router = useRouter(); const tabLoading = ref(false); const tabError = ref(''); const actionError = ref(''); const busy = ref(false); const editProject = ref(false); const stageModal = ref(null); const taskModal = ref(null)
const canManage = computed(() => auth.isAdmin); const editable = computed(() => ['Active', 'Paused'].includes(project.value?.status)); const tabs = computed(() => [
  { id: 'summary', label: 'Resumen' },
  { id: 'board', label: 'Tablero' },
  { id: 'members', label: 'Equipo' },
  ...(canManage.value ? [{ id: 'settings', label: 'Configurar etapas' }] : []),
  { id: 'activity', label: 'Historial' }
])
const activeTab = computed(() => tabs.value.some(tab => tab.id === route.query.tab) ? route.query.tab : 'board')
function selectTab(tab) {
  if (tab === activeTab.value) return
  router.push(projectViewLocation(props.projectId, tab, route.query))
}
const stageMemberList = stage => stageMembers.value[stage.id] || []
const teamAction = ref(null)
const closureAction = ref(null)
const orderFeedback = ref('')
const orderError = ref('')
let workViewsLoaded = false
let loadSequence = 0
async function load() {
  const sequence = ++loadSequence
  const summaryOnly = activeTab.value === 'summary'
  workViewsLoaded = false
  loading.value = true
  error.value = ''
  try {
    const detailRequest = projectsService.get(props.projectId)
    const workRequests = summaryOnly ? [] : [
      projectsService.stages(props.projectId), projectsService.tasks(props.projectId), projectsService.members(props.projectId)
    ]
    const [detail, stageList, taskList, memberList] = await Promise.all([detailRequest, ...workRequests])
    if (sequence !== loadSequence) return
    if (!summaryOnly) {
      stages.value = stageList
      tasks.value = taskList
      members.value = memberList
    }
    workViewsLoaded = !summaryOnly
    project.value = detail
  } catch (cause) { if (sequence === loadSequence) error.value = cause.message }
  finally { if (sequence === loadSequence) loading.value = false }
}
watch(activeTab, tab => {
  if (tab === 'summary' ? loading.value || error.value : !workViewsLoaded) load()
})
watch([activeTab, project, canManage, loading], async ([tab, detail, manage, loadingProject], _, onCleanup) => {
  let cancelled = false
  onCleanup(() => { cancelled = true })
  tabError.value = ''
  tabLoading.value = false
  if (loadingProject || !detail || !manage || !['members', 'settings'].includes(tab)) return
  if (tab === 'members' && !editable.value) return
  tabLoading.value = true
  try {
    if (tab === 'members') {
      const result = await usersService.list()
      if (!cancelled) users.value = result
    } else {
      const result = await stagesService.projectMembers(detail.id)
      if (!cancelled) stageMembers.value = result
    }
  } catch (cause) { if (!cancelled) tabError.value = cause.message }
  finally { if (!cancelled) tabLoading.value = false }
})
async function mutate(operation) { busy.value = true; actionError.value = ''; const ok = await runAdminMutation(operation, load, message => actionError.value = message); busy.value = false; return ok }
async function saveProject(form) { if (await mutate(() => projectsService.update(project.value.id, { ...projectPayload(form), version: project.value.version }))) editProject.value = false }
async function lifecycle(action) { await mutate(() => projectsService.lifecycle(project.value.id, action, project.value.version)) }
function refreshAfterDialog() {
  teamAction.value = null
  closureAction.value = null
  return load()
}
async function saveStage(form) { const current = stageModal.value; const operation = current?.stage ? () => stagesService.update(project.value.id, current.stage.id, { ...form, version: current.stage.version }) : () => stagesService.create(project.value.id, form); if (await mutate(operation)) stageModal.value = null }
async function reorder(stageId, target) {
  if (!canManage.value || !editable.value || busy.value || target < 0 || target >= stages.value.length) return

  const index = stages.value.findIndex(stage => stage.id === stageId)
  if (index < 0 || index === target) return

  const ordered = [...stages.value]
  const [moved] = ordered.splice(index, 1)
  ordered.splice(target, 0, moved)
  const payload = ordered.map((stage, position) => ({ stageId: stage.id, position: position + 1, version: stage.version }))

  busy.value = true
  orderError.value = ''
  orderFeedback.value = 'Guardando el orden...'
  try {
    await stagesService.reorder(props.projectId, payload, moved.id)
    try {
      stages.value = await projectsService.stages(props.projectId)
      orderFeedback.value = `${moved.name} quedó en la posición ${target + 1}.`
    } catch {
      orderFeedback.value = ''
      orderError.value = 'El orden se guardó. Recarga la página para ver la posición actual.'
    }
  } catch (cause) {
    orderFeedback.value = ''
    orderError.value = adminErrorMessage(cause)
    if (cause?.status === 409) {
      try { stages.value = await projectsService.stages(props.projectId) }
      catch { orderError.value = 'El orden cambió. Recarga la página antes de mover una etapa.' }
    }
  } finally {
    busy.value = false
  }
}
async function saveTask(form) { const stage = taskModal.value; if (await mutate(() => tasksService.create(project.value.id, { ...taskPayload(form), stageId: stage.id, assigneeIds: [] }))) taskModal.value = null }
async function addStageMember(stage, userId, role) { await mutate(() => stagesService.addMember(project.value.id, stage.id, userId, role)) }
async function removeStageMember(stage, member) { await mutate(() => stagesService.removeMember(project.value.id, stage.id, member.userId)) }
onMounted(load)
watch([() => route.hash, tabLoading, loading, activeTab], ([hash, loadingTab, loadingProject, tab]) => {
  if (!loadingTab && !loadingProject && tab === 'settings' && hash?.startsWith('#stage-')) {
    document.getElementById(hash.slice(1))?.scrollIntoView?.({ block: 'start' })
  }
}, { flush: 'post' })
</script>
<template><section class="page"><AsyncState :loading="loading" :error="error" :empty="false"><header class="page-header board-header"><div><RouterLink to="/projects" class="back-link">← Proyectos</RouterLink><div class="title-line"><h1>{{ project.name }}</h1><Badges :value="project.status" type="project" /></div><p>{{ project.description || 'Sin descripción del proyecto.' }}</p><p class="project-dates">{{ calendarDate(project.startDate) || 'Sin inicio' }} — {{ calendarDate(project.endDate) || 'Sin fin' }}</p></div><div v-if="canManage" class="action-row"><button class="button secondary" :disabled="busy || !editable" @click="editProject = true">Editar</button><button v-if="project.status === 'Active'" class="button secondary" :disabled="busy" @click="lifecycle('pause')">Pausar</button><button v-if="project.status === 'Paused'" class="button secondary" :disabled="busy" @click="lifecycle('resume')">Reanudar</button><button v-if="editable" class="button secondary" :disabled="busy" @click="closureAction = 'complete'">Completar</button><button v-if="editable" class="button danger-button" :disabled="busy" @click="closureAction = 'cancel'">Cancelar</button></div></header><p v-if="actionError" class="form-error" role="alert">{{ actionError }}</p><nav class="local-tabs" aria-label="Vistas del proyecto"><button v-for="tab in tabs" :key="tab.id" type="button" :aria-pressed="activeTab === tab.id" :class="{ active: activeTab === tab.id }" @click="selectTab(tab.id)">{{ tab.label }}</button><RouterLink :to="mailPath(projectId)" class="project-mail-link">Registro de correos</RouterLink></nav><AsyncState :loading="tabLoading" :error="tabError"><StageBoard
    v-if="activeTab === 'board'"
    :stages="stages"
    :tasks="tasks"
    :can-manage="canManage"
    :editable="editable"
    :busy="busy"
    :order-feedback="orderFeedback"
    :order-error="orderError"
    @add-stage="stageModal = {}"
    @edit-stage="stage => stageModal = { stage }"
    @toggle-stage="stage => mutate(() => stagesService.toggle(project.id, stage.id, stage.isActive ? 'deactivate' : 'activate', stage.version))"
    @add-task="stage => taskModal = stage"
    @reorder="reorder"
  />
  <ProjectOverview v-else-if="activeTab === 'summary'" :project="project" />
  <ProjectMembersPanel
    v-else-if="activeTab === 'members'" :project-id="projectId" :members="members" :users="users" :can-manage="canManage" :can-add="editable" :submitting="busy"
    @add="userId => mutate(() => projectsService.addMember(project.id, userId))"
    @remove="member => teamAction = { mode: 'remove', member }"
    @transfer="member => teamAction = { mode: 'transfer', member }"
  />
  <ProjectActivity v-else-if="activeTab === 'activity'" :key="projectId" :project-id="projectId" />
  <section v-else class="config-panel">
    <header><div><p class="eyebrow">FLUJO</p><h2>Configuración de etapas</h2><p>Define quién participa en cada parte del proceso.</p></div></header>
    <StageMembersPanel v-for="stage in stages" :id="'stage-' + stage.id" :key="stage.id" class="project-stage-target"
      :stage="stage" :members="stageMemberList(stage)" :project-members="members" :can-manage="canManage" :can-add="editable"
      :submitting="busy" @add="addStageMember" @remove="removeStageMember" />
  </section>
</AsyncState><BaseModal v-model="editProject" title="Editar proyecto"><ProjectForm :project="project" :submitting="busy" @submit="saveProject" /></BaseModal><BaseModal :model-value="Boolean(stageModal)" :title="stageModal?.stage ? 'Editar etapa' : 'Nueva etapa'" @update:model-value="value => { if (!value) stageModal = null }"><StageForm :stage="stageModal?.stage" :submitting="busy" @submit="saveStage" /></BaseModal><BaseModal :model-value="Boolean(taskModal)" title="Nueva tarea" @update:model-value="value => { if (!value) taskModal = null }"><TaskForm :submitting="busy" @submit="saveTask" /></BaseModal></AsyncState>
  <ProjectTeamActionDialog v-if="teamAction && canManage" v-bind="teamAction" :project="project" :users="users"
    @close="teamAction = null" @changed="refreshAfterDialog" @refresh="load" />
  <ProjectClosureDialog v-if="closureAction && canManage" :action="closureAction" :project="project"
    @close="closureAction = null" @changed="refreshAfterDialog" @refresh="load" />
</section></template>

<style scoped>
.project-mail-link { display: inline-flex; align-items: center; min-height: 44px; padding: 0 12px; color: var(--heading); font-size: .95rem; font-weight: 700; }
.project-mail-link:hover { background: var(--inset); }
.project-stage-target { scroll-margin-top: 96px; }
</style>
