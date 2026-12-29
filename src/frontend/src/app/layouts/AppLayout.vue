<script setup>
import { computed, onBeforeUnmount, onMounted, ref } from 'vue'
import { useRoute, useRouter } from 'vue-router'
import { useNotificationsStore } from '../../modules/notifications/notifications.store'
import DesktopNotificationSettings from '../../modules/notifications/DesktopNotificationSettings.vue'
import { closeDesktopNotifications, disableOpenTabAlerts, isDesktopNotificationEvent, refreshOpenTabAlerts, syncDesktopSubscription } from '../../modules/notifications/desktop-notifications'
import { useAuthStore } from '../stores/auth.store'
import { useAppearanceStore } from '../stores/appearance.store'
import { appearanceColors } from '../../shared/appearance'
import AppearancePattern from '../../shared/components/AppearancePattern.vue'
import BaseModal from '../../shared/components/BaseModal.vue'
import PersonAvatar from '../../shared/components/PersonAvatar.vue'
import WorkspaceNavigation from './WorkspaceNavigation.vue'
import { roleLabel } from '../../shared/presentation'

const auth = useAuthStore()
const appearance = useAppearanceStore()
const notificationsStore = useNotificationsStore()
const router = useRouter()
const route = useRoute()
const menuOpen = ref(false)
const logoutPending = ref(false)
const logoutError = ref('')
const account = computed(() => ({
  to: '/account',
  label: 'Mi cuenta',
  description: auth.user?.mustChangePassword ? 'Cambia tu contraseña' : 'Contraseña y apariencia'
}))

const navigation = computed(() => {
  if (auth.user?.mustChangePassword) return [account.value]

  const work = { to: '/my-work', label: 'Mi trabajo', description: 'Abre tus tareas asignadas' }
  const projects = { to: '/projects', label: auth.isAdmin ? 'Proyectos' : 'Mis proyectos', description: 'Revisa el tablero y el equipo' }
  const primary = auth.isAdmin
    ? [
        { to: '/dashboard', label: 'Resumen', description: 'Revisa el avance y los bloqueos' },
        projects, work,
        { to: '/users', label: 'Usuarios', description: 'Administra las cuentas' }
      ]
    : [work, projects]

  return [...primary, { to: '/notifications', label: 'Notificaciones', description: 'Consulta las novedades' }, account.value]
})

const home = computed(() => auth.user?.mustChangePassword ? '/account' : auth.isAdmin ? '/dashboard' : '/my-work')
const activeSection = computed(() => route.path?.startsWith('/projects/') || route.path?.startsWith('/tasks/') ? '/projects' : undefined)
let compactViewport
let notificationTimer

function refreshUnreadCount() {
  if (!auth.isAuthenticated || auth.user?.mustChangePassword) return
  notificationsStore.loadUnreadCount().catch(() => {})
  refreshOpenTabAlerts(auth.user?.id, () => auth.user?.id).catch(() => {})
}

function refreshWhenVisible() {
  if (document.visibilityState === 'visible') refreshUnreadCount()
}

function onWorkerMessage(event) {
  if (isDesktopNotificationEvent(event)) refreshUnreadCount()
}
function closeMenuOnDesktop({ matches }) {
  if (!matches) menuOpen.value = false
}

async function logout() {
  logoutPending.value = true
  logoutError.value = ''
  try {
    const userId = auth.user?.id
    await auth.logout()
    disableOpenTabAlerts(userId)
    notificationsStore.reset()
    closeDesktopNotifications().catch(() => {})
    await router.push('/login')
  } catch {
    logoutError.value = 'No se pudo cerrar la sesión. Inténtalo de nuevo.'
  } finally {
    logoutPending.value = false
  }
}

onMounted(() => {
  compactViewport = window.matchMedia?.('(max-width: 960px)')
  compactViewport?.addEventListener('change', closeMenuOnDesktop)
  refreshUnreadCount()
  if (auth.isAuthenticated && !auth.user?.mustChangePassword) syncDesktopSubscription().catch(() => {})
  notificationTimer = window.setInterval(refreshUnreadCount, 45_000)
  document.addEventListener('visibilitychange', refreshWhenVisible)
  window.addEventListener('focus', refreshUnreadCount)
  window.addEventListener('online', refreshUnreadCount)
  navigator.serviceWorker?.addEventListener('message', onWorkerMessage)
})
onBeforeUnmount(() => {
  compactViewport?.removeEventListener('change', closeMenuOnDesktop)
  window.clearInterval(notificationTimer)
  document.removeEventListener('visibilitychange', refreshWhenVisible)
  window.removeEventListener('focus', refreshUnreadCount)
  window.removeEventListener('online', refreshUnreadCount)
  navigator.serviceWorker?.removeEventListener('message', onWorkerMessage)
})
</script>

<template>
  <div class="app-shell workspace-shell appearance-theme" :data-mode="appearance.current.mode"
    :style="appearanceColors(appearance.current.palette, appearance.current.mode)">
    <a class="skip-link" href="#contenido">Saltar al contenido</a>
    <aside class="sidebar workspace-sidebar">
      <RouterLink :to="home" class="workspace-brand">
        <strong><i aria-hidden="true"></i>Nakama</strong>
        <span>Gestión de proyectos</span>
      </RouterLink>
      <WorkspaceNavigation :items="navigation" :unread-count="notificationsStore.unreadCount" :active-section="activeSection" />
    </aside>
    <div class="main-content">
      <header class="workspace-topbar">
        <div class="workspace-topbar-start">
          <button type="button" class="button secondary mobile-menu-button" aria-haspopup="dialog" aria-controls="workspace-menu" @click="menuOpen = true">Menú</button>
          <span class="workspace-mark appearance-mark" aria-hidden="true"></span>
          <div class="workspace-location"><small>Nakama · Proyectos</small><strong>{{ route.meta.title || 'Espacio de trabajo' }}</strong></div>
        </div>
        <div class="workspace-session">
          <RouterLink v-if="auth.user" to="/account" class="workspace-profile" :aria-label="`Mi cuenta de ${auth.user.fullName}`">
            <PersonAvatar :person="auth.user" :size="34" />
            <span class="workspace-person"><strong>{{ auth.user.fullName }}</strong><small>{{ roleLabel(auth.user.role) }}</small></span>
          </RouterLink>
          <button type="button" class="button secondary" :disabled="logoutPending" @click="logout">Cerrar sesión</button>
        </div>
      </header>
      <main id="contenido" tabindex="-1">
        <DesktopNotificationSettings v-if="auth.user?.id && !auth.user.mustChangePassword && route.path !== '/notifications'" onboarding />
        <AppearancePattern v-if="appearance.current.pattern !== 'plain'" class="workspace-art"
          :pattern="appearance.current.pattern" :palette="appearance.current.palette" :mode="appearance.current.mode" />
        <p v-if="logoutError" class="workspace-alert form-error" role="alert">{{ logoutError }}</p>
        <RouterView :key="route.path" />
      </main>
    </div>
    <BaseModal id="workspace-menu" v-model="menuOpen" title="Menú de navegación" class="workspace-drawer">
      <WorkspaceNavigation v-if="menuOpen" :items="navigation" :unread-count="notificationsStore.unreadCount" :active-section="activeSection" @navigate="menuOpen = false" />
    </BaseModal>
  </div>
</template>
