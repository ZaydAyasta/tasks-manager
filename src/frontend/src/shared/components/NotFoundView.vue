<script setup>
import { computed, onMounted, ref } from 'vue'
import { useAuthStore } from '../../app/stores/auth.store'
import symbol from '../assets/nakama-symbol.svg'

const auth = useAuthStore()
const heading = ref(null)

const destination = computed(() => {
  if (!auth.isAuthenticated) return { path: '/login', label: 'Iniciar sesión' }
  if (auth.isAdmin) return { path: '/projects', label: 'Ir a Proyectos' }
  return { path: '/my-work', label: 'Ir a Mi trabajo' }
})

onMounted(() => heading.value?.focus({ preventScroll: true }))
</script>

<template>
  <main class="lost-page">
    <div class="lost-content">
      <div class="lost-brand">
        <img :src="symbol" alt="" width="30" height="30" />
        <span>Nakama</span>
      </div>

      <div class="lost-message">
        <h1 ref="heading" tabindex="-1">
          <span class="lost-code">Error 404. </span>
          Página no encontrada
        </h1>
        <p>La dirección puede haber cambiado o el enlace puede estar incompleto.</p>
        <RouterLink class="button primary lost-action" :to="destination.path">
          {{ destination.label }}
          <span class="lost-arrow" aria-hidden="true"></span>
        </RouterLink>
      </div>
    </div>

    <div class="lost-board" aria-hidden="true">
      <div class="lost-columns">
        <div class="lost-column">
          <div class="lost-tile lost-tile-first"><span>4</span></div>
        </div>
        <div class="lost-column lost-column-empty">
          <div class="lost-slot"></div>
          <div class="lost-tile lost-tile-middle"><span>0</span></div>
        </div>
        <div class="lost-column">
          <div class="lost-tile lost-tile-last"><span>4</span></div>
        </div>
      </div>
    </div>
  </main>
</template>

<style scoped>
.lost-page {
  display: grid;
  grid-template-columns: minmax(0, .83fr) minmax(0, 1.17fr);
  min-height: 100vh;
  min-height: 100svh;
  color: var(--blue-deep);
  background: var(--paper);
}

.lost-content {
  display: grid;
  grid-template-rows: auto 1fr;
  gap: 3rem;
  padding: clamp(1.5rem, 4.5vw, 5rem);
}

.lost-brand {
  display: flex;
  align-items: center;
  gap: .75rem;
  font-size: 1.15rem;
  font-weight: 800;
  letter-spacing: .11em;
  text-transform: uppercase;
}

.lost-message {
  align-self: center;
  padding-bottom: 2rem;
}

.lost-message h1 {
  max-width: 12ch;
  margin: 0;
  font-size: clamp(2.4rem, 4.8vw, 5.25rem);
  font-weight: 800;
  line-height: 1.02;
}

.lost-code {
  position: absolute;
  width: 1px;
  height: 1px;
  overflow: hidden;
  clip-path: inset(50%);
}

.lost-message p {
  max-width: 33ch;
  margin: .65rem 0 1.75rem;
  color: var(--muted);
  font-size: 1rem;
  line-height: 1.6;
}

.lost-action {
  display: inline-flex;
  align-items: center;
  gap: 1rem;
  min-height: 48px;
  padding-inline: 1rem;
}

.lost-message h1:focus {
  outline: none;
}

.lost-action:focus-visible {
  outline: 2px solid var(--blue-deep);
  outline-offset: 5px;
}

.lost-arrow {
  position: relative;
  width: .95rem;
  height: 2px;
  background: currentColor;
}

.lost-arrow::after {
  position: absolute;
  inset: 50% 0 auto auto;
  width: .5rem;
  height: .5rem;
  border: solid currentColor;
  border-width: 2px 2px 0 0;
  transform: translateY(-50%) rotate(45deg);
  content: '';
}

.lost-page ::selection {
  color: var(--blue-deep);
  background: var(--yellow);
}

