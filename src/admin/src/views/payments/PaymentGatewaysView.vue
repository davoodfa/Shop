<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'

interface PaymentGateway {
  id: string
  name: string
  displayName: string
  description: string
  providerType: string
  merchantId: string
  apiKey?: string
  terminalId?: string
  username?: string
  password?: string
  baseUrl?: string
  additionalSettingsJson?: string
  isSandbox: boolean
  isActive: boolean
  isDefault: boolean
  displayOrder: number
  createdAtUtc: string
}

const gateways = ref<PaymentGateway[]>([])
const isLoading = ref(false)
const isSubmitting = ref(false)
const showDialog = ref(false)
const isEditing = ref(false)
const selectedGatewayId = ref<string | null>(null)

// Providers list for selection
const providerPresets = [
  {
    type: 'Zibal',
    title: 'درگاه زیبال (Zibal)',
    defaultUrl: 'https://gateway.zibal.ir',
    hint: 'کد مرچنت برای تست: zibal'
  },
  {
    type: 'ZarinPal',
    title: 'درگاه زرین‌پال (ZarinPal)',
    defaultUrl: 'https://payment.zarinpal.com',
    hint: 'مرچنت آی‌دی ۳۶ کاراکتری'
  },
  {
    type: 'AsanPardakht',
    title: 'درگاه آسان‌پرداخت (آپ)',
    defaultUrl: 'https://asanpardakht.ir',
    hint: 'نیاز به مرچنت و کلید احراز هویت اختصاصی'
  },
  {
    type: 'Sadad',
    title: 'درگاه سداد (بانک ملی)',
    defaultUrl: 'https://sadadpsp.ir',
    hint: 'نیاز به شماره ترمینال و مرچنت سداد'
  },
  {
    type: 'Saman',
    title: 'درگاه سامان‌کیش (سپ)',
    defaultUrl: 'https://sep.ir',
    hint: 'کد پذیرنده و ترمینال سامان'
  },
  {
    type: 'Mellat',
    title: 'درگاه به‌پرداخت ملت',
    defaultUrl: 'https://bpm.shaparak.ir',
    hint: 'ترمینال، نام کاربری و رمز عبور'
  },
  {
    type: 'Parsian',
    title: 'درگاه تجارت الکترونیک پارسیان (تاپ)',
    defaultUrl: 'https://pec.shaparak.ir',
    hint: 'پین درگاه پارسیان'
  },
  {
    type: 'Custom',
    title: 'درگاه اختصاصی / سفارشی دیگر',
    defaultUrl: '',
    hint: 'پیکربندی آزاد برای سایر درگاه‌های بانکی عضو شاپرک'
  }
]

const form = ref({
  name: '',
  displayName: '',
  providerType: 'Zibal',
  merchantId: '',
  apiKey: '',
  terminalId: '',
  username: '',
  password: '',
  baseUrl: 'https://gateway.zibal.ir',
  description: '',
  additionalSettingsJson: '',
  isSandbox: true,
  isActive: true,
  isDefault: false,
  displayOrder: 0
})

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'امور مالی و تراکنش‌ها', to: '/payments' },
  { title: 'درگاه‌های پرداخت', to: '/payment-gateways' }
]

const loadGateways = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PaymentGateway[]>('/api/v1/admin/payments/gateways')
    gateways.value = res || []
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری درگاه‌های پرداخت', 'error')
    gateways.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadGateways()
})

const onProviderTypeChange = (type: string) => {
  const preset = providerPresets.find(p => p.type === type)
  if (preset) {
    if (!form.value.displayName || form.value.displayName === 'درگاه پرداخت زیبال') {
      form.value.displayName = preset.title
    }
    if (preset.defaultUrl) {
      form.value.baseUrl = preset.defaultUrl
    }
    if (type === 'Zibal' && !form.value.merchantId) {
      form.value.merchantId = 'zibal'
    }
  }
}

