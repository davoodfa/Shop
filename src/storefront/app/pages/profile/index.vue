<script setup lang="ts">
import type { CustomerAddressDto } from '~/types/api'

const authStore = useAuthStore()
const router = useRouter()
const api = useApi()
const { setPageSeo } = useSeo()

setPageSeo({
  title: 'پروفایل کاربری و دفترچه آدرس',
  description: 'مشاهده و مدیریت اطلاعات حساب کاربری و آدرس‌های تحویل',
  noindex: true
})

// Profile editing state
const isEditingProfile = ref(false)
const profileForm = reactive({
  firstName: '',
  lastName: '',
  phoneNumber: ''
})
const profileSaving = ref(false)
const profileSuccess = ref('')
const profileError = ref('')

// Address book state
const IRAN_PROVINCES = [
  'تهران', 'اصفهان', 'فارس', 'خراسان رضوی', 'آذربایجان شرقی', 'آذربایجان غربی',
  'البرز', 'قم', 'گیلان', 'مازندران', 'گلستان', 'خوزستان', 'کرمان', 'کرمانشاه',
  'همدان', 'قزوین', 'زنجان', 'اردبیل', 'کردستان', 'لرستان', 'مرکزی', 'سمنان',
  'یزد', 'هرمزگان', 'بوشهر', 'سیستان و بلوچستان', 'خراسان شمالی', 'خراسان جنوبی',
  'چهارمحال و بختیاری', 'کهگیلویه و بویراحمد', 'ایلام'
]

const addresses = ref<CustomerAddressDto[]>([])
const isLoadingAddresses = ref(false)
const isAddingAddress = ref(false)
const addressForm = reactive({
  title: 'خانه',
  fullName: '',
  phoneNumber: '',
  stateOrProvince: 'تهران',
  city: 'تهران',
  streetLine1: '',
  streetLine2: '',
  postalCode: '',
  isDefault: false
})
const addressSaving = ref(false)
const addressError = ref('')

onMounted(async () => {
  if (!authStore.isAuthenticated) {
    router.replace('/auth/login?redirect=/profile')
    return
  }
  await authStore.fetchCurrentUser()
  initProfileForm()
  await loadAddresses()
})

const initProfileForm = () => {
  profileForm.firstName = authStore.user?.firstName || ''
  profileForm.lastName = authStore.user?.lastName || ''
  profileForm.phoneNumber = authStore.user?.phoneNumber || ''
}

const handleSaveProfile = async () => {
  if (!profileForm.firstName.trim() || !profileForm.lastName.trim()) {
    profileError.value = 'نام و نام خانوادگی الزامی است.'
    return
  }

  profileSaving.value = true
  profileError.value = ''
  profileSuccess.value = ''

  try {
    await authStore.updateProfile({
      firstName: profileForm.firstName.trim(),
      lastName: profileForm.lastName.trim(),
      phoneNumber: profileForm.phoneNumber.trim() || undefined
    })
    profileSuccess.value = 'اطلاعات کاربری با موفقیت به‌روزرسانی شد.'
    isEditingProfile.value = false
  } catch (err: any) {
    profileError.value = err?.message || 'خطا در ذخیره اطلاعات کاربری.'
  } finally {
    profileSaving.value = false
  }
}

const loadAddresses = async () => {
  isLoadingAddresses.value = true
  try {
    const list = await api.get<CustomerAddressDto[]>('/api/v1/storefront/customer/addresses')
    addresses.value = list || []
  } catch {
    addresses.value = []
  } finally {
    isLoadingAddresses.value = false
  }
}

