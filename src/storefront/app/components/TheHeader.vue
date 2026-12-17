<script setup lang="ts">
import type { CategoryTreeDto, StorefrontMenuDto } from '~/types/api'

const authStore = useAuthStore()
const cartStore = useCartStore()
const api = useApi()
const router = useRouter()
const route = useRoute()
const { settings, storeName, formatStoreText, currencyUnit, resolveAssetUrl } = useStoreSettings()

const searchQuery = ref('')
const isCategoryMenuOpen = ref(false)
const isUserMenuOpen = ref(false)
const isLiveSearchOpen = ref(false)

watch(() => route.fullPath, () => {
  isCategoryMenuOpen.value = false
  isUserMenuOpen.value = false
  isLiveSearchOpen.value = false
})
const liveSearchResults = ref<any[]>([])
const isSearching = ref(false)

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

onMounted(() => {
  cartStore.fetchCart()
  if (authStore.token && !authStore.user) {
    authStore.fetchCurrentUser()
  }
})

// Persian normalization (ك -> ک, ي -> ی, clean spaces)
const normalizePersian = (text: string) => {
  return text
    .replace(/ي/g, 'ی')
    .replace(/ك/g, 'ک')
    .replace(/[\u200C\u200B]/g, ' ')
    .trim()
}

const { resolveImage } = useMediaUrl()

// Live search suggestions debounce
let searchTimer: any = null
watch(searchQuery, (newVal) => {
  clearTimeout(searchTimer)
  const query = normalizePersian(newVal)
  if (!query || query.length < 2) {
    liveSearchResults.value = []
    isLiveSearchOpen.value = false
    return
  }

  searchTimer = setTimeout(async () => {
    isSearching.value = true
    try {
      const res = await api.get<any>('/api/v1/storefront/catalog/products', {
        search: query,
        pageSize: 5
      })
      liveSearchResults.value = res.items || []
      isLiveSearchOpen.value = true
    } catch {
      liveSearchResults.value = []
    } finally {
      isSearching.value = false
    }
  }, 250)
})

const handleSearch = () => {
  const query = normalizePersian(searchQuery.value)
  if (query) {
    isLiveSearchOpen.value = false
    router.push({ path: '/search', query: { q: query } })
  }
}

const handleSelectSuggestion = (slug: string) => {
  isLiveSearchOpen.value = false
  searchQuery.value = ''
  router.push(`/p/${slug}`)
}

const handleLogout = async () => {
  await authStore.logout()
  isUserMenuOpen.value = false
  router.push('/')
}
</script>

