import { ref } from 'vue'
import { defineStore } from 'pinia'
import { notificationsService } from './notifications.service'

export const useNotificationsStore = defineStore('notifications', () => {
  const unreadCount = ref(0)
  let pending = null
  let revision = 0

  function loadUnreadCount() {
    if (pending) return pending.promise
    const started = revision
    const request = { controller: new AbortController() }
    pending = request
    request.promise = notificationsService.unreadCount({ signal: request.controller.signal }).then(response => {
      if (started === revision) unreadCount.value = Math.max(0, response?.count ?? 0)
    }).finally(() => {
      if (pending === request) pending = null
    })
    return request.promise
  }

  async function markRead(id) {
    await notificationsService.markRead(id)
    revision++
    unreadCount.value = Math.max(0, unreadCount.value - 1)
  }

  async function markAllRead() {
    await notificationsService.markAllRead()
    revision++
    unreadCount.value = 0
  }

  function reset() {
    revision++
    pending?.controller.abort()
    pending = null
    unreadCount.value = 0
  }

  return { unreadCount, loadUnreadCount, markRead, markAllRead, reset }
})
