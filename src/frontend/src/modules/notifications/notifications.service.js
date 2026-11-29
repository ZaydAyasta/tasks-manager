import { api } from '../../app/services/api'

export const notificationsService = {
  list({ unreadOnly, cursor } = {}) {
    const query = new URLSearchParams()

    if (unreadOnly) query.set('unreadOnly', 'true')
    if (cursor) query.set('cursor', cursor)

    const suffix = query.size ? `?${query}` : ''
    return api(`/api/me/notifications${suffix}`)
  },

  unreadCount({ signal } = {}) {
    return api('/api/me/notifications/unread-count', { signal })
  },

  markRead(id) {
    return api(`/api/me/notifications/${id}/read`, { method: 'POST' })
  },

  markAllRead() {
    return api('/api/me/notifications/read-all', { method: 'POST' })
  },

  getPreferences() {
    return api('/api/me/notification-preferences')
  },

  updatePreference(type, enabled) {
    return api(`/api/me/notification-preferences/${type}`, {
      method: 'PUT',
      body: { enabled }
    })
  },

  getDesktopSettings() {
    return api('/api/me/desktop-notifications')
  },

  restoreDesktop(endpoint) {
    return api('/api/me/desktop-notifications/current', { method: 'POST', body: { endpoint } })
  },

  enableDesktop(subscription) {
    const { endpoint, keys } = subscription.toJSON()
    return api('/api/me/desktop-notifications', {
      method: 'PUT',
      body: { endpoint, publicKey: keys?.p256dh, authSecret: keys?.auth }
    })
  },

  disableDesktop() {
    return api('/api/me/desktop-notifications', { method: 'DELETE' })
  }
}
