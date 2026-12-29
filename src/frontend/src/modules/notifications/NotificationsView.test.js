import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import NotificationsView from './NotificationsView.vue'

const push = vi.fn()

vi.mock('vue-router', () => ({ useRouter: () => ({ push }) }))
vi.mock('./notifications.service', () => ({
  notificationsService: {
    list: vi.fn(),
    unreadCount: vi.fn(),
    markRead: vi.fn(),
    markAllRead: vi.fn(),
    getPreferences: vi.fn(),
    updatePreference: vi.fn()
  }
}))

import { notificationsService } from './notifications.service'
import { useNotificationsStore } from './notifications.store'

const item = {
  id: 'notification-1',
  type: 'TaskAssigned',
  isRead: false,
  createdAt: '2026-09-02T10:00:00Z',
  actor: { fullName: 'Ana Pérez' },
  taskId: 'task-1',
  metadata: { taskTitle: 'Preparar informe' }
}

function mountView() {
  const pinia = createPinia()
  setActivePinia(pinia)

  return mount(NotificationsView, { global: { plugins: [pinia] } })
}

describe('NotificationsView', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    item.isRead = false
    notificationsService.list.mockResolvedValue({ items: [item] })
    notificationsService.getPreferences.mockResolvedValue([{ type: 'TaskAssigned', enabled: true }])
    notificationsService.unreadCount.mockResolvedValue({ count: 2 })
    notificationsService.markRead.mockResolvedValue(null)
    notificationsService.markAllRead.mockResolvedValue(null)
    notificationsService.updatePreference.mockResolvedValue(null)
  })

  it('shows notifications and distinguishes unread items', async () => {
    const wrapper = mountView()
    await flushPromises()

    expect(wrapper.text()).toContain('Ana Pérez te asignó “Preparar informe”')
    expect(wrapper.find('.notification-unread').exists()).toBe(true)
  })

  it('opens a review notice at the exact change while marking it read', async () => {
    notificationsService.list.mockResolvedValue({ items: [{ ...item, type: 'TaskChangesRequested', metadata: { ...item.metadata, activityId: 'change-1' } }] })
    const wrapper = mountView(); await flushPromises()
    await wrapper.get('.notification-item').trigger('click'); await flushPromises()
    expect(notificationsService.markRead).toHaveBeenCalledWith(item.id)
    expect(push).toHaveBeenCalledWith({ path: '/tasks/task-1', query: { change: 'change-1' } })
  })

  it('appends cursor pages without duplicating notifications and resets cursor after filtering', async () => {
    notificationsService.list.mockResolvedValueOnce({ items: [item], nextCursor: 'next' })
      .mockResolvedValueOnce({ items: [item, { ...item, id: 'notification-2' }], nextCursor: null })
      .mockResolvedValueOnce({ items: [], nextCursor: null })
    const wrapper = mountView(); await flushPromises()
    await wrapper.findAll('button').find(button => button.text() === 'Cargar más notificaciones').trigger('click'); await flushPromises()
    expect(notificationsService.list).toHaveBeenNthCalledWith(2, { unreadOnly: false, cursor: 'next' })
    expect(wrapper.findAll('.notification-item')).toHaveLength(2)
    await wrapper.get('button[role="tab"][aria-selected="false"]').trigger('click'); await flushPromises()
    expect(wrapper.findAll('.notification-item')).toHaveLength(0)
    expect(wrapper.text()).not.toContain('Cargar más notificaciones')
  })

  it('requests the unread filter', async () => {
    const wrapper = mountView()
    await flushPromises()

    await wrapper.get('button[role="tab"][aria-selected="false"]').trigger('click')
    await flushPromises()

    expect(notificationsService.list).toHaveBeenLastCalledWith({ unreadOnly: true })
  })

  it('shows an empty state for each filter', async () => {
    notificationsService.list.mockResolvedValue({ items: [] })
    const wrapper = mountView()
    await flushPromises()
    expect(wrapper.text()).toContain('No tienes notificaciones.')

    await wrapper.get('button[role="tab"][aria-selected="false"]').trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain('Estás al día.')
  })

  it('marks an unread notification and navigates to its task', async () => {
    const wrapper = mountView()
    await flushPromises()

    await wrapper.get('.notification-item').trigger('click')
    await flushPromises()

    expect(notificationsService.markRead).toHaveBeenCalledWith('notification-1')
    expect(push).toHaveBeenCalledWith('/tasks/task-1')
  })

  it('marks all as read and clears the global count', async () => {
    const wrapper = mountView()
    await flushPromises()
    useNotificationsStore().unreadCount = 2

    await wrapper.get('.page-header .button').trigger('click')
    await flushPromises()

    expect(notificationsService.markAllRead).toHaveBeenCalledOnce()
    expect(useNotificationsStore().unreadCount).toBe(0)
  })

  it('updates a notification preference', async () => {
    const wrapper = mountView()
    await flushPromises()

    await wrapper.get('.preference-row input').setValue(false)

    expect(notificationsService.updatePreference).toHaveBeenCalledWith('TaskAssigned', false)
  })
})
