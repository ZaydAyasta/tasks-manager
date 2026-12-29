import { notificationsService } from './notifications.service'

const workerPath = '/notification-worker.js'
let restoring = null
let checkingOpenTab = false
const openTabKey = userId => `nakama:desktop-open-tab:v1:${userId}`
const desktopTypes = new Set(['TaskAssigned', 'TaskSubmittedForReview', 'TaskChangesRequested', 'TaskCompletionRequirementsUpdated', 'BlockerReported'])

export function supportsDesktopNotifications() {
  return window.isSecureContext && 'serviceWorker' in navigator && 'Notification' in window
}

export function supportsWebPush() {
  return supportsDesktopNotifications() && 'PushManager' in window
}

export function desktopNotificationWorker() {
  return navigator.serviceWorker?.getRegistration(workerPath)
}

export async function registerDesktopWorker() {
  const registration = await navigator.serviceWorker.register(workerPath, { updateViaCache: 'none' })
  return registration.active ? registration : navigator.serviceWorker.ready
}

function restoreCurrentSubscription() {
  if (restoring) return restoring
  restoring = (async () => {
    const registration = await desktopNotificationWorker()
    const subscription = await registration?.pushManager.getSubscription()
    if (!subscription) return false
    const { subscribed } = await notificationsService.restoreDesktop(subscription.endpoint)
    if (!subscribed) await subscription.unsubscribe()
    return subscribed
  })().finally(() => { restoring = null })
  return restoring
}

export async function syncDesktopSubscription() {
  if (!supportsWebPush()) return false
  return restoreCurrentSubscription()
}

export function hasOpenTabAlerts(userId) {
  try { return Boolean(userId) && localStorage.getItem(openTabKey(userId)) !== null }
  catch { return false }
}

export async function enableOpenTabAlerts(userId) {
  const feed = await notificationsService.list()
  localStorage.setItem(openTabKey(userId), feed?.items?.[0]?.id ?? '')
}

export function disableOpenTabAlerts(userId) {
  try { if (userId) localStorage.removeItem(openTabKey(userId)) } catch { /* Storage may be disabled. */ }
}

export async function refreshOpenTabAlerts(userId, currentUserId) {
  if (checkingOpenTab || !supportsDesktopNotifications() || !hasOpenTabAlerts(userId) || Notification.permission !== 'granted') return
  checkingOpenTab = true
  try {
    const [feed, registration] = await Promise.all([notificationsService.list(), desktopNotificationWorker()])
    if (!registration?.active || currentUserId() !== userId) return

    const key = openTabKey(userId)
    const last = localStorage.getItem(key)
    const items = feed?.items ?? []
    if (last === null || !items.length || items[0].id === last) return
    const seen = items.findIndex(item => item.id === last)
    const latest = items.slice(0, seen === -1 ? items.length : seen)
      .find(item => !item.isRead && desktopTypes.has(item.type))
    localStorage.setItem(key, items[0].id)
    if (latest && (document.hidden || !document.hasFocus())) {
      registration.active.postMessage({
        type: 'nakama:show-open-tab-notification',
        notification: { id: latest.id, taskId: latest.taskId, type: latest.type, activityId: latest.metadata?.activityId }
      })
    }
  } finally {
    checkingOpenTab = false
  }
}

export function isDesktopNotificationEvent(event) {
  return event.source?.scriptURL === new URL(workerPath, window.location.origin).href &&
    event.data?.type === 'nakama:notifications-changed'
}

export async function closeDesktopNotifications() {
  const registration = await desktopNotificationWorker()
  const notices = await registration?.getNotifications()
  notices?.forEach(notice => notice.close())
}
