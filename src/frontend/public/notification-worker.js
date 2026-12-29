const eventMessages = {
  TaskAssigned: 'Te asignaron una tarea.',
  TaskSubmittedForReview: 'Tienes una tarea para revisar.',
  TaskChangesRequested: 'Te solicitaron cambios en una tarea.',
  TaskCompletionRequirementsUpdated: 'Cambiaron los requisitos de cierre de una tarea.',
  BlockerReported: 'Reportaron un bloqueo en una tarea.'
}
const uuid = /^[0-9a-f]{8}-(?:[0-9a-f]{4}-){3}[0-9a-f]{12}$/i
const validId = value => typeof value === 'string' && uuid.test(value)

async function showEvent(payload) {
  if (!validId(payload?.id) || typeof payload.type !== 'string' || !Object.hasOwn(eventMessages, payload.type)) return

  await self.registration.showNotification('Nakama', {
    body: eventMessages[payload.type],
    tag: `nakama-${payload.id}`,
    data: {
      taskId: validId(payload.taskId) ? payload.taskId : null,
      activityId: validId(payload.activityId) ? payload.activityId : null
    }
  })
  const clients = await self.clients.matchAll({ type: 'window', includeUncontrolled: true })
  clients.forEach(client => {
    if (new URL(client.url).origin === self.location.origin) client.postMessage({ type: 'nakama:notifications-changed' })
  })
}

self.addEventListener('push', event => {
  try { event.waitUntil(showEvent(event.data?.json())) } catch { /* Ignore invalid push payloads. */ }
})

self.addEventListener('message', event => {
  if (event.source?.type === 'window' && new URL(event.source.url).origin === self.location.origin &&
      event.data?.type === 'nakama:show-open-tab-notification') {
    event.waitUntil(showEvent(event.data.notification))
  }
})

self.addEventListener('notificationclick', event => {
  event.notification.close()
  const taskId = event.notification.data?.taskId
  const target = new URL(validId(taskId) ? `/tasks/${taskId}` : '/notifications', self.location.origin)
  const activityId = event.notification.data?.activityId
  if (validId(taskId) && validId(activityId)) target.searchParams.set('change', activityId)
  event.waitUntil((async () => {
    const clients = await self.clients.matchAll({ type: 'window', includeUncontrolled: true })
    const existing = clients.find(client => client.url === target.href)
    if (existing) await existing.focus()
    else await self.clients.openWindow(target.href)
  })())
})
