<script setup>
import { computed } from 'vue'
import Badges from '../../../shared/components/Badges.vue'

const props = defineProps({
  item: { type: Object, required: true }
})

const dueDate = computed(() => props.item.dueDate ? new Date(props.item.dueDate) : null)
const isOverdue = computed(() => dueDate.value && dueDate.value < new Date())
const formattedDueDate = computed(() => dueDate.value
  ? new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium' }).format(dueDate.value)
  : 'Sin fecha límite')
</script>

<template>
  <RouterLink :to="`/tasks/${item.taskId}`" class="dashboard-attention-item" :class="{ 'blocked-task-surface': item.status === 'Blocked' }">
    <div class="attention-main">
      <div class="attention-title-row">
        <strong>{{ item.title }}</strong>
        <Badges :value="item.status" />
        <Badges :value="item.priority" type="priority" />
      </div>
      <p>{{ item.projectName }}</p>
      <div v-if="item.status === 'Blocked' || isOverdue" class="attention-reasons">
        <span v-if="item.status === 'Blocked'" class="attention-reason blocked">Revisar bloqueo</span>
        <span v-if="isOverdue" class="attention-reason overdue">Vencida</span>
      </div>
    </div>
    <div class="attention-meta">
      <span>{{ formattedDueDate }}</span>
      <span v-if="item.assignees.length">{{ item.assignees.map(assignee => assignee.fullName).join(', ') }}</span>
      <span v-else>Sin responsables</span>
    </div>
  </RouterLink>
</template>
