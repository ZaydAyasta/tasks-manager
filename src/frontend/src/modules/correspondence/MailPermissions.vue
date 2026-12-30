<script setup>
import { ref } from 'vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import { mailService } from './mail.service'
import { apiMessage } from '../../app/services/api'

const props = defineProps({ projectId: String, people: Array })
const emit = defineEmits(['close', 'changed'])
const rows = ref(props.people.map(person => ({ ...person, pending: false, error: '', saved: false })))

async function save(person) {
  person.pending = true
  person.error = ''
  try {
    await mailService.permission(props.projectId, person.id, { canRegister: person.canRegister, canReassign: person.canReassign })
    person.saved = true
    emit('changed')
  } catch (cause) {
    person.error = apiMessage(cause)
  } finally {
    person.pending = false
  }
}
</script>

<template>
  <BaseModal :model-value="true" title="Permisos de correos" @update:model-value="open => { if (!open) emit('close') }">
    <p class="muted">Jefatura y administración pueden registrar y reasignar. Autoriza por separado a los demás miembros.</p>
    <p v-if="!rows.length" class="muted">No hay otros miembros activos para autorizar.</p>
    <ul v-else class="mail-file-queue">
      <li v-for="person in rows" :key="person.id">
        <form class="mail-permission" @submit.prevent="save(person)">
          <strong>{{ person.fullName }}</strong>
          <label class="mail-checkbox"><input v-model="person.canRegister" type="checkbox" :disabled="person.pending" @change="person.saved = false" /> Puede registrar</label>
          <label class="mail-checkbox"><input v-model="person.canReassign" type="checkbox" :disabled="person.pending" @change="person.saved = false" /> Puede reasignar</label>
          <button class="button secondary" :disabled="person.pending" :aria-label="`Guardar permisos de ${person.fullName}`">Guardar</button>
          <p v-if="person.saved" class="feedback-message" role="status">Permisos guardados.</p>
          <p v-if="person.error" class="form-error" role="alert">{{ person.error }}</p>
        </form>
      </li>
    </ul>
    <template #actions><button class="button secondary" type="button" @click="emit('close')">Cerrar</button></template>
  </BaseModal>
</template>
