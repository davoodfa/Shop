<script setup lang="ts">
const route = useRoute()
const cartStore = useCartStore()
const authStore = useAuthStore()
</script>

<template>
  <div class="md:hidden fixed bottom-0 left-0 right-0 z-40 bg-white/95 backdrop-blur-md border-t border-slate-200/90 py-1.5 px-4 shadow-lg safe-bottom">
    <div class="flex items-center justify-around">
      <!-- Home -->
      <NuxtLink
        to="/"
        class="flex flex-col items-center gap-1 text-[11px] font-medium transition"
        :class="route.path === '/' ? 'text-primary-600 font-semibold' : 'text-slate-500 hover:text-slate-900'"
      >
        <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-6 0a1 1 0 001-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 001 1m-6 0h6" />
        </svg>
        <span>خانه</span>
      </NuxtLink>

      <!-- Products / Catalog -->
      <NuxtLink
        to="/products"
        class="flex flex-col items-center gap-1 text-[11px] font-medium transition"
        :class="route.path.startsWith('/products') || route.path.startsWith('/c/') ? 'text-primary-600 font-semibold' : 'text-slate-500 hover:text-slate-900'"
      >
        <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M4 6a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2H6a2 2 0 01-2-2V6zM14 6a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2h-2a2 2 0 01-2-2V6zM4 16a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2H6a2 2 0 01-2-2v-2zM14 16a2 2 0 012-2h2a2 2 0 012 2v2a2 2 0 01-2 2h-2a2 2 0 01-2-2v-2z" />
        </svg>
        <span>دسته‌ها</span>
      </NuxtLink>

      <!-- Cart with Badge -->
      <NuxtLink
        to="/cart"
        class="flex flex-col items-center gap-1 text-[11px] font-medium transition relative"
        :class="route.path.startsWith('/cart') ? 'text-primary-600 font-semibold' : 'text-slate-500 hover:text-slate-900'"
      >
        <div class="relative">
          <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 11-4 0 2 2 0 014 0z" />
          </svg>
          <span
            v-if="cartStore.itemsCount > 0"
            class="absolute -top-1.5 -right-2.5 bg-accent-500 text-white text-[10px] font-bold w-4 h-4 rounded-full flex items-center justify-center border-2 border-white shadow"
          >
            {{ cartStore.itemsCount }}
          </span>
        </div>
        <span>سبد خرید</span>
      </NuxtLink>

      <!-- Profile -->
      <NuxtLink
        :to="authStore.isAuthenticated ? '/profile' : '/auth/login'"
        class="flex flex-col items-center gap-1 text-[11px] font-medium transition"
        :class="route.path.startsWith('/profile') || route.path.startsWith('/auth') ? 'text-primary-600 font-semibold' : 'text-slate-500 hover:text-slate-900'"
      >
        <svg class="w-6 h-6" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
        </svg>
        <span>{{ authStore.isAuthenticated ? 'پروفایل' : 'ورود' }}</span>
      </NuxtLink>
    </div>
  </div>
</template>
