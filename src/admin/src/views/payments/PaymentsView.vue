<script setup lang="ts">
import { ref, computed, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'
import PriceDisplay from '@/components/common/PriceDisplay.vue'

interface PaymentSummaryItem {
  id: string
  orderId: string
  orderNumber: string
  providerName: string
  amount: number
  amountRefunded: number
  currency: string
  status: string
  trackingNumber: string
  referenceNumber?: string
  paidAtUtc?: string
  createdAtUtc: string
}

interface PaymentAttemptItem {
  id: string
  attemptNumber: number
  providerName: string
  authority?: string
  redirectUrl?: string
  amount: number
  status: string
  failureReason?: string
  createdAtUtc: string
  completedAtUtc?: string
}

interface PaymentTransactionItem {
  id: string
  type: number | string
  status: number | string
  amount: number
  providerTransactionId?: string
  referenceNumber?: string
  errorMessage?: string
  createdAtUtc: string
}

interface PaymentDetailItem extends PaymentSummaryItem {
  authorityToken?: string
  maskedCardNumber?: string
  cardHolderName?: string
  failureReason?: string
  attempts: PaymentAttemptItem[]
  transactions: PaymentTransactionItem[]
}

const payments = ref<PaymentSummaryItem[]>([])
const isLoading = ref(false)
const loadError = ref('')

// Pagination & Filters
const pageNumber = ref(1)
const pageSize = ref(15)
const totalCount = ref(0)
const searchQuery = ref('')
const statusFilter = ref<string>('')
const providerFilter = ref<string>('')

// Refund Dialog State
const showRefundDialog = ref(false)
const selectedPayment = ref<PaymentSummaryItem | null>(null)
const refundAmount = ref(0)
const refundReason = ref('')
const isSubmittingRefund = ref(false)

// Details Dialog State
const showDetailsDialog = ref(false)
const detailedPayment = ref<PaymentDetailItem | null>(null)
const isLoadingDetails = ref(false)

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'امور مالی و تراکنش‌ها', to: '/payments' }
]

const totalPages = computed(() => Math.ceil(totalCount.value / pageSize.value) || 1)

const remainingRefundable = computed(() => {
  if (!selectedPayment.value) return 0
  return Math.max(0, selectedPayment.value.amount - selectedPayment.value.amountRefunded)
})

