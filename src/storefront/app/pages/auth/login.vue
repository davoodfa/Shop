<script setup lang="ts">
const authStore = useAuthStore()
const router = useRouter()
const route = useRoute()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'ورود یا ثبت‌نام',
  description: 'ورود و ثبت‌نام با شماره موبایل در فروشگاه اینترنتی',
  noindex: true
})

// Step 1: phone, Step 2: otp
const step = ref<1 | 2>(1)
const phoneNumber = ref('')
const otpCode = ref('')
const isLoading = ref(false)
const errorMessage = ref('')
const successMessage = ref('')

// Countdown timer
const countdown = ref(0)
let timerInterval: any = null

const startTimer = (seconds: number) => {
  countdown.value = seconds
  if (timerInterval) clearInterval(timerInterval)
  timerInterval = setInterval(() => {
    if (countdown.value > 0) {
      countdown.value--
    } else {
      clearInterval(timerInterval)
    }
  }, 1000)
}

onUnmounted(() => {
  if (timerInterval) clearInterval(timerInterval)
})

const formatTime = (secs: number) => {
  const m = Math.floor(secs / 60)
  const s = secs % 60
  return `${m}:${s < 10 ? '0' : ''}${s}`
}

const handleSendOtp = async () => {
  if (!phoneNumber.value) return
  isLoading.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    const res = await authStore.sendOtp(phoneNumber.value)
    step.value = 2
    otpCode.value = ''
    startTimer(res.expiresInSeconds || 180)
    successMessage.value = 'کد تأیید برای شماره شما ارسال شد.'
  } catch (err: any) {
    errorMessage.value = err?.message || 'خطا در ارسال کد تأیید. لطفاً شماره موبایل را بررسی فرمایید.'
  } finally {
    isLoading.value = false
  }
}

const handleVerifyOtp = async () => {
  if (!otpCode.value || otpCode.value.length < 5) return
  isLoading.value = true
  errorMessage.value = ''
  successMessage.value = ''

  try {
    await authStore.verifyOtp(phoneNumber.value, otpCode.value)
    const redirectUrl = (route.query.redirect as string) || '/profile'
    router.push(redirectUrl)
  } catch (err: any) {
    errorMessage.value = err?.message || 'کد وارد شده صحیح نمی‌باشد یا منقضی شده است.'
  } finally {
    isLoading.value = false
  }
}

const handleResendOtp = async () => {
  if (countdown.value > 0 || isLoading.value) return
  await handleSendOtp()
}

const handleChangePhone = () => {
  step.value = 1
  otpCode.value = ''
  errorMessage.value = ''
  successMessage.value = ''
  if (timerInterval) clearInterval(timerInterval)
}
</script>

