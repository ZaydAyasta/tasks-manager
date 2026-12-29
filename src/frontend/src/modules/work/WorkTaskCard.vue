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
<template><RouterLink :to="`/tasks/${task.id}`" class="work-task-card"><header><div><Badges :value="task.status" /><Badges :value="task.priority" type="priority" /></div><span v-if="task.status === 'Blocked'" class="work-blocked">Bloqueada</span></header><strong>{{ task.title }}</strong><p class="work-context">{{ task.project.name }} <span>·</span> {{ task.stage.name }}</p><footer><span v-if="dueDetails" :class="{ overdue: dueDetails.overdue }">{{ dueDetails.overdue ? 'Venció el' : 'Vence el' }} <time :datetime="task.dueDate">{{ dueDetails.label }}</time></span><span>{{ task.subtaskProgress.completed }}/{{ task.subtaskProgress.total }} subtareas</span><span v-if="task.pendingDependencyCount">Esperando {{ task.pendingDependencyCount }} dependencias</span><span v-if="task.activeBlockerCount" class="blocker-count">{{ task.activeBlockerCount }} bloqueo{{ task.activeBlockerCount > 1 ? 's' : '' }}</span></footer></RouterLink></template>