const handleAddAddress = async () => {
  if (!addressForm.fullName.trim() || !addressForm.phoneNumber.trim() || !addressForm.streetLine1.trim() || !addressForm.postalCode.trim()) {
    addressError.value = 'لطفاً تمامی فیلدهای ستاره‌دار آدرس را تکمیل فرمایید.'
    return
  }

  addressSaving.value = true
  addressError.value = ''

  try {
    await api.post<CustomerAddressDto>('/api/v1/storefront/customer/addresses', {
      title: addressForm.title,
      fullName: addressForm.fullName.trim(),
      phoneNumber: addressForm.phoneNumber.trim(),
      stateOrProvince: addressForm.stateOrProvince.trim(),
      city: addressForm.city.trim(),
      streetLine1: addressForm.streetLine1.trim(),
      streetLine2: addressForm.streetLine2.trim() || undefined,
      postalCode: addressForm.postalCode.trim(),
      isDefault: addressForm.isDefault
    })
    isAddingAddress.value = false
    // Reset address form
    addressForm.fullName = authStore.user?.firstName ? `${authStore.user.firstName} ${authStore.user.lastName}` : ''
    addressForm.phoneNumber = authStore.user?.phoneNumber || ''
    addressForm.streetLine1 = ''
    addressForm.streetLine2 = ''
    addressForm.postalCode = ''
    await loadAddresses()
  } catch (err: any) {
    addressError.value = err?.message || 'خطا در افزودن آدرس جدید.'
  } finally {
    addressSaving.value = false
  }
}

const handleSetDefaultAddress = async (id: string) => {
  try {
    await api.put(`/api/v1/storefront/customer/addresses/${id}/default`, {})
    await loadAddresses()
  } catch (err: any) {
    alert(err?.message || 'خطا در تغییر آدرس پیش‌فرض')
  }
}

