<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface PaymentItem {
  id: string
  orderId: string
  orderNumber: string
  providerName: string
  amount: number
  currency: string
  amountRefunded: number
  status: string
  maskedCardNumber?: string
  transactionReference?: string
  createdAtUtc: string
}

const payments = ref<PaymentItem[]>([])
const isLoading = ref(false)
const showRefundDialog = ref(false)
const selectedPayment = ref<PaymentItem | null>(null)
const refundAmount = ref(0)
const refundReason = ref('')

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<PaymentItem>>('/api/v1/admin/payments')
    payments.value = res.items || []
  } catch {
    payments.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const openRefund = (item: PaymentItem) => {
  selectedPayment.value = item
  refundAmount.value = item.amount - item.amountRefunded
  refundReason.value = 'مرجوعی کالا / توافق با مشتری'
  showRefundDialog.value = true
}

const handleRefund = async () => {
  if (!selectedPayment.value || refundAmount.value <= 0) return
  try {
    await api.post(`/api/v1/admin/payments/${selectedPayment.value.id}/refund`, {
      refundAmount: refundAmount.value,
      reason: refundReason.value
    })
    notify('عملیات بازگشت وجه (Refund) با موفقیت ثبت شد.', 'success')
    showRefundDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت استرداد وجه', 'error')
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
    case 'Succeeded':
      return 'success'
    case 'Refunded':
    case 'PartiallyRefunded':
      return 'purple'
    case 'Failed':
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
        <h1 class="text-h5 font-weight-black text-slate-800">تراکنش‌های مالی و درگاه پرداخت</h1>
        <p class="text-caption text-grey">پایش تراکنش‌های شاپرک، ارجاعات بانکی و مدیریت استرداد وجه (Refund)</p>
      </div>
    </div>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">شناسه سفارش</th>
            <th class="text-right">درگاه</th>
            <th class="text-right">مبلغ پرداختی</th>
            <th class="text-right">کد پیگیری تراکنش</th>
            <th class="text-right">وضعیت</th>
            <th class="text-right">استرداد شده</th>
            <th class="text-right">تاریخ</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="8" class="text-center py-6">در حال بارگذاری تراکنش‌ها...</td>
          </tr>
          <tr v-else-if="payments.length === 0">
            <td colspan="8" class="text-center py-6 text-grey">تراکنشی یافت نشد.</td>
          </tr>
          <tr v-for="p in payments" :key="p.id">
            <td class="font-mono font-weight-bold">{{ p.orderNumber }}</td>
            <td>{{ p.providerName }}</td>
            <td class="font-weight-bold">{{ formatPrice(p.amount) }} ت</td>
            <td class="font-mono text-caption">{{ p.transactionReference || '-' }}</td>
            <td>
              <v-chip size="x-small" :color="getStatusColor(p.status)" class="font-weight-bold">
                {{ p.status }}
              </v-chip>
            </td>
            <td class="text-caption text-purple font-weight-bold">
              {{ p.amountRefunded > 0 ? `${formatPrice(p.amountRefunded)} ت` : '-' }}
            </td>
            <td class="text-caption">{{ formatDate(p.createdAtUtc) }}</td>
            <td class="text-center">
              <v-btn
                v-if="p.status === 'Succeeded' && p.amountRefunded < p.amount"
                size="small"
                variant="tonal"
                color="purple"
                prepend-icon="mdi-cash-refund"
                @click="openRefund(p)"
              >
                استرداد وجه
              </v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Refund Dialog -->
    <v-dialog v-model="showRefundDialog" max-width="450">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">استرداد وجه تراکنش</v-card-title>
        <v-card-text>
          <div class="mb-3 text-caption text-grey">
            سفارش: <strong>{{ selectedPayment?.orderNumber }}</strong> | مبلغ کل: <strong>{{ formatPrice(selectedPayment?.amount || 0) }} ت</strong>
          </div>
          <v-text-field
            v-model.number="refundAmount"
            label="مبلغ استرداد (تومان) *"
            type="number"
            variant="outlined"
            density="compact"
            class="mb-3"
            required
          ></v-text-field>
          <v-textarea
            v-model="refundReason"
            label="علت استرداد وجه *"
            rows="2"
            variant="outlined"
            density="compact"
            required
          ></v-textarea>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showRefundDialog = false">انصراف</v-btn>
          <v-btn color="purple" variant="flat" @click="handleRefund">تأیید بازگشت وجه</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
