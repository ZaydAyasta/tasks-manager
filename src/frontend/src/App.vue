<script setup>
import { watchEffect } from 'vue'
import { useRoute } from 'vue-router'
import { useAuthStore } from './app/stores/auth.store'
import { useNotificationsStore } from './modules/notifications/notifications.store'

const route = useRoute()
const auth = useAuthStore()
const notifications = useNotificationsStore()

watchEffect(() => {
  const title = route.meta.title ? `${route.meta.title} | Nakama` : 'Nakama'
  const count = route.meta.requiresAuth && auth.isAuthenticated && !auth.user?.mustChangePassword ? notifications.unreadCount : 0
  document.title = count > 0 ? `(${count}) ${title}` : title
})
</script>

<template><RouterView /></template>
