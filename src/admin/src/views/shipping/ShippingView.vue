<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import PriceDisplay from '@/components/common/PriceDisplay.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

interface ShippingMethod {
  id: string
  name: string
  description?: string
  cost: number
  estimatedDays: number
  freeAboveSubtotal?: number
  isActive: boolean
}

interface ShippingZone {
  id: string
  name: string
  country?: string
  stateOrProvince?: string
  city?: string
  postalCodePattern?: string
  isActive: boolean
}

interface ShippingRate {
  id: string
  shippingMethodId: string
  shippingZoneId?: string | null
  shippingZoneName?: string | null
  rateName: string
  baseRate: number
  perKgRate: number
  minWeightKg?: number | null
  maxWeightKg?: number | null
  minSubtotal?: number | null
  freeAboveSubtotal?: number | null
  isActive: boolean
}

const IRAN_PROVINCES = [
  'تهران', 'اصفهان', 'فارس', 'خراسان رضوی', 'آذربایجان شرقی', 'آذربایجان غربی',
  'البرز', 'قم', 'گیلان', 'مازندران', 'گلستان', 'خوزستان', 'کرمان', 'کرمانشاه',
  'همدان', 'قزوین', 'زنجان', 'اردبیل', 'کردستان', 'لرستان', 'مرکزی', 'سمنان',
  'یزد', 'هرمزگان', 'بوشهر', 'سیستان و بلوچستان', 'خراسان شمالی', 'خراسان جنوبی',
  'چهارمحال و بختیاری', 'کهگیلویه و بویراحمد', 'ایلام'
]

const methods = ref<ShippingMethod[]>([])
const zones = ref<ShippingZone[]>([])
const rates = ref<ShippingRate[]>([])
const activeTab = ref('methods')
const isLoading = ref(false)
const isSaving = ref(false)

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'ارسال و حمل‌ونقل', to: '/shipping' }
]

// Method Modal State
const showMethodDialog = ref(false)
const editingMethodId = ref<string | null>(null)
const methodForm = ref({
  name: '',
  description: '',
  cost: 45000,
  estimatedDays: 2,
  freeAboveSubtotal: 2000000,
  isActive: true
})

// Zone Modal State
const showZoneDialog = ref(false)
const editingZoneId = ref<string | null>(null)
const zoneForm = ref({
  name: '',
  country: 'ایران',
  stateOrProvince: '',
  city: '',
  postalCodePattern: '',
  isActive: true
})

// Rate Modal State
const showRateDialog = ref(false)
const editingRateId = ref<string | null>(null)
const rateForm = ref({
  shippingMethodId: '',
  shippingZoneId: null as string | null,
  rateName: '',
  baseRate: 45000,
  perKgRate: 0,
  minSubtotal: null as number | null,
  freeAboveSubtotal: null as number | null,
  isActive: true
})

// Delete State
const showConfirmDelete = ref(false)
const itemToDelete = ref<{ id: string; type: 'method' | 'zone' | 'rate'; name: string } | null>(null)
const isDeleting = ref(false)

const loadData = async () => {
  isLoading.value = true
  try {
    const [mRes, zRes, rRes] = await Promise.all([
      api.get<ShippingMethod[]>('/api/v1/admin/shipping/methods'),
      api.get<ShippingZone[]>('/api/v1/admin/shipping/zones'),
      api.get<ShippingRate[]>('/api/v1/admin/shipping/rates')
    ])
    methods.value = mRes || []
    zones.value = zRes || []
    rates.value = rRes || []
  } catch {
    methods.value = []
    zones.value = []
    rates.value = []
  } finally {
    isLoading.value = false
  }
}

const getMethodName = (methodId: string) => {
  return methods.value.find(m => m.id === methodId)?.name || 'نامشخص'
}

const getZoneDisplay = (zoneId?: string | null, fallbackName?: string | null) => {
  if (!zoneId) return 'همه مناطق (سراسری)'
  const z = zones.value.find(item => item.id === zoneId)
  if (!z) return fallbackName || 'منطقه نامشخص'
  return z.stateOrProvince ? `${z.name} (${z.stateOrProvince})` : z.name
}

const getZoneRatesCount = (zoneId: string) => {
  return rates.value.filter(r => r.shippingZoneId === zoneId && r.isActive).length
}

onMounted(() => loadData())

