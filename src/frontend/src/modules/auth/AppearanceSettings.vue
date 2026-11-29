<script setup>
import { computed, ref, useId } from 'vue'
import { useAppearanceStore } from '../../app/stores/appearance.store'
import { appearanceColors, defaultAppearance, palettes, patterns } from '../../shared/appearance'
import mark from '../../shared/assets/nakama-mark.png'
import AppearancePattern from '../../shared/components/AppearancePattern.vue'
import BaseModal from '../../shared/components/BaseModal.vue'

const appearance = useAppearanceStore()
const open = ref(false)
const draft = ref({ ...defaultAppearance })
const feedback = ref('')
const id = useId()
const currentPattern = computed(() => patterns.find(pattern => pattern.id === appearance.current.pattern).label)
const currentPalette = computed(() => palettes.find(palette => palette.id === appearance.current.palette).label)
const draftPattern = computed(() => patterns.find(pattern => pattern.id === draft.value.pattern).label)
const draftPalette = computed(() => palettes.find(palette => palette.id === draft.value.palette).label)

function edit() {
  draft.value = { ...appearance.current }
  feedback.value = ''
  open.value = true
}

function save() {
  feedback.value = appearance.save(draft.value)
    ? 'Apariencia guardada.'
    : 'Apariencia aplicada. El navegador solo permite conservarla durante esta sesión.'
  open.value = false
}
</script>

<template>
  <section class="detail-section appearance-card" :aria-labelledby="`${id}-heading`">
    <div class="appearance-card-content">
      <AppearancePattern class="appearance-card-sample" :pattern="appearance.current.pattern" :palette="appearance.current.palette" />
      <div class="appearance-card-copy">
        <h2 :id="`${id}-heading`">Apariencia</h2>
        <p class="muted">{{ currentPattern }} · {{ currentPalette }}</p>
      </div>
      <button type="button" class="button secondary" aria-haspopup="dialog" :aria-controls="`${id}-dialog`" @click="edit">
        Personalizar fondo
      </button>
    </div>
    <p class="appearance-feedback muted" role="status">{{ feedback }}</p>
  </section>

  <BaseModal :id="`${id}-dialog`" v-model="open" title="Personalizar fondo" class="appearance-dialog">
    <form v-if="open" :id="`${id}-form`" class="appearance-editor" aria-label="Apariencia del espacio de trabajo" @submit.prevent="save">
      <figure class="appearance-preview">
        <figcaption>Vista previa</figcaption>
        <div class="appearance-window" aria-hidden="true">
          <AppearancePattern :pattern="draft.pattern" :palette="draft.palette" />
          <div class="appearance-window-sidebar">
            <img :src="mark" alt="" width="22" height="22" />
            <i></i><i></i><i></i>
          </div>
          <div class="appearance-window-top"><i></i></div>
          <div class="appearance-window-card"><i></i><i></i><i></i></div>
        </div>
        <p class="muted">{{ draftPattern }} · {{ draftPalette }}</p>
      </figure>

      <div class="appearance-options">
        <fieldset>
          <legend>Patrón</legend>
          <div class="appearance-patterns">
            <label v-for="pattern in patterns" :key="pattern.id" class="appearance-choice">
              <input v-model="draft.pattern" type="radio" name="pattern" :value="pattern.id" />
              <AppearancePattern :pattern="pattern.id" :palette="draft.palette" />
              <span>{{ pattern.label }}</span>
            </label>
          </div>
        </fieldset>
        <fieldset>
          <legend>Paleta</legend>
          <div class="appearance-palettes">
            <label v-for="palette in palettes" :key="palette.id" class="appearance-color">
              <input v-model="draft.palette" type="radio" name="palette" :value="palette.id" />
              <span class="appearance-swatch" :style="appearanceColors(palette.id)" aria-hidden="true"></span>
              <span>{{ palette.label }}</span>
            </label>
          </div>
        </fieldset>
      </div>
    </form>
    <template #actions>
      <button type="button" class="button secondary" @click="open = false">Cancelar</button>
      <button type="submit" class="button primary" :form="`${id}-form`">Guardar apariencia</button>
    </template>
  </BaseModal>
</template>
