<script setup lang="ts">
import { ref } from 'vue'
import { useRouter } from 'vue-router'
import { useAuthStore } from '@/stores/auth'
import { snackbar } from '@/services/api'

const router = useRouter()
const authStore = useAuthStore()
const drawer = ref(true)

const menuItems = [
  { title: 'داشبورد', icon: 'mdi-view-dashboard', to: '/dashboard', roles: [] },
  { title: 'محصولات', icon: 'mdi-package-variant-closed', to: '/products', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'دسته‌بندی‌ها', icon: 'mdi-shape', to: '/categories', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'برندها', icon: 'mdi-tag-multiple', to: '/brands', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'ویژگی‌های کالا', icon: 'mdi-format-list-bulleted-type', to: '/attributes', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'انبار و موجودی', icon: 'mdi-warehouse', to: '/inventory', roles: ['InventoryManager', 'StoreAdmin'] },
  { title: 'سفارش‌ها', icon: 'mdi-cart', to: '/orders', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'تراکنش‌های مالی', icon: 'mdi-credit-card-outline', to: '/payments', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'مشتریان', icon: 'mdi-account-group', to: '/customers', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'تخفیف‌ها و کوپن‌ها', icon: 'mdi-ticket-percent', to: '/promotions', roles: ['StoreAdmin'] },
  { title: 'روش‌ها و مناطق ارسال', icon: 'mdi-truck-delivery', to: '/shipping', roles: ['StoreAdmin'] },
  { title: 'نظرات کاربران', icon: 'mdi-comment-text-multiple-outline', to: '/reviews', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'قالب‌ها و اطلاع‌رسانی', icon: 'mdi-bell-ring-outline', to: '/notifications', roles: ['StoreAdmin'] },
  { title: 'صفحات CMS', icon: 'mdi-file-document-edit-outline', to: '/cms', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'تنظیمات سئو', icon: 'mdi-google', to: '/seo', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'کاربران و نقش‌ها', icon: 'mdi-shield-account', to: '/users', roles: ['SuperAdmin'] },
  { title: 'گزارش‌های فروش', icon: 'mdi-chart-bar', to: '/reports', roles: ['StoreAdmin'] },
  { title: 'تنظیمات فروشگاه', icon: 'mdi-cog', to: '/settings', roles: ['StoreAdmin'] },
  { title: 'مدیریت داده دمو و راه‌اندازی', icon: 'mdi-database-cog', to: '/demo-data', roles: ['StoreAdmin'] },
  { title: 'لاگ‌های امنیتی (Audit)', icon: 'mdi-history', to: '/audit-logs', roles: ['SuperAdmin'] }
]

const canView = (itemRoles: string[]) => {
  if (authStore.isSuperAdmin) return true
  if (itemRoles.length === 0) return true
  return itemRoles.some((r) => authStore.hasRole(r))
}

const handleLogout = async () => {
  await authStore.logout()
}
</script>

<template>
  <v-layout class="rounded rounded-md">
    <!-- Navigation Drawer -->
    <v-navigation-drawer v-model="drawer" width="280" elevation="2">
      <div class="pa-4 bg-primary text-white d-flex align-center gap-3">
        <v-avatar color="white" size="42">
          <v-icon color="primary" icon="mdi-storefront"></v-icon>
        </v-avatar>
        <div>
          <div class="text-subtitle-1 font-weight-bold">پنل مدیریت فروشگاه</div>
          <div class="text-caption text-blue-lighten-4">سیستم تک‌فروشنده</div>
        </div>
      </div>

      <v-divider></v-divider>

      <v-list density="compact" nav class="pa-2">
        <template v-for="item in menuItems" :key="item.to">
          <v-list-item
            v-if="canView(item.roles)"
            :to="item.to"
            :prepend-icon="item.icon"
            :title="item.title"
            rounded="xl"
            color="primary"
            class="mb-1"
          ></v-list-item>
        </template>
      </v-list>
    </v-navigation-drawer>

    <!-- App Bar -->
    <v-app-bar elevation="1" color="surface">
      <v-app-bar-nav-icon @click="drawer = !drawer"></v-app-bar-nav-icon>

      <v-app-bar-title class="text-subtitle-1 font-weight-bold">
        {{ $route.meta.title || 'پنل مدیریت' }}
      </v-app-bar-title>

      <v-spacer></v-spacer>

      <!-- User Info & Logout -->
      <div class="d-flex align-center me-4">
        <v-chip size="small" color="primary" class="font-weight-bold me-3">
          {{ authStore.user?.roles[0] || 'مدیر' }}
        </v-chip>

        <span class="text-body-2 font-weight-medium me-3 hidden-sm-and-down">
          {{ authStore.user?.firstName }} {{ authStore.user?.lastName }}
        </span>

        <v-btn icon color="error" variant="text" @click="handleLogout" title="خروج از پنل">
          <v-icon icon="mdi-logout"></v-icon>
        </v-btn>
      </div>
    </v-app-bar>

    <!-- Main Content Area -->
    <v-main class="bg-slate-50 min-h-screen">
      <v-container fluid class="pa-6">
        <router-view></router-view>
      </v-container>
    </v-main>

    <!-- Global Notification Snackbar -->
    <v-snackbar
      v-model="snackbar.show"
      :color="snackbar.color"
      :timeout="snackbar.timeout"
      location="top center"
      elevation="4"
    >
      {{ snackbar.text }}
      <template #actions>
        <v-btn variant="text" @click="snackbar.show = false">بستن</v-btn>
      </template>
    </v-snackbar>
  </v-layout>
</template>
