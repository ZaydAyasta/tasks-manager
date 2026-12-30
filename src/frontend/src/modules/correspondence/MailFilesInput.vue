<script setup>
import { computed, ref } from 'vue'
import { mailService } from './mail.service'

const props = defineProps({
  projectId: { type: String, required: true },
  mailId: String,
  maxSize: { type: Number, required: true },
  busy: Boolean
})
const emit = defineEmits(['uploaded'])
const queue = ref([])
const uploading = ref(false)
const activeFile = ref('')
const pending = computed(() => queue.value.some(item => !item.saved))
const uploadedCount = computed(() => queue.value.filter(item => item.saved).length)
const maxMb = computed(() => new Intl.NumberFormat('es-PE', { maximumFractionDigits: 1 }).format(props.maxSize / 1048576))
const types = '.pdf,.png,.jpg,.jpeg,.txt,.docx,.xlsx'
const formatSize = bytes => bytes >= 1048576 ? `${(bytes / 1048576).toFixed(1)} MB` : `${Math.max(1, Math.ceil(bytes / 1024))} KB`

function selectFiles(event) {
  for (const file of event.target.files) {
    queue.value.push({ id: crypto.randomUUID(), file, saved: false, error: '', invalid: file.size > props.maxSize || file.size === 0 })
  }
  event.target.value = ''
}

async function upload(mailId = props.mailId) {
  if (!mailId || uploading.value) return false
  uploading.value = true
  let completed = false
  try {
    for (const item of queue.value.filter(entry => !entry.saved && !entry.invalid)) {
      activeFile.value = item.id
      item.error = ''
      try {
        await mailService.upload(props.projectId, mailId, item.file, item.id)
        item.saved = true
        completed = true
      } catch (error) {
        item.error = error.message
      }
    }
  } finally {
    activeFile.value = ''
    uploading.value = false
  }
  if (completed) emit('uploaded')
  return !pending.value
}

defineExpose({ upload })
</script>

<template>
  <fieldset class="mail-files" :disabled="busy || uploading">
    <legend>Adjuntos opcionales</legend>
    <label class="mail-file-picker">
      <input class="mail-sr-only" type="file" multiple :accept="types" @change="selectFiles" />
      <span class="button secondary">Elegir archivos</span>
    </label>
    <p class="muted">PDF, imágenes JPG o PNG, TXT, Word y Excel. Hasta {{ maxMb }} MB por archivo.</p>
    <div v-if="uploading" class="mail-upload-progress">
      <progress :value="uploadedCount" :max="queue.length" :aria-label="`${uploadedCount} de ${queue.length} archivos guardados`" />
      <span>{{ uploadedCount }} de {{ queue.length }} archivos guardados</span>
    </div>
    <ul v-if="queue.length" class="mail-file-queue" aria-live="polite">
      <li v-for="item in queue" :key="item.id">
        <div>
          <strong>{{ item.file.name }}</strong> <span class="muted">· {{ formatSize(item.file.size) }}</span>
          <p v-if="item.saved" class="feedback-message">Archivo guardado.</p>
          <p v-else-if="item.invalid || item.error" class="form-error">
            {{ item.error || 'El archivo está vacío o supera el tamaño permitido.' }}
          </p>
          <p v-else class="muted">{{ activeFile === item.id ? 'Cargando archivo…' : 'Listo para cargar' }}</p>
        </div>
        <button v-if="!item.saved" class="button secondary" type="button" :aria-label="`Quitar ${item.file.name}`"
          @click="queue = queue.filter(file => file.id !== item.id)">Quitar</button>
      </li>
    </ul>
    <button v-if="mailId && pending" class="button secondary" type="button" @click="upload()">
      {{ uploading ? 'Cargando…' : 'Cargar archivos pendientes' }}
    </button>
  </fieldset>
</template>