.lost-board {
  --grid-line: rgb(189 202 252 / 11%);
  display: grid;
  place-items: center;
  align-self: stretch;
  min-height: 0;
  overflow: hidden;
  background:
    radial-gradient(ellipse at 62% 33%, #293077, transparent 68%),
    var(--blue);
}

.lost-columns {
  --grid-size: clamp(1rem, 2.7vw, 2.25rem);
  position: relative;
  isolation: isolate;
  display: grid;
  grid-template-columns: repeat(3, minmax(0, 1fr));
  align-items: center;
  gap: clamp(.5rem, 1.35vw, 1.2rem);
  width: min(86%, 48rem);
  aspect-ratio: 1.38;
}

.lost-columns::before {
  position: absolute;
  z-index: -1;
  inset: -18% -7%;
  background-image:
    linear-gradient(to right, var(--grid-line) 1px, transparent 1px),
    linear-gradient(to bottom, var(--grid-line) 1px, transparent 1px);
  background-size: var(--grid-size) var(--grid-size);
  background-position: center;
  mask-image: radial-gradient(ellipse closest-side, #000 64%, transparent);
  content: '';
}

.lost-column {
  position: relative;
  display: grid;
  place-items: center;
  aspect-ratio: .46;
  border: 1px solid rgb(194 205 255 / 26%);
  border-radius: clamp(.55rem, 1.2vw, 1rem);
  background: rgb(12 14 62 / 40%);
}

.lost-column::before,
.lost-column::after {
  position: absolute;
  left: 10%;
  width: 32%;
  height: 2px;
  border-radius: 2px;
  background: rgb(202 213 255 / 36%);
  content: '';
}

.lost-column::before {
  top: 7%;
}

.lost-column::after {
  bottom: 7%;
  width: 16%;
}

.lost-column-empty {
  background: rgb(12 14 62 / 24%);
}

.lost-slot,
.lost-tile {
  width: 79%;
  aspect-ratio: .79;
  border-radius: clamp(.55rem, 1.1vw, 1rem);
  grid-area: 1 / 1;
}

.lost-slot {
  translate: 0 13%;
  border: 1px dashed #9da8e5;
  background: rgb(194 205 255 / 11%);
}

.lost-tile {
  position: relative;
  display: grid;
  place-items: center;
  color: var(--blue-deep);
  background: #f4f5ff;
  box-shadow: 0 .6rem 1.25rem rgb(4 5 41 / 38%);
  font-size: clamp(2.8rem, 9.2vw, 10rem);
  font-weight: 850;
  font-variant-numeric: lining-nums tabular-nums;
  line-height: 1;
}

.lost-tile::before {
  position: absolute;
  top: 8%;
  width: clamp(9px, 1.4vw, 19px);
  height: clamp(6px, .87vw, 12px);
  background-image: radial-gradient(circle, currentColor 23%, transparent 28%);
  background-size: 33.333% 50%;
  opacity: .56;
  content: '';
}

.lost-tile span {
  margin-top: .09em;
}

.lost-tile-first {
  transform: translateY(7%) rotate(-7deg);
}

.lost-tile-middle {
  z-index: 1;
  background: var(--yellow);
  transform: translateY(-23%) rotate(11deg);
}

.lost-tile-last {
  transform: translateY(13%) rotate(5deg);
}

@media (prefers-reduced-motion: no-preference) {
  .lost-tile-middle {
    animation: missed-slot .8s cubic-bezier(.2, .65, .28, 1) both;
  }

  .lost-tile-first,
  .lost-tile-last {
    animation: nudge-tile .46s ease .15s both;
  }
}

@keyframes missed-slot {
  0% { transform: translate(-5%, 4%) rotate(-9deg); }
  20% { transform: translate(1%, 13%) rotate(2deg); }
  58% { transform: translate(2%, -28%) rotate(13deg); }
  100% { transform: translate(0, -23%) rotate(11deg); }
}

@keyframes nudge-tile {
  45% { translate: 0 7%; }
}

@media (max-width: 720px) {
  .lost-page {
    grid-template-columns: 1fr;
    grid-template-rows: auto 1fr;
  }

  .lost-content {
    gap: 2rem;
    padding: 1.5rem clamp(1.5rem, 6vw, 3rem) 2rem;
  }

  .lost-message {
    padding-bottom: 0;
  }

  .lost-message h1 {
    max-width: 16ch;
    font-size: clamp(2.3rem, 8vw, 3.6rem);
  }

  .lost-message p {
    margin-bottom: 1.25rem;
  }

  .lost-columns {
    width: min(84%, 28rem);
    aspect-ratio: 1.64;
  }

  .lost-column {
    aspect-ratio: .59;
  }

  .lost-tile {
    font-size: clamp(3rem, 13vw, 5.5rem);
  }
}
</style>