// Method Handlers
const openCreateMethod = () => {
  editingMethodId.value = null
  methodForm.value = {
    name: '',
    description: '',
    cost: 45000,
    estimatedDays: 2,
    freeAboveSubtotal: 2000000,
    isActive: true
  }
  showMethodDialog.value = true
}

const openEditMethod = (m: ShippingMethod) => {
  editingMethodId.value = m.id
  methodForm.value = {
    name: m.name,
    description: m.description || '',
    cost: m.cost,
    estimatedDays: m.estimatedDays,
    freeAboveSubtotal: m.freeAboveSubtotal || 0,
    isActive: m.isActive
  }
  showMethodDialog.value = true
}

const handleSaveMethod = async () => {
  if (!methodForm.value.name.trim()) {
    notify('عنوان روش ارسال الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: methodForm.value.name.trim(),
      description: methodForm.value.description?.trim() || null,
      cost: Number(methodForm.value.cost) || 0,
      estimatedDays: Number(methodForm.value.estimatedDays) || 1,
      freeAboveSubtotal: methodForm.value.freeAboveSubtotal ? Number(methodForm.value.freeAboveSubtotal) : null,
      isActive: methodForm.value.isActive
    }

    if (editingMethodId.value) {
      await api.put(`/api/v1/admin/shipping/methods/${editingMethodId.value}`, payload)
      notify('روش ارسال با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/shipping/methods', payload)
      notify('روش ارسال با موفقیت ایجاد شد.', 'success')
    }

    showMethodDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت روش ارسال', 'error')
  } finally {
    isSaving.value = false
  }
}

// Zone Handlers
const openCreateZone = () => {
  editingZoneId.value = null
  zoneForm.value = {
    name: '',
    country: 'ایران',
    stateOrProvince: '',
    city: '',
    postalCodePattern: '',
    isActive: true
  }
  showZoneDialog.value = true
}

const openEditZone = (z: ShippingZone) => {
  editingZoneId.value = z.id
  zoneForm.value = {
    name: z.name,
    country: z.country || 'ایران',
    stateOrProvince: z.stateOrProvince || '',
    city: z.city || '',
    postalCodePattern: z.postalCodePattern || '',
    isActive: z.isActive
  }
  showZoneDialog.value = true
}

const handleSaveZone = async () => {
  if (!zoneForm.value.name.trim()) {
    notify('نام منطقه یا زون الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: zoneForm.value.name.trim(),
      country: zoneForm.value.country?.trim() || null,
      stateOrProvince: zoneForm.value.stateOrProvince?.trim() || null,
      city: zoneForm.value.city?.trim() || null,
      postalCodePattern: zoneForm.value.postalCodePattern?.trim() || null,
      isActive: zoneForm.value.isActive
    }

    if (editingZoneId.value) {
      await api.put(`/api/v1/admin/shipping/zones/${editingZoneId.value}`, payload)
      notify('منطقه ارسال با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/shipping/zones', payload)
      notify('منطقه ارسال با موفقیت ایجاد شد.', 'success')
    }

    showZoneDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت منطقه ارسال', 'error')
  } finally {
    isSaving.value = false
  }
}

// Rate Handlers
const openCreateRate = (preselectedZoneId: string | null = null) => {
  editingRateId.value = null
  const defaultMethodId = methods.value[0]?.id || ''
  const preselectedZone = preselectedZoneId ? zones.value.find(z => z.id === preselectedZoneId) : null
  const defaultMethod = methods.value.find(m => m.id === defaultMethodId)
  const suggestedName = preselectedZone && defaultMethod
    ? `${defaultMethod.name} - ${preselectedZone.stateOrProvince || preselectedZone.name}`
    : ''

  rateForm.value = {
    shippingMethodId: defaultMethodId,
    shippingZoneId: preselectedZoneId,
    rateName: suggestedName,
    baseRate: defaultMethod?.cost ?? 45000,
    perKgRate: 0,
    minSubtotal: null,
    freeAboveSubtotal: null,
    isActive: true
  }
  showRateDialog.value = true
}

const openEditRate = (r: ShippingRate) => {
  editingRateId.value = r.id
  rateForm.value = {
    shippingMethodId: r.shippingMethodId,
    shippingZoneId: r.shippingZoneId ?? null,
    rateName: r.rateName,
    baseRate: r.baseRate,
    perKgRate: r.perKgRate ?? 0,
    minSubtotal: r.minSubtotal ?? null,
    freeAboveSubtotal: r.freeAboveSubtotal ?? null,
    isActive: r.isActive
  }
  showRateDialog.value = true
}

