<script setup lang="ts">
const authStore = useAuthStore()
const router = useRouter()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'پروفایل کاربری',
  description: 'مشاهده و مدیریت اطلاعات حساب کاربری',
  noindex: true
})

onMounted(async () => {
  if (!authStore.isAuthenticated) {
    router.replace('/auth/login?redirect=/profile')
    return
  }
  await authStore.fetchCurrentUser()
})

const handleLogout = async () => {
  await authStore.logout()
  router.push('/')
}
</script>

<template>
  <div class="max-w-4xl mx-auto px-4 py-8 space-y-6">
    <h1 class="text-2xl font-black text-slate-800">حساب کاربری من</h1>

    <div class="grid grid-cols-1 md:grid-cols-3 gap-6">
      <!-- Profile Navigation Sidebar -->
      <div class="bg-white p-5 rounded-3xl border border-slate-100 shadow-sm space-y-2">
        <div class="p-3 bg-blue-50 rounded-2xl flex items-center gap-3 mb-4">
          <div class="w-12 h-12 bg-blue-600 text-white font-bold rounded-xl flex items-center justify-center text-lg shadow-sm">
            {{ (authStore.user?.firstName || 'U')[0] }}
          </div>
          <div>
            <h3 class="text-sm font-bold text-slate-800">{{ authStore.user?.firstName }} {{ authStore.user?.lastName }}</h3>
            <span class="text-xs text-slate-500 font-mono">{{ authStore.user?.email }}</span>
          </div>
        </div>

        <NuxtLink
          to="/profile"
          class="block px-4 py-2.5 rounded-xl text-xs font-bold bg-blue-50 text-blue-600 transition"
        >
          اطلاعات حساب
        </NuxtLink>
        <NuxtLink
          to="/profile/orders"
          class="block px-4 py-2.5 rounded-xl text-xs font-medium text-slate-600 hover:bg-slate-50 transition"
        >
          تاریخچه سفارشات
        </NuxtLink>
        <button
          @click="handleLogout"
          class="w-full text-right px-4 py-2.5 rounded-xl text-xs font-medium text-red-600 hover:bg-red-50 transition"
        >
          خروج از حساب
        </button>
      </div>

      <!-- User Details Card -->
      <div class="md:col-span-2 bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-6">
        <h2 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100">
          اطلاعات شخصی
        </h2>

        <div class="grid grid-cols-1 sm:grid-cols-2 gap-6 text-xs">
          <div class="p-4 bg-slate-50 rounded-2xl border border-slate-100">
            <span class="text-slate-400 block mb-1">نام و نام خانوادگی:</span>
            <span class="font-bold text-slate-800 text-sm">{{ authStore.user?.firstName }} {{ authStore.user?.lastName }}</span>
          </div>

          <div class="p-4 bg-slate-50 rounded-2xl border border-slate-100">
            <span class="text-slate-400 block mb-1">پست الکترونیک (ایمیل):</span>
            <span class="font-bold text-slate-800 text-sm font-mono force-ltr block text-right">{{ authStore.user?.email }}</span>
          </div>

          <div class="p-4 bg-slate-50 rounded-2xl border border-slate-100">
            <span class="text-slate-400 block mb-1">شماره تماس:</span>
            <span class="font-bold text-slate-800 text-sm font-mono force-ltr block text-right">{{ authStore.user?.phoneNumber || 'ثبت نشده' }}</span>
          </div>

          <div class="p-4 bg-slate-50 rounded-2xl border border-slate-100">
            <span class="text-slate-400 block mb-1">وضعیت تأیید ایمیل:</span>
            <span class="font-bold text-sm" :class="[authStore.user?.emailConfirmed ? 'text-emerald-600' : 'text-amber-600']">
              {{ authStore.user?.emailConfirmed ? 'تأیید شده' : 'در انتظار تأیید' }}
            </span>
          </div>
        </div>

        <div class="pt-4 border-t border-slate-100">
          <NuxtLink
            to="/profile/orders"
            class="inline-flex items-center gap-2 py-3 px-6 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow-md transition"
          >
            <span>مشاهده سفارش‌ها</span>
            <svg class="w-4 h-4 rotate-180" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M9 5l7 7-7 7" />
            </svg>
          </NuxtLink>
        </div>
      </div>
    </div>
  </div>
</template>
