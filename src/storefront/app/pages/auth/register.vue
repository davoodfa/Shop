<script setup lang="ts">
const authStore = useAuthStore()
const router = useRouter()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'عضویت و ثبت‌نام',
  description: 'ایجاد حساب کاربری جدید در فروشگاه اینترنتی',
  noindex: true
})

const form = reactive({
  firstName: '',
  lastName: '',
  email: '',
  phoneNumber: '',
  password: ''
})

const isLoading = ref(false)
const errorMessage = ref('')

const handleRegister = async () => {
  isLoading.value = true
  errorMessage.value = ''
  try {
    await authStore.register({
      firstName: form.firstName,
      lastName: form.lastName,
      email: form.email,
      phoneNumber: form.phoneNumber || undefined,
      password: form.password
    })
    router.push('/profile')
  } catch (err: any) {
    errorMessage.value = err?.message || 'خطا در ثبت‌نام. لطفاً اطلاعات را مجدداً بررسی فرمایید.'
  } finally {
    isLoading.value = false
  }
}
</script>

<template>
  <div class="max-w-md mx-auto px-4 py-16">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl p-8 space-y-6">
      <div class="text-center space-y-1">
        <h1 class="text-2xl font-black text-slate-800">ایجاد حساب کاربری</h1>
        <p class="text-xs text-slate-500">مشخصات خود را جهت عضویت در فروشگاه وارد نمایید</p>
      </div>

      <form @submit.prevent="handleRegister" class="space-y-4">
        <div class="grid grid-cols-2 gap-3">
          <div>
            <label class="block text-xs font-bold text-slate-700 mb-1">نام:</label>
            <input
              v-model="form.firstName"
              type="text"
              required
              class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
            />
          </div>
          <div>
            <label class="block text-xs font-bold text-slate-700 mb-1">نام خانوادگی:</label>
            <input
              v-model="form.lastName"
              type="text"
              required
              class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
            />
          </div>
        </div>

        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1">پست الکترونیک (ایمیل):</label>
          <input
            v-model="form.email"
            type="email"
            required
            placeholder="example@domain.com"
            class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-2.5 text-xs focus:outline-none focus:border-blue-500 force-ltr"
          />
        </div>

        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1">شماره موبایل (اختیاری):</label>
          <input
            v-model="form.phoneNumber"
            type="tel"
            placeholder="09123456789"
            class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-2.5 text-xs focus:outline-none focus:border-blue-500 force-ltr"
          />
        </div>

        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1">رمز عبور (حداقل ۸ کاراکتر با حروف و ارقام):</label>
          <input
            v-model="form.password"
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
          <span v-if="isLoading">در حال ثبت‌نام...</span>
          <span v-else>ثبت‌نام و عضویت</span>
        </button>
      </form>

      <div class="text-center text-xs text-slate-500 pt-2 border-t border-slate-100">
        <span>قبلاً ثبت‌نام کرده‌اید؟</span>
        <NuxtLink to="/auth/login" class="font-bold text-blue-600 hover:underline mr-1">
          ورود به حساب
        </NuxtLink>
      </div>
    </div>
  </div>
</template>