const handleSaveRate = async () => {
  if (!rateForm.value.shippingMethodId) {
    notify('انتخاب روش ارسال الزامی است.', 'warning')
    return
  }

  let finalRateName = rateForm.value.rateName.trim()
  if (!finalRateName) {
    const mName = getMethodName(rateForm.value.shippingMethodId)
    const zName = rateForm.value.shippingZoneId
      ? getZoneDisplay(rateForm.value.shippingZoneId)
      : 'سراسری'
    finalRateName = `${mName} - ${zName}`
  }

  isSaving.value = true
  try {
    if (editingRateId.value) {
      const updatePayload = {
        rateName: finalRateName,
        baseRate: Number(rateForm.value.baseRate) || 0,
        shippingZoneId: rateForm.value.shippingZoneId || null,
        perKgRate: Number(rateForm.value.perKgRate) || 0,
        minWeightKg: null,
        maxWeightKg: null,
        minSubtotal: rateForm.value.minSubtotal ? Number(rateForm.value.minSubtotal) : null,
        freeAboveSubtotal: rateForm.value.freeAboveSubtotal ? Number(rateForm.value.freeAboveSubtotal) : null,
        isActive: rateForm.value.isActive
      }
      await api.put(`/api/v1/admin/shipping/rates/${editingRateId.value}`, updatePayload)
      notify('تعرفه ارسال با موفقیت ویرایش شد.', 'success')
    } else {
      const createPayload = {
        shippingMethodId: rateForm.value.shippingMethodId,
        rateName: finalRateName,
        baseRate: Number(rateForm.value.baseRate) || 0,
        shippingZoneId: rateForm.value.shippingZoneId || null,
        perKgRate: Number(rateForm.value.perKgRate) || 0,
        minWeightKg: null,
        maxWeightKg: null,
        minSubtotal: rateForm.value.minSubtotal ? Number(rateForm.value.minSubtotal) : null,
        freeAboveSubtotal: rateForm.value.freeAboveSubtotal ? Number(rateForm.value.freeAboveSubtotal) : null,
        isActive: rateForm.value.isActive
      }
      await api.post('/api/v1/admin/shipping/rates', createPayload)
      notify('تعرفه ارسال با موفقیت ایجاد شد.', 'success')
    }

    showRateDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت تعرفه ارسال', 'error')
  } finally {
    isSaving.value = false
  }
}

// Delete Item
const confirmDeleteItem = (id: string, type: 'method' | 'zone' | 'rate', name: string) => {
  itemToDelete.value = { id, type, name }
  showConfirmDelete.value = true
}

