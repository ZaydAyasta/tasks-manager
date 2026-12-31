const messages = {
  TaskAssigned: '{actor} te asignó “{taskTitle}”',
  TaskUnassigned: '{actor} te quitó de “{taskTitle}”',
  TaskSubmittedForReview: '{actor} envió “{taskTitle}” a revisión',
  TaskChangesRequested: '{actor} solicitó cambios en “{taskTitle}”',
  TaskCompletionRequirementsUpdated: '{actor} editó los requisitos de cierre en “{taskTitle}”',
  TaskCompleted: '{actor} completó “{taskTitle}”',
  BlockerReported: '{actor} reportó un bloqueo en “{taskTitle}”',
  BlockerResolved: '{actor} resolvió un bloqueo en “{taskTitle}”',
  CommentAdded: '{actor} comentó en “{taskTitle}”'
}

const SYSTEM_ACTOR = 'El sistema'
const FALLBACK_TASK = 'una tarea'

export function presentNotification(notification) {
  const actor = notification.actor?.fullName || SYSTEM_ACTOR
  if (notification.type === 'MailAssigned') return `${actor} te asignó el correo “${notification.metadata?.mailSubject || 'Sin asunto'}”`
  if (notification.type === 'MailChangesRequested') return `${actor} solicitó una corrección en “${notification.metadata?.mailSubject || 'Sin asunto'}”`
  if (notification.type === 'MailReminder') {
    const subject = `“${notification.metadata?.mailSubject || 'Sin asunto'}”`
    const kind = notification.metadata?.kind
    if (notification.metadata?.postponed || kind === 'FollowUp') return `Recordatorio personal para responder el correo ${subject}.`
    if (kind === 'Advance') return `Se acerca el plazo para responder el correo ${subject}.`
    return `Venció el plazo para responder el correo ${subject}.`
  }
  const taskTitle = notification.metadata?.taskTitle || FALLBACK_TASK
  const template = messages[notification.type]

  if (!template) return `${actor} generó una actualización en tu trabajo.`

  return template
    .replace('{actor}', actor)
    .replace('{taskTitle}', taskTitle)
}

export const notificationPreferenceLabels = {
  TaskAssigned: 'Asignaciones',
  TaskUnassigned: 'Desasignaciones',
  TaskSubmittedForReview: 'Envíos a revisión',
  TaskChangesRequested: 'Cambios solicitados',
  TaskCompletionRequirementsUpdated: 'Cambios en requisitos de cierre',
  TaskCompleted: 'Tareas completadas',
  BlockerReported: 'Bloqueos reportados',
  BlockerResolved: 'Bloqueos resueltos',
  CommentAdded: 'Comentarios',
  MailAssigned: 'Asignaciones de correo',
  MailReminder: 'Avisos de respuesta de correos',
  MailChangesRequested: 'Correcciones de correspondencia'
}
