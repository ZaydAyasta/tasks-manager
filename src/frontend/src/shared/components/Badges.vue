<script setup>
defineProps({ value: String, type: { type: String, default: 'status' } })
const labels = { Pending: 'Pendiente', InProgress: 'En progreso', InReview: 'En revisión', Blocked: 'Bloqueada', Completed: 'Completada', Cancelled: 'Cancelada', High: 'Alta', Medium: 'Media', Low: 'Baja', Critical: 'Crítica', Active: 'Activo', Paused: 'Pausado' }
const projectLabels = { Completed: 'Completado', Cancelled: 'Cancelado' }
</script>
<template>
  <span :class="['badge', type, value?.toLowerCase()]">
    <span v-if="type === 'status' && value === 'Blocked'" class="blocked-symbol" aria-hidden="true"></span>
    {{ (type === 'project' && projectLabels[value]) || labels[value] || value }}
  </span>
</template>

<style scoped>
.badge.status.pending { border: 1px solid var(--status-info); }
.blocked-symbol { display: inline-block; width: .55em; height: .8em; margin-inline-end: .36em; border-inline: 2px solid currentColor; }
</style>
