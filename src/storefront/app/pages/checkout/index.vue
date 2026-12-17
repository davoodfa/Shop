<script setup lang="ts">
import type { CheckoutEstimateDto, CustomerAddressDto, OrderConfirmationDto, ShippingMethodDto } from '~/types/api'

const cartStore = useCartStore()
const authStore = useAuthStore()
const api = useApi()
const router = useRouter()
const { setPageSeo } = useSeo()
const { currencyUnit } = useStoreSettings()

setPageSeo({
  title: 'تکمیل سفارش و پرداخت',
  description: 'ثبت آدرس و انتخاب روش ارسال جهت نهایی‌سازی سفارش',
  noindex: true
})

// Address Book State
const addresses = ref<CustomerAddressDto[]>([])
const isLoadingAddresses = ref(false)
const selectedAddressId = ref<string>('custom')
const showNewAddressModal = ref(false)
const isSavingNewAddress = ref(false)
const newAddressError = ref('')

const newAddressForm = reactive({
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

// Address Form
const form = reactive({
  firstName: authStore.user?.firstName || '',
  lastName: authStore.user?.lastName || '',
  phoneNumber: authStore.user?.phoneNumber || '',
  country: 'Iran',
  province: 'تهران',
  city: 'تهران',
  postalCode: '',
  streetAddress: '',
  unit: '',
  customerNotes: ''
})

const IRAN_PROVINCES = [
  'تهران', 'اصفهان', 'فارس', 'خراسان رضوی', 'آذربایجان شرقی', 'آذربایجان غربی',
  'البرز', 'قم', 'گیلان', 'مازندران', 'گلستان', 'خوزستان', 'کرمان', 'کرمانشاه',
  'همدان', 'قزوین', 'زنجان', 'اردبیل', 'کردستان', 'لرستان', 'مرکزی', 'سمنان',
  'یزد', 'هرمزگان', 'بوشهر', 'سیستان و بلوچستان', 'خراسان شمالی', 'خراسان جنوبی',
  'چهارمحال و بختیاری', 'کهگیلویه و بویراحمد', 'ایلام'
]

const shippingMethods = ref<ShippingMethodDto[]>([])
const shippingMethodFees = ref<Record<string, number>>({})
const selectedShippingMethodId = ref<string>('')
interface GatewayOption {
  name: string
  displayName: string
  description: string
  isActive: boolean
  isSandbox?: boolean
}

const paymentGateways = ref<GatewayOption[]>([])
const selectedGatewayName = ref<string>('')
const isLoadingGateways = ref(false)
const gatewayLoadError = ref('')

// Prefer a live gateway as the default selection so shoppers do not accidentally
// land on a sandbox gateway when a real one is available.
const defaultGatewayName = () => {
  const live = paymentGateways.value.find(g => !g.isSandbox)
  return (live || paymentGateways.value[0])?.name || ''
}

const isSandboxGateway = (gateway?: GatewayOption | null) =>
  Boolean(gateway && (gateway.isSandbox || gateway.name === 'Fake'))

const selectedGateway = computed(() =>
  paymentGateways.value.find(g => g.name === selectedGatewayName.value) || null)

const isSelectedGatewaySandbox = computed(() => isSandboxGateway(selectedGateway.value))
const estimate = ref<CheckoutEstimateDto | null>(null)
const isEstimating = ref(false)
const isSubmitting = ref(false)
const submitError = ref('')

const loadPaymentGateways = async () => {
  isLoadingGateways.value = true
  gatewayLoadError.value = ''
  try {
    const providers = await api.get<GatewayOption[]>('/api/v1/storefront/payments/providers')
    paymentGateways.value = (providers || []).filter(p => p.isActive)
    if (paymentGateways.value.length > 0) {
      if (!paymentGateways.value.some(g => g.name === selectedGatewayName.value)) {
        selectedGatewayName.value = defaultGatewayName()
      }
    } else {
      selectedGatewayName.value = ''
    }
  } catch (err: any) {
    paymentGateways.value = []
    selectedGatewayName.value = ''
    gatewayLoadError.value = 'خطا در برقراری ارتباط و دریافت درگاه‌های پرداخت فعال.'
  } finally {
    isLoadingGateways.value = false
  }
}

onMounted(async () => {
  await cartStore.fetchCart()
  if (!cartStore.cart || cartStore.cart.items.length === 0) {
    router.replace('/cart')
    return
  }

  // Load Payment Gateways
  await loadPaymentGateways()

  // Load Shipping Methods
  try {
    const methods = await api.get<ShippingMethodDto[]>('/api/v1/storefront/shipping-methods')
    shippingMethods.value = methods || []
    if (methods?.length > 0) {
      selectedShippingMethodId.value = methods[0].id
    }
  } catch {
    // Fallback if not configured
  }

  // Load User Addresses if authenticated
  if (authStore.isAuthenticated) {
    await loadUserAddresses()
  } else {
    // Default guest fallback
    form.firstName = authStore.user?.firstName || ''
    form.lastName = authStore.user?.lastName || ''
    form.phoneNumber = authStore.user?.phoneNumber || ''
  }

  await updateEstimate()
})

const loadUserAddresses = async () => {
  isLoadingAddresses.value = true
  try {
    const res = await api.get<CustomerAddressDto[]>('/api/v1/storefront/customer/addresses')
    addresses.value = res || []
    if (addresses.value.length > 0) {
      const defaultAddr = addresses.value.find(a => a.isDefault) || addresses.value[0]
      applySelectedAddress(defaultAddr)
    }
  } catch {
    addresses.value = []
  } finally {
    isLoadingAddresses.value = false
  }
}

const applySelectedAddress = (addr: CustomerAddressDto) => {
  selectedAddressId.value = addr.id
  
  // Split fullName to firstName and lastName
  const nameParts = (addr.fullName || '').trim().split(' ')
  form.firstName = nameParts[0] || authStore.user?.firstName || ''
  form.lastName = nameParts.slice(1).join(' ') || authStore.user?.lastName || ''
  form.phoneNumber = addr.phoneNumber || authStore.user?.phoneNumber || ''
  form.country = addr.country || 'Iran'
  form.province = addr.stateOrProvince || 'تهران'
  form.city = addr.city || 'تهران'
  form.postalCode = addr.postalCode || ''
  form.streetAddress = addr.streetLine1 || ''
  form.unit = addr.streetLine2 || ''

  updateEstimate()
}

const onSelectSavedAddress = (addr: CustomerAddressDto) => {
  applySelectedAddress(addr)
}

const onSelectManualAddress = () => {
  selectedAddressId.value = 'custom'
  // Keep existing values or reset if needed
  updateEstimate()
}

const openNewAddressModal = () => {
  newAddressForm.fullName = authStore.user?.firstName ? `${authStore.user.firstName} ${authStore.user.lastName}`.trim() : ''
  newAddressForm.phoneNumber = authStore.user?.phoneNumber || ''
  newAddressForm.stateOrProvince = 'تهران'
  newAddressForm.city = 'تهران'
  newAddressForm.streetLine1 = ''
  newAddressForm.streetLine2 = ''
  newAddressForm.postalCode = ''
  newAddressForm.isDefault = addresses.value.length === 0
  newAddressError.value = ''
  showNewAddressModal.value = true
}

const handleSaveNewAddress = async () => {
  if (!newAddressForm.fullName.trim() || !newAddressForm.phoneNumber.trim() || !newAddressForm.streetLine1.trim() || !newAddressForm.postalCode.trim()) {
    newAddressError.value = 'لطفاً نام، شماره تماس، کد پستی و آدرس را تکمیل فرمایید.'
    return
  }

  isSavingNewAddress.value = true
  newAddressError.value = ''

  try {
    const created = await api.post<CustomerAddressDto>('/api/v1/storefront/customer/addresses', {
      title: newAddressForm.title,
      fullName: newAddressForm.fullName.trim(),
      phoneNumber: newAddressForm.phoneNumber.trim(),
      stateOrProvince: newAddressForm.stateOrProvince.trim(),
      city: newAddressForm.city.trim(),
      streetLine1: newAddressForm.streetLine1.trim(),
      streetLine2: newAddressForm.streetLine2.trim() || undefined,
      postalCode: newAddressForm.postalCode.trim(),
      isDefault: newAddressForm.isDefault
    })

    if (created) {
      showNewAddressModal.value = false
      await loadUserAddresses()
      applySelectedAddress(created)
    }
  } catch (err: any) {
    newAddressError.value = err?.message || 'خطا در ثبت آدرس جدید.'
  } finally {
    isSavingNewAddress.value = false
  }
}

const refreshShippingMethodFees = async () => {
  if (shippingMethods.value.length === 0) return
  const discountedSubtotal = Math.max(0, (cartStore.cart?.subtotal || 0) - (cartStore.cart?.discountAmount || 0))
  const addressPayload = {
    firstName: form.firstName || 'Guest',
    lastName: form.lastName || 'User',
    phoneNumber: form.phoneNumber || '09000000000',
    country: form.country || 'Iran',
    province: form.province,
    city: form.city,
    postalCode: form.postalCode || '1000000000',
    streetAddress: form.streetAddress || 'Standard'
  }

  try {
    const results = await Promise.all(
      shippingMethods.value.map(async (m) => {
        try {
          const fee = await api.post<number>('/api/v1/storefront/shipping-methods/calculate', {
            shippingMethodId: m.id,
            address: addressPayload,
            subtotal: discountedSubtotal,
            weightKg: 0
          })
          return { id: m.id, fee: typeof fee === 'number' ? fee : m.cost }
        } catch {
          return { id: m.id, fee: m.cost }
        }
      })
    )
    const map: Record<string, number> = {}
    for (const r of results) {
      map[r.id] = r.fee
    }
    shippingMethodFees.value = map
  } catch {
    // Keep existing fees
  }
}

const updateEstimate = async () => {
  if (!selectedShippingMethodId.value) return
  isEstimating.value = true
  try {
    const [data] = await Promise.all([
      api.post<CheckoutEstimateDto>('/api/v1/storefront/checkout/estimate', {
        guestId: cartStore.guestIdCookie,
        shippingMethodId: selectedShippingMethodId.value,
        country: form.country,
        province: form.province,
        city: form.city,
        postalCode: form.postalCode
      }),
      refreshShippingMethodFees()
    ])
    estimate.value = data
  } catch {
    await cartStore.fetchCart()
    if (!cartStore.cart || cartStore.cart.items.length === 0) {
      router.replace('/cart')
    }
  } finally {
    isEstimating.value = false
  }
}

watch(() => selectedShippingMethodId.value, () => {
  updateEstimate()
})

watch(() => form.province, () => {
  updateEstimate()
})

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)

const handlePlaceOrder = async () => {
  if (!selectedShippingMethodId.value) {
    submitError.value = 'لطفاً روش ارسال را انتخاب نمایید.'
    return
  }

  if (!form.firstName.trim() || !form.lastName.trim() || !form.phoneNumber.trim() || !form.streetAddress.trim()) {
    submitError.value = 'لطفاً اطلاعات تحویل‌گیرنده و آدرس را به صورت کامل وارد نمایید.'
    return
  }

  isSubmitting.value = true
  submitError.value = ''

  try {
    const idempotencyKey = `ord-${Date.now()}-${Math.random().toString(36).substring(2, 9)}`

    // 1. Create order from cart
    const orderConfirmation = await api.post<OrderConfirmationDto>('/api/v1/storefront/checkout/order', {
      guestId: cartStore.guestIdCookie,
      shippingMethodId: selectedShippingMethodId.value,
      shippingAddress: {
        firstName: form.firstName,
        lastName: form.lastName,
        phoneNumber: form.phoneNumber,
        country: form.country,
        province: form.province,
        city: form.city,
        postalCode: form.postalCode,
        streetAddress: form.streetAddress,
        unit: form.unit
      },
      customerNotes: form.customerNotes,
      idempotencyKey
    })

    // 2. Initiate Payment with selected gateway
    if (!selectedGatewayName.value || paymentGateways.value.length === 0) {
      submitError.value = 'لطفاً یک درگاه پرداخت فعال برای تکمیل سفارش انتخاب کنید.'
      isSubmitting.value = false
      return
    }

    const chosenProvider = selectedGatewayName.value
    // Keep the callback URL free of query parameters: gateways append their own
    // parameters (e.g. Zibal sends trackId/success/status/orderId) and a pre-existing
    // query string can produce duplicated or broken parameters. The provider travels
    // in the path, and order data is resolved from the server-side verification.
    const callbackUrl = `${window.location.origin}/checkout/callback/${encodeURIComponent(chosenProvider)}`

    const initRes = await api.post<{ paymentId: string; authority: string; paymentUrl: string; redirectUrl: string }>(
      `/api/v1/storefront/payments/orders/${orderConfirmation.orderId}/initiate`,
      {
        providerName: chosenProvider,
        callbackUrl
      }
    )

    // Cart is intentionally preserved here! It will be cleared on the callback page only after server confirms successful payment.

    // 3. Redirect to bank gateway if external URL or simulated callback
    const targetUrl = initRes.paymentUrl || initRes.redirectUrl
    if (targetUrl && (targetUrl.startsWith('http://') || targetUrl.startsWith('https://'))) {
      window.location.href = targetUrl
      return
    }

    // Fallback direct redirect for local mock/testing. Only a sandbox gateway may
    // assert a simulated "OK" status; for anything else the status stays unknown and
    // is resolved by server-to-server verification.
    const query: Record<string, string> = {
      authority: initRes.authority,
      provider: chosenProvider,
      orderId: orderConfirmation.orderId,
      orderNumber: orderConfirmation.orderNumber
    }
    if (isSelectedGatewaySandbox.value) {
      query.status = 'OK'
    }

    router.push({ path: '/checkout/callback', query })
  } catch (err: any) {
    submitError.value = err?.message || 'خطا در ثبت سفارش. لطفاً موجودی و اطلاعات وارد شده را بررسی کنید.'
  } finally {
    isSubmitting.value = false
  }
}
</script>

<template>
  <div class="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8 space-y-6">
    <h1 class="text-2xl font-bold text-slate-800">تکمیل اطلاعات ارسال و پرداخت</h1>

    <div class="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
      <!-- Address & Shipping Form (Cols 8) -->
      <div class="lg:col-span-8 space-y-6">
        
        <!-- Saved Addresses Section (If user is logged in) -->
        <div v-if="authStore.isAuthenticated" class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-5">
          <div class="flex items-center justify-between pb-3 border-b border-slate-100">
            <h2 class="text-base font-bold text-slate-800 flex items-center gap-2">
              <svg class="w-5 h-5 text-emerald-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
              </svg>
              <span>انتخاب از دفترچه آدرس‌ها</span>
            </h2>
            <button
              @click="openNewAddressModal"
              type="button"
              class="inline-flex items-center gap-1.5 px-3 py-1.5 bg-emerald-50 hover:bg-emerald-100 text-emerald-700 font-bold text-xs rounded-xl transition"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M12 4v16m8-8H4" />
              </svg>
              <span>افزودن آدرس جدید</span>
            </button>
          </div>

          <!-- Loading state -->
          <div v-if="isLoadingAddresses" class="text-center py-4 text-xs text-slate-400">
            در حال بارگذاری آدرس‌های شما...
          </div>

          <!-- Empty addresses state -->
          <div v-else-if="addresses.length === 0" class="p-4 bg-slate-50 border border-dashed border-slate-200 rounded-2xl text-xs text-slate-500 text-center">
            آدرسی در حساب کاربری شما یافت نشد. می‌توانید یک آدرس جدید ثبت کنید یا فرم زیر را تکمیل نمایید.
          </div>

          <!-- List of addresses -->
          <div v-else class="grid grid-cols-1 sm:grid-cols-2 gap-3.5">
            <div
              v-for="addr in addresses"
              :key="addr.id"
              @click="onSelectSavedAddress(addr)"
              class="relative p-4 rounded-2xl border cursor-pointer transition flex flex-col justify-between"
              :class="[
                selectedAddressId === addr.id
                  ? 'border-emerald-600 bg-emerald-50/40 ring-1 ring-emerald-600 shadow-sm'
                  : 'border-slate-200 hover:border-slate-300 bg-white'
              ]"
            >
              <div class="space-y-2">
                <div class="flex items-center justify-between">
                  <span class="inline-flex items-center gap-1.5 font-bold text-xs text-slate-800">
                    <span class="w-2.5 h-2.5 rounded-full" :class="selectedAddressId === addr.id ? 'bg-emerald-600' : 'bg-slate-300'"></span>
                    {{ addr.title || 'آدرس تحویل' }}
                  </span>
                  <span v-if="addr.isDefault" class="px-2 py-0.5 bg-slate-100 text-slate-600 text-[10px] rounded-md font-medium">پیش‌فرض</span>
                </div>
                <p class="text-xs text-slate-600 line-clamp-2 leading-relaxed">
                  {{ addr.stateOrProvince }}، {{ addr.city }}، {{ addr.streetLine1 }}
                  <span v-if="addr.streetLine2"> - {{ addr.streetLine2 }}</span>
                </p>
              </div>

              <div class="pt-3 mt-3 border-t border-slate-100 flex items-center justify-between text-[11px] text-slate-500">
                <span>تحویل‌گیرنده: {{ addr.fullName }}</span>
                <span class="font-mono force-ltr">{{ addr.phoneNumber }}</span>
              </div>
            </div>

            <!-- Custom / Manual Option -->
            <div
              @click="onSelectManualAddress"
              class="p-4 rounded-2xl border cursor-pointer transition flex items-center justify-center gap-2 border-dashed"
              :class="[
                selectedAddressId === 'custom'
                  ? 'border-emerald-600 bg-emerald-50/40 text-emerald-800 ring-1 ring-emerald-600 font-bold'
                  : 'border-slate-300 hover:border-slate-400 bg-slate-50/50 text-slate-600'
              ]"
            >
              <svg class="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M11 5H6a2 2 0 00-2 2v11a2 2 0 002 2h11a2 2 0 002-2v-5m-1.414-9.414a2 2 0 112.828 2.828L11.828 15H9v-2.828l8.586-8.586z" />
              </svg>
              <span class="text-xs">وارد کردن دستی مشخصات آدرس</span>
            </div>
          </div>
        </div>

        <!-- Address Details Form -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-6">
          <h2 class="text-base font-bold text-slate-800 pb-3 border-b border-slate-100 flex items-center gap-2">
            <svg class="w-5 h-5 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z" />
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M15 11a3 3 0 11-6 0 3 3 0 016 0z" />
            </svg>
            <span>مشخصات و آدرس دقیق ارسال سفارش</span>
          </h2>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">نام تحویل‌گیرنده:</label>
              <input
                v-model="form.firstName"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">نام خانوادگی:</label>
              <input
                v-model="form.lastName"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">شماره تماس همراه:</label>
              <input
                v-model="form.phoneNumber"
                type="text"
                required
                placeholder="09123456789"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">کد پستی (۱۰ رقمی):</label>
              <input
                v-model="form.postalCode"
                type="text"
                required
                @blur="updateEstimate"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">استان:</label>
              <select
                v-model="form.province"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              >
                <option v-if="form.province && !IRAN_PROVINCES.includes(form.province)" :value="form.province">
                  {{ form.province }}
                </option>
                <option v-for="prov in IRAN_PROVINCES" :key="prov" :value="prov">
                  {{ prov }}
                </option>
              </select>
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">شهر:</label>
              <input
                v-model="form.city"
                type="text"
                required
                @blur="updateEstimate"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-700 mb-1">آدرس کامل پستی:</label>
              <textarea
                v-model="form.streetAddress"
                rows="2"
                required
                placeholder="نام خیابان، کوچه، پلاک، طبقه و واحد"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              ></textarea>
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-bold text-slate-700 mb-1">یادداشت برای سفارش (اختیاری):</label>
              <input
                v-model="form.customerNotes"
                type="text"
                placeholder="مثلاً: تحویل به لابی من یا زنگ شماره ۳"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
          </div>
        </div>

        <!-- Shipping Methods Card -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-4">
          <div class="flex items-center justify-between pb-3 border-b border-slate-100">
            <h2 class="text-base font-extrabold text-slate-800 flex items-center gap-2">
              <svg class="w-5 h-5 text-blue-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M13 16V6a1 1 0 00-1-1H4a1 1 0 00-1 1v10a1 1 0 001 1h1m8-1a1 1 0 01-1 1H9m4-1V8a1 1 0 011-1h2.586a1 1 0 01.707.293l3.414 3.414a1 1 0 01.293.707V16a1 1 0 01-1 1h-1m-6-1a1 1 0 001 1h1M5 17a2 2 0 104 0m-4 0a2 2 0 114 0m6 0a2 2 0 104 0m-4 0a2 2 0 114 0" />
              </svg>
              <span>روش ارسال سفارش</span>
            </h2>
            <span v-if="isEstimating" class="text-xs text-blue-600 flex items-center gap-1.5 animate-pulse">
              <svg class="w-3.5 h-3.5 animate-spin" fill="none" viewBox="0 0 24 24">
                <circle class="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" stroke-width="4"></circle>
                <path class="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8V0C5.373 0 0 5.373 0 12h4zm2 5.291A7.962 7.962 0 014 12H0c0 3.042 1.135 5.824 3 7.938l3-2.647z"></path>
              </svg>
              <span>در حال به‌روزرسانی نرخ ارسال...</span>
            </span>
          </div>

          <div class="space-y-3">
            <label
              v-for="method in shippingMethods"
              :key="method.id"
              class="flex items-center justify-between p-4 rounded-2xl border cursor-pointer transition"
              :class="[
                selectedShippingMethodId === method.id
                  ? 'border-blue-600 bg-blue-50/50 shadow-sm'
                  : 'border-slate-200 hover:border-slate-300 bg-white'
              ]"
            >
              <div class="flex items-center gap-3">
                <input
                  type="radio"
                  :value="method.id"
                  v-model="selectedShippingMethodId"
                  class="text-blue-600 focus:ring-blue-500"
                />
                <div>
                  <h4 class="text-sm font-bold text-slate-800">{{ method.name }}</h4>
                  <p v-if="method.description" class="text-xs text-slate-500 mt-0.5">{{ method.description }}</p>
                </div>
              </div>
              <div class="text-xs font-bold text-slate-700">
                <span v-if="selectedShippingMethodId === method.id && estimate">
                  <span v-if="estimate.shippingFee === 0" class="text-emerald-600">رایگان</span>
                  <span v-else>{{ formatPrice(estimate.shippingFee) }} {{ currencyUnit }}</span>
                </span>
                <span v-else-if="shippingMethodFees[method.id] !== undefined">
                  <span v-if="shippingMethodFees[method.id] === 0" class="text-emerald-600">رایگان</span>
                  <span v-else>{{ formatPrice(shippingMethodFees[method.id]) }} {{ currencyUnit }}</span>
                </span>
                <span v-else>
                  <span v-if="method.cost === 0" class="text-emerald-600">رایگان</span>
                  <span v-else>{{ formatPrice(method.cost) }} {{ currencyUnit }}</span>
                </span>
              </div>
            </label>
          </div>
        </div>

        <!-- Payment Gateway Selection Section -->
        <div class="bg-white p-6 sm:p-8 rounded-3xl border border-slate-100 shadow-sm space-y-4">
          <div class="flex items-center justify-between pb-3 border-b border-slate-100">
            <h2 class="text-base font-extrabold text-slate-800 flex items-center gap-2">
              <svg class="w-5 h-5 text-emerald-600" fill="none" stroke="currentColor" viewBox="0 0 24 24">
                <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M3 10h18M7 15h1m4 0h1m-7 4h12a3 3 0 003-3V8a3 3 0 00-3-3H6a3 3 0 00-3 3v8a3 3 0 003 3z" />
              </svg>
              <span>انتخاب درگاه پرداخت آنلاین</span>
            </h2>
          </div>

          <!-- Loading State -->
          <div v-if="isLoadingGateways" class="py-8 text-center space-y-2">
            <LoadingSpinner />
            <p class="text-xs text-slate-500">در حال دریافت فهرست درگاه‌های پرداخت فعال...</p>
          </div>

          <!-- Gateway Load Error -->
          <div v-else-if="gatewayLoadError" class="p-4 bg-red-50 border border-red-200 rounded-2xl flex items-center justify-between flex-wrap gap-2 text-xs text-red-700">
            <span>{{ gatewayLoadError }}</span>
            <button
              type="button"
              @click="loadPaymentGateways"
              class="px-3 py-1.5 bg-red-600 hover:bg-red-700 text-white rounded-lg font-bold text-xs transition"
            >
              تلاش مجدد
            </button>
          </div>

          <!-- Empty Gateways Warning -->
          <div v-else-if="paymentGateways.length === 0" class="p-4 bg-amber-50 border border-amber-200 rounded-2xl text-xs text-amber-800 space-y-2">
            <p class="font-bold">در حال حاضر هیچ درگاه پرداخت آنلاینی فعال نیست.</p>
            <p class="text-[11px] text-amber-700">امکان ثبت و پرداخت سفارش موقتاً مقدور نمی‌باشد. لطفاً با پشتیبانی فروشگاه تماس حاصل فرمایید.</p>
            <button
              type="button"
              @click="loadPaymentGateways"
              class="px-3 py-1 bg-amber-600 hover:bg-amber-700 text-white rounded-lg font-bold text-xs transition mt-1"
            >
              بررسی مجدد درگاه‌ها
            </button>
          </div>

          <!-- Gateways List -->
          <div v-else class="space-y-3">
            <label
              v-for="gateway in paymentGateways"
              :key="gateway.name"
              class="flex items-center justify-between p-4 rounded-2xl border cursor-pointer transition"
              :class="[
                selectedGatewayName === gateway.name
                  ? 'border-emerald-600 bg-emerald-50/40 shadow-sm'
                  : 'border-slate-200 hover:border-slate-300 bg-white'
              ]"
            >
              <div class="flex items-center gap-3">
                <input
                  type="radio"
                  :value="gateway.name"
                  v-model="selectedGatewayName"
                  class="text-emerald-600 focus:ring-emerald-500"
                />
                <div>
                  <h4 class="text-sm font-bold text-slate-800 flex items-center gap-2">
                    {{ gateway.displayName }}
                    <span v-if="gateway.name === 'zibal'" class="px-2 py-0.5 bg-emerald-100 text-emerald-700 text-[10px] rounded-full font-bold">
                      پیشنهادی
                    </span>
                    <span v-if="isSandboxGateway(gateway)" class="px-2 py-0.5 bg-amber-100 text-amber-800 text-[10px] rounded-full font-bold">
                      محیط آزمایشی (تست)
                    </span>
                  </h4>
                  <p v-if="gateway.description" class="text-xs text-slate-500 mt-0.5">{{ gateway.description }}</p>
                </div>
              </div>
              <div class="text-xs font-bold text-slate-500">
                شاپرک / شتاب
              </div>
            </label>
          </div>

          <!-- Sandbox warning for the selected gateway -->
          <div
            v-if="!isLoadingGateways && !gatewayLoadError && isSelectedGatewaySandbox"
            class="p-3 bg-amber-50 border border-amber-200 rounded-2xl text-[11px] text-amber-800 font-medium"
          >
            درگاه انتخاب‌شده در حالت «محیط آزمایشی (سندباکس)» است و پرداخت واقعی انجام نمی‌شود؛ این گزینه فقط برای تست فروشگاه است.
          </div>
        </div>
      </div>

      <!-- Financial Breakdown Sidebar (Cols 4) -->
      <div class="lg:col-span-4 bg-white p-6 rounded-3xl border border-slate-100 shadow-sm space-y-4 sticky top-6">
        <h3 class="text-base font-extrabold text-slate-800 pb-3 border-b border-slate-100">
          صورتحساب سفارش
        </h3>

        <!-- Blocking Issues Alert -->
        <div v-if="estimate && !estimate.canProceedToOrder && estimate.blockingIssues && estimate.blockingIssues.length > 0" 
             class="p-3 bg-red-50 border border-red-200 rounded-2xl space-y-1.5">
          <div class="flex items-center gap-2 text-red-800 font-bold text-xs">
            <svg class="w-4 h-4 flex-shrink-0" fill="currentColor" viewBox="0 0 20 20">
              <path fill-rule="evenodd" d="M10 18a8 8 0 100-16 8 8 0 000 16zM8.707 7.293a1 1 0 00-1.414 1.414L8.586 10l-1.293 1.293a1 1 0 101.414 1.414L10 11.414l1.293 1.293a1 1 0 001.414-1.414L11.414 10l1.293-1.293a1 1 0 00-1.414-1.414L10 8.586 8.707 7.293z" clip-rule="evenodd" />
            </svg>
            سفارش قابل تکمیل نیست:
          </div>
          <ul class="text-[11px] text-red-700 space-y-1 mr-5 list-disc">
            <li v-for="issue in estimate.blockingIssues" :key="issue">{{ issue }}</li>
          </ul>
        </div>

        <!-- Item Stock Status (from estimate) -->
        <div v-if="estimate && estimate.items && estimate.items.length > 0" class="space-y-2 max-h-48 overflow-y-auto pr-1">
          <div class="text-xs font-bold text-slate-600 uppercase tracking-wide mb-1">اقلام سفارش:</div>
          <div 
            v-for="item in estimate.items" 
            :key="item.productVariantId" 
            class="flex flex-col gap-1 p-2 rounded-xl bg-slate-50 text-xs"
          >
            <div class="flex justify-between items-center">
              <span class="font-medium text-slate-800 truncate pr-2">{{ item.productName }}</span>
              <span class="font-bold text-slate-900">{{ formatPrice(item.lineTotal) }} {{ currencyUnit }}</span>
            </div>
            <div class="flex items-center justify-between">
              <span class="text-slate-500">تعداد: {{ item.quantity }} × {{ formatPrice(item.unitPrice) }} {{ currencyUnit }}</span>
              <span 
                class="inline-flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-bold"
                :class="item.isAvailable ? 'bg-emerald-50 text-emerald-700' : 'bg-red-50 text-red-700'"
              >
                <span class="w-1.5 h-1.5 rounded-full" :class="item.isAvailable ? 'bg-emerald-500' : 'bg-red-500'"></span>
                {{ item.isAvailable ? `موجود (${item.availableStock} عدد)` : `ناموجود (${item.availableStock} عدد)` }}
              </span>
            </div>
          </div>
        </div>

        <div class="space-y-3 text-xs text-slate-600">
          <div class="flex justify-between">
            <span>مبلغ کالاها:</span>
            <span class="font-bold text-slate-800">{{ formatPrice(estimate?.subtotal || cartStore.cart?.subtotal || 0) }} {{ currencyUnit }}</span>
          </div>

          <div v-if="(estimate?.discountAmount || cartStore.cart?.discountAmount || 0) > 0" class="flex justify-between text-red-600">
            <span>تخفیف:</span>
            <span class="font-bold">- {{ formatPrice(estimate?.discountAmount || cartStore.cart?.discountAmount || 0) }} {{ currencyUnit }}</span>
          </div>

          <div class="flex justify-between">
            <span>هزینه ارسال ({{ form.province }}):</span>
            <span class="font-bold text-slate-800">
              <span v-if="estimate && estimate.shippingFee === 0" class="text-emerald-600">رایگان</span>
              <span v-else>{{ formatPrice(estimate?.shippingFee ?? 0) }} {{ currencyUnit }}</span>
            </span>
          </div>

          <div v-if="(estimate?.taxAmount || 0) > 0" class="flex justify-between">
            <span>مالیات و عوارض:</span>
            <span class="font-bold text-slate-800">{{ formatPrice(estimate?.taxAmount || 0) }} {{ currencyUnit }}</span>
          </div>

          <div class="pt-3 border-t border-slate-100 flex justify-between items-baseline text-sm">
            <span class="font-extrabold text-slate-800">مبلغ نهایی:</span>
            <div class="text-left">
              <span class="text-xl font-black text-slate-900 font-price">{{ formatPrice(estimate?.totalAmount || cartStore.cart?.finalTotal || 0) }}</span>
              <span class="text-xs text-slate-500 mr-1">{{ currencyUnit }}</span>
            </div>
          </div>
        </div>

        <!-- Error Message -->
        <p v-if="submitError" class="p-3 bg-red-50 border border-red-200 text-red-700 text-xs rounded-xl">
          {{ submitError }}
        </p>

        <!-- Place Order Button -->
        <button
          @click="handlePlaceOrder"
          :disabled="isSubmitting || !selectedShippingMethodId || !selectedGatewayName || paymentGateways.length === 0 || (estimate && !estimate.canProceedToOrder)"
          class="w-full py-4 px-6 bg-emerald-600 hover:bg-emerald-700 disabled:bg-slate-300 text-white font-extrabold text-sm rounded-2xl shadow-lg shadow-emerald-600/20 transition flex items-center justify-center gap-2"
        >
          <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
            <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M5 13l4 4L19 7" />
          </svg>
          <span>{{ isSubmitting ? 'در حال ثبت سفارش...' : 'تأیید و پرداخت اینترنتی' }}</span>
        </button>

        <p class="text-[11px] text-slate-400 text-center leading-normal">
          با کلیک بر روی پرداخت، به درگاه امن بانکی شاپرک هدایت خواهید شد.
        </p>
      </div>
    </div>

    <!-- New Address Modal -->
    <div
      v-if="showNewAddressModal"
      class="fixed inset-0 z-50 bg-slate-900/40 backdrop-blur-sm flex items-center justify-center p-4"
    >
      <div class="bg-white rounded-3xl p-6 sm:p-8 max-w-lg w-full shadow-2xl border border-slate-100 space-y-4">
        <div class="flex items-center justify-between pb-3 border-b border-slate-100">
          <h3 class="text-sm font-bold text-slate-800">افزودن آدرس جدید</h3>
          <button @click="showNewAddressModal = false" class="text-slate-400 hover:text-slate-600">
            <svg class="w-5 h-5" fill="none" stroke="currentColor" viewBox="0 0 24 24">
              <path stroke-linecap="round" stroke-linejoin="round" stroke-width="2" d="M6 18L18 6M6 6l12 12" />
            </svg>
          </button>
        </div>

        <form @submit.prevent="handleSaveNewAddress" class="space-y-4">
          <div v-if="newAddressError" class="p-3 bg-red-50 border border-red-200 text-red-700 text-xs rounded-xl">
            {{ newAddressError }}
          </div>

          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">عنوان آدرس (مثل: منزل، محل کار) *</label>
              <input
                v-model="newAddressForm.title"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">نام کامل تحویل‌گیرنده *</label>
              <input
                v-model="newAddressForm.fullName"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">شماره تماس همراه *</label>
              <input
                v-model="newAddressForm.phoneNumber"
                type="text"
                required
                placeholder="0912..."
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">کد پستی (۱۰ رقمی) *</label>
              <input
                v-model="newAddressForm.postalCode"
                type="text"
                required
                maxlength="10"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500 force-ltr"
              />
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">استان *</label>
              <select
                v-model="newAddressForm.stateOrProvince"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              >
                <option v-for="prov in IRAN_PROVINCES" :key="prov" :value="prov">
                  {{ prov }}
                </option>
              </select>
            </div>
            <div>
              <label class="block text-xs font-medium text-slate-700 mb-1">شهر *</label>
              <input
                v-model="newAddressForm.city"
                type="text"
                required
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-700 mb-1">نشانی دقیق پستی *</label>
              <textarea
                v-model="newAddressForm.streetLine1"
                rows="2"
                required
                placeholder="خیابان، کوچه، پلاک..."
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              ></textarea>
            </div>
            <div class="sm:col-span-2">
              <label class="block text-xs font-medium text-slate-700 mb-1">واحد / طبقه (اختیاری)</label>
              <input
                v-model="newAddressForm.streetLine2"
                type="text"
                placeholder="واحد ۴"
                class="w-full bg-slate-50 border border-slate-200 rounded-xl px-3 py-2 text-xs focus:outline-none focus:border-blue-500"
              />
            </div>
          </div>

          <div class="flex items-center gap-2 pt-1">
            <input
              id="modalDefault"
              v-model="newAddressForm.isDefault"
              type="checkbox"
              class="w-4 h-4 rounded text-blue-600 focus:ring-blue-500"
            />
            <label for="modalDefault" class="text-xs text-slate-700">تنظیم به عنوان آدرس پیش‌فرض</label>
          </div>

          <div class="flex items-center justify-end gap-3 pt-3 border-t border-slate-100">
            <button
              type="button"
              @click="showNewAddressModal = false"
              class="py-2.5 px-4 bg-slate-100 hover:bg-slate-200 text-slate-700 font-bold text-xs rounded-xl transition"
            >
              انصراف
            </button>
            <button
              type="submit"
              :disabled="isSavingNewAddress"
              class="py-2.5 px-6 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-xs rounded-xl shadow transition disabled:opacity-50"
            >
              {{ isSavingNewAddress ? 'در حال ثبت...' : 'ذخیره و انتخاب آدرس' }}
            </button>
          </div>
        </form>
      </div>
    </div>
  </div>
</template>
