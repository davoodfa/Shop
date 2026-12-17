<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { useDisplay } from 'vuetify'
import { useAuthStore } from '@/stores/auth'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import { snackbar } from '@/services/api'

const router = useRouter()
const authStore = useAuthStore()
const storeSettingsStore = useStoreSettingsStore()
const { mdAndUp } = useDisplay()
const drawer = ref(true)
const storeBrandName = computed(() => storeSettingsStore.isLoaded ? storeSettingsStore.storeName : 'پنل مدیریت فروشگاه')

onMounted(async () => {
  drawer.value = mdAndUp.value
  await storeSettingsStore.loadStoreSettings()
})

const menuItems = [
  { title: 'داشبورد', icon: 'mdi-view-dashboard-outline', to: '/dashboard', roles: [] },
  { title: 'محصولات', icon: 'mdi-package-variant-closed', to: '/products', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'دسته‌بندی‌ها', icon: 'mdi-shape-outline', to: '/categories', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'برندها', icon: 'mdi-tag-multiple-outline', to: '/brands', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'ویژگی‌های کالا', icon: 'mdi-format-list-bulleted-type', to: '/attributes', roles: ['ProductManager', 'StoreAdmin'] },
  { title: 'انبار و موجودی', icon: 'mdi-warehouse', to: '/inventory', roles: ['InventoryManager', 'StoreAdmin'] },
  { title: 'سفارش‌ها', icon: 'mdi-cart-outline', to: '/orders', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'تراکنش‌های مالی', icon: 'mdi-credit-card-outline', to: '/payments', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'درگاه‌های پرداخت', icon: 'mdi-bank-transfer', to: '/payment-gateways', roles: ['StoreAdmin'] },
  { title: 'مشتریان', icon: 'mdi-account-group-outline', to: '/customers', roles: ['OrderManager', 'StoreAdmin'] },
  { title: 'تخفیف‌ها و کوپن‌ها', icon: 'mdi-ticket-percent-outline', to: '/promotions', roles: ['StoreAdmin'] },
  { title: 'روش‌ها و مناطق ارسال', icon: 'mdi-truck-delivery-outline', to: '/shipping', roles: ['StoreAdmin'] },
  { title: 'نظرات کاربران', icon: 'mdi-comment-text-multiple-outline', to: '/reviews', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'سامانه پیامک (SMS.ir)', icon: 'mdi-message-processing-outline', to: '/sms', roles: ['StoreAdmin'] },
  { title: 'CMS و محتوای فروشگاه', icon: 'mdi-file-document-edit-outline', to: '/cms', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'مجله و مقالات', icon: 'mdi-newspaper-variant-outline', to: '/articles', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'تنظیمات سئو', icon: 'mdi-google', to: '/seo', roles: ['ContentManager', 'StoreAdmin'] },
  { title: 'کاربران و نقش‌ها', icon: 'mdi-shield-account-outline', to: '/users', roles: ['SuperAdmin'] },
  { title: 'گزارش‌های فروش', icon: 'mdi-chart-box-outline', to: '/reports', roles: ['StoreAdmin'] },
  { title: 'تنظیمات فروشگاه', icon: 'mdi-cog-outline', to: '/settings', roles: ['StoreAdmin'] },
  { title: 'راه‌اندازی فروشگاه', icon: 'mdi-rocket-launch-outline', to: '/store-setup', roles: ['StoreAdmin'] },
  { title: 'مدیریت داده دمو', icon: 'mdi-database-cog-outline', to: '/demo-data', roles: ['StoreAdmin'] },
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
  <v-layout class="fm-admin-layout">
    <!-- Navigation Drawer -->
    <v-navigation-drawer
      v-model="drawer"
      width="270"
      elevation="0"
      class="fm-sidebar border-s-0 border-t-0 border-b-0"
    >
      <!-- Sidebar Header / Branding -->
      <div class="sidebar-brand pa-4 d-flex align-center gap-3">
        <v-avatar size="44" color="white" class="elevation-1 pa-1">
          <v-img src="/logo.png" alt="هایپر پروتئین طبیعت" cover></v-img>
        </v-avatar>
        <div>
          <div class="brand-title">{{ storeBrandName }}</div>
          <div class="brand-subtitle">پنل مدیریت فروشگاه</div>
        </div>
      </div>

      <div class="sidebar-divider"></div>

      <!-- Navigation Menu List -->
      <v-list density="compact" nav class="pa-3 sidebar-menu-list">
        <template v-for="item in menuItems" :key="item.to">
          <v-list-item
            v-if="canView(item.roles)"
            :to="item.to"
            :prepend-icon="item.icon"
            :title="item.title"
            rounded="lg"
            color="primary"
            class="sidebar-nav-item mb-1"
            active-class="sidebar-nav-item-active"
          ></v-list-item>
        </template>
      </v-list>
    </v-navigation-drawer>

    <!-- App Bar -->
    <v-app-bar elevation="0" color="surface" class="fm-app-bar border-b px-2">
      <v-app-bar-nav-icon
        variant="text"
        color="secondary"
        size="small"
        @click="drawer = !drawer"
      ></v-app-bar-nav-icon>

      <div class="d-flex align-center ms-2">
        <span class="text-subtitle-1 font-weight-bold text-slate-800">
          {{ $route.meta.title || 'پنل مدیریت' }}
        </span>
      </div>

      <v-spacer></v-spacer>

      <!-- Storefront Shortcut -->
      <v-btn
        href="http://localhost:3000"
        target="_blank"
        rel="noopener noreferrer"
        variant="text"
        size="small"
        color="secondary"
        prepend-icon="mdi-open-in-new"
        class="me-3 hidden-xs"
      >
        مشاهده فروشگاه
      </v-btn>

      <!-- User Profile & Logout -->
      <div class="d-flex align-center gap-2 me-2">
        <div class="user-profile-badge d-flex align-center gap-2 pa-1 pe-3">
          <v-avatar color="primary" variant="tonal" size="32">
            <span class="text-caption font-weight-bold">
              {{ (authStore.user?.firstName?.[0] || 'م') }}
            </span>
          </v-avatar>

          <div class="d-flex flex-column text-end hidden-sm-and-down">
            <span class="text-caption font-weight-bold text-slate-800 leading-tight">
              {{ authStore.user?.firstName }} {{ authStore.user?.lastName }}
            </span>
            <span class="user-role-label text-slate-500">
              {{ authStore.user?.roles[0] || 'مدیر سیستم' }}
            </span>
          </div>
        </div>

        <v-btn
          icon="mdi-logout-variant"
          variant="text"
          color="slate-500"
          size="small"
          title="خروج از پنل مدیریت"
          @click="handleLogout"
        ></v-btn>
      </div>
    </v-app-bar>

    <!-- Main Content Area -->
    <v-main class="fm-main-area">
      <v-container fluid class="pa-4 pa-md-6 pa-lg-8">
        <router-view></router-view>
      </v-container>
    </v-main>

    <!-- Global Notification Snackbar -->
    <v-snackbar
      v-model="snackbar.show"
      :color="snackbar.color"
      :timeout="snackbar.timeout"
      location="top center"
      elevation="2"
      rounded="lg"
    >
      <div class="d-flex align-center gap-2">
        <v-icon
          :icon="snackbar.color === 'success' ? 'mdi-check-circle' : 'mdi-alert-circle'"
          size="20"
        ></v-icon>
        <span class="font-weight-medium">{{ snackbar.text }}</span>
      </div>
      <template #actions>
        <v-btn variant="text" size="small" @click="snackbar.show = false">بستن</v-btn>
      </template>
    </v-snackbar>
  </v-layout>
</template>

<style scoped>
.fm-admin-layout {
  min-height: 100vh;
  background-color: var(--fm-color-slate-50);
}

.fm-sidebar {
  border-inline-end: 1px solid var(--fm-border-color) !important;
  background-color: #ffffff !important;
}

.sidebar-brand {
  height: 64px;
}

.brand-logo-icon {
  width: 38px;
  height: 38px;
  border-radius: var(--fm-radius-md);
  background: linear-gradient(135deg, var(--fm-color-primary) 0%, var(--fm-color-primary-hover) 100%);
  display: flex;
  align-items: center;
  justify-content: center;
  box-shadow: 0 2px 6px 0 rgb(22 163 74 / 0.35);
  flex-shrink: 0;
}

.brand-title {
  font-weight: 700;
  font-size: 1rem;
  color: var(--fm-color-slate-900);
  line-height: 1.2;
}

.brand-subtitle {
  font-size: 0.6875rem;
  color: var(--fm-color-slate-400);
  letter-spacing: 0.02em;
}

.sidebar-divider {
  height: 1px;
  background-color: var(--fm-border-color);
  margin: 0 16px;
}

.sidebar-nav-item {
  color: var(--fm-color-slate-600);
  font-size: 0.875rem;
  font-weight: var(--fm-weight-nav);
  transition: all 0.15s ease;
  min-height: 40px;
}

.sidebar-nav-item:hover {
  background-color: var(--fm-color-slate-100);
  color: var(--fm-color-slate-900);
}

.sidebar-nav-item-active {
  background-color: var(--fm-color-primary-50) !important;
  color: var(--fm-color-primary) !important;
  font-weight: 600 !important;
}

.fm-app-bar {
  border-bottom: 1px solid var(--fm-border-color) !important;
  background-color: #ffffff !important;
  height: 64px;
}

.fm-main-area {
  background-color: var(--fm-color-slate-50);
  min-height: calc(100vh - 64px);
}

.user-profile-badge {
  background-color: var(--fm-color-slate-100);
  border-radius: var(--fm-radius-full);
}

.user-role-label {
  font-size: 0.6875rem;
  line-height: 1;
}

.leading-tight {
  line-height: 1.2;
}
</style>
