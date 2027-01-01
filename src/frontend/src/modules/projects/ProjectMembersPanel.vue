<script setup>
import { computed } from 'vue'
import { roleLabel } from '../../shared/presentation'
import MemberSelector from './MemberSelector.vue'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'
import PersonBadges from '../../shared/components/PersonBadges.vue'

const props = defineProps({
  members: { type: Array, default: () => [] },
  projectId: String,
  users: { type: Array, default: () => [] },
  canManage: Boolean,
  canAdd: { type: Boolean, default: true },
  submitting: Boolean
})
const emit = defineEmits(['add', 'remove', 'transfer'])

const leadership = computed(() => props.members.find(member => member.role === 'Owner'))
const collaborators = computed(() => props.members.filter(member => member.role !== 'Owner'))
</script>

<template>
  <section class="config-panel project-team" aria-labelledby="project-team-title">
    <header>
      <h2 id="project-team-title">Equipo del proyecto</h2>
      <RouterLink v-if="canManage" to="/users" class="team-areas-link">Gestionar áreas en Usuarios</RouterLink>
    </header>

    <section class="project-lead" aria-labelledby="project-lead-title">
      <div class="team-lead-heading">
        <h3 id="project-lead-title">Jefatura principal</h3>
        <div v-if="leadership && canManage && canAdd" class="action-row">
          <button type="button" class="button secondary" @click="emit('transfer', leadership)">Transferir jefatura</button>
          <button type="button" class="button danger-button" @click="emit('remove', leadership)">Retirar jefatura del equipo</button>
        </div>
      </div>
      <div v-if="leadership" class="team-person">
        <PersonAvatar :person="leadership" :project-id="projectId" />
        <div class="team-person-info">
          <strong>{{ leadership.fullName }}</strong>
          <span>{{ leadership.email }}</span>
          <div class="team-areas">
            <span class="team-areas-label">Áreas</span>
            <PersonBadges v-if="leadership.areas?.length" :areas="leadership.areas" />
            <span v-else>Sin asignar</span>
          </div>
        </div>
      </div>
      <p v-else class="team-empty">No hay una jefatura registrada.</p>
    </section>

    <section class="project-members" aria-labelledby="project-members-title">
      <h3 id="project-members-title">Miembros del proyecto</h3>
      <MemberSelector
        v-if="canManage && canAdd"
        :users="users"
        :members="members"
        :submitting="submitting"
        @add="userId => emit('add', userId)"
      />
      <p v-if="!collaborators.length" class="team-empty">Todavía no hay otros miembros en el proyecto.</p>
      <ul v-else class="team-list">
        <li v-for="member in collaborators" :key="member.userId" class="team-member">
          <div class="team-person">
            <PersonAvatar :person="member" :project-id="projectId" />
            <div class="team-person-info">
              <strong>{{ member.fullName }}</strong>
              <span>{{ member.email }}</span>
              <div class="team-areas">
                <span class="team-areas-label">Áreas</span>
                <PersonBadges v-if="member.areas?.length" :areas="member.areas" />
                <span v-else>Sin asignar</span>
              </div>
            </div>
          </div>
          <PersonBadges class="team-badges" :role="roleLabel(member.role)" />
          <button
            v-if="canManage"
            type="button"
            class="text-button danger team-remove"
            :aria-label="`Quitar a ${member.fullName} del proyecto`"
            @click="emit('remove', member)"
          >Quitar</button>
        </li>
      </ul>
    </section>
  </section>
</template>

<style scoped>
.project-team h2 { color: var(--heading); font-size: 1.13rem; }
.project-team > header { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 8px; margin-bottom: 16px; }
.team-areas-link { color: var(--blue); text-decoration: underline; text-underline-offset: 3px; }
.project-team h3 { margin: 0; color: var(--heading); font-size: 1rem; }
.project-lead { display: grid; gap: 12px; padding: 16px; border-radius: 8px; background: var(--inset); }
.team-lead-heading { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 8px; }
.project-members { margin-top: 24px; }
.team-list { margin: 12px 0 0; padding: 0; list-style: none; }
.team-member { display: flex; align-items: center; flex-wrap: wrap; gap: 8px 16px; padding: 12px 0; border-top: 1px solid var(--line); }
.team-person { display: flex; flex-wrap: wrap; align-items: center; gap: 12px; min-width: 0; }
.team-member .team-person { flex: 1 1 240px; }
.team-person-info { display: grid; gap: 2px; min-width: 0; overflow-wrap: anywhere; }
.team-person-info span, .team-empty { color: var(--muted); font-size: .95rem; }
.team-areas { display: flex; flex-wrap: wrap; align-items: center; gap: 5px 8px; margin-top: 2px; }
.team-person-info .team-areas-label { color: var(--heading); font-size: .85rem; font-weight: 700; }
.team-empty { margin: 0; }
.project-members .team-empty { margin-top: 12px; }
.team-badges { margin-inline-start: auto; }
.team-remove { min-width: 44px; min-height: 44px; padding-inline: 8px; }
</style>
