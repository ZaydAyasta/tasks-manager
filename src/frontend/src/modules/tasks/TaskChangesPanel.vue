<script setup>
import PersonAvatar from '../../shared/components/PersonAvatar.vue'

defineProps({ items: Array, projectId: String, selectedId: String, error: String, hasMore: Boolean, loading: Boolean })
const emit = defineEmits(['select', 'close', 'load-more', 'retry'])
const isCorrection = item => item.activityType === 'TaskChangesRequested'
const date = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short' })
</script>

<template>
  <aside id="task-changes-panel" class="detail-section task-changes-panel" aria-labelledby="task-changes-title">
    <header>
      <h2 id="task-changes-title">Cambios de la tarea</h2>
      <button type="button" class="text-button" @click="emit('close')">Cerrar panel</button>
    </header>
    <p v-if="error" class="form-error" role="alert">{{ error }}</p>
    <button v-if="error && !items.length" type="button" class="button secondary" :disabled="loading" @click="emit('retry')">Reintentar</button>
    <p v-else-if="!items.length" class="muted">{{ loading ? 'Cargando cambios…' : 'Aún no hay cambios registrados.' }}</p>
    <ol v-if="items.length" aria-label="Cambios registrados">
      <li v-for="item in items" :key="item.id">
        <button type="button" :aria-current="selectedId === item.id ? 'true' : undefined" @click="emit('select', item)">
          <PersonAvatar :person="item.actor" :project-id="projectId" :size="28" />
          <span>
            <strong>{{ item.actor.fullName }}</strong>
            <span>{{ isCorrection(item) ? 'Solicitó una corrección' : 'Editó Requisitos de cierre' }}</span>
            <time :datetime="item.occurredAt">{{ date.format(new Date(item.occurredAt)) }}</time>
          </span>
        </button>
      </li>
    </ol>
    <button v-if="hasMore" type="button" class="button secondary" :disabled="loading" @click="emit('load-more')">Cargar más cambios</button>
  </aside>
</template>

<style scoped>
.task-changes-panel header { gap: 8px; }
.task-changes-panel header button { min-height: 32px; flex-shrink: 0; }
.task-changes-panel ol { list-style: none; margin: 0 0 12px; padding: 0; display: grid; gap: 6px; }
.task-changes-panel li button {
  display: flex; gap: 10px; align-items: start; width: 100%; padding: 10px; text-align: left;
  background: var(--paper); color: var(--ink); border: 1px solid var(--line); border-radius: 8px;
}
.task-changes-panel li button:hover { background: var(--inset); }
.task-changes-panel li button[aria-current] { background: var(--yellow-soft); border-color: var(--focus); }
.task-changes-panel li button > span:last-child { display: grid; gap: 3px; overflow-wrap: anywhere; }
.task-changes-panel time { color: var(--muted); font-size: .8rem; }
</style>
