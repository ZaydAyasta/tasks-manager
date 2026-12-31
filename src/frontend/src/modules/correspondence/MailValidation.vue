<script setup>
import { computed, ref, useId } from 'vue'
import { apiMessage } from '../../app/services/api'
import BaseModal from '../../shared/components/BaseModal.vue'
import { businessDateTime, reviewStates } from './mail-ui'
import { mailService } from './mail.service'

const props = defineProps({ projectId: String, mailId: String, observationId: String, review: Object, text: String, compact: Boolean })
const emit = defineEmits(['reviewed'])
const action = ref('')
const reason = ref('')
const correction = ref('')
const error = ref('')
const busy = ref(false)
const formId = useId()
const titles = { Approve: 'Validar registro', RequestChanges: 'Solicitar corrección', Correct: 'Enviar corrección' }
const actions = { Approve: 'validó el registro', RequestChanges: 'solicitó una corrección', Correct: 'envió una corrección', Reopen: 'reabrió la validación' }
const state = computed(() => reviewStates[props.review.status])

function open(next) {
  action.value = next
  reason.value = ''
  correction.value = props.text
  error.value = ''
}

async function submit() {
  if (busy.value) return
  error.value = ''
  busy.value = true
  try {
    await mailService.review(props.projectId, props.mailId, props.observationId, {
      action: action.value, version: props.review.version, reason: reason.value || null,
      text: action.value === 'Correct' ? correction.value : null
    })
    action.value = ''
    emit('reviewed')
  } catch (cause) {
    error.value = apiMessage(cause)
  } finally {
    busy.value = false
  }
}
</script>

<template>
  <div v-if="review" class="mail-validation-view">
    <div class="mail-section-heading">
      <h3 v-if="!compact">Validación documentaria</h3>
      <span class="badge" :class="state.className">{{ state.label }}</span>
    </div>
    <p v-if="review.needsReviewer" class="muted">Falta designar a un validador de Control Documentario distinto del autor.</p>
    <p v-else-if="review.reviewer && review.status === 'Pending'" class="muted">Revisión a cargo de {{ review.reviewer.fullName }}.</p>
    <p v-if="review.status === 'ChangesRequested'" class="mail-text"><strong>Corrección solicitada</strong> · {{ review.history[0].reason }}</p>
    <div v-if="review.canReview || review.canCorrect" class="action-row">
      <button v-if="review.canReview" class="button primary" type="button" @click="open('Approve')">Validar</button>
      <button v-if="review.canReview" class="button secondary" type="button" @click="open('RequestChanges')">Solicitar corrección</button>
      <button v-if="review.canCorrect" class="button secondary" type="button" @click="open('Correct')">
        {{ review.status === 'Validated' ? 'Rectificar registro' : 'Enviar corrección' }}
      </button>
    </div>
    <ol v-if="review.history.length" class="mail-history">
      <li v-for="(entry, index) in review.history" :key="index">
        <p><strong>{{ entry.actor.fullName }}</strong> {{ actions[entry.action] }}</p>
        <time :datetime="entry.createdAt" class="muted">{{ businessDateTime(entry.createdAt) }} · UTC−5</time>
        <p v-if="entry.reason && !(index === 0 && review.status === 'ChangesRequested')" class="mail-text">{{ entry.reason }}</p>
        <details v-if="entry.previousText"><summary>Ver texto anterior</summary><p class="mail-text">{{ entry.previousText }}</p></details>
      </li>
    </ol>
    <BaseModal v-if="action" :model-value="true" :title="titles[action]" @update:model-value="open => { if (!open && !busy) action = '' }">
      <form :id="formId" class="admin-form" @submit.prevent="submit">
        <p v-if="action === 'Approve'">Se registrará quién validó y cuándo.</p>
        <label v-if="action === 'Correct'">Texto corregido<textarea v-model="correction" rows="4" maxlength="4000" required /></label>
        <label v-if="action !== 'Approve'">
          {{ action === 'RequestChanges' ? 'Qué debe corregirse' : 'Motivo de la corrección' }}
          <textarea v-model="reason" rows="3" maxlength="500" required />
        </label>
        <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      </form>
      <template #actions>
        <button type="button" class="button secondary" :disabled="busy" @click="action = ''">Cancelar</button>
        <button type="submit" class="button primary" :form="formId" :disabled="busy">Confirmar</button>
      </template>
    </BaseModal>
  </div>
</template>
<style scoped>
.mail-validation-view { display: grid; gap: 8px; }
h3 { margin: 0; font-size: 1.05rem; color: var(--heading); }
p { margin: 0; }
summary { cursor: pointer; color: var(--blue); }
</style>
