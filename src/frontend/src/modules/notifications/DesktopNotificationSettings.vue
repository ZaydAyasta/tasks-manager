<script setup>
import { onMounted, ref } from 'vue'
import { ApiError } from '../../app/services/api'
import { useAuthStore } from '../../app/stores/auth.store'
import {
  closeDesktopNotifications, desktopNotificationWorker, disableOpenTabAlerts, enableOpenTabAlerts, hasOpenTabAlerts,
  registerDesktopWorker, supportsDesktopNotifications, supportsWebPush, syncDesktopSubscription
} from './desktop-notifications'
import { notificationsService } from './notifications.service'

const supported = supportsDesktopNotifications()
const auth = useAuthStore()
const settings = ref(null)
const active = ref(false)
const openTabOnly = ref(false)
const busy = ref(supported)
const blocked = ref(supported && Notification.permission === 'denied')
const error = ref('')
const feedback = ref('')

async function load() {
  if (!supported) return
  busy.value = true
  error.value = ''
  try {
    settings.value = await notificationsService.getDesktopSettings()
    const pushActive = await syncDesktopSubscription()
    openTabOnly.value = !pushActive && hasOpenTabAlerts(auth.user?.id)
    active.value = pushActive || openTabOnly.value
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
    const permission = await Notification.requestPermission()
    blocked.value = permission === 'denied'
    if (permission !== 'granted') {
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
    feedback.value = 'Avisos activados mientras Nakama siga abierto.'
  } catch {
    error.value = 'No se pudieron activar los avisos. Inténtalo de nuevo.'
  } finally {
    busy.value = false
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
  <div class="desktop-notification-settings">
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
