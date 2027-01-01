import { beforeEach, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createMemoryHistory, createRouter } from 'vue-router'

const { auth, projects, stages, users, correspondence } = vi.hoisted(() => ({
  auth: { isAdmin: true },
  projects: Object.fromEntries(['get', 'stages', 'tasks', 'members', 'activity'].map(key => [key, vi.fn()])),
  stages: { projectMembers: vi.fn() },
  users: { list: vi.fn() },
  correspondence: { context: vi.fn() }
}))
vi.mock('../../app/stores/auth.store', () => ({ useAuthStore: () => auth }))
vi.mock('./projects.service', () => ({ projectsService: projects }))
vi.mock('./stages.service', () => ({ stagesService: stages }))
vi.mock('./users.service', () => ({ usersService: users }))
vi.mock('../correspondence/mail.service', () => ({ mailService: correspondence }))
import ProjectBoardView from './ProjectBoardView.vue'

const tab = (view, label) => view.findAll('.local-tabs button').find(button => button.text() === label)

async function render(url) {
  const placeholder = { template: '<div />' }
  const router = createRouter({
    history: createMemoryHistory(),
    routes: [
      { path: '/projects/:projectId', component: ProjectBoardView },
      { path: '/projects', component: placeholder },
      { path: '/users', component: placeholder },
      { path: '/projects/:projectId/correos/:mailId?', component: placeholder },
      { path: '/projects/:projectId/observaciones', component: placeholder }
    ]
  })
  await router.push(url)
  await router.isReady()
  const view = mount(ProjectBoardView, { props: { projectId: 'project' }, global: { plugins: [router], stubs: { BaseModal: true } } })
  await flushPromises()
  return { view, router }
}

beforeEach(() => {
  vi.clearAllMocks()
  auth.isAdmin = true
  projects.get.mockResolvedValue({ id: 'project', name: 'Demo', status: 'Active' })
  projects.stages.mockResolvedValue([{ id: 'stage', name: 'Etapa A', isActive: true }])
  projects.tasks.mockResolvedValue([])
  projects.members.mockResolvedValue([])
  projects.activity.mockResolvedValue({ items: [], nextCursor: null })
  stages.projectMembers.mockResolvedValue({})
  users.list.mockResolvedValue([])
  correspondence.context.mockResolvedValue({ canRegister: false })
})

it('opens a direct history link and loads management data only when its tab is selected', async () => {
  const { view, router } = await render('/projects/project?tab=activity')
  expect(view.text()).toContain('Historial del proyecto')
  expect(tab(view, 'Historial').attributes('aria-pressed')).toBe('true')
  expect(users.list).not.toHaveBeenCalled()
  expect(stages.projectMembers).not.toHaveBeenCalled()

  await tab(view, 'Equipo').trigger('click')
  await flushPromises()
  expect(router.currentRoute.value.query.tab).toBe('members')
  expect(users.list).toHaveBeenCalledTimes(1)
  expect(stages.projectMembers).not.toHaveBeenCalled()

  await tab(view, 'Configurar etapas').trigger('click')
  await flushPromises()
  expect(router.currentRoute.value.query.tab).toBe('settings')
  expect(stages.projectMembers).toHaveBeenCalledWith('project')
  router.back()
  await flushPromises()
  expect(tab(view, 'Equipo').attributes('aria-pressed')).toBe('true')
  view.unmount()
})

it('falls back to the board when a collaborator opens an admin settings link', async () => {
  auth.isAdmin = false
  const { view } = await render('/projects/project?tab=settings')
  expect(tab(view, 'Tablero').attributes('aria-pressed')).toBe('true')
  expect(tab(view, 'Configurar etapas')).toBeUndefined()
  expect(view.get('.local-tabs a[href="/projects/project/correos"]').text()).toBe('Registro de correos')
  expect(stages.projectMembers).not.toHaveBeenCalled()
  view.unmount()
})

it('opens the summary for a collaborator and links to the existing project views', async () => {
  auth.isAdmin = false
  projects.get.mockResolvedValue({
    id: 'project', name: 'Demo', status: 'Active', members: [{ fullName: 'Ana Torres', role: 'Owner' }]
  })
  const { view, router } = await render('/projects/project?tab=summary')
  const overview = view.get('[aria-labelledby="project-overview-title"]')
  expect(overview.text()).toContain('Ana Torres')
  expect(overview.findAll('a').map(link => link.attributes('href'))).toEqual([
    '/projects/project', '/projects/project?tab=members', '/projects/project/correos',
    '/projects/project/observaciones', '/projects/project?tab=activity'
  ])
  expect(projects.tasks).not.toHaveBeenCalled()

  await overview.get('a[href="/projects/project"]').trigger('click')
  await flushPromises()
  expect(router.currentRoute.value.fullPath).toBe('/projects/project')
  expect(tab(view, 'Tablero').attributes('aria-pressed')).toBe('true')
  expect(view.text()).toContain('Etapa A')
  expect(users.list).not.toHaveBeenCalled()
  view.unmount()
})

it('offers direct mail registration from the overview when the project grants it', async () => {
  correspondence.context.mockResolvedValue({ canRegister: true })
  const { view } = await render('/projects/project?tab=summary')
  expect(view.get('a[href="/projects/project/correos/nuevo"]').text()).toBe('Registrar correo recibido')
  view.unmount()
})