const openCreateDialog = () => {
  isEditing.value = false
  selectedGatewayId.value = null
  originalIsSandbox.value = true
  form.value = {
    name: '',
    displayName: 'درگاه پرداخت زیبال',
    providerType: 'Zibal',
    merchantId: 'zibal',
    apiKey: '',
    terminalId: '',
    username: '',
    password: '',
    baseUrl: 'https://gateway.zibal.ir',
    description: 'درگاه واسط پرداخت آنلاین زیبال متصل به شاپرک',
    additionalSettingsJson: '',
    isSandbox: true,
    isActive: true,
    isDefault: gateways.value.length === 0,
    displayOrder: gateways.value.length + 1
  }
  showDialog.value = true
}

const originalIsSandbox = ref(false)

const openEditDialog = (item: PaymentGateway) => {
  isEditing.value = true
  selectedGatewayId.value = item.id
  originalIsSandbox.value = item.isSandbox
  form.value = {
    name: item.name,
    displayName: item.displayName,
    providerType: item.providerType,
    merchantId: item.merchantId,
    apiKey: item.apiKey === '••••••••' ? '' : (item.apiKey || ''),
    terminalId: '',
    username: '',
    password: item.password === '••••••••' ? '' : (item.password || ''),
    baseUrl: item.baseUrl || '',
    description: item.description,
    additionalSettingsJson: '',
    isSandbox: item.isSandbox,
    isActive: item.isActive,
    isDefault: item.isDefault,
    displayOrder: item.displayOrder
  }
  showDialog.value = true
}

const handleSave = async () => {
  if (!form.value.displayName.trim() || !form.value.providerType) {
    notify('لطفاً عنوان درگاه و نوع پرووایدر را وارد نمایید.', 'warning')
    return
  }

  if (!isEditing.value && !form.value.name.trim()) {
    notify('شناسه یکتا برای درگاه الزامی است (مثلاً zibal یا asanpardakht).', 'warning')
    return
  }

  if (isEditing.value && originalIsSandbox.value && !form.value.isSandbox) {
    if (!confirm('هشدار مهم: شما در حال تغییر این درگاه از حالت «آزمایشی (سندباکس)» به «محیط عملیاتی و زنده (شاپرک)» هستید. آیا صحت کد مرچنت، ترمینال و کلیدهای واقعی را بررسی و تأیید می‌فرمایید؟')) {
      return
    }
  }

  isSubmitting.value = true
  try {
    if (isEditing.value && selectedGatewayId.value) {
      await api.put(`/api/v1/admin/payments/gateways/${selectedGatewayId.value}`, {
        displayName: form.value.displayName,
        providerType: form.value.providerType,
        merchantId: form.value.merchantId,
        description: form.value.description,
        apiKey: form.value.apiKey,
        terminalId: form.value.terminalId,
        username: form.value.username,
        password: form.value.password,
        baseUrl: form.value.baseUrl,
        additionalSettingsJson: form.value.additionalSettingsJson,
        isSandbox: form.value.isSandbox,
        isActive: form.value.isActive,
        isDefault: form.value.isDefault,
        displayOrder: form.value.displayOrder
      })
      notify('تنظیمات درگاه پرداخت با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/payments/gateways', {
        name: form.value.name.trim().toLowerCase(),
        displayName: form.value.displayName,
        providerType: form.value.providerType,
        merchantId: form.value.merchantId,
        description: form.value.description,
        apiKey: form.value.apiKey,
        terminalId: form.value.terminalId,
        username: form.value.username,
        password: form.value.password,
        baseUrl: form.value.baseUrl,
        additionalSettingsJson: form.value.additionalSettingsJson,
        isSandbox: form.value.isSandbox,
        isActive: form.value.isActive,
        isDefault: form.value.isDefault,
        displayOrder: form.value.displayOrder
      })
      notify('درگاه پرداخت جدید با موفقیت اضافه شد.', 'success')
    }
    showDialog.value = false
    await loadGateways()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره درگاه پرداخت', 'error')
  } finally {
    isSubmitting.value = false
  }
}

