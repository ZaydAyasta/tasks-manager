import { flushPromises, mount } from '@vue/test-utils'
import { expect, it, vi } from 'vitest'
import ProjectActivity from './ProjectActivity.vue'
import { projectsService } from './projects.service'

vi.mock('./projects.service', () => ({ projectsService: { activity: vi.fn() } }))

it('keeps visible project changes when a page fails and retries without duplicates', async () => {
  const created = { id: '1', actor: { fullName: 'Ana' }, activityType: 'ProjectCreated', occurredAt: '2026-11-25T14:00:00Z' }
  const completed = { ...created, id: '2', activityType: 'TaskCompleted', taskId: 'task-2' }
  projectsService.activity.mockResolvedValueOnce({ items: [created], nextCursor: 'older' })
    .mockRejectedValueOnce(new Error('Conexión interrumpida'))
    .mockResolvedValueOnce({ items: [created, completed], nextCursor: null })

  const view = mount(ProjectActivity, { props: { projectId: 'project-1' }, global: { stubs: { RouterLink: true } } })
  await flushPromises()
  await view.get('button').trigger('click')
  await flushPromises()
  expect(view.get('[role="alert"]').text()).toBe('Conexión interrumpida')
  expect(view.findAll('li')).toHaveLength(1)

  await view.get('button').trigger('click')
  await flushPromises()
  expect(projectsService.activity).toHaveBeenLastCalledWith('project-1', 'older')
  expect(view.findAll('li')).toHaveLength(2)
  expect(view.get('router-link-stub').attributes('to')).toBe('/tasks/task-2')
  expect(view.find('button').exists()).toBe(false)
})

it('shows the moved stage, former occupant and every displaced stage in plain language', async () => {
  projectsService.activity.mockResolvedValueOnce({ items: [{
    id: 'reorder', actor: { fullName: 'Ana Torres' }, activityType: 'StageReordered', occurredAt: '2026-12-06T15:08:00Z',
    metadata: { movedStageId: 'review', changes: [
      { stageId: 'review', stageName: 'Revisión', previousPosition: 3, newPosition: 1, previousOccupantName: 'Diseño' },
      { stageId: 'design', stageName: 'Diseño', previousPosition: 1, newPosition: 2, previousOccupantName: 'Desarrollo' },
      { stageId: 'development', stageName: 'Desarrollo', previousPosition: 2, newPosition: 3, previousOccupantName: 'Revisión' }
    ] }
  }], nextCursor: null })

  const view = mount(ProjectActivity, { props: { projectId: 'project-1' } })
  await flushPromises()
  const text = view.text().replace(/\s+/g, ' ')
  expect(text).toContain('Ana Torres movió «Revisión» de la posición 3 a la 1, antes ocupada por «Diseño».')
  expect(text).toContain('«Diseño» pasó de la posición 1 a la 2.')
  expect(text).toContain('«Desarrollo» pasó de la posición 2 a la 3.')
})

it('renders complete changes without a moved stage identifier and explains older entries without details', async () => {
  const event = { actor: { fullName: 'Ana Torres' }, activityType: 'StageReordered', occurredAt: '2026-12-06T15:08:00Z' }
  projectsService.activity.mockResolvedValueOnce({ items: [
    { ...event, id: 'direct-reorder', metadata: { movedStageId: null, changes: [
      { stageId: 'design', stageName: 'Diseño', previousPosition: 1, newPosition: 2 },
      { stageId: 'review', stageName: 'Revisión', previousPosition: 2, newPosition: 1 }
    ] } },
    { ...event, id: 'legacy-reorder', metadata: null }
  ], nextCursor: null })
  const view = mount(ProjectActivity, { props: { projectId: 'project-1' } })
  await flushPromises()
  expect(view.findAll('li')[0].text()).toContain('«Diseño» pasó de la posición 1 a la 2.')
  expect(view.findAll('li')[0].text()).toContain('«Revisión» pasó de la posición 2 a la 1.')
  expect(view.findAll('li')[1].text()).toContain('El registro original no contiene el detalle de las posiciones.')
})
