<script setup>
import { ref } from 'vue'
import { useAuthStore } from '../../app/stores/auth.store'
import { api, apiForm, apiMessage } from '../../app/services/api'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'

const auth = useAuthStore()
const selectedFile = ref(null)
const input = ref(null)
const busy = ref(false)
const error = ref('')
const feedback = ref('')

function choose(event) {
  feedback.value = ''
  error.value = ''
  const file = event.target.files?.[0]
  selectedFile.value = file ?? null
  if (file && (!['image/jpeg', 'image/png'].includes(file.type) || file.size > 512 * 1024 || !file.size)) {
    selectedFile.value = null
    event.target.value = ''
    error.value = 'Elige una imagen PNG o JPEG de hasta 512 KB.'
  }
}

async function save(remove = false) {
  if (busy.value || (!remove && !selectedFile.value)) return
  busy.value = true
  error.value = ''
  feedback.value = ''
  try {
    let result
    if (remove) result = await api('/api/me/avatar', { method: 'DELETE' })
    else {
      const form = new FormData()
      form.append('file', selectedFile.value)
      result = await apiForm('/api/me/avatar', form, { method: 'PUT' })
    }
    if (auth.user) auth.user.avatarVersion = result.avatarVersion
    selectedFile.value = null
    if (input.value) input.value.value = ''
    feedback.value = remove ? 'Foto eliminada. Ahora se muestran tus iniciales.' : 'Foto de perfil actualizada.'
  } catch (cause) { error.value = apiMessage(cause) }
  finally { busy.value = false }
}
</script>

<template>
  <section class="detail-section account-form" aria-labelledby="profile-photo-title">
    <h2 id="profile-photo-title">Foto de perfil</h2>
    <div class="profile-photo-person">
      <PersonAvatar :person="auth.user" :size="56" /> <strong>{{ auth.user.fullName }}</strong>
    </div>
    <form class="admin-form" @submit.prevent="save()">
      <label>Elegir foto<input ref="input" type="file" accept="image/png,image/jpeg" :disabled="busy" @change="choose" /></label>
      <p class="muted">PNG o JPEG de hasta 512 KB.</p>
      <div class="action-row">
        <button class="button primary" :disabled="busy || !selectedFile">Guardar foto</button>
        <button v-if="auth.user.avatarVersion" type="button" class="button secondary" :disabled="busy" @click="save(true)">Quitar foto</button>
      </div>
      <p v-if="error" class="form-error" role="alert">{{ error }}</p>
      <p v-if="feedback" class="feedback-message" role="status">{{ feedback }}</p>
    </form>
  </section>
</template>

<style scoped>
.profile-photo-person { display: flex; align-items: center; gap: 12px; margin-block: 12px; }
.admin-form p { margin-bottom: 0; }
</style>
