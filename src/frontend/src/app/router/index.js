import { createRouter, createWebHistory } from 'vue-router'
import { useAuthStore } from '../stores/auth.store'
import AppLayout from '../layouts/AppLayout.vue'
import LoginView from '../../modules/auth/LoginView.vue'
import ProjectsView from '../../modules/projects/ProjectsView.vue'
import ProjectBoardView from '../../modules/projects/ProjectBoardView.vue'
import TaskDetailView from '../../modules/tasks/TaskDetailView.vue'
import MyWorkView from '../../modules/work/MyWorkView.vue'
import NotificationsView from '../../modules/notifications/NotificationsView.vue'
import DashboardView from '../../modules/dashboard/DashboardView.vue'
import BasicStateView from '../../shared/components/BasicStateView.vue'
import NotFoundView from '../../shared/components/NotFoundView.vue'
import UsersView from '../../modules/users/UsersView.vue'
import AccountView from '../../modules/auth/AccountView.vue'
import CorrespondenceView from '../../modules/correspondence/CorrespondenceView.vue'

export const routes = [
  { path: '/login', component: LoginView, meta: { guest: true, title: 'Iniciar sesión' } },
  {
    path: '/',
    component: AppLayout,
    meta: { requiresAuth: true },
    children: [
      { path: 'users', component: UsersView, meta: { requiresAuth: true, roles: ['Admin'], title: 'Usuarios' } },
      { path: 'account', component: AccountView, meta: { requiresAuth: true, title: 'Mi cuenta' } },
      { path: 'dashboard', component: DashboardView, meta: { requiresAuth: true, roles: ['Admin'], title: 'Resumen' } },
      { path: 'projects', component: ProjectsView, meta: { requiresAuth: true, title: 'Proyectos' } },
      { path: 'projects/:projectId', component: ProjectBoardView, props: true, meta: { requiresAuth: true, title: 'Proyecto' } },
      { path: 'projects/:projectId/correos', component: CorrespondenceView, props: true, meta: { title: 'Registro de correos' } },
      { path: 'projects/:projectId/correos/nuevo', component: CorrespondenceView,
        props: route => ({ projectId: route.params.projectId, view: 'register' }), meta: { title: 'Registrar correo recibido' } },
      { path: 'projects/:projectId/correos/:mailId', component: CorrespondenceView,
        props: route => ({ ...route.params, view: 'detail' }), meta: { title: 'Detalle del correo' } },
      { path: 'projects/:projectId/observaciones', component: CorrespondenceView,
        props: route => ({ projectId: route.params.projectId, view: 'observations' }), meta: { title: 'Observaciones' } },
      { path: 'tasks/:taskId', component: TaskDetailView, props: true, meta: { requiresAuth: true, title: 'Detalle de la tarea' } },
      { path: 'my-work', component: MyWorkView, meta: { requiresAuth: true, title: 'Mi trabajo' } },
      { path: 'notifications', component: NotificationsView, meta: { requiresAuth: true, title: 'Notificaciones' } },
      { path: '403', component: BasicStateView, props: { kind: 'forbidden' }, meta: { title: 'Acceso restringido' } }
    ]
  },
  { path: '/:pathMatch(.*)*', name: 'not-found', component: NotFoundView, meta: { title: 'Página no encontrada' } }
]
export const resolveNavigation = (to, auth) => {
  if (to.meta.requiresAuth && !auth.isAuthenticated) return { path: '/login', query: { redirect: to.fullPath } }
  if (auth.isAuthenticated && auth.user?.mustChangePassword && to.path !== '/account') return '/account'
  if (to.path === '/' && auth.isAuthenticated) return auth.isAdmin ? '/dashboard' : '/my-work'
  if (to.meta.roles && !to.meta.roles.includes(auth.user?.role)) return '/403'
  if (to.meta.guest && auth.isAuthenticated) return auth.isAdmin ? '/dashboard' : '/my-work'
}
export const restoreSessionOrRedirect = async (to, auth) => {
  if (!auth.sessionChecked) {
    try {
      await auth.restoreSession()
    } catch {
      if (to.path === '/login' || to.name === 'not-found') return
      return { path: '/login', query: { redirect: to.fullPath, error: 'unavailable' } }
    }
  }

  return resolveNavigation(to, auth)
}
const router = createRouter({ history: createWebHistory(), routes })
router.beforeEach(to => restoreSessionOrRedirect(to, useAuthStore()))
export default router
