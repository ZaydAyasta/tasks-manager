<script setup>
import { computed, nextTick, ref, useId } from 'vue'
import { useAppearanceStore } from '../../app/stores/appearance.store'
import { appearanceColors, defaultAppearance, palettes, patterns } from '../../shared/appearance'
import AppearancePattern from '../../shared/components/AppearancePattern.vue'
import BaseModal from '../../shared/components/BaseModal.vue'

const appearance = useAppearanceStore()
const open = ref(false)
const draft = ref({ ...defaultAppearance })
const gallery = ref('')
const galleryTitle = ref(null)
const patternsLink = ref(null)
const palettesLink = ref(null)
const feedback = ref('')
const id = useId()
const mainPatterns = patterns.filter(pattern => !pattern.extra)
const extraPatterns = patterns.filter(pattern => pattern.extra)
const mainPalettes = palettes.filter(palette => !palette.extra)
const extraPalettes = palettes.filter(palette => palette.extra)

const currentSummary = computed(() => summarize(appearance.current))
const draftSummary = computed(() => summarize(draft.value))

function summarize({ pattern, palette, mode }) {
  const patternLabel = patterns.find(option => option.id === pattern).label
  const paletteLabel = palettes.find(option => option.id === palette).label
  return `${paletteLabel} · ${patternLabel} · ${mode === 'dark' ? 'Oscuro' : 'Claro'}`
}

function edit() {
  draft.value = { ...appearance.current }
  gallery.value = ''
  feedback.value = ''
  open.value = true
}

async function showGallery(name) {
  const previous = gallery.value
  gallery.value = name
  await nextTick()
  if (name) galleryTitle.value?.focus()
  else (previous === 'patterns' ? patternsLink.value : palettesLink.value)?.focus()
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
      <AppearancePattern class="appearance-card-sample" :pattern="appearance.current.pattern"
        :palette="appearance.current.palette" :mode="appearance.current.mode" />
      <div class="appearance-card-copy">
        <h2 :id="`${id}-heading`">Apariencia</h2>
        <p class="muted">{{ currentSummary }}</p>
      </div>
      <button type="button" class="button secondary" aria-haspopup="dialog" :aria-controls="`${id}-dialog`" @click="edit">
        Personalizar apariencia
      </button>
    </div>
    <p class="appearance-feedback muted" role="status">{{ feedback }}</p>
  </section>

  <BaseModal :id="`${id}-dialog`" v-model="open" title="Personalizar apariencia" class="appearance-dialog">
    <form v-if="open" :id="`${id}-form`" class="appearance-editor"
      aria-label="Apariencia del espacio de trabajo" @submit.prevent="save">
      <div class="appearance-preview-pane">
        <figure class="appearance-preview">
          <figcaption>Vista previa</figcaption>
          <div class="appearance-window appearance-theme" :data-mode="draft.mode"
            :style="appearanceColors(draft.palette, draft.mode)" aria-hidden="true">
            <AppearancePattern :pattern="draft.pattern" :palette="draft.palette" :mode="draft.mode" />
            <div class="appearance-window-sidebar">
              <i class="appearance-mark"></i>
              <span class="preview-nav-active"><i></i>Proyectos</span>
              <span><i></i>Mi trabajo</span>
            </div>
            <div class="appearance-window-top"><strong>Tablero del proyecto</strong><i>DR</i></div>
            <div class="appearance-window-card">
              <span class="badge inprogress">En progreso</span>
              <strong>Revisar informe</strong>
              <small>Entrega del proyecto</small>
              <span class="appearance-preview-action">Abrir tarea <span aria-hidden="true">&rarr;</span></span>
            </div>
          </div>
          <p class="appearance-preview-summary">{{ draftSummary }}</p>
        </figure>

        <fieldset class="appearance-mode">
          <legend class="appearance-sr-only">Modo de color</legend>
          <div class="appearance-mode-track" :data-selection="draft.mode">
            <label>
              <input v-model="draft.mode" type="radio" name="mode" value="light" />
              <svg viewBox="0 0 24 24" aria-hidden="true"><circle cx="12" cy="12" r="4" /><path d="M12 2v2m0 16v2M2 12h2m16 0h2M5 5l1.4 1.4m11.2 11.2L19 19M5 19l1.4-1.4M17.6 6.4 19 5" /></svg>
              Claro
            </label>
            <label>
              <input v-model="draft.mode" type="radio" name="mode" value="dark" />
              <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M20.4 15A8.7 8.7 0 0 1 9 3.6 8.7 8.7 0 1 0 20.4 15Z" /></svg>
              Oscuro
            </label>
          </div>
        </fieldset>
      </div>

      <div class="appearance-options" :key="gallery">
        <div v-if="gallery" class="appearance-gallery-header">
          <button type="button" class="appearance-back" @click="showGallery('')">
            <span aria-hidden="true">&larr;</span> Volver a Apariencia
          </button>
          <h3 ref="galleryTitle" tabindex="-1">{{ gallery === 'patterns' ? 'Más patrones' : 'Más paletas' }}</h3>
        </div>

        <fieldset v-if="!gallery || gallery === 'patterns'">
          <legend :class="{ 'appearance-sr-only': gallery }">
            Patrón
            <button v-if="!gallery" ref="patternsLink" type="button" class="appearance-more"
              aria-label="Ver más patrones" @click="showGallery('patterns')">Ver más <span aria-hidden="true">&rarr;</span></button>
          </legend>
          <div class="appearance-patterns" :class="{ 'appearance-gallery-grid': gallery }">
            <label v-for="pattern in gallery ? extraPatterns : mainPatterns" :key="pattern.id" class="appearance-choice">
              <input v-model="draft.pattern" type="radio" name="pattern" :value="pattern.id" />
              <AppearancePattern :pattern="pattern.id" :palette="draft.palette" :mode="draft.mode" />
              <span class="appearance-choice-name">{{ pattern.label }}</span>
              <small v-if="gallery">{{ pattern.detail }}</small>
            </label>
          </div>
        </fieldset>

        <fieldset v-if="!gallery || gallery === 'palettes'">
          <legend :class="{ 'appearance-sr-only': gallery }">
            Paleta
            <button v-if="!gallery" ref="palettesLink" type="button" class="appearance-more"
              aria-label="Ver más paletas" @click="showGallery('palettes')">Ver más <span aria-hidden="true">&rarr;</span></button>
          </legend>
          <div class="appearance-palettes" :class="{ 'appearance-gallery-grid': gallery }">
            <label v-for="palette in gallery ? extraPalettes : mainPalettes" :key="palette.id"
              :class="gallery ? 'appearance-choice appearance-palette-card' : 'appearance-color'">
              <input v-model="draft.palette" type="radio" name="palette" :value="palette.id" />
              <span v-if="gallery" aria-hidden="true" class="appearance-mini appearance-theme" :data-mode="draft.mode"
                :style="appearanceColors(palette.id, draft.mode)">
                <i class="appearance-mini-nav"></i><i class="appearance-mini-header"></i><i class="appearance-mini-card"></i>
              </span>
              <span v-else class="appearance-swatch" :style="appearanceColors(palette.id, draft.mode)" aria-hidden="true"></span>
              <span class="appearance-choice-name">{{ palette.label }}</span>
              <small v-if="gallery">{{ palette.detail }}</small>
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