const toggleStatus = async (item: PaymentGateway) => {
  try {
    await api.patch(`/api/v1/admin/payments/gateways/${item.id}/toggle-status`, {})
    item.isActive = !item.isActive
    notify(`وضعیت درگاه ${item.displayName} تغییر کرد.`, 'success')
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت درگاه', 'error')
  }
}

const handleDelete = async (item: PaymentGateway) => {
  if (!confirm(`آیا از حذف درگاه «${item.displayName}» اطمینان دارید؟`)) return

  try {
    await api.delete(`/api/v1/admin/payments/gateways/${item.id}`)
    notify('درگاه پرداخت با موفقیت حذف شد.', 'success')
    await loadGateways()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف درگاه پرداخت', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <AdminPageHeader
      title="مدیریت درگاه‌های پرداخت اینترنتی"
      subtitle="افزودن و پیکربندی درگاه‌های پرداخت الکترونیک شتاب و شاپرک (زیبال، آسان‌پرداخت، سداد، زرین‌پال و ...)"
      :breadcrumbs="breadcrumbs"
    >
      <template #actions>
        <v-btn
          color="primary"
          prepend-icon="mdi-plus"
          class="font-weight-bold"
          rounded="lg"
          elevation="2"
          @click="openCreateDialog"
        >
          افزودن درگاه پرداخت جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Content / Table -->
    <v-card elevation="0" class="border rounded-xl">
      <LoadingSkeleton v-if="isLoading" type="table" />

      <template v-else-if="gateways.length === 0">
        <EmptyState
          icon="mdi-credit-card-off-outline"
          title="هیچ درگاه پرداختی یافت نشد"
          description="با کلیک روی دکمه افزودن درگاه جدید، اولین درگاه پرداخت (مانند زیبال، سداد، آسان‌پرداخت) را به سیستم متصل کنید."
          action-text="افزودن درگاه پرداخت"
          @action="openCreateDialog"
        />
      </template>

      <div v-else class="table-responsive">
        <v-table hover density="comfortable">
          <thead>
            <tr>
              <th class="text-right font-weight-bold">درگاه پرداخت</th>
              <th class="text-right font-weight-bold">نوع پرووایدر</th>
              <th class="text-right font-weight-bold">کد مرچنت / شناسه پذیرنده</th>
              <th class="text-center font-weight-bold">محیط</th>
              <th class="text-center font-weight-bold">پیش‌فرض</th>
              <th class="text-center font-weight-bold">وضعیت</th>
              <th class="text-center font-weight-bold">ترتیب</th>
              <th class="text-left font-weight-bold">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="gw in gateways" :key="gw.id">
              <td>
                <div class="d-flex align-center py-2">
                  <v-avatar color="primary" variant="tonal" size="38" class="me-3">
                    <v-icon size="20">
                      {{ gw.providerType === 'Zibal' ? 'mdi-bank-check' : 'mdi-credit-card-chip-outline' }}
                    </v-icon>
                  </v-avatar>
                  <div>
                    <div class="font-weight-bold text-subtitle-2">{{ gw.displayName }}</div>
                    <div class="text-caption text-medium-emphasis force-ltr d-inline-block">
                      #{{ gw.name }}
                    </div>
                  </div>
                </div>
              </td>
              <td>
                <v-chip size="small" variant="outlined" color="primary" class="font-weight-medium">
                  {{ gw.providerType }}
                </v-chip>
              </td>
              <td>
                <span class="font-mono text-body-2 font-weight-medium text-slate-700">
                  {{ gw.merchantId || '—' }}
                </span>
              </td>
              <td class="text-center">
                <v-chip
                  size="x-small"
                  :color="gw.isSandbox ? 'warning' : 'success'"
                  variant="flat"
                  class="font-weight-bold"
                >
                  {{ gw.isSandbox ? 'آزمایشی (Sandbox)' : 'عملیاتی (Live)' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-chip
                  v-if="gw.isDefault"
                  size="x-small"
                  color="blue"
                  variant="flat"
                  class="font-weight-bold"
                >
                  پیش‌فرض
                </v-chip>
                <span v-else class="text-medium-emphasis text-caption">—</span>
              </td>
              <td class="text-center">
                <v-switch
                  :model-value="gw.isActive"
                  color="success"
                  density="compact"
                  hide-details
                  inset
                  class="d-inline-flex"
                  @update:model-value="toggleStatus(gw)"
                ></v-switch>
              </td>
              <td class="text-center">
                <span class="font-weight-bold text-caption">{{ gw.displayOrder }}</span>
              </td>
              <td class="text-left">
                <v-btn
                  icon="mdi-pencil-outline"
                  variant="text"
                  size="small"
                  color="primary"
                  title="ویرایش"
                  @click="openEditDialog(gw)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete-outline"
                  variant="text"
                  size="small"
                  color="error"
                  title="حذف"
                  @click="handleDelete(gw)"
                ></v-btn>
              </td>
            </tr>
          </tbody>
        </v-table>
      </div>
    </v-card>

    <!-- Create / Edit Dialog -->
    <v-dialog v-model="showDialog" max-width="700px" persistent>
      <v-card class="rounded-2xl pa-2">
        <v-card-title class="pa-4 d-flex align-center justify-between border-b">
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="24">mdi-bank-transfer</v-icon>
            <span class="font-weight-bold text-h6">
              {{ isEditing ? 'ویرایش تنظیمات درگاه پرداخت' : 'افزودن درگاه پرداخت جدید' }}
            </span>
          </div>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-4 pt-6 space-y-4">
          <v-row dense>
            <!-- Provider Preset Selection -->
            <v-col cols="12" md="6">
              <v-select
                v-model="form.providerType"
                label="نوع درگاه / پرووایدر *"
                :items="providerPresets"
                item-title="title"
                item-value="type"
                variant="outlined"
                density="comfortable"
                hint="برای زیبال، آسان‌پرداخت، سداد، زرین‌پال یا درگاه سفارشی"
                persistent-hint
                @update:model-value="onProviderTypeChange"
              ></v-select>
            </v-col>

            <!-- Unique Identifier Name -->
            <v-col cols="12" md="6">
              <v-text-field
                v-model="form.name"
                label="شناسه یکتا (انگلیسی) *"
                placeholder="مثال: zibal یا asanpardakht"
                variant="outlined"
                density="comfortable"
                :disabled="isEditing"
                hint="تنها حروف کوچک، عدد و خط‌فاصله"
                persistent-hint
              ></v-text-field>
            </v-col>

            <!-- Display Name -->
            <v-col cols="12" md="12">
              <v-text-field
                v-model="form.displayName"
                label="عنوان نمایشی درگاه (فارسی) *"
                placeholder="مثال: درگاه پرداخت امن زیبال"
                variant="outlined"
                density="comfortable"
              ></v-text-field>
            </v-col>

            <!-- Section 2: Technical & Merchant Settings -->
            <v-col cols="12">
              <div class="pa-2 bg-slate-50 rounded-lg text-caption font-weight-bold text-slate-700 mb-1 border">
                تنظیمات فنی و اطلاعات پذیرندگی
              </div>
            </v-col>

            <!-- Merchant ID -->
            <v-col cols="12" md="6">
              <v-text-field
                v-model="form.merchantId"
                label="کد مرچنت (Merchant ID) *"
                placeholder="کد پذیرنده دریافتی از درگاه (تست زیبال: zibal)"
                variant="outlined"
                density="comfortable"
                hint="برای درگاه تستی زیبال کلمه zibal را وارد کنید"
                persistent-hint
              ></v-text-field>
            </v-col>

            <!-- Terminal ID -->
            <v-col cols="12" md="6">
              <v-text-field
                v-model="form.terminalId"
                label="شماره ترمینال (Terminal ID)"
                placeholder="برای ویرایش مقدار جدید وارد کنید"
                hint="مقدار فعلی به دلایل امنیتی نمایش داده نمی‌شود؛ خالی‌گذاشتن آن مقدار قبلی را حفظ می‌کند."
                persistent-hint
                variant="outlined"
                density="comfortable"
              ></v-text-field>
            </v-col>

            <!-- Base URL / Gateway Address -->
            <v-col cols="12">
              <v-text-field
                v-model="form.baseUrl"
                label="آدرس پایه سرور درگاه (Base URL)"
                placeholder="https://gateway.zibal.ir"
                variant="outlined"
                density="comfortable"
                class="force-ltr"
              ></v-text-field>
            </v-col>

            <!-- Section 3: Credentials & Secrets -->
            <v-col cols="12">
              <div class="pa-2 bg-slate-50 rounded-lg text-caption font-weight-bold text-slate-700 mb-1 border d-flex justify-space-between align-center">
                <span>کلیدها و اطلاعات امنیتی وب‌سرویس</span>
                <span class="text-[11px] font-weight-normal text-slate-500">در صورت عدم تغییر، فیلدهای رمز را خالی بگذارید</span>
              </div>
            </v-col>

            <!-- API Key / Secret Key -->
            <v-col cols="12" md="6">
              <v-text-field
                v-model="form.apiKey"
                label="کلید API / سکرت درگاه"
                placeholder="در صورت عدم تغییر خالی بگذارید"
                variant="outlined"
                density="comfortable"
                type="password"
              ></v-text-field>
            </v-col>

            <!-- Username / Password if needed -->
            <v-col cols="12" md="6">
              <v-text-field
                v-model="form.password"
                label="نام کاربری / رمز عبور وب‌سرویس درگاه"
                placeholder="در صورت عدم تغییر خالی بگذارید"
                variant="outlined"
                density="comfortable"
                type="password"
              ></v-text-field>
            </v-col>

            <!-- Section 4: General Settings & Environment -->
            <v-col cols="12">
              <div class="pa-2 bg-slate-50 rounded-lg text-caption font-weight-bold text-slate-700 mb-1 border">
                توضیحات و تنظیمات اجرایی
              </div>
            </v-col>

            <!-- Description -->
            <v-col cols="12">
              <v-textarea
                v-model="form.description"
                label="توضیحات درگاه برای خریدار"
                placeholder="توضیحاتی که کاربر در صفحه انتخاب روش پرداخت مشاهده می‌کند..."
                rows="2"
                variant="outlined"
                density="comfortable"
              ></v-textarea>
            </v-col>

            <!-- Display Order -->
            <v-col cols="12" md="4">
              <v-text-field
                v-model.number="form.displayOrder"
                label="ترتیب نمایش"
                type="number"
                variant="outlined"
                density="comfortable"
              ></v-text-field>
            </v-col>

            <!-- Switches -->
            <v-col cols="12" md="8" class="d-flex flex-wrap gap-4 align-center pt-2">
              <v-checkbox
                v-model="form.isSandbox"
                label="محیط آزمایشی (سندباکس)"
                color="warning"
                density="compact"
                hide-details
              ></v-checkbox>

              <v-checkbox
                v-model="form.isDefault"
                label="درگاه پیش‌فرض"
                color="blue"
                density="compact"
                hide-details
              ></v-checkbox>

              <v-checkbox
                v-model="form.isActive"
                label="فعال"
                color="success"
                density="compact"
                hide-details
              ></v-checkbox>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 border-t d-flex justify-end gap-2">
          <v-btn
            variant="text"
            color="secondary"
            :disabled="isSubmitting"
            @click="showDialog = false"
          >
            انصراف
          </v-btn>
          <v-btn
            color="primary"
            variant="flat"
            class="px-6 font-weight-bold"
            rounded="lg"
            :loading="isSubmitting"
            @click="handleSave"
          >
            {{ isEditing ? 'ذخیره تغییرات' : 'افزودن درگاه' }}
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.force-ltr {
  direction: ltr !important;
  text-align: left !important;
}
</style>