const handleDeleteItem = async () => {
  if (!itemToDelete.value) return
  isDeleting.value = true
  try {
    if (itemToDelete.value.type === 'method') {
      await api.delete(`/api/v1/admin/shipping/methods/${itemToDelete.value.id}`)
      notify('روش ارسال با موفقیت حذف شد.', 'success')
    } else if (itemToDelete.value.type === 'zone') {
      await api.delete(`/api/v1/admin/shipping/zones/${itemToDelete.value.id}`)
      notify('منطقه ارسال با موفقیت حذف شد.', 'success')
    } else {
      await api.delete(`/api/v1/admin/shipping/rates/${itemToDelete.value.id}`)
      notify('تعرفه ارسال با موفقیت حذف شد.', 'success')
    }
    showConfirmDelete.value = false
    itemToDelete.value = null
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف آیتم', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="shipping-view">
    <!-- Header -->
    <AdminPageHeader
      title="روش‌ها و مناطق ارسال (Logistics)"
      description="پیکربندی ناوگان حمل‌ونقل، زون‌های پستی و قیمت‌گذاری ارسال بر اساس استان"
      :breadcrumbs="breadcrumbs"
      :count="activeTab === 'methods' ? methods.length : activeTab === 'zones' ? zones.length : rates.length"
      :count-label="activeTab === 'methods' ? 'روش ارسال' : activeTab === 'zones' ? 'زون پستی' : 'تعرفه ارسال'"
    >
      <template #actions>
        <v-btn
          v-if="activeTab === 'methods'"
          color="primary"
          variant="flat"
          prepend-icon="mdi-truck-fast-outline"
          class="font-weight-bold"
          @click="openCreateMethod"
        >
          افزودن روش ارسال
        </v-btn>
        <v-btn
          v-else-if="activeTab === 'zones'"
          color="primary"
          variant="flat"
          prepend-icon="mdi-map-marker-plus-outline"
          class="font-weight-bold"
          @click="openCreateZone"
        >
          افزودن زون جغرافیایی
        </v-btn>
        <v-btn
          v-else
          color="primary"
          variant="flat"
          prepend-icon="mdi-cash-plus"
          class="font-weight-bold"
          @click="openCreateRate(null)"
        >
          افزودن تعرفه ارسال
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Tabs -->
    <div class="fm-card mb-4 pa-2">
      <v-tabs v-model="activeTab" color="primary" density="comfortable">
        <v-tab value="methods" class="font-weight-bold">
          <v-icon start icon="mdi-truck-delivery-outline"></v-icon>
          روش‌های ارسال کالا
        </v-tab>
        <v-tab value="zones" class="font-weight-bold">
          <v-icon start icon="mdi-map-marker-radius-outline"></v-icon>
          مناطق و زون‌های جغرافیایی
        </v-tab>
        <v-tab value="rates" class="font-weight-bold">
          <v-icon start icon="mdi-currency-usd"></v-icon>
          تعرفه‌های ارسال (قیمت‌گذاری زون‌ها)
        </v-tab>
      </v-tabs>
    </div>

    <!-- Methods Table -->
    <div v-if="activeTab === 'methods'" class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">عنوان روش ارسال</th>
            <th class="text-right">هزینه پایه ارسال</th>
            <th class="text-center">مدت زمان تحویل تقریبی</th>
            <th class="text-right">آستانه ارسال رایگان</th>
            <th class="text-center">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="3" :cols="6" />
        </tbody>

        <tbody v-else-if="methods.length === 0">
          <tr>
            <td colspan="6" class="pa-0">
              <EmptyState
                title="هیچ روش ارسالی تعریف نشده است"
                description="روش‌های ارسالی مانند «پیک فوری»، «پست پیشتاز» یا «تیپاکس» را تنظیم کنید."
                action-text="افزودن روش ارسال"
                @action="openCreateMethod"
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="m in methods" :key="m.id">
            <!-- Name -->
            <td>
              <div class="d-flex align-center gap-2">
                <v-icon icon="mdi-package-variant-closed" color="primary" size="20"></v-icon>
                <div>
                  <span class="font-weight-bold text-slate-800">{{ m.name }}</span>
                  <div v-if="m.description" class="text-caption text-slate-500">{{ m.description }}</div>
                </div>
              </div>
            </td>

            <!-- Base Cost -->
            <td>
              <PriceDisplay :price="m.cost" />
            </td>

            <!-- Estimated Days -->
            <td class="text-center">
              <span class="text-caption text-slate-700 font-weight-medium">
                {{ m.estimatedDays }} روز کاری
              </span>
            </td>

            <!-- Free Threshold -->
            <td>
              <span v-if="m.freeAboveSubtotal">
                <PriceDisplay :price="m.freeAboveSubtotal" />
              </span>
              <span v-else class="text-slate-400 text-caption">ندارد (ثابت)</span>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="m.isActive ? 'success' : 'slate-500'"
                class="font-weight-medium"
              >
                {{ m.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn icon="mdi-pencil-outline" size="small" variant="text" color="primary" @click="openEditMethod(m)"></v-btn>
                <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" @click="confirmDeleteItem(m.id, 'method', m.name)"></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Zones Table -->
    <div v-else-if="activeTab === 'zones'" class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">نام منطقه یا زون</th>
            <th class="text-right">کشور</th>
            <th class="text-right">استان</th>
            <th class="text-right">شهر</th>
            <th class="text-center">الگوی کد پستی</th>
            <th class="text-center">تعرفه‌های فعال</th>
            <th class="text-center">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="3" :cols="8" />
        </tbody>

        <tbody v-else-if="zones.length === 0">
          <tr>
            <td colspan="8" class="pa-0">
              <EmptyState
                title="زون جغرافیایی ثبت نشده است"
                description="محدوده‌ها و پوشش‌دهی استانی و شهری ارسال را جهت محاسبه دقیق هزینه مشخص نمایید."
                action-text="افزودن زون جغرافیایی"
                @action="openCreateZone"
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="z in zones" :key="z.id">
            <td class="font-weight-bold text-slate-800">{{ z.name }}</td>
            <td class="text-caption text-slate-700">{{ z.country || 'ایران' }}</td>
            <td class="text-caption text-slate-700">{{ z.stateOrProvince || 'سراسری' }}</td>
            <td class="text-caption text-slate-700">{{ z.city || 'همه شهرها' }}</td>
            <td class="text-center font-mono text-caption text-slate-600 force-ltr">{{ z.postalCodePattern || '*' }}</td>
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="getZoneRatesCount(z.id) > 0 ? 'primary' : 'warning'"
                class="font-weight-medium cursor-pointer"
                @click="openCreateRate(z.id)"
              >
                {{ getZoneRatesCount(z.id) }} تعرفه
              </v-chip>
            </td>
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="z.isActive ? 'success' : 'slate-500'"
                class="font-weight-medium"
              >
                {{ z.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn
                  size="x-small"
                  variant="tonal"
                  color="primary"
                  prepend-icon="mdi-cash-plus"
                  @click="openCreateRate(z.id)"
                >
                  تعیین قیمت
                </v-btn>
                <v-btn icon="mdi-pencil-outline" size="small" variant="text" color="primary" @click="openEditZone(z)"></v-btn>
                <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" @click="confirmDeleteItem(z.id, 'zone', z.name)"></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Rates Table -->
    <div v-else class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">عنوان تعرفه</th>
            <th class="text-right">روش ارسال</th>
            <th class="text-right">منطقه / استان</th>
            <th class="text-right">هزینه ارسال</th>
            <th class="text-right">ارسال رایگان بالای</th>
            <th class="text-center">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="3" :cols="7" />
        </tbody>

        <tbody v-else-if="rates.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="هنوز تعرفه‌ای برای زون‌ها ثبت نشده است"
                description="برای قیمت‌گذاری جداگانه هر استان یا زون جغرافیایی، یک تعرفه جدید برای روش ارسال مورد نظر ثبت کنید."
                action-text="افزودن تعرفه ارسال"
                @action="openCreateRate(null)"
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="r in rates" :key="r.id">
            <td class="font-weight-bold text-slate-800">{{ r.rateName }}</td>
            <td class="text-caption text-slate-700 font-weight-medium">{{ getMethodName(r.shippingMethodId) }}</td>
            <td class="text-caption text-slate-700">
              <v-chip size="small" variant="tonal" :color="r.shippingZoneId ? 'info' : 'secondary'">
                {{ getZoneDisplay(r.shippingZoneId, r.shippingZoneName) }}
              </v-chip>
            </td>
            <td>
              <PriceDisplay :price="r.baseRate" />
              <div v-if="r.perKgRate > 0" class="text-caption text-slate-500">
                + {{ r.perKgRate.toLocaleString('fa-IR') }} / کیلوگرم
              </div>
            </td>
            <td>
              <span v-if="r.freeAboveSubtotal">
                <PriceDisplay :price="r.freeAboveSubtotal" />
              </span>
              <span v-else class="text-slate-400 text-caption">ندارد</span>
            </td>
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="r.isActive ? 'success' : 'slate-500'"
                class="font-weight-medium"
              >
                {{ r.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn icon="mdi-pencil-outline" size="small" variant="text" color="primary" @click="openEditRate(r)"></v-btn>
                <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" @click="confirmDeleteItem(r.id, 'rate', r.rateName)"></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Create/Edit Method Dialog -->
    <v-dialog v-model="showMethodDialog" max-width="500">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ editingMethodId ? 'ویرایش روش ارسال' : 'افزودن روش ارسال جدید' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showMethodDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSaveMethod">
            <v-text-field
              v-model="methodForm.name"
              label="عنوان روش ارسال *"
              placeholder="مثال: پیک اختصاصی فروشگاه"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
            ></v-text-field>

            <v-text-field
              v-model="methodForm.description"
              label="توضیحات کوتاه (اختیاری)"
              placeholder="مثال: تحویل سریع زیر ۲ ساعت"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-text-field
              v-model.number="methodForm.cost"
              label="هزینه پایه حمل‌ونقل (تومان) *"
              type="number"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
            ></v-text-field>

            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="methodForm.estimatedDays"
                  label="مدت تحویل تقریبی (روز) *"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                  required
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="methodForm.freeAboveSubtotal"
                  label="سقف ارسال رایگان (تومان)"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-switch
              v-model="methodForm.isActive"
              color="primary"
              label="روش ارسال فعال باشد"
              density="compact"
              hide-details
              class="mt-1"
            ></v-switch>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showMethodDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                {{ editingMethodId ? 'ذخیره تغییرات' : 'ثبت روش ارسال' }}
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Create/Edit Zone Dialog -->
    <v-dialog v-model="showZoneDialog" max-width="500">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ editingZoneId ? 'ویرایش منطقه جغرافیایی' : 'افزودن منطقه جغرافیایی جدید' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showZoneDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSaveZone">
            <v-text-field
              v-model="zoneForm.name"
              label="نام منطقه یا زون *"
              placeholder="مثال: تهران بزرگ یا شهرستان‌ها"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
            ></v-text-field>

            <v-row dense>
              <v-col cols="12" sm="6">
                <v-combobox
                  v-model="zoneForm.stateOrProvince"
                  :items="IRAN_PROVINCES"
                  label="استان (اختیاری)"
                  placeholder="انتخاب یا تایپ نام استان"
                  variant="outlined"
                  density="comfortable"
                  clearable
                  class="mb-3"
                ></v-combobox>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="zoneForm.city"
                  label="شهر (اختیاری)"
                  placeholder="مثال: تهران"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-text-field
              v-model="zoneForm.postalCodePattern"
              label="الگوی پیشوند کدپستی (اختیاری)"
              placeholder="مثال: 19* یا خالی برای همه"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-switch
              v-model="zoneForm.isActive"
              color="primary"
              label="منطقه فعال باشد"
              density="compact"
              hide-details
              class="mt-1"
            ></v-switch>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showZoneDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                {{ editingZoneId ? 'ذخیره تغییرات' : 'ثبت منطقه' }}
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Create/Edit Rate Dialog -->
    <v-dialog v-model="showRateDialog" max-width="540">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ editingRateId ? 'ویرایش تعرفه ارسال' : 'افزودن تعرفه ارسال بر اساس زون' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showRateDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSaveRate">
            <v-select
              v-model="rateForm.shippingMethodId"
              :items="methods"
              item-title="name"
              item-value="id"
              label="روش ارسال *"
              variant="outlined"
              density="comfortable"
              :disabled="Boolean(editingRateId)"
              class="mb-3"
              required
            ></v-select>

            <v-select
              v-model="rateForm.shippingZoneId"
              :items="[{ id: null, label: 'همه مناطق (سراسری)' }, ...zones.map(z => ({ id: z.id, label: z.stateOrProvince ? `${z.name} (${z.stateOrProvince})` : z.name }))]"
              item-title="label"
              item-value="id"
              label="منطقه / زون جغرافیایی"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-select>

            <v-text-field
              v-model="rateForm.rateName"
              label="عنوان تعرفه (اختیاری - در صورت خالی بودن خودکار ساخته می‌شود)"
              placeholder="مثال: ارسال به استان اصفهان با پست پیشتاز"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="rateForm.baseRate"
                  label="هزینه ارسال برای این زون (تومان) *"
                  type="number"
                  min="0"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                  required
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="rateForm.freeAboveSubtotal"
                  label="سقف ارسال رایگان (تومان - اختیاری)"
                  type="number"
                  min="0"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="rateForm.perKgRate"
                  label="هزینه به ازای هر کیلوگرم (تومان)"
                  type="number"
                  min="0"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="rateForm.minSubtotal"
                  label="حداقل مبلغ سفارش (تومان - اختیاری)"
                  type="number"
                  min="0"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
            </v-row>

            <v-switch
              v-model="rateForm.isActive"
              color="primary"
              label="تعرفه فعال باشد"
              density="compact"
              hide-details
              class="mt-1"
            ></v-switch>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showRateDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                {{ editingRateId ? 'ذخیره تغییرات' : 'ثبت تعرفه' }}
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Confirm Delete Dialog -->
    <ConfirmDialog
      v-model="showConfirmDelete"
      title="حذف آیتم"
      :message="`آیا از حذف «${itemToDelete?.name}» اطمینان دارید؟ این عمل غیرقابل بازگشت است.`"
      confirm-text="حذف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="handleDeleteItem"
    />
  </div>
</template>

<style scoped>
.shipping-view {
  display: flex;
  flex-direction: column;
}
</style>
