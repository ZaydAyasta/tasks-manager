<script setup>
import { onMounted, ref } from 'vue'
import { adminErrorMessage } from '../../app/services/admin-ui'
import AsyncState from '../../shared/components/AsyncState.vue'
import Badges from '../../shared/components/Badges.vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import { projectsService } from './projects.service'

const props = defineProps({ project: Object, action: String })
const emit = defineEmits(['close', 'changed', 'refresh'])
const tasks = ref([])
const loading = ref(true)
const busy = ref(false)
const stale = ref(false)
const loadError = ref('')
const actionError = ref('')
const version = props.project.version

async function load() {
  loading.value = true
  loadError.value = ''
  try { tasks.value = await projectsService.closureImpact(props.project.id) }
  catch (error) { loadError.value = adminErrorMessage(error) }
  finally { loading.value = false }
}

async function submit() {
  if (loading.value || busy.value || stale.value || loadError.value || tasks.value.length) return
  busy.value = true
  actionError.value = ''
  try {
    await projectsService.lifecycle(props.project.id, props.action, version)
    emit('changed')
  } catch (error) {
    actionError.value = adminErrorMessage(error)
    if (error?.problem?.type?.endsWith('/project-version-conflict')) {
      stale.value = true
      emit('refresh')
    } else if (error?.status === 409) await load()
  } finally { busy.value = false }
}

onMounted(load)
</script>

<template>
  <BaseModal :model-value="true" :title="action === 'complete' ? 'Completar proyecto' : 'Cancelar proyecto'" @update:model-value="open => { if (!open) emit('close') }">
    <form class="admin-form" @submit.prevent="submit">
      <p><strong>{{ project.name }}</strong></p>
      <AsyncState :loading="loading" :error="loadError">
        <template v-if="tasks.length">
          <p>Completa o cancela estas tareas antes de cerrar el proyecto.</p>
          <ul class="link-list">
            <li v-for="task in tasks" :key="task.id"><RouterLink :to="`/tasks/${task.id}`" @click="emit('close')">{{ task.title }}</RouterLink><Badges :value="task.status" /></li>
          </ul>
        </template>
        <p v-else>El proyecto no tiene tareas abiertas y quedará disponible para consulta.</p>
      </AsyncState>
      <button v-if="loadError" type="button" class="button secondary" @click="load">Reintentar</button>
      <p v-if="actionError" class="form-error" role="alert">{{ actionError }}<span v-if="stale"> Cierra esta ventana y vuelve a intentarlo.</span></p>
      <div class="action-row">
        <button type="button" class="button secondary" :disabled="busy" @click="emit('close')">Volver</button>
        <button :class="action === 'complete' ? 'button primary' : 'button danger-button'" :disabled="loading || busy || stale || !!loadError || !!tasks.length">Confirmar cierre</button>
      </div>
    </form>
  </BaseModal>
</template>
