<script setup>
import { computed, onMounted, ref } from 'vue'
import { apiMessage } from '../../app/services/api'
import { activityLabels, appendUnique } from '../../shared/presentation'
import AsyncState from '../../shared/components/AsyncState.vue'
import { projectsService } from './projects.service'

const props = defineProps({ projectId: { type: String, required: true } })
const items = ref([])
const nextCursor = ref(null)
const loading = ref(false)
const error = ref('')
const dateFormatter = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' })
const displayItems = computed(() => items.value.map(event => {
  const changes = event.activityType === 'StageReordered' && Array.isArray(event.metadata?.changes)
    ? event.metadata.changes : []
  const movedStage = changes.find(change => change.stageId === event.metadata?.movedStageId)
  return { ...event, movedStage, displacedStages: changes.filter(change => change.stageId !== movedStage?.stageId) }
}))

async function load() {
  if (loading.value) return
  loading.value = true
  error.value = ''
  try {
    const page = await projectsService.activity(props.projectId, nextCursor.value)
    items.value = appendUnique(items.value, page.items)
    nextCursor.value = page.nextCursor
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    loading.value = false
  }
}

onMounted(load)
</script>

<template>
  <section class="detail-section activity project-activity" aria-labelledby="project-history-title">
    <header><div><h2 id="project-history-title">Historial del proyecto</h2><p class="muted">Consulta qué cambió, quién lo hizo y cuándo.</p></div></header>
    <AsyncState :loading="loading && !items.length" :error="!items.length ? error : ''" :empty="!items.length" empty-title="Aún no hay cambios registrados" empty-description="Aquí aparecerá la actividad del proyecto y sus tareas.">
      <ol>
        <li v-for="event in displayItems" :key="event.id">
          <span class="activity-dot" aria-hidden="true"></span>
          <div>
            <strong>{{ event.actor.fullName }}</strong>
            <template v-if="event.movedStage">
              movió <strong>«{{ event.movedStage.stageName }}»</strong>
              de la posición {{ event.movedStage.previousPosition }} a la {{ event.movedStage.newPosition }}<template v-if="event.movedStage.previousOccupantName">, antes ocupada por <strong>«{{ event.movedStage.previousOccupantName }}»</strong></template>.
            </template>
            <template v-else-if="event.activityType === 'ProjectLeadershipTransferred'">
              transfirió la jefatura de <strong>{{ event.metadata?.previousOwnerName }}</strong> a <strong>{{ event.metadata?.ownerName }}</strong>.
              <p class="muted">Motivo: {{ event.metadata?.reason }}</p>
            </template>
            <template v-else>{{ ' ' + (activityLabels[event.activityType] || 'actualizó el proyecto') }}</template>
            <span v-if="event.activityType === 'ProjectCreated' && event.metadata?.ownerName"> · Jefatura: {{ event.metadata.ownerName }}</span>
            <span v-if="event.activityType === 'ProjectMemberRemoved' && event.metadata?.memberName"> · {{ event.metadata.memberName }}</span>
            <span v-if="event.taskId"> &middot; <RouterLink :to="`/tasks/${event.taskId}`">{{ event.metadata?.taskTitle || event.metadata?.Title || 'Ver tarea' }}</RouterLink></span>
            <span v-else-if="event.metadata?.stageName"> &middot; {{ event.metadata.stageName }}</span>
            <p v-for="stage in event.displacedStages" :key="stage.stageId" class="muted">
              «{{ stage.stageName }}» pasó de la posición {{ stage.previousPosition }} a la {{ stage.newPosition }}.
            </p>
            <p v-if="event.activityType === 'StageReordered' && !event.movedStage && !event.displacedStages.length" class="muted">
              El registro original no contiene el detalle de las posiciones.
            </p>
            <time :datetime="event.occurredAt">{{ dateFormatter.format(new Date(event.occurredAt)) }}</time>
          </div>
        </li>
      </ol>
    </AsyncState>
    <p v-if="items.length && error" class="form-error" role="alert">{{ error }}</p>
    <button v-if="nextCursor || error" class="button secondary" type="button" :disabled="loading" @click="load">
      {{ loading ? 'Cargando historial...' : error ? 'Reintentar' : 'Cargar más cambios' }}
    </button>
  </section>
</template>
