import { beforeEach, expect, it, vi } from 'vitest'
import { flushPromises, mount } from '@vue/test-utils'
const { auth, tasks, comments, attachments, projects, route } = vi.hoisted(() => ({
  auth: { isAdmin: false, user: { id: 'member' } },
  tasks: Object.fromEntries(['get', 'subtasks', 'blockers', 'dependencies', 'dependents', 'activity', 'changes', 'workflow', 'requestChanges', 'addDependency', 'removeDependency', 'createSubtask', 'subtaskAction'].map(key => [key, vi.fn()])),
  route: { query: {} },
  comments: { list: vi.fn(), create: vi.fn() }, attachments: { list: vi.fn() },
  projects: { get: vi.fn(), members: vi.fn(), stages: vi.fn(), tasks: vi.fn() }
}))
vi.mock('../../app/stores/auth.store', () => ({ useAuthStore: () => auth }))
vi.mock('vue-router', () => ({ useRoute: () => route }))
vi.mock('./tasks.service', async importOriginal => ({ ...await importOriginal(), tasksService: tasks }))
vi.mock('./comments.service', () => ({ commentsService: comments }))
vi.mock('./attachments.service', () => ({ attachmentsService: attachments }))
vi.mock('../projects/projects.service', () => ({ projectsService: projects }))
import TaskDetailView from './TaskDetailView.vue'
const render = () => mount(TaskDetailView, {
  props: { taskId: 'task' },
  global: { stubs: {
    RouterLink: { template: '<a><slot /></a>' },
    BaseModal: { props: ['modelValue'], template: '<div v-if="modelValue"><slot /></div>' }
  } }
})
const button = (view, label) => view.findAll('button').find(item => item.text() === label)
beforeEach(() => {
  vi.clearAllMocks(); auth.isAdmin = false
  route.query = {}
  tasks.get.mockResolvedValue({ id: 'task', projectId: 'project', title: 'Review evidence', status: 'Pending', priority: 'Medium', version: 7, assignees: [], subtaskProgress: { completed: 0, total: 0 } })
  for (const key of ['subtasks', 'blockers', 'dependencies', 'dependents']) tasks[key].mockResolvedValue([])
  tasks.activity.mockResolvedValue({ items: [], nextCursor: null })
  tasks.changes.mockResolvedValue({ items: [], nextCursor: null })
  comments.list.mockResolvedValue({ items: [], nextCursor: null }); attachments.list.mockResolvedValue([])
  projects.get.mockResolvedValue({ status: 'Active' }); projects.members.mockResolvedValue([]); projects.stages.mockResolvedValue([])
  projects.tasks.mockResolvedValue([{ id: 'prerequisite', title: 'Prepare files' }])
  vi.spyOn(window, 'confirm').mockReturnValue(true)
})

const edit = {
  id: '11111111-1111-1111-1111-111111111111', activityType: 'TaskCompletionRequirementsUpdated',
  actor: { fullName: 'Ana Torres' }, occurredAt: '2026-10-22T12:00:00Z',
  metadata: { before: { requirement: 'Review', instructions: 'Adjunta el informe' }, after: { requirement: 'Review', instructions: 'Adjunta el informe firmado' } }
}