<template>
  <header class="sticky top-0 z-40 bg-white border-b border-slate-200 shadow-sm">
    <!-- Top Announcement Bar (RTL & LTR isolation) -->
    <div class="bg-primary-700 text-white text-xs py-2 px-4 font-medium">
      <div class="max-w-7xl mx-auto flex items-center justify-between">
        <div class="flex items-center gap-2">
          <span class="inline-block w-2 h-2 rounded-full bg-accent-400 animate-pulse"></span>
          <span>{{ settings.topAnnouncementText || 'تحویل اکسپرس سوپرمارکتی زیر ۲ ساعت | تضمین ۱۰۰٪ طراوت و کیفیت مواد غذایی' }}</span>
        </div>
        <div v-if="settings.contactPhone" class="hidden sm:flex items-center gap-4 text-[11px] text-primary-100">
          <span>سفارش تلفنی:</span>
          <bdi dir="ltr" class="font-bold text-white tracking-wider">{{ settings.contactPhone }}</bdi>
        </div>
      </div>
    </div>

    <!-- Main Navigation Bar -->
    <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
      <div class="flex items-center justify-between h-16 sm:h-20 gap-2 sm:gap-4">
        <!-- Logo -->
        <NuxtLink to="/" class="flex items-center gap-2 sm:gap-3 min-w-0 flex-shrink group">
          <img
            :src="resolveAssetUrl(settings.logoUrl, '/images/logo.png')"
            :alt="settings.storeName"
            class="w-9 h-9 sm:w-12 sm:h-12 object-contain flex-shrink-0 group-hover:scale-105 transition-transform duration-200"
          />
          <div class="flex flex-col min-w-0">
            <span class="font-extrabold text-base sm:text-xl text-slate-900 tracking-tight truncate group-hover:text-primary-600 transition-colors">
              {{ settings.storeName }}
            </span>
            <span class="hidden sm:block text-[11px] font-medium text-slate-500 -mt-0.5 line-clamp-1 max-w-[220px]">
              {{ settings.description || 'فروشگاه اینترنتی' }}
            </span>
          </div>
        </NuxtLink>

        <!-- Search Bar with Live Suggestions (Desktop) -->
        <div class="hidden md:block flex-1 max-w-xl mx-2 relative">
          <form @submit.prevent="handleSearch" class="relative">
            <input
              v-model="searchQuery"
              type="text"
              placeholder="جستجو در میان میوه، لبنیات، خواربار، گوشت و ..."
              class="w-full bg-slate-100/90 text-slate-800 text-sm rounded-2xl py-3 pr-11 pl-10 border border-transparent focus:border-primary-500 focus:bg-white focus:outline-none focus:ring-2 focus:ring-primary-100 transition-all"
              @focus="liveSearchResults.length > 0 ? isLiveSearchOpen = true : null"
            />
            <button
              type="submit"
              aria-label="جستجو"
              class="absolute right-3.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-primary-600 transition-colors"
            >
              <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
            </button>
            <div v-if="isSearching" class="absolute left-3.5 top-1/2 -translate-y-1/2">
              <div class="w-4 h-4 border-2 border-primary-600 border-t-transparent rounded-full animate-spin"></div>
            </div>
          </form>

          <!-- Live Search Dropdown -->
          <div
            v-if="isLiveSearchOpen && liveSearchResults.length > 0"
            class="absolute top-full left-0 right-0 mt-2 bg-white rounded-2xl shadow-2xl border border-slate-100 py-2 z-50 overflow-hidden"
          >
            <div class="px-4 py-1.5 text-xs font-bold text-slate-400 border-b border-slate-100">
              پیشنهادات محصول
            </div>
            <button
              v-for="item in liveSearchResults"
              :key="item.id"
              @click="handleSelectSuggestion(item.slug)"
              class="w-full px-4 py-2.5 text-right flex items-center justify-between hover:bg-primary-50/60 transition group"
            >
              <div class="flex items-center gap-3">
                <div class="w-9 h-9 rounded-lg bg-slate-100 overflow-hidden flex-shrink-0">
                  <img
                    :src="resolveImage(item.mainImageUrl)"
                    :alt="item.name"
                    class="w-full h-full object-contain p-1"
                  />
                </div>
                <div class="text-xs font-semibold text-slate-700 group-hover:text-primary-700 transition">
                  {{ item.name }}
                </div>
              </div>
              <div class="text-xs font-bold text-slate-900 font-price flex-shrink-0">
                {{ new Intl.NumberFormat('fa-IR').format(item.price) }} <span class="text-[10px] font-normal text-slate-500">{{ currencyUnit }}</span>
              </div>
            </button>
            <div class="pt-2 px-4 border-t border-slate-100 text-center">
              <button
                @click="handleSearch"
                class="text-xs font-bold text-primary-600 hover:text-primary-700 py-1 inline-block"
              >
                مشاهده همه نتایج جستجو «{{ searchQuery }}» ←
              </button>
            </div>
          </div>
        </div>

        <!-- Actions: Auth & Cart -->
        <div class="flex items-center gap-3">
          <!-- Auth Menu -->
          <div class="relative">
            <template v-if="authStore.isAuthenticated">
              <button
                @click="isUserMenuOpen = !isUserMenuOpen"
                class="flex items-center gap-2 px-3.5 py-2.5 text-sm font-medium text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-xl transition"
              >
                <svg class="w-5 h-5 text-slate-500" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
                </svg>
                <span class="hidden md:inline">{{ authStore.user?.firstName || 'حساب کاربری' }}</span>
              </button>

              <div
                v-if="isUserMenuOpen"
                class="absolute left-0 mt-2 w-48 bg-white rounded-2xl shadow-xl border border-slate-100 py-2 z-50"
              >
                <NuxtLink
                  to="/profile"
                  @click="isUserMenuOpen = false"
                  class="block px-4 py-2.5 text-sm text-slate-700 hover:bg-primary-50 hover:text-primary-700"
                >
                  پروفایل من
                </NuxtLink>
                <NuxtLink
                  to="/profile/orders"
                  @click="isUserMenuOpen = false"
                  class="block px-4 py-2.5 text-sm text-slate-700 hover:bg-primary-50 hover:text-primary-700"
                >
                  سفارش‌های من
                </NuxtLink>
                <hr class="my-1.5 border-slate-100" />
                <button
                  @click="handleLogout"
                  class="w-full text-right px-4 py-2.5 text-sm text-red-600 hover:bg-red-50"
                >
                  خروج از حساب
                </button>
              </div>
            </template>

            <template v-else>
              <NuxtLink
                to="/auth/login"
                class="flex items-center gap-2 px-4 py-2.5 text-sm font-semibold text-primary-700 bg-primary-50 hover:bg-primary-100 rounded-2xl transition shadow-sm"
              >
                <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                  <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M11 16l-4-4m0 0l4-4m-4 4h14m-5 4v1a3 3 0 01-3 3H6a3 3 0 01-3-3V7a3 3 0 013-3h7a3 3 0 013 3v1" />
                </svg>
                <span class="hidden sm:inline">ورود / ثبت‌نام</span>
              </NuxtLink>
            </template>
          </div>

          <!-- Cart Button with Animated Badge -->
          <NuxtLink
            to="/cart"
            class="relative flex items-center gap-2 px-3.5 py-2.5 text-slate-800 bg-slate-100 hover:bg-slate-200 rounded-2xl transition group"
            aria-label="سبد خرید"
          >
            <svg class="w-6 h-6 text-slate-700 group-hover:text-primary-600 transition-colors" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 11-4 0 2 2 0 014 0z" />
            </svg>
            <span class="hidden lg:inline text-xs font-bold text-slate-700">سبد خرید</span>
            <span
              v-if="cartStore.itemsCount > 0"
              class="absolute -top-1.5 -right-1.5 bg-accent-500 text-white text-[11px] font-black w-5 h-5 rounded-full flex items-center justify-center border-2 border-white shadow-md animate-bounce"
            >
              {{ cartStore.itemsCount }}
            </span>
          </NuxtLink>
        </div>
      </div>

      <!-- Category Navigation & Mega Bar -->
      <nav class="hidden md:flex items-center gap-6 py-2.5 border-t border-slate-100 text-sm font-medium text-slate-700">
        <!-- All Categories Dropdown Trigger -->
        <div class="relative">
          <button
            @click="isCategoryMenuOpen = !isCategoryMenuOpen"
            class="flex items-center gap-2 text-primary-700 hover:text-primary-800 transition font-bold"
          >
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2" d="M4 6h16M4 12h16M4 18h7" />
            </svg>
            <span>دسته‌بندی کالاهای سوپرمارکت</span>
            <svg class="w-4 h-4 transition-transform duration-200" :class="{ 'rotate-180': isCategoryMenuOpen }" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 9l-7 7-7-7" />
            </svg>
          </button>

          <!-- Category Dropdown Grid -->
          <div
            v-if="isCategoryMenuOpen"
            class="absolute right-0 mt-3 w-96 bg-white rounded-3xl shadow-2xl border border-slate-100 p-4 z-50 grid grid-cols-2 gap-2"
            @mouseleave="isCategoryMenuOpen = false"
          >
            <NuxtLink
              v-for="cat in categories"
              :key="cat.id"
              :to="`/c/${cat.slug}`"
              @click="isCategoryMenuOpen = false"
              class="flex items-center gap-2.5 p-2 rounded-xl hover:bg-primary-50 transition group"
            >
              <div class="w-8 h-8 rounded-lg bg-slate-100 overflow-hidden flex-shrink-0">
                <img
                  :src="resolveImage(cat.imageUrl || cat.iconUrl)"
                  :alt="cat.name"
                  class="w-full h-full object-cover"
                />
              </div>
              <span class="text-xs font-semibold text-slate-800 group-hover:text-primary-700 transition">
                {{ cat.name }}
              </span>
            </NuxtLink>
          </div>
        </div>

        <div class="h-4 w-px bg-slate-200"></div>

        <!-- Quick Links -->
        <template v-if="menuItems.length > 0">
          <NuxtLink
            v-for="item in menuItems"
            :key="item.id"
            :to="item.url"
            :target="item.target"
            class="hover:text-primary-600 transition-colors"
          >
            {{ formatStoreText(item.title) }}
          </NuxtLink>
          <NuxtLink
            v-if="!menuItems.some(i => i.url === '/blog')"
            to="/blog"
            class="hover:text-primary-600 transition-colors"
          >
            مجله {{ storeName }}
          </NuxtLink>
        </template>
        <template v-else>
          <NuxtLink to="/products" class="hover:text-primary-600 transition-colors">
            همه محصولات
          </NuxtLink>
          <NuxtLink to="/c/fresh-fruits" class="hover:text-primary-600 transition-colors">
            میوه تازه
          </NuxtLink>
          <NuxtLink to="/c/dairy-and-eggs" class="hover:text-primary-600 transition-colors">
            لبنیات و تخم‌مرغ
          </NuxtLink>
          <NuxtLink to="/c/meat-and-poultry" class="hover:text-primary-600 transition-colors">
            گوشت و مرغ
          </NuxtLink>
          <NuxtLink to="/c/rice-and-grains" class="hover:text-primary-600 transition-colors">
            برنج و غلات
          </NuxtLink>
          <NuxtLink to="/blog" class="hover:text-primary-600 transition-colors font-medium">
            مجله {{ storeName }}
          </NuxtLink>
          <NuxtLink to="/page/about-us" class="hover:text-primary-600 transition-colors mr-auto">
            درباره {{ storeName }}
          </NuxtLink>
        </template>
      </nav>
    </div>
  </header>
</template>
