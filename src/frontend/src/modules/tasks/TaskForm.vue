<script setup>
import { computed, reactive, watch } from 'vue'
import { completionRequirementLabels } from './tasks.service'

const props = defineProps({ task: Object, submitting: Boolean })
const emit = defineEmits(['submit'])
const form = reactive({ title: '', description: '', priority: 'Medium', dueDate: '', completionRequirement: 'Review', completionInstructions: '' })
const terminal = computed(() => ['Completed', 'Cancelled'].includes(props.task?.status))

watch(() => props.task, value => Object.assign(form, {
  title: value?.title || '', description: value?.description || '', priority: value?.priority || 'Medium',
  dueDate: value?.dueDate?.slice(0, 10) || '', completionRequirement: value?.completionRequirement || 'Review',
  completionInstructions: value?.completionInstructions || ''
}), { immediate: true })

function submit() {
  emit('submit', {
    ...form,
    completionRequirement: terminal.value ? undefined : form.completionRequirement,
    completionInstructions: form.completionRequirement === 'None' ? '' : form.completionInstructions
  })
}
</script>
<template>
  <form class="admin-form" @submit.prevent="submit">
    <label>Título<input v-model="form.title" required maxlength="240" /></label>
    <label>Descripción<textarea v-model="form.description" maxlength="4000" /></label>
    <div class="form-row">
      <label>Prioridad<select v-model="form.priority"><option value="Low">Baja</option><option value="Medium">Media</option><option value="High">Alta</option><option value="Critical">Crítica</option></select></label>
      <label>Vencimiento<input v-model="form.dueDate" type="date" /></label>
    </div>
    <template v-if="!terminal">
      <label class="task-requirement-toggle">
        <input type="checkbox" :checked="form.completionRequirement !== 'None'"
          @change="form.completionRequirement = $event.target.checked ? 'Review' : 'None'" />
        Requiere revisión o evidencia
      </label>
      <template v-if="form.completionRequirement !== 'None'">
        <label>Qué se requiere para completar
          <select v-model="form.completionRequirement">
            <option v-for="(label, value) in completionRequirementLabels" :key="value" :value="value">{{ label }}</option>
          </select>
        </label>
        <label>Instrucciones de cierre (opcional)
          <textarea v-model="form.completionInstructions" maxlength="500" rows="2" />
        </label>
      </template>
    </template>
    <button class="button primary" :disabled="submitting">{{ submitting ? 'Guardando…' : 'Guardar tarea' }}</button>
  </form>
</template>

<style scoped>
.admin-form .task-requirement-toggle { display: flex; align-items: center; gap: .5rem; }
.admin-form .task-requirement-toggle input { width: auto; min-height: auto; margin: 0; }
</style>