<template>
  <div class="max-w-md mx-auto px-4 py-16">
    <div class="bg-white rounded-3xl border border-slate-100 shadow-xl p-8 space-y-6">
      
      <!-- Header -->
      <div class="text-center space-y-1">
        <h1 class="text-2xl font-black text-slate-800">
          {{ step === 1 ? 'ورود / ثبت‌نام در فروشگاه' : 'تأیید شماره موبایل' }}
        </h1>
        <p class="text-xs text-slate-500">
          {{ step === 1 ? 'لطفاً شماره موبایل خود را وارد نمایید' : `کد تأیید پیامک‌شده به شماره ${phoneNumber} را وارد کنید` }}
        </p>
      </div>

      <!-- Messages -->
      <div v-if="errorMessage" class="p-3 bg-red-50 border border-red-200 text-red-600 text-xs rounded-xl flex items-center gap-2">
        <svg class="w-4 h-4 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 8v4m0 4h.01M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
        </svg>
        <span>{{ errorMessage }}</span>
      </div>

      <div v-if="successMessage" class="p-3 bg-emerald-50 border border-emerald-200 text-emerald-600 text-xs rounded-xl flex items-center gap-2">
        <svg class="w-4 h-4 shrink-0" fill="none" stroke="currentColor" viewBox="0 0 24 24">
          <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
        </svg>
        <span>{{ successMessage }}</span>
      </div>

      <!-- STEP 1: Phone input -->
      <form v-if="step === 1" @submit.prevent="handleSendOtp" class="space-y-5">
        <div>
          <label class="block text-xs font-bold text-slate-700 mb-1.5">شماره موبایل:</label>
          <div class="relative">
            <input
              v-model="phoneNumber"
              type="tel"
              required
              autofocus
              placeholder="09123456789"
              maxlength="11"
              class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-3 text-sm font-semibold tracking-wider text-slate-800 focus:outline-none focus:border-blue-500 focus:bg-white transition force-ltr"
            />
          </div>
          <span class="text-[11px] text-slate-400 mt-1 block">کد تأیید یکبار مصرف به این شماره ارسال خواهد شد.</span>
        </div>

        <button
          type="submit"
          :disabled="isLoading || !/^09\d{9}$/.test(phoneNumber.trim())"
          class="w-full py-3.5 px-4 bg-primary-600 hover:bg-primary-700 disabled:bg-primary-300 text-white font-extrabold text-sm rounded-xl shadow-lg shadow-primary-500/20 transition flex items-center justify-center gap-2 cursor-pointer disabled:cursor-not-allowed"
        >
          <span v-if="isLoading">در حال ارسال کد...</span>
          <span v-else>دریافت کد تأیید</span>
        </button>
      </form>

      <!-- STEP 2: OTP input -->
      <form v-else @submit.prevent="handleVerifyOtp" class="space-y-5">
        <div>
          <div class="flex justify-between items-center mb-1.5">
            <label class="block text-xs font-bold text-slate-700">کد یکبار مصرف (۵ رقمی):</label>
            <button
              type="button"
              @click="handleChangePhone"
              class="text-[11px] text-blue-600 hover:underline font-semibold cursor-pointer"
            >
              ویرایش شماره
            </button>
          </div>
          <input
            v-model="otpCode"
            type="text"
            required
            autofocus
            placeholder="• • • • •"
            maxlength="6"
            class="w-full bg-slate-50 border border-slate-200 rounded-xl px-4 py-3 text-center text-lg font-black tracking-widest text-slate-800 focus:outline-none focus:border-blue-500 focus:bg-white transition force-ltr"
          />
        </div>

        <button
          type="submit"
          :disabled="isLoading || otpCode.length < 5"
          class="w-full py-3.5 px-4 bg-primary-600 hover:bg-primary-700 disabled:bg-primary-300 text-white font-extrabold text-sm rounded-xl shadow-lg shadow-primary-500/20 transition flex items-center justify-center gap-2 cursor-pointer disabled:cursor-not-allowed"
        >
          <span v-if="isLoading">در حال بررسی...</span>
          <span v-else>ورود به حساب</span>
        </button>

        <div class="text-center pt-2">
          <button
            v-if="countdown === 0"
            type="button"
            @click="handleResendOtp"
            :disabled="isLoading"
            class="text-xs text-primary-600 font-bold hover:underline cursor-pointer disabled:opacity-50"
          >
            ارسال مجدد کد تأیید
          </button>
          <span v-else class="text-xs text-slate-400">
            امکان ارسال مجدد کد پس از: 
            <span class="font-bold text-slate-600 force-ltr inline-block">{{ formatTime(countdown) }}</span>
          </span>
        </div>
      </form>

      <!-- Security note -->
      <div class="text-center text-[11px] text-slate-400 pt-3 border-t border-slate-100">
        ورود یا ثبت‌نام شما به منزله پذیرش
        <NuxtLink to="/page/terms" class="text-primary-600 hover:underline font-bold">قوانین و مقررات</NuxtLink>
        فروشگاه است.
      </div>
    </div>
  </div>
</template>
