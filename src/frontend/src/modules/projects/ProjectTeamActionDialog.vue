<script setup>
import { computed, onMounted, ref } from 'vue'
import { adminErrorMessage } from '../../app/services/admin-ui'
import AsyncState from '../../shared/components/AsyncState.vue'
import Badges from '../../shared/components/Badges.vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import { roleLabel } from '../../shared/presentation'
import { projectsService } from './projects.service'
import { projectViewLocation } from './project-view-location'

const props = defineProps({ project: Object, member: Object, mode: String, users: Array })
const emit = defineEmits(['close', 'changed', 'refresh'])
const replacementUserId = ref('')
const reason = ref('')
const busy = ref(false)
const loading = ref(false)
const stale = ref(false)
const loadError = ref('')
const actionError = ref('')
const impact = ref({ tasks: [], stages: [] })
const version = props.project.version

const removing = computed(() => props.mode === 'remove')
const needsReplacement = computed(() => props.member.role === 'Owner')
const title = computed(() => removing.value ? 'Retirar del proyecto' : 'Transferir jefatura')
const blocked = computed(() => impact.value.tasks.length > 0 || impact.value.stages.length > 0)
const options = computed(() => props.users.filter(user => user.isActive && user.id !== props.member.userId))
const disabled = computed(() => loading.value || busy.value || !!loadError.value || blocked.value || stale.value ||
  (needsReplacement.value && (!replacementUserId.value || !reason.value.trim())))

async function loadImpact() {
  if (!removing.value) return
  loading.value = true
  loadError.value = ''
  try { impact.value = await projectsService.removalImpact(props.project.id, props.member.userId) }
  catch (error) { loadError.value = adminErrorMessage(error) }
  finally { loading.value = false }
}

function openStage(stageId) {
  return { ...projectViewLocation(props.project.id, 'settings'), hash: `#stage-${stageId}` }
}

async function submit() {
  if (disabled.value) return
  busy.value = true
  actionError.value = ''
  const payload = { replacementUserId: replacementUserId.value, reason: reason.value.trim(), version }
  try {
    if (!removing.value) await projectsService.transferLeadership(props.project.id, payload)
    else if (needsReplacement.value) await projectsService.replaceAndRemove(props.project.id, props.member.userId, payload)
    else await projectsService.removeMember(props.project.id, props.member.userId)
    emit('changed')
  } catch (error) {
    actionError.value = adminErrorMessage(error)
    if (error?.problem?.type?.endsWith('/project-version-conflict')) {
      stale.value = true
      emit('refresh')
    } else if (error?.status === 409 && removing.value) await loadImpact()
  } finally { busy.value = false }
}

onMounted(loadImpact)
</script>

<template>
  <BaseModal :model-value="true" :title="title" @update:model-value="open => { if (!open) emit('close') }">
    <form class="admin-form" @submit.prevent="submit">
      <p><strong>{{ member.fullName }}</strong> · {{ roleLabel(member.role) }}</p>
      <AsyncState v-if="removing" :loading="loading" :error="loadError">
        <template v-if="blocked">
          <p role="status">Antes de retirar a esta persona, reasigna sus etapas y tareas activas o resuelve las tareas pendientes.</p>
          <h3 v-if="impact.tasks.length">Tareas activas</h3>
          <ul v-if="impact.tasks.length" class="link-list">
            <li v-for="task in impact.tasks" :key="task.id"><RouterLink :to="`/tasks/${task.id}`" @click="emit('close')">{{ task.title }}</RouterLink><Badges :value="task.status" /></li>
          </ul>
          <h3 v-if="impact.stages.length">Etapas asignadas</h3>
          <ul v-if="impact.stages.length" class="link-list">
            <li v-for="stage in impact.stages" :key="stage.id"><RouterLink :to="openStage(stage.id)" @click="emit('close')">{{ stage.name }}</RouterLink><span>{{ roleLabel(stage.role) }}</span></li>
          </ul>
        </template>
        <p v-else>Al confirmar, esta persona perderá el acceso que le daba su membresía.</p>
      </AsyncState>
      <button v-if="loadError" type="button" class="button secondary" @click="loadImpact">Reintentar</button>
      <template v-if="needsReplacement && !blocked">
        <label>Reemplazo activo<select v-model="replacementUserId" required>
          <option value="" disabled>Selecciona un reemplazo</option>
          <option v-for="user in options" :key="user.id" :value="user.id">{{ user.fullName }} · {{ user.email }}</option>
        </select></label>
        <label>Motivo<textarea v-model="reason" required maxlength="500" /></label>
      </template>
      <p v-if="actionError" class="form-error" role="alert">{{ actionError }}<span v-if="stale"> Cierra esta ventana y vuelve a intentarlo.</span></p>
      <div class="action-row">
        <button type="button" class="button secondary" :disabled="busy" @click="emit('close')">Volver</button>
        <button :class="removing ? 'button danger-button' : 'button primary'" :disabled="disabled">{{ removing ? 'Confirmar retiro' : 'Confirmar transferencia' }}</button>
      </div>
    </form>
  </BaseModal>
</template>
