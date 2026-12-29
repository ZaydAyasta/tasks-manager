<script setup>
import { computed } from 'vue'
import { roleLabel } from '../../shared/presentation'
import MemberSelector from './MemberSelector.vue'

const props = defineProps({
  members: { type: Array, default: () => [] },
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
        <span class="avatar" aria-hidden="true">{{ leadership.fullName.slice(0, 1) }}</span>
        <div class="team-person-info">
          <strong>{{ leadership.fullName }}</strong>
          <span>{{ leadership.email }}</span>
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
            <span class="avatar" aria-hidden="true">{{ member.fullName.slice(0, 1) }}</span>
            <div class="team-person-info">
              <strong>{{ member.fullName }}</strong>
              <span>{{ member.email }}</span>
            </div>
          </div>
          <span class="team-role">{{ roleLabel(member.role) }}</span>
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
.project-team > header { margin-bottom: 16px; }
.project-team h3 { margin: 0; color: var(--heading); font-size: 1rem; }
.project-lead { display: grid; gap: 12px; padding: 16px; border-radius: 8px; background: var(--inset); }
.team-lead-heading { display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 8px; }
.project-members { margin-top: 24px; }
.team-list { margin: 12px 0 0; padding: 0; list-style: none; }
.team-member { display: flex; align-items: center; flex-wrap: wrap; gap: 8px 16px; padding: 12px 0; border-top: 1px solid var(--line); }
.team-person { display: flex; align-items: center; gap: 12px; min-width: 0; }
.team-member .team-person { flex: 1 1 240px; }
.team-person .avatar { flex: 0 0 28px; }
.team-person-info { display: grid; gap: 2px; min-width: 0; overflow-wrap: anywhere; }
.team-person-info span, .team-empty { color: var(--muted); font-size: .95rem; }
.team-empty { margin: 0; }
.project-members .team-empty { margin-top: 12px; }
.team-role { padding: 4px 8px; border-radius: 99px; background: var(--inset); color: var(--muted); font-size: .875rem; }
.team-remove { min-width: 44px; min-height: 44px; padding-inline: 8px; }
</style>