it('keeps subtasks compact and opens their help by pointer, focus or activation', async () => {
  auth.isAdmin = true
  const view = render(); await flushPromises()
  const section = view.get('.task-subtasks')
  const trigger = section.get('button[aria-label="¿Para qué sirven las subtareas?"]')
  const hint = section.get('[role="tooltip"]')
  expect(trigger.attributes('aria-describedby')).toBe(hint.attributes('id'))
  expect(hint.get('.info-tip-example').text()).toContain('Preparar informe')
  expect(hint.get('.info-tip-note').text()).toContain('Marcar un paso no cierra la tarea.')
  expect(hint.get('.info-tip-note-icon').attributes('aria-hidden')).toBe('true')
  expect(trigger.attributes('aria-expanded')).toBe('false')
  await section.get('.info-tip').trigger('pointerenter', { pointerType: 'mouse' })
  expect(trigger.attributes('aria-expanded')).toBe('true')
  document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }))
  await flushPromises()
  expect(trigger.attributes('aria-expanded')).toBe('false')
  await section.get('.info-tip').trigger('pointerleave')
  await trigger.trigger('focus')
  expect(trigger.attributes('aria-expanded')).toBe('true')
  await trigger.trigger('blur')
  expect(trigger.attributes('aria-expanded')).toBe('false')
  await trigger.trigger('click')
  expect(trigger.attributes('aria-expanded')).toBe('true')
  await trigger.trigger('click')
  expect(trigger.attributes('aria-expanded')).toBe('false')

  expect(section.find('[aria-label="Nueva subtarea"]').exists()).toBe(false)
  await button(view, '+ Añadir subtarea').trigger('click')
  await section.get('[aria-label="Nueva subtarea"]').setValue('Preparar informe')
  await section.get('form').trigger('submit'); await flushPromises()
  expect(tasks.createSubtask).toHaveBeenCalledWith('task', 'Preparar informe', 7)
  expect(section.text()).toContain('Subtarea añadida: Preparar informe.')
  expect(section.find('[aria-label="Nueva subtarea"]').exists()).toBe(false)
  view.unmount()
})

it('ignores rapid repeated completion and uses a separate action to reopen', async () => {
  auth.isAdmin = true
  const step = { id: 'step', title: 'Comprobar firmas', isCompleted: false }
  tasks.subtasks.mockResolvedValue([step])
  let finish
  tasks.subtaskAction.mockReturnValueOnce(new Promise(resolve => { finish = resolve }))
  const view = render(); await flushPromises()
  const checkbox = view.get('input[aria-label="Completar subtarea Comprobar firmas"]')
  await Promise.all([checkbox.trigger('click'), checkbox.trigger('click'), checkbox.trigger('click')])
  expect(tasks.subtaskAction).toHaveBeenCalledTimes(1)
  expect(tasks.subtaskAction).toHaveBeenLastCalledWith('task', 'step', 'complete', 7)
  tasks.subtasks.mockResolvedValue([{ ...step, isCompleted: true }])
  finish(); await flushPromises()
  expect(view.find('input[aria-label="Completar subtarea Comprobar firmas"]').exists()).toBe(false)
  await view.get('button[aria-label="Reabrir subtarea Comprobar firmas"]').trigger('click')
  expect(tasks.subtaskAction).toHaveBeenLastCalledWith('task', 'step', 'reopen', 7)
})

it('keeps old requirements edits in Changes and groups repeated checklist events without discarding them', async () => {
  const subtasks = [{ id: 'step', title: 'Comprobar firmas' }]
  tasks.subtasks.mockResolvedValue(subtasks)
  tasks.changes.mockResolvedValue({ items: [edit], nextCursor: null })
  tasks.activity.mockResolvedValue({ items: ['SubtaskCompleted', 'SubtaskReopened'].map((activityType, index) => ({
    id: `event-${index}`, activityType, actor: { id: 'member', fullName: 'Diego Ramos' },
    occurredAt: `2026-10-22T12:00:0${1 - index}Z`, metadata: { subtaskId: 'step' }
  })), nextCursor: null })
  const view = render(); await flushPromises()

  expect(view.get('.task-requirements-card').find('del').exists()).toBe(false)
  const history = view.get('.activity')
  expect(history.get('summary').text()).toBe('Ver 2 cambios')
  expect(history.get('details').attributes('open')).toBeUndefined()
  expect(history.get('details').findAll('li')).toHaveLength(2)
  await button(view, 'Cambios · 1').trigger('click')
  await view.get('aside li button').trigger('click'); await flushPromises()
  expect(view.get('.task-requirements-card del').text()).toBe('Adjunta el informe')
  await button(view, 'Volver a los requisitos actuales').trigger('click')
  expect(view.get('.task-requirements-card').find('del').exists()).toBe(false)
})

it('opens and closes the change panel and brings the requirement edit into focus', async () => {
  tasks.changes.mockResolvedValue({ items: [edit], nextCursor: null })
  const scrollIntoView = vi.fn()
  const view = render(); await flushPromises()
  expect(view.find('aside').exists()).toBe(false)
  await button(view, 'Cambios · 1').trigger('click')
  const card = view.get('.task-requirements-card')
  card.element.scrollIntoView = scrollIntoView
  await view.get('aside li button').trigger('click'); await flushPromises()
  expect(scrollIntoView).toHaveBeenCalledOnce()
  expect(card.get('del').text()).toBe('Adjunta el informe')
  expect(card.get('ins').text()).toBe('Adjunta el informe firmado')
  await button(view, 'Cerrar panel').trigger('click')
  expect(view.find('aside').exists()).toBe(false)
})

