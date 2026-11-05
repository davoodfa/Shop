<script setup lang="ts">
import type { CategoryTreeDto, StorefrontMenuDto } from '~/types/api'

const authStore = useAuthStore()
const cartStore = useCartStore()
const api = useApi()
const router = useRouter()

const searchQuery = ref('')
const isMobileMenuOpen = ref(false)
const isUserMenuOpen = ref(false)

// Fetch categories and dynamic menu for navbar with full SSR
const { data: navData } = await useAsyncData('header-nav-data', async () => {
  const [categories, menu] = await Promise.all([
    api.get<CategoryTreeDto[]>('/api/v1/storefront/catalog/categories').catch(() => []),
    api.get<StorefrontMenuDto>('/api/v1/storefront/cms/menus/main-nav').catch(() => null)
  ])
  return {
    categories: categories || [],
    menu: menu || null
  }
}, { default: () => ({ categories: [], menu: null }) })

const categories = computed(() => navData.value?.categories || [])
const menuItems = computed(() => navData.value?.menu?.items || [])

// Fetch cart count on client mount
onMounted(() => {
  cartStore.fetchCart()
  if (authStore.token && !authStore.user) {
    authStore.fetchCurrentUser()
  }
})

const handleSearch = () => {
  if (searchQuery.value.trim()) {
    router.push({ path: '/search', query: { q: searchQuery.value.trim() } })
  }
}

const handleLogout = async () => {
  await authStore.logout()
  isUserMenuOpen.value = false
  router.push('/')
}
</script>

<template>
  <header class="sticky top-0 z-40 bg-white border-b border-slate-200 shadow-sm">
    <!-- Top Announcement Bar -->
    <div class="bg-blue-600 text-white text-xs py-1.5 px-4 text-center font-medium">
      <span>ارسال رایگان برای خریدهای بالای ۲ میلیون تومان | پشتیبانی ۷ روز هفته</span>
    </div>

    <!-- Main Navigation Bar -->
    <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <div class="flex items-center justify-between h-20 gap-4">
        <!-- Logo -->
        <NuxtLink to="/" class="flex items-center gap-2 flex-shrink-0">
          <div class="w-10 h-10 rounded-xl bg-blue-600 flex items-center justify-center text-white font-bold text-xl shadow-md">
            S
          </div>
          <span class="font-extrabold text-xl text-slate-800 tracking-tight hidden sm:inline">فروشگاه آنلاین</span>
        </NuxtLink>

        <!-- Search Bar -->
        <div class="flex-1 max-w-xl mx-2">
          <form @submit.prevent="handleSearch" class="relative">
            <input
              v-model="searchQuery"
              type="text"
              placeholder="جستجو در میان کالاها..."
              class="w-full bg-slate-100 text-slate-800 text-sm rounded-xl py-2.5 pr-10 pl-4 border border-transparent focus:border-blue-500 focus:bg-white focus:outline-none transition-all"
            />
            <button
              type="submit"
              aria-label="جستجو"
              class="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-blue-600 transition-colors"
            >
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
            </button>
          </form>
        </div>

        <!-- Actions: Auth & Cart -->
        <div class="flex items-center gap-3">
          <!-- Auth Menu -->
          <div class="relative">
            <template v-if="authStore.isAuthenticated">
              <button
                @click="isUserMenuOpen = !isUserMenuOpen"
                class="flex items-center gap-2 px-3 py-2 text-sm font-medium text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-xl transition"
              >
                <svg class="w-5 h-5 text-slate-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
                </svg>
                <span class="hidden md:inline">{{ authStore.user?.firstName || 'حساب کاربری' }}</span>
              </button>

              <!-- Dropdown Menu -->
              <div
                v-if="isUserMenuOpen"
                class="absolute left-0 mt-2 w-48 bg-white rounded-xl shadow-lg border border-slate-100 py-1.5 z-50"
              >
                <NuxtLink
                  to="/profile"
                  @click="isUserMenuOpen = false"
                  class="block px-4 py-2 text-sm text-slate-700 hover:bg-slate-50 hover:text-blue-600"
                >
                  پروفایل من
                </NuxtLink>
                <NuxtLink
                  to="/profile/orders"
                  @click="isUserMenuOpen = false"
                  class="block px-4 py-2 text-sm text-slate-700 hover:bg-slate-50 hover:text-blue-600"
                >
                  سفارش‌های من
                </NuxtLink>
                <hr class="my-1 border-slate-100" />
                <button
                  @click="handleLogout"
                  class="w-full text-right px-4 py-2 text-sm text-red-600 hover:bg-red-50"
                >
                  خروج از حساب
                </button>
              </div>
            </template>

            <template v-else>
              <NuxtLink
                to="/auth/login"
                class="flex items-center gap-1.5 px-4 py-2 text-sm font-medium text-blue-600 bg-blue-50 hover:bg-blue-100 rounded-xl transition"
              >
                <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M11 16l-4-4m0 0l4-4m-4 4h14m-5 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h7a3 3 0 013 3v1" />
                </svg>
                <span>ورود / ثبت‌نام</span>
              </NuxtLink>
            </template>
          </div>

          <!-- Cart Button -->
          <NuxtLink
            to="/cart"
            class="relative flex items-center justify-center p-2.5 text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-xl transition"
            aria-label="سبد خرید"
          >
            <svg class="w-6 h-6 text-slate-700" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 11-4 0 2 2 0 014 0z" />
            </svg>
            <span
              v-if="cartStore.itemsCount > 0"
              class="absolute -top-1.5 -right-1.5 bg-red-500 text-white text-xs font-bold w-5 h-5 rounded-full flex items-center justify-center border-2 border-white shadow-sm"
            >
              {{ cartStore.itemsCount }}
            </span>
          </NuxtLink>
        </div>
      </div>

      <!-- Dynamic Navigation Bar -->
      <nav class="hidden md:flex items-center gap-6 py-2.5 border-t border-slate-100 text-sm font-medium text-slate-600">
        <template v-if="menuItems.length > 0">
          <NuxtLink
            v-for="item in menuItems"
            :key="item.id"
            :to="item.url"
            :target="item.target"
            class="hover:text-blue-600 transition-colors"
          >
            {{ item.title }}
          </NuxtLink>
        </template>
        <template v-else>
          <NuxtLink to="/" class="hover:text-blue-600 transition-colors">
            صفحه اصلی
          </NuxtLink>
          <NuxtLink to="/products" class="hover:text-blue-600 transition-colors">
            همه محصولات
          </NuxtLink>
          <template v-for="cat in categories?.slice(0, 5)" :key="cat.id">
            <NuxtLink :to="`/c/${cat.slug}`" class="hover:text-blue-600 transition-colors">
              {{ cat.name }}
            </NuxtLink>
          </template>
          <NuxtLink to="/contact" class="hover:text-blue-600 mr-auto transition-colors">
            تماس با ما
          </NuxtLink>
        </template>
      </nav>
    </div>
  </header>
</template>
