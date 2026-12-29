<script setup>
defineProps({ areas: { type: Array, default: () => [] }, role: String })

const areaTones = {
  Ingeniería: 'engineering', TI: 'technology', 'Recursos Humanos': 'people', Gerencia: 'management',
  'Control Documentario': 'documentation', Logística: 'logistics', Contabilidad: 'accounting', Planificación: 'planning'
}
</script>

<template>
  <span class="person-badges">
    <span v-for="area in areas" :key="area" class="badge area-badge" :class="areaTones[area]">{{ area }}</span>
    <span v-if="role" class="badge role-badge">{{ role }}</span>
  </span>
</template>

<style scoped>
.person-badges { display: inline-flex; flex-wrap: wrap; gap: 5px; justify-content: end; }
.role-badge { background: var(--inset); border: 1px solid var(--line); color: var(--heading); }
.area-badge.engineering { background: #e0ebff; color: #214885; }
.area-badge.technology { background: #e9e3ff; color: #503382; }
.area-badge.people { background: #fce7f1; color: #822756; }
.area-badge.management { background: #ffe9bd; color: #714418; }
.area-badge.documentation { background: #d6f0f1; color: #15555b; }
.area-badge.logistics { background: #e1f2df; color: #2c5c33; }
.area-badge.accounting { background: #f9e8db; color: #793b25; }
.area-badge.planning { background: #ebebf1; color: #4e4e64; }
</style>
