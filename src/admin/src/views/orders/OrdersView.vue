<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { api, notify, type PagedList } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import PriceDisplay from '@/components/common/PriceDisplay.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'

interface OrderItem {
  id: string
  orderNumber: string
  status: string
  paymentStatus: string
  totalAmount: number
  currency: string
  itemsCount: number
  createdAtUtc: string
  shippingAddress: {
    firstName: string
    lastName: string
    phoneNumber: string
    city: string
    streetAddress: string
  }
}

const orders = ref<OrderItem[]>([])
const isLoading = ref(false)
const statusFilter = ref('')
const search = ref('')
const page = ref(1)
const totalItems = ref(0)
const pageSize = ref(15)

// Detail modal
const showDetail = ref(false)
const selectedOrder = ref<any>(null)
const isLoadingDetail = ref(false)

// Action modals
const showStatusDialog = ref(false)
const newStatus = ref('Processing')
const statusComment = ref('')
const isSavingStatus = ref(false)

const showCancelDialog = ref(false)
const cancelReason = ref('')
const isCancelling = ref(false)

const breadcrumbs = [
  { title: 'داشبورد', to: '/dashboard' },
  { title: 'سفارش‌ها', disabled: true }
]

const statusOptions = [
  { title: 'همه وضعیت‌های سفارش', value: '' },
  { title: 'در انتظار پرداخت', value: 'PendingPayment' },
  { title: 'پرداخت شده', value: 'Paid' },
  { title: 'در حال پردازش در انبار', value: 'Processing' },
  { title: 'تحویل به پیک / ارسال شده', value: 'Shipped' },
  { title: 'تحویل داده شده به مشتری', value: 'Delivered' },
  { title: 'لغو شده', value: 'Cancelled' },
  { title: 'مسترد شده', value: 'Refunded' }
]

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<OrderItem>>('/api/v1/admin/orders', {
      pageNumber: page.value,
      pageSize: pageSize.value,
      status: statusFilter.value || undefined,
      search: search.value || undefined
    })
    orders.value = res.items || []
    totalItems.value = res.totalCount || 0
  } catch (err: any) {
    orders.value = []
    totalItems.value = 0
    notify(err.message || 'خطا در بارگذاری فهرست سفارش‌ها', 'error')
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const viewDetails = async (order: OrderItem) => {
  isLoadingDetail.value = true
  showDetail.value = true
  try {
    const details = await api.get<any>(`/api/v1/admin/orders/${order.id}`)
    selectedOrder.value = details
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری جزئیات سفارش', 'error')
    showDetail.value = false
  } finally {
    isLoadingDetail.value = false
  }
}

const allowedTransitions: Record<string, string[]> = {
  PendingPayment: ['Paid', 'Cancelled'],
  Paid: ['Processing', 'Shipped', 'Cancelled', 'Refunded'],
  PaymentConfirmed: ['Processing', 'Shipped', 'Cancelled', 'Refunded'],
  Processing: ['Shipped', 'Cancelled', 'Refunded'],
  Shipped: ['Delivered', 'Cancelled', 'Refunded'],
  Delivered: ['Refunded'],
  Cancelled: [],
  Refunded: []
}

const availableStatusOptions = computed(() => {
  const current = selectedOrder.value?.status
  if (!current) return statusOptions.filter(o => o.value)
  const allowed = allowedTransitions[current] ?? []
  return statusOptions.filter(o => o.value && allowed.includes(o.value))
})

const openStatusChange = (order: any) => {
  selectedOrder.value = order
  const allowed = allowedTransitions[order.status] ?? []
  newStatus.value = allowed[0] || ''
  statusComment.value = ''
  showStatusDialog.value = true
}

const handleStatusChange = async () => {
  if (!selectedOrder.value || !newStatus.value) return
  isSavingStatus.value = true
  try {
    await api.put(`/api/v1/admin/orders/${selectedOrder.value.id}/status`, {
      status: newStatus.value,
      comment: statusComment.value || `تغییر وضعیت به ${newStatus.value}`
    })
    notify('وضعیت سفارش با موفقیت به‌روزرسانی شد.', 'success')
    showStatusDialog.value = false
    showDetail.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت سفارش', 'error')
  } finally {
    isSavingStatus.value = false
  }
}

const openCancel = (order: any) => {
  selectedOrder.value = order
  cancelReason.value = 'عدم موجودی برخی اقلام یا انصراف خریدار'
  showCancelDialog.value = true
}

const handleCancel = async () => {
  if (!selectedOrder.value) return
  isCancelling.value = true
  try {
    await api.post(`/api/v1/admin/orders/${selectedOrder.value.id}/cancel`, {
      reason: cancelReason.value
    })
    notify('سفارش با موفقیت لغو گردید.', 'success')
    showCancelDialog.value = false
    showDetail.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در لغو سفارش', 'error')
  } finally {
    isCancelling.value = false
  }
}

const getStatusBadgeClass = (st: string) => {
  switch (st) {
    case 'Paid':
    case 'PaymentConfirmed':
    case 'Delivered':
      return 'fm-badge-published'
    case 'Processing':
    case 'Shipped':
      return 'fm-badge-in-stock'
    case 'Cancelled':
      return 'fm-badge-archived'
    case 'Refunded':
      return 'fm-badge-archived'
    default:
      return 'fm-badge-draft'
  }
}

const getStatusTitle = (st: string) => {
  switch (st) {
    case 'PendingPayment': return 'در انتظار پرداخت'
    case 'Paid':
    case 'PaymentConfirmed': return 'پرداخت شده'
    case 'Processing': return 'در حال پردازش'
    case 'Shipped': return 'ارسال شده'
    case 'Delivered': return 'تحویل شده'
    case 'Cancelled': return 'لغو شده'
    case 'Refunded': return 'مسترد شده'
    default: return st
  }
}

const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR', {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    })
  } catch {
    return iso
  }
}