const handleDeleteAddress = async (id: string) => {
  if (!confirm('آیا از حذف این آدرس اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/storefront/customer/addresses/${id}`)
    await loadAddresses()
  } catch (err: any) {
    alert(err?.message || 'خطا در حذف آدرس')
  }
}

const handleLogout = async () => {
  await authStore.logout()
  router.push('/')
}
</script>

<template>
  <div class="max-w-5xl mx-auto px-4 py-8 space-y-6">
    <h1 class="text-2xl font-black text-slate-800">حساب کاربری و دفترچه آدرس</h1>

    <div class="grid grid-cols-1 md:grid-cols-3 gap-6">
      <!-- Profile Navigation Sidebar -->
      <div class="bg-white p-5 rounded-3xl border border-slate-100 shadow-sm space-y-2 h-fit">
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
          اطلاعات حساب و آدرس‌ها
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

      <!-- Main Profile Column -->
      <div class="md:col-span-2 space-y-6">
        <!-- User Details Card -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-6">
          <div class="flex items-center justify-between pb-3 border-b border-slate-100">
            <h2 class="text-base font-extrabold text-slate-800">
              اطلاعات شخصی
            </h2>
            <button
              v-if="!isEditingProfile"
              @click="isEditingProfile = true; initProfileForm()"
              class="text-xs font-bold text-blue-600 hover:text-blue-700 bg-blue-50 px-3 py-1.5 rounded-lg transition"
            >
              ویرایش اطلاعات
            </button>
          </div>

          <p v-if="profileSuccess" class="text-xs text-emerald-600 bg-emerald-50 p-3 rounded-xl border border-emerald-200">
            {{ profileSuccess }}
          </p>
          <p v-if="profileError" class="text-xs text-red-600 bg-red-50 p-3 rounded-xl border border-red-200">
            {{ profileError }}
          </p>

          <!-- Edit Profile Form -->
          <form v-if="isEditingProfile" @submit.prevent="handleSaveProfile" class="space-y-4">
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">نام</label>
                <input
                  v-model="profileForm.firstName"
                  type="text"
                  required
                  class="w-full px-4 py-2.5 rounded-xl border border-slate-200 text-xs focus:ring-2 focus:ring-blue-500 focus:outline-none"
                />
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">نام خانوادگی</label>
                <input
                  v-model="profileForm.lastName"
                  type="text"
                  required
                  class="w-full px-4 py-2.5 rounded-xl border border-slate-200 text-xs focus:ring-2 focus:ring-blue-500 focus:outline-none"
                />
              </div>
            </div>

            <div>
              <label class="block text-xs font-bold text-slate-700 mb-1">شماره همراه</label>
              <input
                v-model="profileForm.phoneNumber"
                type="tel"
                placeholder="09121234567"
                class="w-full px-4 py-2.5 rounded-xl border border-slate-200 text-xs font-mono force-ltr text-right focus:ring-2 focus:ring-blue-500 focus:outline-none"
              />
            </div>

            <div class="flex items-center gap-3 pt-2">
              <button
                type="submit"
                :disabled="profileSaving"
                class="py-2.5 px-6 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl transition shadow-md disabled:opacity-50"
              >
                {{ profileSaving ? 'در حال ذخیره...' : 'ذخیره تغییرات' }}
              </button>
              <button
                type="button"
                @click="isEditingProfile = false"
                class="py-2.5 px-5 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition"
              >
                انصراف
              </button>
            </div>
          </form>

          <!-- Display Profile Info -->
          <div v-else class="grid grid-cols-1 sm:grid-cols-2 gap-6 text-xs">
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
        </div>

        <!-- Address Book Section -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-6">
          <div class="flex items-center justify-between pb-3 border-b border-slate-100">
            <div>
              <h2 class="text-base font-extrabold text-slate-800">
                دفترچه آدرس‌های تحویل
              </h2>
              <p class="text-xs text-slate-400 mt-0.5">آدرس‌های ثبت‌شده برای ارسال سریع سفارش‌ها</p>
            </div>
            <button
              v-if="!isAddingAddress"
              @click="isAddingAddress = true"
              class="text-xs font-bold text-white bg-blue-600 hover:bg-blue-700 px-4 py-2 rounded-xl shadow-md transition"
            >
              + افزودن آدرس جدید
            </button>
          </div>

          <!-- Add Address Form -->
          <form v-if="isAddingAddress" @submit.prevent="handleAddAddress" class="p-5 bg-blue-50/50 rounded-2xl border border-blue-100 space-y-4">
            <h3 class="text-xs font-extrabold text-blue-900">مشخصات آدرس جدید</h3>

            <p v-if="addressError" class="text-xs text-red-600 bg-red-50 p-3 rounded-xl border border-red-200">
              {{ addressError }}
            </p>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">عنوان (مانند: خانه، محل کار)</label>
                <input
                  v-model="addressForm.title"
                  type="text"
                  required
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">تحویل‌گیرنده *</label>
                <input
                  v-model="addressForm.fullName"
                  type="text"
                  required
                  placeholder="نام و نام خانوادگی"
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">شماره تماس *</label>
                <input
                  v-model="addressForm.phoneNumber"
                  type="tel"
                  required
                  placeholder="09121234567"
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs font-mono force-ltr text-right bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">استان *</label>
                <select
                  v-model="addressForm.stateOrProvince"
                  required
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                >
                  <option v-for="prov in IRAN_PROVINCES" :key="prov" :value="prov">
                    {{ prov }}
                  </option>
                </select>
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">شهر *</label>
                <input
                  v-model="addressForm.city"
                  type="text"
                  required
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">کد پستی (۱۰ رقمی) *</label>
                <input
                  v-model="addressForm.postalCode"
                  type="text"
                  required
                  placeholder="1234567890"
                  maxlength="10"
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs font-mono force-ltr text-right bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div class="sm:col-span-2">
                <label class="block text-xs font-bold text-slate-700 mb-1">نشانی دقیق پستی *</label>
                <input
                  v-model="addressForm.streetLine1"
                  type="text"
                  required
                  placeholder="خیابان، کوچه، پلاک"
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
              <div>
                <label class="block text-xs font-bold text-slate-700 mb-1">واحد / طبقه</label>
                <input
                  v-model="addressForm.streetLine2"
                  type="text"
                  placeholder="واحد ۳"
                  class="w-full px-3 py-2 rounded-xl border border-slate-200 text-xs bg-white focus:outline-none focus:ring-2 focus:ring-blue-500"
                />
              </div>
            </div>

            <div class="flex items-center gap-2">
              <input
                id="defaultCheck"
                v-model="addressForm.isDefault"
                type="checkbox"
                class="w-4 h-4 rounded text-blue-600 focus:ring-blue-500"
              />
              <label for="defaultCheck" class="text-xs text-slate-700 font-medium">به عنوان آدرس پیش‌فرض تحویل تنظیم شود</label>
            </div>

            <div class="flex items-center gap-3 pt-2">
              <button
                type="submit"
                :disabled="addressSaving"
                class="py-2.5 px-6 bg-blue-600 hover:bg-blue-700 text-white font-bold text-xs rounded-xl shadow transition disabled:opacity-50"
              >
                {{ addressSaving ? 'در حال ثبت...' : 'ثبت آدرس' }}
              </button>
              <button
                type="button"
                @click="isAddingAddress = false"
                class="py-2.5 px-4 bg-slate-200 hover:bg-slate-300 text-slate-700 font-bold text-xs rounded-xl transition"
              >
                انصراف
              </button>
            </div>
          </form>

          <!-- Address List -->
          <div v-if="isLoadingAddresses" class="py-8 text-center text-xs text-slate-400">
            در حال بارگذاری آدرس‌ها...
          </div>
          <div v-else-if="addresses.length === 0" class="text-center py-8 bg-slate-50 rounded-2xl border border-dashed border-slate-200 text-xs text-slate-500">
            هنوز آدرسی در دفترچه آدرس شما ثبت نشده است. با کلیک روی دکمه «افزودن آدرس جدید» اولین آدرس خود را ثبت نمایید.
          </div>
          <div v-else class="space-y-3">
            <div
              v-for="addr in addresses"
              :key="addr.id"
              class="p-4 rounded-2xl border transition"
              :class="[addr.isDefault ? 'border-blue-300 bg-blue-50/20 shadow-sm' : 'border-slate-100 bg-white hover:border-slate-200']"
            >
              <div class="flex items-start justify-between gap-4">
                <div>
                  <div class="flex items-center gap-2 mb-1">
                    <span class="font-extrabold text-xs text-slate-800">{{ addr.title }}</span>
                    <span
                      v-if="addr.isDefault"
                      class="px-2 py-0.5 text-[10px] font-bold bg-blue-100 text-blue-700 rounded-full"
                    >
                      پیش‌فرض
                    </span>
                  </div>
                  <p class="text-xs text-slate-600 leading-relaxed font-medium">
                    {{ addr.stateOrProvince }}، {{ addr.city }}، {{ addr.streetLine1 }} {{ addr.streetLine2 ? ` - ${addr.streetLine2}` : '' }}
                  </p>
                  <div class="flex items-center gap-4 mt-2 text-[11px] text-slate-400">
                    <span>تحویل‌گیرنده: <strong>{{ addr.fullName }}</strong></span>
                    <span>شماره تماس: <strong class="font-mono">{{ addr.phoneNumber }}</strong></span>
                    <span>کد پستی: <strong class="font-mono">{{ addr.postalCode }}</strong></span>
                  </div>
                </div>

                <div class="flex items-center gap-2 shrink-0">
                  <button
                    v-if="!addr.isDefault"
                    @click="handleSetDefaultAddress(addr.id)"
                    class="text-[11px] text-blue-600 hover:underline font-bold"
                  >
                    پیش‌فرض شود
                  </button>
                  <button
                    @click="handleDeleteAddress(addr.id)"
                    class="text-[11px] text-red-600 hover:underline font-bold"
                  >
                    حذف
                  </button>
                </div>
              </div>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