const loadData = async (resetPage = false) => {
  if (resetPage) {
    pageNumber.value = 1
  }
  isLoading.value = true
  loadError.value = ''
  try {
    const params: Record<string, any> = {
      pageNumber: pageNumber.value,
      pageSize: pageSize.value
    }
    if (searchQuery.value.trim()) {
      params.search = searchQuery.value.trim()
    }
    if (statusFilter.value) {
      params.status = statusFilter.value
    }
    if (providerFilter.value) {
      params.provider = providerFilter.value
    }

    const res = await api.get<PagedList<PaymentSummaryItem>>('/api/v1/admin/payments', params)
    payments.value = res.items || []
    totalCount.value = res.totalCount || 0
  } catch (err: any) {
    payments.value = []
    loadError.value = err?.message || 'خطا در ارتباط با سرور و دریافت لیست تراکنش‌ها.'
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleSearch = () => {
  loadData(true)
}

const handleResetFilters = () => {
  searchQuery.value = ''
  statusFilter.value = ''
  providerFilter.value = ''
  loadData(true)
}

const goToPage = (page: number) => {
  if (page < 1 || page > totalPages.value || page === pageNumber.value) return
  pageNumber.value = page
  loadData()
}

// Refund operations
const openRefund = (item: PaymentSummaryItem) => {
  selectedPayment.value = item
  refundAmount.value = item.amount - item.amountRefunded
  refundReason.value = 'مرجوعی کالا / توافق با مشتری'
  showRefundDialog.value = true
}

const setRefundPreset = (percentage: number) => {
  if (!selectedPayment.value) return
  const maxRefund = selectedPayment.value.amount - selectedPayment.value.amountRefunded
  if (percentage === 100) {
    refundAmount.value = maxRefund
  } else {
    refundAmount.value = Math.round((maxRefund * percentage) / 100)
  }
}

const handleRefund = async () => {
  if (!selectedPayment.value) return

  if (refundAmount.value <= 0) {
    notify('مبلغ استرداد باید بزرگتر از صفر باشد.', 'warning')
    return
  }

  if (refundAmount.value > remainingRefundable.value) {
    notify(`مبلغ استرداد نمی‌تواند بیشتر از مانده قابل استرداد (${new Intl.NumberFormat('fa-IR').format(remainingRefundable.value)} تومان) باشد.`, 'warning')
    return
  }

  if (!refundReason.value.trim()) {
    notify('لطفاً دلیل استرداد وجه را وارد کنید.', 'warning')
    return
  }

  isSubmittingRefund.value = true
  try {
    await api.post(`/api/v1/admin/payments/${selectedPayment.value.id}/refund`, {
      amount: refundAmount.value,
      reason: refundReason.value.trim()
    })
    notify('عملیات بازگشت وجه با موفقیت ثبت گردید.', 'success')
    showRefundDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت استرداد وجه', 'error')
  } finally {
    isSubmittingRefund.value = false
  }
}

// Details operations
const openDetails = async (item: PaymentSummaryItem) => {
  showDetailsDialog.value = true
  isLoadingDetails.value = true
  detailedPayment.value = null
  try {
    const res = await api.get<PaymentDetailItem>(`/api/v1/admin/payments/${item.id}`)
    detailedPayment.value = res
  } catch (err: any) {
    notify(err?.message || 'خطا در دریافت جزئیات کامل تراکنش', 'error')
    showDetailsDialog.value = false
  } finally {
    isLoadingDetails.value = false
  }
}

const formatDate = (iso?: string) => {
  if (!iso) return '—'
  try {
    return new Date(iso).toLocaleDateString('fa-IR', {
      year: 'numeric',
      month: 'short',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    })
  } catch {
    return iso
  }
}

const getStatusInfo = (status: string) => {
  switch (status) {
    case 'Succeeded':
      return { text: 'پرداخت موفق', color: 'success' }
    case 'Authorized':
      return { text: 'تأیید شده (بلوکه)', color: 'info' }
    case 'Refunded':
      return { text: 'استرداد کامل', color: 'purple' }
    case 'PartiallyRefunded':
      return { text: 'استرداد جزئی', color: 'purple' }
    case 'Failed':
      return { text: 'ناموفق', color: 'error' }
    case 'Pending':
      return { text: 'در انتظار پرداخت', color: 'warning' }
    case 'Cancelled':
      return { text: 'لغو شده', color: 'slate-500' }
    default:
      return { text: status, color: 'info' }
  }
}

const getTransactionTypeName = (type: number | string) => {
  if (type === 1 || type === 'Initiation') return 'شروع پرداخت'
  if (type === 2 || type === 'Authorization') return 'مجوز پرداخت'
  if (type === 3 || type === 'Capture') return 'برداشت وجه'
  if (type === 4 || type === 'Verification') return 'تأییدیه بانکی'
  if (type === 5 || type === 'Refund') return 'استرداد وجه'
  if (type === 6 || type === 'Void') return 'برگشت تراکنش'
  return String(type)
}

const getTransactionStatusName = (status: number | string) => {
  if (status === 1 || status === 'Success') return 'موفق'
  if (status === 2 || status === 'Failed') return 'ناموفق'
  if (status === 3 || status === 'Pending') return 'در جریان'
  return String(status)
}
</script>

<template>
  <div class="payments-view space-y-4">
    <!-- Header -->
    <AdminPageHeader
      title="تراکنش‌های مالی و درگاه پرداخت"
      description="پایش تراکنش‌های شاپرک، ارجاعات بانکی، رسید پرداخت و مدیریت استرداد وجه"
      :breadcrumbs="breadcrumbs"
      :count="totalCount"
      count-label="تراکنش"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="slate-600"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          @click="loadData(false)"
        >
          تازه‌سازی
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Filters & Search Toolbar -->
    <div class="fm-card pa-4">
      <v-row dense align="center">
        <v-col cols="12" sm="4" md="5">
          <v-text-field
            v-model="searchQuery"
            placeholder="جستجو در شماره سفارش، کد رهگیری، شماره مرجع یا ۴ رقم کارت..."
            prepend-inner-icon="mdi-magnify"
            variant="outlined"
            density="compact"
            hide-details
            clearable
            @keyup.enter="handleSearch"
            @click:clear="handleSearch"
          ></v-text-field>
        </v-col>

        <v-col cols="6" sm="3" md="2">
          <v-select
            v-model="statusFilter"
            label="وضعیت تراکنش"
            :items="[
              { title: 'همه وضعیت‌ها', value: '' },
              { title: 'پرداخت موفق', value: 'Succeeded' },
              { title: 'استرداد کامل', value: 'Refunded' },
              { title: 'استرداد جزئی', value: 'PartiallyRefunded' },
              { title: 'ناموفق', value: 'Failed' },
              { title: 'در انتظار پرداخت', value: 'Pending' },
              { title: 'لغو شده', value: 'Cancelled' }
            ]"
            item-title="title"
            item-value="value"
            variant="outlined"
            density="compact"
            hide-details
            @update:model-value="handleSearch"
          ></v-select>
        </v-col>

        <v-col cols="6" sm="3" md="2">
          <v-select
            v-model="providerFilter"
            label="درگاه پرداخت"
            :items="[
              { title: 'همه درگاه‌ها', value: '' },
              { title: 'زیبال (Zibal)', value: 'Zibal' },
              { title: 'زرین‌پال (ZarinPal)', value: 'ZarinPal' },
              { title: 'به‌پرداخت (Mellat)', value: 'Behpardakht' },
              { title: 'سداد (Melli)', value: 'Sadad' },
              { title: 'آسان‌پرداخت (AsanPardakht)', value: 'AsanPardakht' },
              { title: 'تست (Fake)', value: 'Fake' }
            ]"
            item-title="title"
            item-value="value"
            variant="outlined"
            density="compact"
            hide-details
            @update:model-value="handleSearch"
          ></v-select>
        </v-col>

        <v-col cols="12" sm="2" md="3" class="d-flex gap-2 justify-end">
          <v-btn color="primary" variant="flat" prepend-icon="mdi-filter" @click="handleSearch">
            اعمال فیلتر
          </v-btn>
          <v-btn variant="text" icon="mdi-filter-off" title="حذف فیلترها" @click="handleResetFilters"></v-btn>
        </v-col>
      </v-row>
    </div>

    <!-- Error Banner (Separated from empty state) -->
    <v-alert
      v-if="loadError"
      type="error"
      variant="tonal"
      class="rounded-xl"
      closable
      @click:close="loadError = ''"
    >
      <div class="d-flex align-center justify-space-between flex-wrap gap-2">
        <span>{{ loadError }}</span>
        <v-btn size="small" variant="flat" color="error" prepend-icon="mdi-reload" @click="loadData(false)">
          تلاش دوباره
        </v-btn>
      </div>
    </v-alert>

    <!-- Table -->
    <div class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">شماره سفارش</th>
            <th class="text-right">درگاه</th>
            <th class="text-right">مبلغ پرداختی</th>
            <th class="text-right">شماره پیگیری و مرجع بانکی</th>
            <th class="text-center">وضعیت پرداخت</th>
            <th class="text-right">استرداد شده</th>
            <th class="text-right">زمان پرداخت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="5" :cols="8" />
        </tbody>

        <tbody v-else-if="!loadError && payments.length === 0">
          <tr>
            <td colspan="8" class="pa-0">
              <EmptyState
                title="تراکنشی یافت نشد"
                description="هیچ تراکنش مالی منطبق با جستجو یا فیلترهای انتخابی یافت نشد."
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="p in payments" :key="p.id">
            <!-- Order Number -->
            <td>
              <div class="d-flex flex-column">
                <span class="font-mono font-weight-bold text-slate-800 text-body-2">
                  #{{ p.orderNumber }}
                </span>
                <span class="text-[11px] text-slate-400 font-mono force-ltr">{{ p.id.substring(0, 8) }}...</span>
              </div>
            </td>

            <!-- Provider -->
            <td>
              <div class="d-flex align-center gap-2">
                <v-icon icon="mdi-credit-card-outline" color="primary" size="18"></v-icon>
                <span class="text-caption font-weight-medium text-slate-700">{{ p.providerName }}</span>
              </div>
            </td>

            <!-- Amount -->
            <td>
              <PriceDisplay :price="p.amount" />
            </td>

            <!-- Bank Reference & Tracking Number -->
            <td>
              <div class="d-flex flex-column gap-1">
                <div v-if="p.referenceNumber" class="d-flex align-center gap-1">
                  <span class="text-[11px] text-slate-400">بانک:</span>
                  <span class="font-mono text-caption text-emerald-800 font-weight-bold force-ltr select-all">
                    {{ p.referenceNumber }}
                  </span>
                </div>
                <div v-if="p.trackingNumber" class="d-flex align-center gap-1">
                  <span class="text-[11px] text-slate-400">سامانه:</span>
                  <span class="font-mono text-[11px] text-slate-600 force-ltr select-all">
                    {{ p.trackingNumber }}
                  </span>
                </div>
                <span v-if="!p.referenceNumber && !p.trackingNumber" class="text-slate-400 text-caption">—</span>
              </div>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="getStatusInfo(p.status).color"
                class="font-weight-medium"
              >
                {{ getStatusInfo(p.status).text }}
              </v-chip>
            </td>

            <!-- Refunded -->
            <td>
              <span v-if="p.amountRefunded > 0" class="text-caption text-purple font-weight-bold">
                <PriceDisplay :price="p.amountRefunded" />
              </span>
              <span v-else class="text-slate-400 text-caption">—</span>
            </td>

            <!-- Date -->
            <td>
              <span class="text-caption text-slate-600 font-mono">{{ formatDate(p.paidAtUtc || p.createdAtUtc) }}</span>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <!-- Details Button -->
                <v-btn
                  size="small"
                  variant="text"
                  color="blue"
                  icon="mdi-eye-outline"
                  title="مشاهده جزئیات کامل تراکنش"
                  @click="openDetails(p)"
                ></v-btn>

                <!-- Refund Button -->
                <v-btn
                  v-if="(p.status === 'Succeeded' || p.status === 'PartiallyRefunded') && p.amountRefunded < p.amount"
                  size="small"
                  variant="tonal"
                  color="purple"
                  prepend-icon="mdi-cash-refund"
                  class="font-weight-medium"
                  @click="openRefund(p)"
                >
                  استرداد وجه
                </v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>

      <!-- Pagination Footer -->
      <div v-if="totalCount > 0" class="d-flex align-center justify-space-between pa-4 border-t border-slate-100 flex-wrap gap-3">
        <div class="text-caption text-slate-500">
          نمایش صفحه {{ pageNumber }} از {{ totalPages }} (مجموع {{ totalCount }} تراکنش)
        </div>

        <div class="d-flex align-center gap-1">
          <v-btn
            icon="mdi-chevron-right"
            variant="outlined"
            size="small"
            :disabled="pageNumber <= 1 || isLoading"
            @click="goToPage(pageNumber - 1)"
          ></v-btn>

          <span class="px-3 text-caption font-weight-bold text-slate-700 font-mono">{{ pageNumber }}</span>

          <v-btn
            icon="mdi-chevron-left"
            variant="outlined"
            size="small"
            :disabled="pageNumber >= totalPages || isLoading"
            @click="goToPage(pageNumber + 1)"
          ></v-btn>
        </div>
      </div>
    </div>

    <!-- Refund Dialog -->
    <v-dialog v-model="showRefundDialog" max-width="520">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>استرداد وجه تراکنش بانکی (Refund)</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showRefundDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <div class="mb-4 pa-4 bg-purple-50 rounded-2xl text-caption text-purple-900 border border-purple-200 space-y-2">
            <div class="d-flex justify-space-between items-center">
              <span>شماره سفارش:</span>
              <strong class="font-mono text-body-2">#{{ selectedPayment?.orderNumber }}</strong>
            </div>
            <div class="d-flex justify-space-between items-center">
              <span>مبلغ کل پرداختی مشتری:</span>
              <strong>{{ new Intl.NumberFormat('fa-IR').format(selectedPayment?.amount || 0) }} تومان</strong>
            </div>
            <div class="d-flex justify-space-between items-center">
              <span>مبلغ قبلاً مسترد شده:</span>
              <span class="text-purple-700 font-weight-bold">{{ new Intl.NumberFormat('fa-IR').format(selectedPayment?.amountRefunded || 0) }} تومان</span>
            </div>
            <div class="d-flex justify-space-between items-center pt-2 border-t border-purple-200/60 font-weight-bold text-purple-950">
              <span>مانده سقف قابل استرداد:</span>
              <span class="text-body-2 text-purple-900 font-black">{{ new Intl.NumberFormat('fa-IR').format(remainingRefundable) }} تومان</span>
            </div>
          </div>

          <div class="mb-3">
            <div class="d-flex align-center justify-space-between mb-1">
              <label class="text-caption font-weight-bold text-slate-700">مبلغ استرداد (تومان) *</label>
              <div class="d-flex gap-1">
                <v-btn size="x-small" variant="tonal" color="purple" @click="setRefundPreset(50)">۵۰٪ مانده</v-btn>
                <v-btn size="x-small" variant="flat" color="purple" @click="setRefundPreset(100)">استرداد کامل ۱۰۰٪</v-btn>
              </div>
            </div>
            <v-text-field
              v-model.number="refundAmount"
              type="number"
              variant="outlined"
              density="comfortable"
              :max="remainingRefundable"
              min="1"
              required
              :error="refundAmount <= 0 || refundAmount > remainingRefundable"
              :error-messages="refundAmount <= 0 ? ['مبلغ استرداد باید بیشتر از صفر باشد.'] : (refundAmount > remainingRefundable ? ['مبلغ درخواستی بیشتر از مانده قابل استرداد است.'] : [])"
            ></v-text-field>
          </div>

          <v-textarea
            v-model="refundReason"
            label="علت استرداد وجه *"
            rows="2"
            variant="outlined"
            density="comfortable"
            placeholder="مثال: لغو سفارش توسط مشتری، خرابی کالا در حمل یا توافق مالی"
            class="mb-3"
            required
          ></v-textarea>

          <div class="d-flex align-center justify-end gap-2 mt-4">
            <v-btn variant="text" @click="showRefundDialog = false">انصراف</v-btn>
            <v-btn
              color="purple"
              variant="flat"
              :loading="isSubmittingRefund"
              :disabled="refundAmount <= 0 || refundAmount > remainingRefundable"
              class="font-weight-bold"
              @click="handleRefund"
            >
              تأیید بازگشت وجه
            </v-btn>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Details Dialog -->
    <v-dialog v-model="showDetailsDialog" max-width="720">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <div class="d-flex align-center gap-2">
            <v-icon icon="mdi-receipt-text-outline" color="primary"></v-icon>
            <span>جزئیات کامل تراکنش و لاگ درگاه</span>
          </div>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDetailsDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <div v-if="isLoadingDetails" class="py-12 text-center">
            <LoadingSkeleton :rows="4" :cols="3" />
          </div>

          <div v-else-if="detailedPayment" class="space-y-4">
            <!-- Summary Info Grid -->
            <div class="bg-slate-50 p-4 rounded-2xl border border-slate-200/70 text-caption space-y-2">
              <div class="row g-2">
                <div class="col-6 col-md-3">
                  <span class="text-slate-400 block">شماره سفارش:</span>
                  <strong class="font-mono text-slate-800">#{{ detailedPayment.orderNumber }}</strong>
                </div>
                <div class="col-6 col-md-3">
                  <span class="text-slate-400 block">درگاه پرداخت:</span>
                  <strong class="text-slate-800">{{ detailedPayment.providerName }}</strong>
                </div>
                <div class="col-6 col-md-3">
                  <span class="text-slate-400 block">مبلغ پرداختی:</span>
                  <strong class="text-emerald-700">{{ new Intl.NumberFormat('fa-IR').format(detailedPayment.amount) }} تومان</strong>
                </div>
                <div class="col-6 col-md-3">
                  <span class="text-slate-400 block">وضعیت:</span>
                  <v-chip size="x-small" :color="getStatusInfo(detailedPayment.status).color" variant="tonal" class="font-weight-bold">
                    {{ getStatusInfo(detailedPayment.status).text }}
                  </v-chip>
                </div>
              </div>

              <div class="row g-2 pt-2 border-t border-slate-200/50">
                <div class="col-12 col-md-4">
                  <span class="text-slate-400 block">کد رهگیری سامانه:</span>
                  <span class="font-mono text-slate-800 force-ltr text-xs select-all">{{ detailedPayment.trackingNumber }}</span>
                </div>
                <div class="col-12 col-md-4">
                  <span class="text-slate-400 block">شماره مرجع بانکی (RRN):</span>
                  <span class="font-mono font-weight-bold text-slate-800 force-ltr text-xs select-all">{{ detailedPayment.referenceNumber || '—' }}</span>
                </div>
                <div class="col-12 col-md-4">
                  <span class="text-slate-400 block">شماره کارت خریدار:</span>
                  <span class="font-mono text-slate-800 force-ltr text-xs">{{ detailedPayment.maskedCardNumber || '—' }}</span>
                </div>
              </div>

              <div v-if="detailedPayment.failureReason" class="pt-2 border-t border-red-200 text-red-700">
                <span class="font-weight-bold">دلیل خطا یا انصراف: </span>
                <span>{{ detailedPayment.failureReason }}</span>
              </div>
            </div>

            <!-- Attempts Section -->
            <div v-if="detailedPayment.attempts && detailedPayment.attempts.length > 0">
              <h4 class="text-subtitle-2 font-weight-bold text-slate-800 mb-2">تلاش‌های پرداخت (Attempts)</h4>
              <div class="border rounded-xl overflow-hidden">
                <table class="fm-table text-caption">
                  <thead>
                    <tr>
                      <th class="text-right">#</th>
                      <th class="text-right">درگاه</th>
                      <th class="text-center">توکن / Authority</th>
                      <th class="text-center">وضعیت</th>
                      <th class="text-right">زمان</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="att in detailedPayment.attempts" :key="att.id">
                      <td>{{ att.attemptNumber }}</td>
                      <td>{{ att.providerName }}</td>
                      <td class="text-center font-mono force-ltr text-xs select-all">{{ att.authority || '—' }}</td>
                      <td class="text-center">
                        <v-chip size="x-small" :color="getStatusInfo(att.status).color" variant="tonal">
                          {{ getStatusInfo(att.status).text }}
                        </v-chip>
                      </td>
                      <td class="font-mono text-xs">{{ formatDate(att.createdAtUtc) }}</td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>

            <!-- Transactions Ledger Section -->
            <div v-if="detailedPayment.transactions && detailedPayment.transactions.length > 0">
              <h4 class="text-subtitle-2 font-weight-bold text-slate-800 mb-2">تراکنش‌های دفتری (Ledger Transactions)</h4>
              <div class="border rounded-xl overflow-hidden">
                <table class="fm-table text-caption">
                  <thead>
                    <tr>
                      <th class="text-right">نوع عملیات</th>
                      <th class="text-right">مبلغ</th>
                      <th class="text-center">شماره مرجع</th>
                      <th class="text-center">وضعیت</th>
                      <th class="text-right">زمان</th>
                    </tr>
                  </thead>
                  <tbody>
                    <tr v-for="tx in detailedPayment.transactions" :key="tx.id">
                      <td>{{ getTransactionTypeName(tx.type) }}</td>
                      <td><PriceDisplay :price="tx.amount" /></td>
                      <td class="text-center font-mono force-ltr text-xs select-all">{{ tx.referenceNumber || tx.providerTransactionId || '—' }}</td>
                      <td class="text-center">
                        <span :class="tx.status === 1 || tx.status === 'Success' ? 'text-emerald-700 font-weight-bold' : (tx.status === 3 || tx.status === 'Pending' ? 'text-amber-600 font-weight-bold' : 'text-red-600')">
                          {{ getTransactionStatusName(tx.status) }}
                        </span>
                      </td>
                      <td class="font-mono text-xs">{{ formatDate(tx.createdAtUtc) }}</td>
                    </tr>
                  </tbody>
                </table>
              </div>
            </div>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.payments-view {
  display: flex;
  flex-direction: column;
}

.force-ltr {
  direction: ltr;
  text-align: left;
}
</style>
