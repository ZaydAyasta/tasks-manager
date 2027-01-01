<script setup>
import { computed } from 'vue'
import Badges from '../../shared/components/Badges.vue'
const props = defineProps({ task: Object })
const formatter = new Intl.DateTimeFormat('es-PE', { day: 'numeric', month: 'long', year: 'numeric' })
const dueDetails = computed(() => {
  const { task } = props
  if (!task.dueDate) return null
  const due = new Date(task.dueDate)
  const today = new Date()
  today.setHours(0, 0, 0, 0)
  const overdue = due < today && !['Completed', 'Cancelled'].includes(task.status)
  return { overdue, label: formatter.format(due) }
})
</script>
<template>
  <RouterLink :to="`/tasks/${task.id}`" class="work-task-card"
    :class="{ 'blocked-task-surface': task.status === 'Blocked', 'work-task-correction': task.hasPendingCorrection }">
    <header>
      <div class="work-task-labels">
        <span v-if="task.hasPendingCorrection" class="work-correction-label">Cambios solicitados</span>
        <Badges :value="task.status" />
        <Badges :value="task.priority" type="priority" />
      </div>
    </header>
    <strong>{{ task.title }}</strong>
    <p class="work-context">{{ task.project.name }} <span>·</span> {{ task.stage.name }}</p>
    <footer>
      <span v-if="dueDetails" :class="{ overdue: dueDetails.overdue }">{{ dueDetails.overdue ? 'Venció el' : 'Vence el' }} <time :datetime="task.dueDate">{{ dueDetails.label }}</time></span>
      <span>{{ task.subtaskProgress.completed }}/{{ task.subtaskProgress.total }} subtareas</span>
      <span v-if="task.pendingDependencyCount">Esperando {{ task.pendingDependencyCount }} dependencias</span>
      <span v-if="task.activeBlockerCount" class="blocker-count">{{ task.activeBlockerCount }} bloqueo{{ task.activeBlockerCount > 1 ? 's' : '' }}</span>
    </footer>
  </RouterLink>
</template>

<style scoped>
.work-task-labels { flex-wrap: wrap; }
.work-task-card:not(.blocked-task-surface).work-task-correction { border-inline-start: 4px solid var(--status-review); }
.work-correction-label {
  display: inline-flex;
  align-items: center;
  padding: 3px 8px;
  border: 1px solid currentColor;
  border-radius: 999px;
  background: var(--status-review-surface);
  color: var(--status-review);
  font-size: .84rem;
  font-weight: 750;
}
</style>
