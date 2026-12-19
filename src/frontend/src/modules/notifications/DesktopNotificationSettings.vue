<script setup>
import { computed, nextTick, onMounted, ref } from 'vue'
import { ApiError } from '../../app/services/api'
import { useAuthStore } from '../../app/stores/auth.store'
import {
  closeDesktopNotifications, desktopNotificationWorker, disableOpenTabAlerts, enableOpenTabAlerts, hasOpenTabAlerts,
  registerDesktopWorker, supportsDesktopNotifications, supportsWebPush, syncDesktopSubscription
} from './desktop-notifications'
import { notificationsService } from './notifications.service'

const props = defineProps({ onboarding: Boolean })
const supported = supportsDesktopNotifications()
const auth = useAuthStore()
const settings = ref(null)
const active = ref(false)
const openTabOnly = ref(false)
const busy = ref(supported)
const blocked = ref(supported && Notification.permission === 'denied')
const error = ref('')
const feedback = ref('')
const invitationAction = ref(null)
const invitationKey = computed(() => `nakama:desktop-invitation:v1:${auth.user?.id ?? ''}`)
const invitationDismissed = ref(props.onboarding && invitationWasAnswered())
const showInvitation = computed(() => supported && !invitationDismissed.value &&
  ((settings.value && !blocked.value && !active.value) || feedback.value || error.value))

function invitationWasAnswered() {
  try { return localStorage.getItem(invitationKey.value) === 'answered' } catch { return false }
}

function rememberInvitationChoice() {
  if (!auth.user?.id) return
  try { localStorage.setItem(invitationKey.value, 'answered') } catch { /* Storage may be disabled. */ }
}

function dismissInvitation() {
  rememberInvitationChoice()
  invitationDismissed.value = true
}

async function load() {
  if (!supported || (props.onboarding && (invitationDismissed.value || blocked.value))) return
  busy.value = true
  error.value = ''
  try {
    const desktopSettings = await notificationsService.getDesktopSettings()
    const pushActive = await syncDesktopSubscription()
    openTabOnly.value = !pushActive && hasOpenTabAlerts(auth.user?.id)
    active.value = pushActive || openTabOnly.value
    settings.value = desktopSettings
  } catch {
    error.value = 'No se pudo consultar el estado de los avisos.'
  } finally {
    busy.value = false
  }
}

async function enable() {
  busy.value = true
  error.value = ''
  feedback.value = ''
  try {
    const permission = Notification.permission === 'granted' ? 'granted' : await Notification.requestPermission()
    blocked.value = permission === 'denied'
    if (permission !== 'granted') {
      rememberInvitationChoice()
      feedback.value = 'Los avisos siguen desactivados.'
      return
    }

    const registration = await registerDesktopWorker()
    if (settings.value.available && supportsWebPush()) {
      let subscription
      try {
        const previous = await registration.pushManager.getSubscription()
        if (previous) await previous.unsubscribe()
        subscription = await registration.pushManager.subscribe({
          userVisibleOnly: true,
          applicationServerKey: settings.value.publicKey
        })
        await notificationsService.enableDesktop(subscription)
        disableOpenTabAlerts(auth.user?.id)
        active.value = true
        openTabOnly.value = false
        rememberInvitationChoice()
        feedback.value = 'Avisos activados en este navegador, incluso con la pestaña cerrada.'
        return
      } catch (cause) {
        await subscription?.unsubscribe().catch(() => {})
        if (cause instanceof ApiError && [401, 403].includes(cause.status)) throw cause
      }
    }
    if (!auth.user?.id) return
    await enableOpenTabAlerts(auth.user.id)
    active.value = true
    openTabOnly.value = true
    rememberInvitationChoice()
    feedback.value = 'Avisos activados mientras Nakama siga abierto.'
  } catch {
    error.value = 'No se pudieron activar los avisos. Inténtalo de nuevo.'
  } finally {
    busy.value = false
    if (props.onboarding && (active.value || blocked.value)) {
      await nextTick()
      invitationAction.value?.focus({ preventScroll: true })
    }
  }
}

async function disable() {
  busy.value = true
  error.value = ''
  feedback.value = ''
  try {
    if (!openTabOnly.value) await notificationsService.disableDesktop()
    disableOpenTabAlerts(auth.user?.id)
    active.value = false
    openTabOnly.value = false
    feedback.value = 'Avisos desactivados en este navegador.'
    const registration = await desktopNotificationWorker().catch(() => null)
    const subscription = await registration?.pushManager?.getSubscription().catch(() => null)
    await subscription?.unsubscribe().catch(() => {})
    await closeDesktopNotifications().catch(() => {})
  } catch {
    error.value = 'No se pudieron desactivar los avisos. Inténtalo de nuevo.'
  } finally {
    busy.value = false
  }
}

onMounted(load)
</script>

<template>
  <template v-if="onboarding">
    <aside v-if="showInvitation" class="desktop-notification-invite" aria-label="Avisos de escritorio">
      <div>
        <strong>Recibe avisos de Nakama en tu equipo</strong>
        <p>Entérate de asignaciones, revisiones y bloqueos mientras trabajas en otra ventana.</p>
        <p v-if="error" class="form-error" role="alert">{{ error }}</p>
        <p v-if="feedback" class="muted" role="status">{{ feedback }}</p>
      </div>
      <div class="desktop-notification-invite-actions">
        <button v-if="settings && !blocked && !active" type="button" class="button primary" :disabled="busy" @click="enable">
          Activar avisos
        </button>
        <button v-else-if="!settings && error" type="button" class="button primary" :disabled="busy" @click="load">Reintentar</button>
        <button ref="invitationAction" type="button" class="button secondary" :disabled="busy" @click="dismissInvitation">
          {{ active || blocked ? 'Cerrar' : 'Ahora no' }}
        </button>
      </div>
    </aside>
  </template>
  <div v-else class="desktop-notification-settings">
    <h3>Avisos de escritorio</h3>
    <p>Recibe asignaciones, solicitudes de revisión y bloqueos en tu equipo. Al pulsar el aviso se abre la tarea.</p>
    <p v-if="!supported">Este navegador no admite los avisos de escritorio de Nakama.</p>
    <p v-else-if="blocked">Permite las notificaciones de Nakama en los ajustes del navegador y vuelve a abrir esta página.</p>
    <p v-else-if="openTabOnly || (settings && !settings.available)">Los avisos requieren que Nakama siga abierto en este navegador.</p>
    <p v-else-if="active">Los avisos también pueden llegar con la pestaña cerrada.</p>
    <button v-if="active || (!blocked && settings)" type="button" class="button secondary" :disabled="busy"
      @click="active ? disable() : enable()">
      {{ active ? 'Desactivar avisos en este equipo' : 'Activar avisos en este equipo' }}
    </button>
    <button v-else-if="supported && !settings && error" type="button" class="button secondary" :disabled="busy" @click="load">Reintentar</button>
    <p v-if="error" class="form-error" role="alert">{{ error }}</p>
    <p v-if="feedback" class="muted" role="status">{{ feedback }}</p>
  </div>
</template>