it('loads the exact linked correction when it is outside the first change page', async () => {
  const notice = { ...edit, id: '22222222-2222-2222-2222-222222222222', activityType: 'TaskChangesRequested', metadata: { correction: 'Reemplaza el archivo' } }
  route.query.change = notice.id
  tasks.changes.mockResolvedValueOnce({ items: [edit], nextCursor: 'next' })
    .mockResolvedValueOnce({ items: [notice], nextCursor: null })
  const view = render(); await flushPromises()
  expect(tasks.changes).toHaveBeenCalledWith('task', { changeId: notice.id })
  expect(view.get('aside').text()).toContain('Cambios de la tarea')
  expect(view.get('.task-requirements-card').text()).toContain('Reemplaza el archivo')
})

it('shows requested corrections above the task details and brings the current correction into focus', async () => {
  tasks.get.mockResolvedValue({ ...(await tasks.get()), status: 'InProgress' })
  tasks.changes.mockResolvedValue({
    items: [{ ...edit, activityType: 'TaskChangesRequested', metadata: { correction: 'Incluye la firma' } }], nextCursor: null
  })
  const view = render(); await flushPromises()
  const callout = view.get('.task-correction-callout')
  expect(callout.text()).toContain('Cambios solicitados')
  expect(callout.text()).toContain('Incluye la firma')
  expect(button(view, 'Cambios · 1').classes()).toContain('task-changes-available')
  const card = view.get('.task-requirements-card')
  card.element.scrollIntoView = vi.fn()
  await callout.get('button').trigger('click')
  expect(card.element.scrollIntoView).toHaveBeenCalledOnce()
})

it('asks administrators for a correction before sending it', async () => {
  auth.isAdmin = true
  const task = await tasks.get()
  tasks.get.mockResolvedValue({ ...task, status: 'InReview' })
  tasks.requestChanges.mockResolvedValue(null)
  const view = render(); await flushPromises()
  await button(view, 'Solicitar cambios').trigger('click')
  expect(tasks.requestChanges).not.toHaveBeenCalled()
  await view.get('form.admin-form textarea[maxlength="1000"]').setValue('  Incluye la firma  ')
  await button(view, 'Enviar solicitud').trigger('submit'); await flushPromises()
  expect(tasks.requestChanges).toHaveBeenCalledWith('task', 7, 'Incluye la firma')
})
it('unassigned collaborator can comment but has no workflow, checklist, blocker or dependency mutations', async () => {
  const view = render(); await flushPromises()
  expect(button(view, 'Iniciar')).toBeUndefined()
  expect(button(view, 'Reportar bloqueo')).toBeUndefined()
  expect(button(view, 'Agregar dependencia')).toBeUndefined()
  expect(view.find('input[aria-label="Nueva subtarea"]').exists()).toBe(false)
  expect(button(view, 'Comentar')).toBeDefined()
})
it('administrator can create dependency with current version and cancel task', async () => {
  auth.isAdmin = true
  const view = render(); await flushPromises()
  const dependencies = view.findAll('.detail-section').find(section => section.get('h2').text() === 'Dependencias')
  await dependencies.get('select').setValue('prerequisite')
  await button(view, 'Agregar dependencia').trigger('submit'); await flushPromises()
  expect(tasks.addDependency).toHaveBeenCalledWith('task', 'prerequisite', 7)
  await button(view, 'Cancelar tarea').trigger('click'); await flushPromises()
  expect(tasks.workflow).toHaveBeenCalledWith('task', 'cancel', 7)
})
it('comment mutation never displays upload progress', async () => {
  let finish
  comments.create.mockReturnValue(new Promise(resolve => { finish = resolve }))
  const view = render(); await flushPromises()
  await view.get('textarea[aria-label="Nuevo comentario"]').setValue('Review update')
  await view.get('.comment-form').trigger('submit')
  expect(view.text()).toContain('Guardando cambios...')
  expect(view.get('.attachments .button').text()).toBe('Subir archivo')
  finish(); await flushPromises()
})
it('loads subsequent comments and activity pages with their respective cursors', async () => {
  tasks.activity.mockResolvedValueOnce({ items: [{ id: 'a1', actor: { fullName: 'Ana' }, activityType: 'TaskCreated', occurredAt: '2026-10-22T12:00:00Z' }], nextCursor: 'activity-next' })
    .mockResolvedValueOnce({ items: [{ id: 'a2', actor: { fullName: 'Ana' }, activityType: 'TaskUpdated', occurredAt: '2026-10-22T11:00:00Z' }], nextCursor: null })
  comments.list.mockResolvedValueOnce({ items: [], nextCursor: 'comments-next' }).mockResolvedValueOnce({ items: [{ id: 'c2', author: { id: 'other', fullName: 'Luis' }, content: 'Second page', createdAt: '2026-10-22T12:00:00Z' }], nextCursor: null })
  const view = render(); await flushPromises()
  await button(view, 'Cargar más actividad').trigger('click'); await flushPromises()
  await button(view, 'Cargar más comentarios').trigger('click'); await flushPromises()
  expect(tasks.activity).toHaveBeenLastCalledWith('task', 'activity-next')
  expect(comments.list).toHaveBeenLastCalledWith('task', 'comments-next')
  expect(view.text()).toContain('editó la tarea'); expect(view.text()).toContain('Second page')
})

