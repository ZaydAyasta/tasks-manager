import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
import { createPinia, setActivePinia } from 'pinia'
import { createMemoryHistory, createRouter } from 'vue-router'
vi.mock('../../app/services/api', () => ({ api: vi.fn(), configureApi: vi.fn() }))
vi.mock('./projects.service', () => ({ projectsService: { list: vi.fn(), userProjects: vi.fn(), create: vi.fn() } }))
import { projectsService } from './projects.service'; import { useAuthStore } from '../../app/stores/auth.store'; import ProjectsView from './ProjectsView.vue'; import ProjectMembersPanel from './ProjectMembersPanel.vue'; import MemberSelector from './MemberSelector.vue'; import { projectPayload, runAdminMutation } from '../../app/services/admin-ui'
import StageBoard from './StageBoard.vue'
import ProjectForm from './ProjectForm.vue'
const stubs = { RouterLink: { template: '<a><slot /></a>' }, BaseModal: { template: '<div><slot /></div>' } }
describe('admin project management', () => {
  beforeEach(() => { setActivePinia(createPinia()); vi.clearAllMocks(); projectsService.list.mockResolvedValue([]) })
  it('shows the create-project CTA to an Admin', async () => { const auth = useAuthStore(); auth.user = { role: 'Admin' }; auth.accessToken = 'token'; const wrapper = mount(ProjectsView, { global: { stubs } }); await Promise.resolve(); expect(wrapper.text()).toContain('+ Nuevo proyecto') })
  it('opens the project summary from the list and after project creation', async () => {
    const auth = useAuthStore()
    auth.user = { role: 'Admin' }
    auth.accessToken = 'token'
    projectsService.list.mockResolvedValue([{ id: 'existing', name: 'Existente', status: 'Active', memberCount: 1 }])
    projectsService.create.mockResolvedValue({ id: 'created' })
    const router = createRouter({
      history: createMemoryHistory(),
      routes: [
        { path: '/projects', component: ProjectsView },
        { path: '/projects/:projectId', component: { template: '<div />' } }
      ]
    })
    await router.push('/projects')
    const view = mount(ProjectsView, { global: { plugins: [router], stubs: { BaseModal: stubs.BaseModal } } })
    await flushPromises()
    const card = view.get('a.project-card')
    await card.trigger('click')
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe('/projects/existing?tab=summary')

    await router.push('/projects')
    view.getComponent(ProjectForm).vm.$emit('submit', { name: 'Nuevo proyecto' })
    await flushPromises()
    expect(router.currentRoute.value.fullPath).toBe('/projects/created?tab=summary')
    view.unmount()
  })
  it('shows the project lead and members to both roles and reserves management actions for Admin', async () => {
    const lead = { userId: '1', fullName: 'Ana Torres', email: 'ana@nakama.test', role: 'Owner', areas: ['TI', 'Recursos Humanos'] }
    const member = { userId: '2', fullName: 'Diego Ramos', email: 'diego@nakama.test', role: 'Member' }
    const view = mount(ProjectMembersPanel, {
      props: { members: [member, lead], canManage: false },
      global: { stubs: { RouterLink: { template: '<a><slot /></a>' } } }
    })

    expect(view.get('[aria-labelledby="project-lead-title"]').text()).toContain('Ana Torres')
    expect(view.get('[aria-labelledby="project-members-title"]').text()).toContain('Diego Ramos')
    expect(view.get('[aria-labelledby="project-lead-title"] .team-areas').text()).toContain('Recursos Humanos')
    expect(view.get('[aria-labelledby="project-members-title"] .team-areas').text()).toContain('Sin asignar')
    expect(view.find('.team-areas-link').exists()).toBe(false)
    expect(view.findComponent(MemberSelector).exists()).toBe(false)
    expect(view.find('button').exists()).toBe(false)

    await view.setProps({ canManage: true })
    expect(view.get('.team-areas-link').text()).toBe('Gestionar áreas en Usuarios')
    expect(view.findComponent(MemberSelector).exists()).toBe(true)
    expect(view.find('[aria-label="Quitar a Ana Torres del proyecto"]').exists()).toBe(false)
    await view.get('[aria-label="Quitar a Diego Ramos del proyecto"]').trigger('click')
    expect(view.emitted('remove')).toEqual([[member]])
    view.unmount()
  })
  it('filters users that are already project members', () => { const wrapper = mount(MemberSelector, { props: { users: [{ id: 'a', fullName: 'Ana', email: 'a@test', isActive: true }, { id: 'b', fullName: 'Bruno', email: 'b@test', isActive: true }], members: [{ userId: 'a' }] } }); expect(wrapper.text()).not.toContain('Ana'); expect(wrapper.text()).toContain('Bruno') })
  it('passes the normalized create-project payload to the service', async () => { const payload = projectPayload({ name: ' Plataforma ', description: ' Trabajo ', startDate: '2026-01-01', endDate: '' }); await projectsService.create(payload); expect(projectsService.create).toHaveBeenCalledWith({ name: 'Plataforma', description: 'Trabajo', startDate: '2026-01-01', endDate: null }) })
  it('reports and refreshes after a version conflict', async () => { const refresh = vi.fn(); const setError = vi.fn(); await runAdminMutation(() => Promise.reject({ status: 409, problem: { type: 'https://nakama/errors/project-version-conflict' } }), refresh, setError); expect(setError).toHaveBeenCalledWith('El proyecto cambió mientras lo editabas. Recargamos la información.'); expect(refresh).toHaveBeenCalledTimes(1) })

  it('keeps the stage order controls available within bounds for administrators', async () => {
    const stages = [{ id: 'a', name: 'Diseño', position: 1 }, { id: 'b', name: 'Entrega', position: 2 }]
    const board = mount(StageBoard, { props: { stages, tasks: [], canManage: true, editable: true } })

    const left = board.get('[aria-label="Mover Diseño a la izquierda"]')
    expect(left.attributes('aria-disabled')).toBe('true')
    await left.trigger('click')
    expect(board.emitted('reorder')).toBeUndefined()

    await board.get('[aria-label="Mover Diseño a la derecha"]').trigger('click')
    expect(board.emitted('reorder')).toEqual([['a', 1]])
    await board.setProps({ canManage: false })
    expect(board.find('.stage-drag-handle').exists()).toBe(false)
    expect(board.find('.stage-move').exists()).toBe(false)
  })
})