const formatPersianNumber = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="orders-page">
    <!-- Header -->
    <AdminPageHeader
      title="مدیریت سفارش‌ها"
      description="بررسی، پیگیری وضعیت پردازش، تسویه‌حساب و تحویل سفارش‌های مشتریان"
      :breadcrumbs="breadcrumbs"
      :badge-text="totalItems"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="secondary"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          class="font-weight-medium"
          @click="loadData"
        >
          تازه‌سازی
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Search & Filter Toolbar -->
    <div class="fm-card pa-4 mb-4">
      <v-row align="center" dense>
        <v-col cols="12" sm="6" md="5">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            placeholder="جستجوی شماره سفارش یا نام خریدار..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            rounded="lg"
            @keyup.enter="loadData"
            @click:clear="loadData"
          ></v-text-field>
        </v-col>

        <v-col cols="12" sm="6" md="4">
          <v-select
            v-model="statusFilter"
            :items="statusOptions"
            item-title="title"
            item-value="value"
            label="فیلتر وضعیت سفارش"
            variant="outlined"
            density="compact"
            hide-details
            rounded="lg"
            @update:model-value="loadData"
          ></v-select>
        </v-col>

        <v-col cols="12" sm="12" md="3" class="text-start text-md-end text-caption text-slate-500">
          نمایش <strong>{{ formatPersianNumber(orders.length) }}</strong> سفارش
        </v-col>
      </v-row>
    </div>

    <!-- Orders Table -->
    <div class="fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right" style="width: 150px;">شماره سفارش</th>
            <th class="text-right">نام مشتری و شهر</th>
            <th class="text-right" style="width: 170px;">تاریخ ثبت</th>
            <th class="text-center" style="width: 90px;">اقلام</th>
            <th class="text-right" style="width: 150px;">مبلغ کل</th>
            <th class="text-center" style="width: 140px;">وضعیت سفارش</th>
            <th class="text-center" style="width: 130px;">عملیات</th>
          </tr>
        </thead>

        <!-- Loading -->
        <tbody v-if="isLoading">
          <tr>
            <td colspan="7" class="pa-0">
              <LoadingSkeleton :rows="6" />
            </td>
          </tr>
        </tbody>

        <!-- Empty -->
        <tbody v-else-if="orders.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="سفارشی یافت نشد"
                description="هیچ سفارشی منطبق با معیارهای جستجو یا وضعیت فیلتر پیدا نشد."
              />
            </td>
          </tr>
        </tbody>

        <!-- Rows -->
        <tbody v-else>
          <tr v-for="order in orders" :key="order.id">
            <!-- Order Number -->
            <td>
              <span class="code-ltr font-mono font-weight-bold text-slate-900">
                #{{ order.orderNumber }}
              </span>
            </td>

            <!-- Customer & City -->
            <td>
              <div class="d-flex flex-column">
                <span class="font-weight-bold text-slate-800">
                  {{ order.shippingAddress?.firstName }} {{ order.shippingAddress?.lastName }}
                </span>
                <span class="text-caption text-slate-500">
                  <v-icon icon="mdi-map-marker-outline" size="12" class="me-1"></v-icon>
                  {{ order.shippingAddress?.city || 'تهران' }}
                </span>
              </div>
            </td>

            <!-- Date -->
            <td class="text-caption text-slate-600">
              {{ formatDate(order.createdAtUtc) }}
            </td>

            <!-- Items Count -->
            <td class="text-center">
              <v-chip size="small" variant="tonal" color="slate-700 font-weight-bold">
                {{ formatPersianNumber(order.itemsCount || 1) }} قلم
              </v-chip>
            </td>

            <!-- Total Amount -->
            <td>
              <PriceDisplay :price="order.totalAmount" />
            </td>

            <!-- Status -->
            <td class="text-center">
              <span class="fm-badge" :class="getStatusBadgeClass(order.status)">
                <span class="fm-badge-dot"></span>
                <span>{{ getStatusTitle(order.status) }}</span>
              </span>
            </td>

            <!-- Actions -->
            <td class="text-center">
              <div class="d-flex align-center justify-center gap-1">
                <v-btn
                  icon="mdi-eye-outline"
                  size="small"
                  variant="text"
                  color="primary"
                  title="مشاهده فاکتور و جزئیات"
                  @click="viewDetails(order)"
                ></v-btn>
                <v-btn
                  icon="mdi-swap-horizontal"
                  size="small"
                  variant="text"
                  color="secondary"
                  title="تغییر وضعیت"
                  @click="openStatusChange(order)"
                ></v-btn>
                <v-btn
                  v-if="order.status !== 'Cancelled'"
                  icon="mdi-close-circle-outline"
                  size="small"
                  variant="text"
                  color="error"
                  title="لغو سفارش"
                  @click="openCancel(order)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Order Detail Modal -->
    <v-dialog v-model="showDetail" max-width="720" scrollable>
      <v-card v-if="selectedOrder" class="fm-card border-0">
        <v-card-title class="pa-4 border-b d-flex align-center justify-space-between">
          <div class="d-flex align-center gap-3">
            <v-avatar color="primary" variant="tonal" size="36">
              <v-icon icon="mdi-receipt-text-outline" size="20"></v-icon>
            </v-avatar>
            <div>
              <h3 class="text-subtitle-1 font-weight-bold ma-0">
                فاکتور سفارش #{{ selectedOrder.orderNumber }}
              </h3>
              <span class="text-caption text-slate-500">{{ formatDate(selectedOrder.createdAtUtc) }}</span>
            </div>
          </div>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDetail = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-6">
          <!-- Customer & Address Information -->
          <div class="fm-card-subtle pa-4 mb-4">
            <h4 class="text-caption font-weight-bold text-slate-600 mb-2">مشخصات خریدار و نشانی تحویل:</h4>
            <div class="text-body-2 font-weight-bold text-slate-800">
              {{ selectedOrder.shippingAddress?.firstName }} {{ selectedOrder.shippingAddress?.lastName }} — {{ selectedOrder.shippingAddress?.phoneNumber }}
            </div>
            <div class="text-caption text-slate-600 mt-1">
              {{ selectedOrder.shippingAddress?.province ? `${selectedOrder.shippingAddress.province}، ` : '' }}{{ selectedOrder.shippingAddress?.city }}، {{ selectedOrder.shippingAddress?.streetAddress }}
            </div>
          </div>

          <!-- Items Table -->
          <h4 class="text-caption font-weight-bold text-slate-600 mb-2">اقلام سفارش داده شده:</h4>
          <v-table density="compact" class="border rounded-lg mb-4">
            <thead>
              <tr>
                <th>نام کالا</th>
                <th class="text-center">تعداد</th>
                <th class="text-left">قیمت واحد</th>
                <th class="text-left">مجموع</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="item in (selectedOrder.items || [])" :key="item.id">
                <td class="font-weight-medium">{{ item.productName }}</td>
                <td class="text-center font-weight-bold">{{ formatPersianNumber(item.quantity) }}</td>
                <td class="text-left">{{ formatPersianNumber(item.unitPrice) }} ت</td>
                <td class="text-left font-weight-bold">{{ formatPersianNumber(item.totalPrice) }} ت</td>
              </tr>
            </tbody>
          </v-table>

          <!-- Financial Breakdown -->
          <div class="d-flex flex-column gap-2 pt-3 border-t text-caption">
            <div v-if="selectedOrder.subtotal !== undefined" class="d-flex align-center justify-space-between text-slate-600">
              <span>جمع اقلام:</span>
              <span class="font-weight-medium">{{ formatPersianNumber(selectedOrder.subtotal) }} ت</span>
            </div>
            <div v-if="selectedOrder.discountAmount > 0" class="d-flex align-center justify-space-between text-error">
              <span>تخفیف:</span>
              <span class="font-weight-medium">- {{ formatPersianNumber(selectedOrder.discountAmount) }} ت</span>
            </div>
            <div v-if="selectedOrder.shippingFee !== undefined" class="d-flex align-center justify-space-between text-slate-600">
              <span>
                هزینه ارسال
                <span v-if="selectedOrder.shippingMethodName" class="text-slate-400">({{ selectedOrder.shippingMethodName }})</span>:
              </span>
              <span class="font-weight-medium">
                {{ selectedOrder.shippingFee === 0 ? 'رایگان' : `${formatPersianNumber(selectedOrder.shippingFee)} ت` }}
              </span>
            </div>
            <div v-if="selectedOrder.taxAmount > 0" class="d-flex align-center justify-space-between text-slate-600">
              <span>مالیات:</span>
              <span class="font-weight-medium">{{ formatPersianNumber(selectedOrder.taxAmount) }} ت</span>
            </div>
            <div class="d-flex align-center justify-space-between pt-2 border-t">
              <span class="font-weight-bold text-slate-800 text-body-2">مبلغ نهایی پرداختی:</span>
              <PriceDisplay :price="selectedOrder.totalAmount" size="large" />
            </div>
          </div>
        </v-card-text>

        <v-card-actions class="pa-4 border-t d-flex align-center justify-end gap-2">
          <v-btn variant="text" color="secondary" @click="showDetail = false">بستن</v-btn>
          <v-btn color="primary" variant="tonal" prepend-icon="mdi-swap-horizontal" @click="openStatusChange(selectedOrder)">
            تغییر وضعیت سفارش
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Status Change Dialog -->
    <v-dialog v-model="showStatusDialog" max-width="480">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-3 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>تغییر وضعیت سفارش #{{ selectedOrder?.orderNumber }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showStatusDialog = false"></v-btn>
        </v-card-title>
        <v-card-text class="pa-0">
          <v-alert
            v-if="availableStatusOptions.length === 0"
            type="info"
            variant="tonal"
            density="compact"
            class="mb-3"
          >
            برای سفارش با وضعیت «{{ getStatusTitle(selectedOrder?.status) }}» تغییر وضعیت دیگری مجاز نیست.
          </v-alert>
          <template v-else>
            <p class="text-caption text-slate-600 mb-3">
              وضعیت فعلی: <strong>{{ getStatusTitle(selectedOrder?.status) }}</strong>
            </p>
            <v-select
              v-model="newStatus"
              :items="availableStatusOptions"
              item-title="title"
              item-value="value"
              label="وضعیت جدید"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-select>
            <v-textarea
              v-model="statusComment"
              label="یادداشت و توضیح تغییر وضعیت"
              placeholder="علت یا جزئیات پیگیری پیک..."
              rows="2"
              variant="outlined"
              density="comfortable"
            ></v-textarea>
          </template>
        </v-card-text>
        <v-card-actions class="pa-0 mt-6 d-flex align-center justify-end gap-2">
          <v-btn variant="text" color="secondary" @click="showStatusDialog = false">انصراف</v-btn>
          <v-btn
            v-if="availableStatusOptions.length > 0"
            color="primary"
            variant="flat"
            :loading="isSavingStatus"
            :disabled="!newStatus"
            class="font-weight-bold px-6"
            @click="handleStatusChange"
          >
            ثبت تغییر
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Cancel Dialog -->
    <v-dialog v-model="showCancelDialog" max-width="480">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-3 font-weight-bold text-h6 text-danger d-flex align-center gap-2">
          <v-icon icon="mdi-alert-circle-outline" color="error"></v-icon>
          لغو سفارش #{{ selectedOrder?.orderNumber }}
        </v-card-title>
        <v-card-text class="pa-0">
          <p class="text-caption text-slate-600 mb-3">
            با لغو سفارش، وضعیت آن به بایگانی لغو تغییر کرده و اقلام به موجودی قابل فروش انبار بازگردانده می‌شوند.
          </p>
          <v-textarea
            v-model="cancelReason"
            label="دلیل لغو سفارش *"
            rows="2"
            variant="outlined"
            density="comfortable"
            required
          ></v-textarea>
        </v-card-text>
        <v-card-actions class="pa-0 mt-6 d-flex align-center justify-end gap-2">
          <v-btn variant="text" color="secondary" @click="showCancelDialog = false">انصراف</v-btn>
          <v-btn color="error" variant="flat" :loading="isCancelling" class="font-weight-bold px-6" @click="handleCancel">
            تأیید و لغو سفارش
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.orders-page {
  animation: fadeIn 0.2s ease-in-out;
}

.border-b {
  border-bottom: 1px solid var(--fm-border-color);
}

.border-t {
  border-top: 1px solid var(--fm-border-color);
}

@keyframes fadeIn {
  from {
    opacity: 0;
    transform: translateY(4px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>
