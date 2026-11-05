<script setup lang="ts">
const authStore = useAuthStore()
const router = useRouter()
const route = useRoute()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'ورود به حساب کاربری',
  description: 'ورود به حساب کاربری فروشگاه اینترنتی',
  noindex: true
})

const email = ref('')
const password = ref('')
const isLoading = ref(false)
const errorMessage = ref('')

const handleLogin = async () => {
  if (!email.value || !password.value) return
  isLoading.value = true
  errorMessage.value = ''
  try {
    await authStore.login(email.value, password.value)
    const redirectUrl = (route.query.redirect as string) || '/profile'
    router.push(redirectUrl)
  } catch (err: any) {
    errorMessage.value = err?.message || 'نام کاربری یا رمز عبور اشتباه است.'
  } finally {
    isLoading.value = false
  }
}
</script>

<template>
  <div class="max-w-md mx-auto px-4 py-16">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl p-8 space-y-6">
      <div class="text-center space-y-1">
        <h1 class="text-2xl font-black text-slate-800">ورود به حساب کاربری</h1>
        <p class="text-xs text-slate-500">جهت دسترسی به سفارشات و سبد خرید وارد شوید</p>
      </div>

      <form @submit.prevent="handleLogin" class="space-y-4">
        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1">پست الکترونیک (ایمیل):</label>
          <input
            v-model="email"
            type="email"
            required
            placeholder="example@domain.com"
            class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-2.5 text-xs focus:outline-none focus:border-blue-500 force-ltr"
          />
        </div>

        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1">رمز عبور:</label>
          <input
            v-model="password"
            type="password"
            required
            placeholder="••••••••"
            class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-2.5 text-xs focus:outline-none focus:border-blue-500 force-ltr"
          />
        </div>

        <p v-if="errorMessage" class="p-3 bg-red-50 border border-red-200 text-red-600 text-xs rounded-xl">
          {{ errorMessage }}
        </p>

        <button
          type="submit"
          :disabled="isLoading"
          class="w-full py-3.5 px-4 bg-blue-600 hover:bg-blue-700 disabled:bg-blue-300 text-white font-extrabold text-xs rounded-xl shadow-lg shadow-blue-500/20 transition flex items-center justify-center gap-2"
        >
          <span v-if="isLoading">در حال ورود...</span>
          <span v-else>ورود به فروشگاه</span>
        </button>
      </form>

      <div class="text-center text-xs text-slate-500 pt-2 border-t border-slate-100">
        <span>هنوز حسابی ندارید؟</span>
        <NuxtLink to="/auth/register" class="font-bold text-blue-600 hover:underline mr-1">
          ثبت‌نام در فروشگاه
        </NuxtLink>
      </div>
    </div>
  </div>
</template>
