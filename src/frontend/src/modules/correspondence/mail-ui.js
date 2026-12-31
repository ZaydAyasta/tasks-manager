const businessZone = 'Etc/GMT+5'
const dateTimeStyle = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeStyle: 'short', timeZone: businessZone })
const dateStyle = new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium', timeZone: 'UTC' })

export const mailPath = (project, mail) => `/projects/${project}/correos${mail ? `/${mail}` : ''}`
export const observationsPath = project => `/projects/${project}/observaciones`
export const observationTarget = (project, mail, observation) => `${mailPath(project, mail)}#observacion-${observation}`
export const businessInputNow = () => new Date(Date.now() - 5 * 60 * 60 * 1000).toISOString().slice(0, 16)
export const businessInstant = input => input ? `${input}:00-05:00` : null
export const businessTime = input => input ? `${input}:00` : null
export const businessDateTime = instant => instant ? dateTimeStyle.format(new Date(instant)) : ''
export const deadlineText = (date, time) => date
  ? `${dateStyle.format(new Date(`${date}T12:00:00Z`))} · ${time ? time.slice(0, 5) : 'Hasta el final del día'}`
  : 'Sin plazo'

export const mailStates = {
  NotRequired: { label: 'Sin respuesta requerida', className: 'low' },
  Pending: { label: 'Pendiente de respuesta', className: 'pending' },
  Overdue: { label: 'Vencido', className: 'blocked' },
  Responded: { label: 'Respondido', className: 'completed' }
}

export const observationStates = {
  Pending: { label: 'Pendiente', className: 'pending' },
  Overdue: { label: 'Vencida', className: 'blocked' },
  Resolved: { label: 'Resuelta', className: 'completed' }
}

export const reviewStates = {
  NotRequired: { label: 'Sin validación requerida', className: 'low' },
  Pending: { label: 'Por validar', className: 'inreview' },
  ChangesRequested: { label: 'Corrección solicitada', className: 'blocked' },
  Validated: { label: 'Validado', className: 'completed' }
}

export const mailEvents = {
  Registered: 'registró el correo',
  Reassigned: 'reasignó el correo',
  DeadlineChanged: 'cambió el plazo de respuesta',
  ResponseRecorded: 'registró una respuesta',
  AcknowledgementRecorded: 'registró un acuse de recepción',
  AttachmentAdded: 'adjuntó un archivo',
  ObservationRegistered: 'registró una observación',
  ObservationResolved: 'resolvió una observación'
}