it('closed project remains readable and hides comment and attachment mutations', async () => {
  auth.isAdmin = true
  projects.get.mockResolvedValue({ status: 'Completed' })
  const view = render(); await flushPromises()
  expect(view.text()).toContain('Review evidence')
  expect(button(view, 'Comentar')).toBeUndefined()
  expect(button(view, 'Subir archivo')).toBeUndefined()
  expect(button(view, 'Iniciar')).toBeUndefined()
})

it('explains missing evidence and enables review when the assigned collaborator has uploaded evidence', async () => {
  const task = await tasks.get()
  tasks.get.mockResolvedValue({ ...task, status: 'InProgress', completionRequirement: 'ReviewAndEvidence', completionInstructions: 'Adjunta el informe', assignees: [{ id: 'member' }] })
  const withoutEvidence = render(); await flushPromises()
  expect(withoutEvidence.text()).toContain('Falta adjuntar al menos un archivo de evidencia.')
  expect(withoutEvidence.text()).toContain('Adjunta el informe')
  expect(button(withoutEvidence, 'Enviar a revisión').attributes('disabled')).toBeDefined()
  withoutEvidence.unmount()

  attachments.list.mockResolvedValue([{ id: 'file', fileName: 'informe.txt', sizeBytes: 100, uploadedBy: { id: 'member', fullName: 'Diego' } }])
  const withEvidence = render(); await flushPromises()
  await button(withEvidence, 'Enviar a revisión').trigger('click')
  expect(tasks.workflow).toHaveBeenCalledWith('task', 'submit-review', 7)
})

it('shows direct completion for administration when review is optional', async () => {
  auth.isAdmin = true
  const task = await tasks.get()
  tasks.get.mockResolvedValue({ ...task, status: 'InProgress', completionRequirement: 'None' })
  const view = render(); await flushPromises()
  expect(button(view, 'Enviar a revisión')).toBeUndefined()
  await button(view, 'Completar').trigger('click')
  expect(tasks.workflow).toHaveBeenCalledWith('task', 'complete', 7)
})

it('hides a previously displayed task when reloading after membership is revoked', async () => {
  const view = render(); await flushPromises()
  expect(view.text()).toContain('Review evidence')
  tasks.get.mockRejectedValue({ status: 403, message: 'Forbidden' })
  comments.create.mockRejectedValue({ status: 403, message: 'Forbidden' })
  await view.get('textarea[aria-label="Nuevo comentario"]').setValue('Update')
  await view.get('.comment-form').trigger('submit'); await flushPromises()
  expect(view.text()).toContain('Ya no tienes permiso para ver esta tarea.')
  expect(view.text()).not.toContain('Review evidence')
})
