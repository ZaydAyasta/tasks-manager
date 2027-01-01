<script setup>
import { computed, onMounted, ref } from 'vue'
import { useRoute } from 'vue-router'
import { projectViewLocation } from './project-view-location'
import { mailPath, observationsPath } from '../correspondence/mail-ui'
import { mailService } from '../correspondence/mail.service'

const props = defineProps({ project: { type: Object, required: true } })
const route = useRoute()
const canRegister = ref(false)

const lead = computed(() => props.project.members?.find(member => member.role === 'Owner')?.fullName)
const links = [
  { tab: 'board', title: 'Tablero de tareas', description: 'Ve las tareas organizadas por etapas.' },
  { tab: 'members', title: 'Equipo', description: 'Consulta quién participa en el proyecto y de qué área es.' },
  { tab: 'mail', title: 'Registro de correos', description: 'Consulta los correos recibidos, quién responde y en qué plazo.', path: mailPath },
  { tab: 'observations', title: 'Observaciones', description: 'Encuentra lo que queda por atender de cada correo.', path: observationsPath }
]

onMounted(async () => {
  try { canRegister.value = (await mailService.context(props.project.id)).canRegister }
  catch { /* The correspondence list reports access and loading errors. */ }
})
</script>

<template>
  <section class="project-overview" aria-labelledby="project-overview-title">
    <header class="overview-header">
      <h2 id="project-overview-title">Resumen del proyecto</h2>
      <p><span>Responsable</span> <strong>{{ lead || 'Sin responsable registrado' }}</strong></p>
      <RouterLink v-if="canRegister" class="button secondary" :to="mailPath(project.id, 'nuevo')">Registrar correo recibido</RouterLink>
    </header>

    <ul class="overview-links">
      <li v-for="link in links" :key="link.tab">
        <RouterLink
          :to="link.path ? link.path(project.id) : projectViewLocation(project.id, link.tab, route.query)"
          class="overview-link"
          :class="{ 'overview-link-primary': link.tab === 'board' }"
        >
          <strong>{{ link.title }}</strong>
          <span>{{ link.description }}</span>
          <span class="overview-arrow" aria-hidden="true">&rarr;</span>
        </RouterLink>
      </li>
    </ul>
    <RouterLink :to="projectViewLocation(project.id, 'activity', route.query)" class="overview-history">Historial del proyecto</RouterLink>
  </section>
</template>

<style scoped>
.project-overview {
  display: grid;
  gap: 16px;
}

.overview-header {
  display: flex;
  align-items: baseline;
  flex-wrap: wrap;
  justify-content: space-between;
  gap: 8px 24px;
}

.overview-header h2 {
  color: var(--heading);
  font-size: 1.13rem;
}

.overview-header p {
  margin: 0;
  color: var(--muted);
  font-size: .95rem;
  overflow-wrap: anywhere;
}

.overview-header p strong {
  margin-inline-start: 4px;
  color: var(--ink);
}

.overview-links {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(min(100%, 255px), 1fr));
  gap: 12px;
  list-style: none;
  padding: 0;
  margin: 0;
}

.overview-link {
  display: grid;
  grid-template-columns: minmax(0, 1fr) auto;
  grid-template-rows: auto 1fr;
  gap: 4px 16px;
  height: 100%;
  min-height: 96px;
  padding: 16px;
  border: 1px solid var(--line);
  border-radius: var(--radius);
  background: var(--paper);
  color: var(--heading);
}

.overview-link > span:not(.overview-arrow) {
  color: var(--muted);
  font-size: .95rem;
}

.overview-arrow {
  grid-column: 2;
  grid-row: 1 / span 2;
  align-self: center;
  font-size: 1.25rem;
}

.overview-link:hover {
  background: var(--inset);
}

.overview-link-primary,
.overview-link-primary:hover {
  background: var(--yellow-soft);
  border-color: var(--yellow);
}

.overview-link:hover strong {
  text-decoration: underline;
}

.overview-link:focus-visible {
  outline: 2px solid var(--focus);
  outline-offset: 3px;
}

.overview-history {
  width: fit-content;
  color: var(--blue);
  text-decoration: underline;
  text-underline-offset: 3px;
}
</style>
