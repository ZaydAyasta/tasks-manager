<script setup>
import { ref } from 'vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import { apiMessage } from '../../app/services/api'
import { mailService } from './mail.service'

const props = defineProps({ projectId: String, settings: Object })
const emit = defineEmits(['close', 'changed'])
const rows = ref(props.settings.rules.map(rule => ({ ...rule, busy: false, saved: false, error: '' })))
const titles = { Mail: 'Correo', Observation: 'Observación' }

async function save(row) {
  row.error = ''
  row.busy = true
  try {
    await mailService.validationRule(props.projectId, row.kind, {
      required: row.required, validatorId: row.validatorId || null, backupId: row.backupId || null
    })
    row.saved = true
    emit('changed')
  } catch (cause) {
    row.error = apiMessage(cause)
  } finally {
    row.busy = false
  }
}
</script>

<template>
  <BaseModal :model-value="true" wide title="Validación documentaria" class="mail-rule-dialog"
    @update:model-value="open => { if (!open) emit('close') }">
    <p class="muted">Designa a miembros activos del área de Control Documentario. Cada registro lo revisa alguien distinto de su autor.</p>
    <p v-if="!settings.candidates.length" class="state-card">Primero agrega al proyecto a alguien del área de Control Documentario.</p>
    <div class="mail-rule-grid">
      <form v-for="row in rows" :key="row.kind" class="mail-observation admin-form" @submit.prevent="save(row)" @change="row.saved = false">
        <h3>{{ titles[row.kind] }}</h3>
        <label class="mail-checkbox" :for="`required-${row.kind}`">
          <input :id="`required-${row.kind}`" v-model="row.required" type="checkbox" :disabled="row.busy" /> Requiere validación
        </label>
        <div class="mail-field">
          <label :for="`validator-${row.kind}`">Validador titular</label>
          <select :id="`validator-${row.kind}`" v-model="row.validatorId" :disabled="row.busy">
            <option :value="null">Pendiente de designar</option>
            <option v-for="person in settings.candidates" :key="person.id" :value="person.id">{{ person.fullName }}</option>
          </select>
        </div>
        <div class="mail-field">
          <label :for="`backup-${row.kind}`">Sustituto</label>
          <select :id="`backup-${row.kind}`" v-model="row.backupId" :disabled="row.busy">
            <option :value="null">Pendiente de designar</option>
            <option v-for="person in settings.candidates" :key="person.id" :value="person.id">{{ person.fullName }}</option>
          </select>
        </div>
        <p v-if="row.saved" class="feedback-message" role="status">Regla guardada.</p>
        <p v-if="row.error" class="form-error" role="alert">{{ row.error }}</p>
        <button class="button secondary" :disabled="row.busy" type="submit" :aria-label="`Guardar validación de ${titles[row.kind]}`">Guardar regla</button>
      </form>
    </div>
    <template #actions><button type="button" class="button secondary" @click="emit('close')">Cerrar</button></template>
  </BaseModal>
</template>
<style scoped>
.mail-rule-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 12px; margin-top: 12px; }
form { min-width: 0; }
.mail-rule-grid .mail-checkbox { display: flex; align-items: center; min-height: 40px; }
.mail-rule-grid .mail-checkbox input { min-height: 0; }
h3 { margin: 0; color: var(--heading); }
p { margin: 0; }
@media (max-width: 620px) { .mail-rule-grid { grid-template-columns: minmax(0, 1fr); } }
</style>
