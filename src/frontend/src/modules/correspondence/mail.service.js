import { api, apiBlob, apiForm } from '../../app/services/api'

const endpoint = projectId => `/api/projects/${projectId}/correspondence`
const item = (projectId, mailId) => `${endpoint(projectId)}/${mailId}`
const send = (path, body, method = 'POST') => api(path, { method, body })

export const mailService = {
  context: project => api(`${endpoint(project)}/context`),
  list: (project, position) => api(`${endpoint(project)}${position ? `?${new URLSearchParams(position)}` : ''}`),
  detail: (project, mail) => api(item(project, mail)),
  observations: project => api(`${endpoint(project)}/observations`),
  register: (project, body) => send(endpoint(project), body),
  permission: (project, user, body) => send(`${endpoint(project)}/permissions/${user}`, body, 'PUT'),
  validationRule: (project, kind, body) => send(`${endpoint(project)}/validation/${kind}`, body, 'PUT'),
  review(project, mail, observation, body) {
    const target = observation ? `${item(project, mail)}/observations/${observation}` : item(project, mail)
    return send(`${target}/validation`, body)
  },
  postpone: (project, mail, until) => send(`${item(project, mail)}/reminders/postpone`, { until }),
  reassign: (project, mail, body) => send(`${item(project, mail)}/responsible`, body, 'PUT'),
  deadline: (project, mail, body) => send(`${item(project, mail)}/deadline`, body, 'PUT'),
  dispatch: (project, mail, body) => send(`${item(project, mail)}/dispatches`, body),
  observe: (project, mail, body) => send(`${item(project, mail)}/observations`, body),
  resolve: (project, mail, observation) => api(`${item(project, mail)}/observations/${observation}/resolve`, { method: 'POST' }),
  upload(project, mail, file, uploadId) {
    const body = new FormData()
    body.set('file', file)
    body.set('uploadId', uploadId)
    return apiForm(`${item(project, mail)}/attachments`, body)
  },
  download: (project, mail, file) => apiBlob(`${item(project, mail)}/attachments/${file}/download`)
}
