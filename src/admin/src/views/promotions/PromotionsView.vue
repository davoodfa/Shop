<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface CouponItem {
  id: string
  code: string
  type: string
  value: number
  usageLimit?: number
  usedCount: number
  perCustomerUsageLimit?: number
  minOrderAmount?: number
  isActive: boolean
  startDateUtc: string
  endDateUtc: string
}

interface CampaignItem {
  id: string
  title: string
  description?: string
  priority: number
  discountType: string
  discountValue: number
  canCombineWithCoupons: boolean
  isActive: boolean
}

const coupons = ref<CouponItem[]>([])
const campaigns = ref<CampaignItem[]>([])
const activeTab = ref('coupons')
const isLoading = ref(false)

// Coupon Modal
const showCouponDialog = ref(false)
const couponForm = ref({
  code: '',
  type: 'Percentage',
  value: 15,
  minOrderAmount: 200000,
  maxDiscountAmount: 500000,
  usageLimit: 100,
  perCustomerUsageLimit: 1,
  eligibilityType: 'AllCustomers',
  startDateUtc: new Date().toISOString(),
  endDateUtc: new Date(Date.now() + 30 * 24 * 3600 * 1000).toISOString()
})

const loadData = async () => {
  isLoading.value = true
  try {
    const [coupRes, campRes] = await Promise.all([
      api.get<PagedList<CouponItem>>('/api/v1/admin/promotions/coupons'),
      api.get<CampaignItem[]>('/api/v1/admin/campaigns')
    ])
    coupons.value = coupRes.items || []
    campaigns.value = campRes || []
  } catch {
    coupons.value = []
    campaigns.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleSaveCoupon = async () => {
  if (!couponForm.value.code || couponForm.value.value <= 0) return
  try {
    await api.post('/api/v1/admin/promotions/coupons', couponForm.value)
    notify('کوپن تخفیف با موفقیت ایجاد گردید.', 'success')
    showCouponDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت کوپن', 'error')
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">تخفیف‌ها، کوپن‌ها و کمپین‌ها</h1>
        <p class="text-caption text-grey">مدیریت کدهای تخفیف، سقف استفاده کاربران و کمپین‌های سراسری</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="showCouponDialog = true">
        تعریف کوپن تخفیف
      </v-btn>
    </div>

    <v-tabs v-model="activeTab" color="primary" class="mb-4">
      <v-tab value="coupons">کدهای تخفیف (Coupons)</v-tab>
      <v-tab value="campaigns">کمپین‌های فروشگاهی</v-tab>
    </v-tabs>

    <!-- Coupons Table -->
    <v-card v-if="activeTab === 'coupons'" elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">کد کوپن</th>
            <th class="text-right">نوع تخفیف</th>
            <th class="text-right">مقدار</th>
            <th class="text-right">تعداد مصرف شده</th>
            <th class="text-right">سقف هر مشتری</th>
            <th class="text-right">حداقل سفارش</th>
            <th class="text-right">وضعیت</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="7" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="coupons.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">کوپنی تعریف نشده است.</td>
          </tr>
          <tr v-for="c in coupons" :key="c.id">
            <td class="font-mono font-weight-black text-primary">{{ c.code }}</td>
            <td>{{ c.type === 'Percentage' ? 'درصدی' : 'مبلغ ثابت' }}</td>
            <td class="font-weight-bold">
              {{ c.type === 'Percentage' ? `${c.value}٪` : `${formatPrice(c.value)} ت` }}
            </td>
            <td>{{ c.usedCount }} / {{ c.usageLimit || 'نامحدود' }}</td>
            <td>{{ c.perCustomerUsageLimit || 'نامحدود' }} بار</td>
            <td>{{ c.minOrderAmount ? `${formatPrice(c.minOrderAmount)} ت` : '-' }}</td>
            <td>
              <v-chip size="x-small" :color="c.isActive ? 'success' : 'grey'">
                {{ c.isActive ? 'فعال' : 'منقضی' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Campaigns Table -->
    <v-card v-else elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">عنوان کمپین</th>
            <th class="text-right">اولویت</th>
            <th class="text-right">نوع تخفیف</th>
            <th class="text-right">میزان</th>
            <th class="text-right">ترکیب با کوپن</th>
            <th class="text-right">وضعیت</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="campaigns.length === 0">
            <td colspan="6" class="text-center py-6 text-grey">کمپینی ثبت نشده است.</td>
          </tr>
          <tr v-for="camp in campaigns" :key="camp.id">
            <td class="font-weight-bold">{{ camp.title }}</td>
            <td>{{ camp.priority }}</td>
            <td>{{ camp.discountType }}</td>
            <td class="font-weight-bold">{{ camp.discountValue }}</td>
            <td>
              <v-chip size="x-small" :color="camp.canCombineWithCoupons ? 'info' : 'grey'">
                {{ camp.canCombineWithCoupons ? 'مجاز' : 'غیرمجاز' }}
              </v-chip>
            </td>
            <td>
              <v-chip size="x-small" :color="camp.isActive ? 'success' : 'grey'">
                {{ camp.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create Coupon Dialog -->
    <v-dialog v-model="showCouponDialog" max-width="550">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تعریف کوپن تخفیف جدید</v-card-title>
        <v-card-text>
          <v-row>
            <v-col cols="12" sm="6">
              <v-text-field v-model="couponForm.code" label="کد کوپن *" variant="outlined" density="compact" class="text-uppercase" required></v-text-field>
            </v-col>
            <v-col cols="12" sm="6">
              <v-select
                v-model="couponForm.type"
                :items="[{ title: 'درصدی (%)', value: 'Percentage' }, { title: 'مبلغ ثابت', value: 'FixedAmount' }]"
                item-title="title"
                item-value="value"
                label="نوع تخفیف"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>
            <v-col cols="12" sm="6">
              <v-text-field v-model.number="couponForm.value" label="میزان تخفیف *" type="number" variant="outlined" density="compact" required></v-text-field>
            </v-col>
            <v-col cols="12" sm="6">
              <v-text-field v-model.number="couponForm.perCustomerUsageLimit" label="سقف استفاده هر مشتری" type="number" variant="outlined" density="compact"></v-text-field>
            </v-col>
            <v-col cols="12" sm="6">
              <v-text-field v-model.number="couponForm.minOrderAmount" label="حداقل سبد خرید (تومان)" type="number" variant="outlined" density="compact"></v-text-field>
            </v-col>
            <v-col cols="12" sm="6">
              <v-text-field v-model.number="couponForm.usageLimit" label="سقف کل دفعات مصرف" type="number" variant="outlined" density="compact"></v-text-field>
            </v-col>
            <v-col cols="12">
              <v-select
                v-model="couponForm.eligibilityType"
                :items="[
                  { title: 'همه مشتریان (AllCustomers)', value: 'AllCustomers' },
                  { title: 'مشتریان خرید اولی (FirstTimeCustomersOnly)', value: 'FirstTimeCustomersOnly' }
                ]"
                item-title="title"
                item-value="value"
                label="اهلیت مشتری"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showCouponDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleSaveCoupon">ایجاد کوپن</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
