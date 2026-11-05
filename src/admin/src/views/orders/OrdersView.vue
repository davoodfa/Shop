<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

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

// Detail modal
const showDetail = ref(false)
const selectedOrder = ref<any>(null)

// Action modals
const showStatusDialog = ref(false)
const newStatus = ref('Processing')
const statusComment = ref('')

const showCancelDialog = ref(false)
const cancelReason = ref('')

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<OrderItem>>('/api/v1/admin/orders', {
      pageNumber: page.value,
      pageSize: 20,
      status: statusFilter.value || undefined,
      search: search.value || undefined
    })
    orders.value = res.items || []
  } catch {
    orders.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const viewDetails = async (order: OrderItem) => {
  try {
    const details = await api.get<any>(`/api/v1/admin/orders/${order.id}`)
    selectedOrder.value = details
    showDetail.value = true
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری جزئیات سفارش', 'error')
  }
}

const openStatusChange = (order: any) => {
  selectedOrder.value = order
  newStatus.value = 'Processing'
  statusComment.value = ''
  showStatusDialog.value = true
}

const handleStatusChange = async () => {
  if (!selectedOrder.value) return
  try {
    await api.put(`/api/v1/admin/orders/${selectedOrder.value.id}/status`, {
      newStatus: newStatus.value,
      comment: statusComment.value || `تغییر وضعیت به ${newStatus.value}`
    })
    notify('وضعیت سفارش به‌روزرسانی شد.', 'success')
    showStatusDialog.value = false
    showDetail.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت سفارش', 'error')
  }
}

const openCancel = (order: any) => {
  selectedOrder.value = order
  cancelReason.value = 'انصراف خریدار / عدم تأیید پردازش'
  showCancelDialog.value = true
}

const handleCancel = async () => {
  if (!selectedOrder.value) return
  try {
    await api.post(`/api/v1/admin/orders/${selectedOrder.value.id}/cancel`, {
      reason: cancelReason.value
    })
    notify('سفارش لغو شد و رزرو موجودی کالاها آزاد گردید.', 'success')
    showCancelDialog.value = false
    showDetail.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در لغو سفارش', 'error')
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
const formatDate = (iso: string) => {
  try {
    return new Date(iso).toLocaleDateString('fa-IR')
  } catch {
    return iso
  }
}

const getStatusColor = (status: string) => {
  switch (status) {
    case 'Paid':
    case 'Processing':
      return 'info'
    case 'Shipped':
      return 'purple'
    case 'Delivered':
      return 'success'
    case 'Cancelled':
      return 'error'
    default:
      return 'warning'
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت سفارش‌ها</h1>
        <p class="text-caption text-grey">پایش، پردازش، بسته‌بندی و تغییر وضعیت سفارش‌های خرید</p>
      </div>
    </div>

    <!-- Filters -->
    <v-card elevation="2" rounded="xl" class="pa-4 mb-4">
      <v-row align="center">
        <v-col cols="12" md="5">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            label="جستجوی شماره سفارش..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            @keyup.enter="loadData"
            @click:clear="loadData"
          ></v-text-field>
        </v-col>
        <v-col cols="12" md="4">
          <v-select
            v-model="statusFilter"
            :items="[
              { title: 'همه وضعیت‌ها', value: '' },
              { title: 'در انتظار پرداخت (PendingPayment)', value: 'PendingPayment' },
              { title: 'پرداخت شده (Paid)', value: 'Paid' },
              { title: 'در حال پردازش (Processing)', value: 'Processing' },
              { title: 'ارسال شده (Shipped)', value: 'Shipped' },
              { title: 'تحویل داده شده (Delivered)', value: 'Delivered' },
              { title: 'لغو شده (Cancelled)', value: 'Cancelled' }
            ]"
            item-title="title"
            item-value="value"
            label="فیلتر وضعیت سفارش"
            variant="outlined"
            density="compact"
            hide-details
            @update:model-value="loadData"
          ></v-select>
        </v-col>
        <v-col cols="12" md="3">
          <v-btn color="primary" block variant="tonal" prepend-icon="mdi-filter" @click="loadData">
            اعمال فیلتر
          </v-btn>
        </v-col>
      </v-row>
    </v-card>

    <!-- Orders Table -->
    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">شماره سفارش</th>
            <th class="text-right">تحویل‌گیرنده</th>
            <th class="text-right">شهر مقصد</th>
            <th class="text-right">مبلغ فاکتور</th>
            <th class="text-right">وضعیت سفارش</th>
            <th class="text-right">وضعیت پرداخت</th>
            <th class="text-right">تاریخ ثبت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="8" class="text-center py-6">در حال دریافت لیست سفارش‌ها...</td>
          </tr>
          <tr v-else-if="orders.length === 0">
            <td colspan="8" class="text-center py-6 text-grey">سفارشی مطابق فیلتر یافت نشد.</td>
          </tr>
          <tr v-for="ord in orders" :key="ord.id">
            <td class="font-mono font-weight-bold">{{ ord.orderNumber }}</td>
            <td>{{ ord.shippingAddress?.firstName }} {{ ord.shippingAddress?.lastName }}</td>
            <td class="text-caption">{{ ord.shippingAddress?.city }}</td>
            <td class="font-weight-bold">{{ formatPrice(ord.totalAmount) }} ت</td>
            <td>
              <v-chip size="x-small" :color="getStatusColor(ord.status)" class="font-weight-bold">
                {{ ord.status }}
              </v-chip>
            </td>
            <td>
              <v-chip size="x-small" :color="ord.paymentStatus === 'Succeeded' ? 'success' : 'grey'">
                {{ ord.paymentStatus }}
              </v-chip>
            </td>
            <td class="text-caption">{{ formatDate(ord.createdAtUtc) }}</td>
            <td class="text-center">
              <v-btn
                icon="mdi-eye-outline"
                size="small"
                variant="text"
                color="primary"
                @click="viewDetails(ord)"
                title="مشاهده فاکتور و جزئیات"
              ></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Order Detail Dialog -->
    <v-dialog v-model="showDetail" max-width="800">
      <v-card v-if="selectedOrder" rounded="xl" class="pa-6">
        <div class="d-flex align-center justify-space-between mb-4 pb-3 border-b">
          <div>
            <h2 class="text-h6 font-weight-black font-mono">سفارش: {{ selectedOrder.orderNumber }}</h2>
            <span class="text-caption text-grey">ثبت شده در: {{ formatDate(selectedOrder.createdAtUtc) }}</span>
          </div>

          <div class="d-flex gap-2">
            <v-chip :color="getStatusColor(selectedOrder.status)" class="font-weight-bold">
              {{ selectedOrder.status }}
            </v-chip>
            <v-btn
              v-if="selectedOrder.status !== 'Delivered' && selectedOrder.status !== 'Cancelled'"
              size="small"
              color="primary"
              variant="tonal"
              prepend-icon="mdi-pencil"
              @click="openStatusChange(selectedOrder)"
            >
              تغییر وضعیت
            </v-btn>
            <v-btn
              v-if="selectedOrder.status !== 'Cancelled'"
              size="small"
              color="error"
              variant="tonal"
              prepend-icon="mdi-cancel"
              @click="openCancel(selectedOrder)"
            >
              لغو سفارش
            </v-btn>
          </div>
        </div>

        <!-- Address Snapshot -->
        <div class="bg-grey-lighten-4 pa-4 rounded-xl mb-4 text-caption leading-relaxed">
          <div class="font-weight-bold mb-1">نشانی تحویل‌گیرنده (فریز شده):</div>
          <div>{{ selectedOrder.shippingAddress?.firstName }} {{ selectedOrder.shippingAddress?.lastName }} (تلفن: {{ selectedOrder.shippingAddress?.phoneNumber }})</div>
          <div>{{ selectedOrder.shippingAddress?.province }}، {{ selectedOrder.shippingAddress?.city }}، {{ selectedOrder.shippingAddress?.streetAddress }}</div>
          <div>کد پستی: {{ selectedOrder.shippingAddress?.postalCode }}</div>
        </div>

        <!-- Items -->
        <v-table density="compact" class="mb-4">
          <thead>
            <tr>
              <th class="text-right">کالا</th>
              <th class="text-right">SKU</th>
              <th class="text-right">تعداد</th>
              <th class="text-right">قیمت واحد</th>
              <th class="text-right">جمع کل</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="it in selectedOrder.items" :key="it.id">
              <td class="font-weight-bold">{{ it.productName }}</td>
              <td class="font-mono text-caption">{{ it.sku }}</td>
              <td>{{ it.quantity }}</td>
              <td>{{ formatPrice(it.unitPrice) }} ت</td>
              <td class="font-weight-bold">{{ formatPrice(it.totalPrice) }} ت</td>
            </tr>
          </tbody>
        </v-table>

        <!-- Summary -->
        <div class="d-flex justify-end">
          <div class="w-50 text-caption space-y-1">
            <div class="d-flex justify-space-between"><span>جمع اقلام:</span><span class="font-weight-bold">{{ formatPrice(selectedOrder.subtotal) }} ت</span></div>
            <div class="d-flex justify-space-between"><span>هزینه ارسال:</span><span class="font-weight-bold">{{ formatPrice(selectedOrder.shippingFee) }} ت</span></div>
            <div v-if="selectedOrder.discountAmount > 0" class="d-flex justify-space-between text-error"><span>تخفیف:</span><span class="font-weight-bold">- {{ formatPrice(selectedOrder.discountAmount) }} ت</span></div>
            <div class="d-flex justify-space-between text-subtitle-2 font-weight-black pt-2 border-t"><span>مبلغ قابل پرداخت:</span><span class="text-primary font-weight-black">{{ formatPrice(selectedOrder.totalAmount) }} تومان</span></div>
          </div>
        </div>

        <v-card-actions class="justify-end mt-4">
          <v-btn variant="text" @click="showDetail = false">بستن</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Change Status Dialog -->
    <v-dialog v-model="showStatusDialog" max-width="450">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تغییر وضعیت سفارش</v-card-title>
        <v-card-text>
          <v-select
            v-model="newStatus"
            :items="['Paid', 'Processing', 'Shipped', 'Delivered']"
            label="وضعیت جدید *"
            variant="outlined"
            density="compact"
            class="mb-3"
          ></v-select>
          <v-text-field
            v-model="statusComment"
            label="توضیح یا علت تغییر"
            variant="outlined"
            density="compact"
          ></v-text-field>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showStatusDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleStatusChange">تأیید وضعیت</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Cancel Dialog -->
    <v-dialog v-model="showCancelDialog" max-width="450">
      <v-card rounded="xl" class="pa-4 text-center">
        <v-card-title class="font-weight-bold justify-center text-error">لغو سفارش خرید</v-card-title>
        <v-card-text>
          <p class="text-caption text-grey mb-3">با لغو این سفارش، سهمیه موجودی رزرو شده اقلام به انبار فروشگاه بازگردانده خواهد شد.</p>
          <v-text-field v-model="cancelReason" label="علت لغو سفارش *" variant="outlined" density="compact" required></v-text-field>
        </v-card-text>
        <v-card-actions class="justify-center gap-2">
          <v-btn variant="text" @click="showCancelDialog = false">انصراف</v-btn>
          <v-btn color="error" variant="flat" @click="handleCancel">تأیید لغو سفارش</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
