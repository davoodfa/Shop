<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'
import LoadingSkeleton from '@/components/common/LoadingSkeleton.vue'

interface CouponItem {
  id: string
  code: string
  description?: string
  discountType: number | string
  discountValue: number
  usageLimit?: number | null
  timesUsed: number
  perCustomerUsageLimit?: number | null
  minOrderAmount?: number | null
  maxDiscountAmount?: number | null
  eligibilityType: number | string
  isActive: boolean
  startDateUtc?: string | null
  endDateUtc?: string | null
}

interface CampaignItem {
  id: string
  name: string
  description?: string
  priority: number
  discountType: number | string
  discountValue: number
  canCombineWithCoupons: boolean
  isActive: boolean
}

const coupons = ref<CouponItem[]>([])
const campaigns = ref<CampaignItem[]>([])
const activeTab = ref('coupons')
const isLoading = ref(false)
const isSaving = ref(false)

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'تخفیف‌ها و کوپن‌ها', to: '/promotions' }
]

const createDefaultCouponForm = () => ({
  code: '',
  discountType: 1,
  discountValue: 15,
  minOrderAmount: 200000 as number | null | '',
  usageLimit: 100 as number | null | '',
  perCustomerUsageLimit: 1 as number | null | '',
  eligibilityType: 1
})

// Coupon Modal
const showCouponDialog = ref(false)
const couponForm = ref(createDefaultCouponForm())

const isPercentageDiscount = (discountType: number | string) =>
  discountType === 1 || discountType === 'Percentage'

const toNullableNumber = (val: number | string | null | undefined): number | null => {
  if (val === '' || val === null || val === undefined) return null
  const num = Number(val)
  return Number.isFinite(num) ? num : null
}

const loadData = async () => {
  isLoading.value = true
  try {
    const [coupRes, campRes] = await Promise.all([
      api.get<CouponItem[]>('/api/v1/admin/promotions/coupons'),
      api.get<CampaignItem[]>('/api/v1/admin/promotions/campaigns')
    ])
    coupons.value = Array.isArray(coupRes) ? coupRes : []
    campaigns.value = Array.isArray(campRes) ? campRes : []
  } catch {
    coupons.value = []
    campaigns.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleSaveCoupon = async () => {
  const code = couponForm.value.code.trim()
  const discountValue = Number(couponForm.value.discountValue)

  if (!code || !Number.isFinite(discountValue) || discountValue <= 0) {
    notify('کد کوپن و میزان تخفیف الزامی است.', 'warning')
    return
  }

  if (couponForm.value.discountType === 1 && discountValue > 100) {
    notify('درصد تخفیف نمی‌تواند بیشتر از ۱۰۰ باشد.', 'warning')
    return
  }

  const now = new Date()
  const payload = {
    code,
    discountType: couponForm.value.discountType,
    discountValue,
    minOrderAmount: toNullableNumber(couponForm.value.minOrderAmount),
    maxDiscountAmount: null,
    usageLimit: toNullableNumber(couponForm.value.usageLimit),
    perCustomerUsageLimit: toNullableNumber(couponForm.value.perCustomerUsageLimit),
    eligibilityType: couponForm.value.eligibilityType,
    startDateUtc: now.toISOString(),
    endDateUtc: new Date(now.getTime() + 30 * 24 * 3600 * 1000).toISOString()
  }

  isSaving.value = true
  try {
    await api.post('/api/v1/admin/promotions/coupons', payload)
    notify('کوپن تخفیف با موفقیت ایجاد گردید.', 'success')
    showCouponDialog.value = false
    couponForm.value = createDefaultCouponForm()
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت کوپن', 'error')
  } finally {
    isSaving.value = false
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="promotions-view">
    <!-- Header -->
    <AdminPageHeader
      title="تخفیف‌ها، کوپن‌ها و کمپین‌ها"
      description="مدیریت کدهای تخفیف، سقف استفاده کاربران و کمپین‌های تخفیف خودکار"
      :breadcrumbs="breadcrumbs"
      :count="activeTab === 'coupons' ? coupons.length : campaigns.length"
      :count-label="activeTab === 'coupons' ? 'کوپن' : 'کمپین'"
    >
      <template #actions>
        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-ticket-percent-outline"
          class="font-weight-bold"
          @click="showCouponDialog = true"
        >
          تعریف کوپن تخفیف
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Tabs -->
    <div class="fm-card mb-4 pa-2">
      <v-tabs v-model="activeTab" color="primary" density="comfortable">
        <v-tab value="coupons" class="font-weight-bold">
          <v-icon start icon="mdi-ticket-confirmation-outline"></v-icon>
          کدهای تخفیف (Coupons)
        </v-tab>
        <v-tab value="campaigns" class="font-weight-bold">
          <v-icon start icon="mdi-bullhorn-outline"></v-icon>
          کمپین‌های فروشگاهی
        </v-tab>
      </v-tabs>
    </div>

    <!-- Coupons Table -->
    <div v-if="activeTab === 'coupons'" class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">کد تخفیف</th>
            <th class="text-right">نوع تخفیف</th>
            <th class="text-right">میزان تخفیف</th>
            <th class="text-center">دفعات استفاده</th>
            <th class="text-center">سقف هر مشتری</th>
            <th class="text-right">حداقل سفارش</th>
            <th class="text-center">وضعیت</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="4" :cols="7" />
        </tbody>

        <tbody v-else-if="coupons.length === 0">
          <tr>
            <td colspan="7" class="pa-0">
              <EmptyState
                title="هیچ کوپن تخفیفی یافت نشد"
                description="برای افزایش فروش و جذب مشتریان، اولین کد تخفیف را ایجاد کنید."
                action-text="ایجاد کد تخفیف"
                @action="showCouponDialog = true"
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="c in coupons" :key="c.id">
            <!-- Code -->
            <td>
              <span class="code-ltr font-mono font-weight-black text-primary px-2 py-1 bg-green-50 rounded">
                {{ c.code }}
              </span>
            </td>

            <!-- Type -->
            <td>
              <span class="text-caption text-slate-700">
                {{ isPercentageDiscount(c.discountType) ? 'درصدی (%)' : 'مبلغ ثابت' }}
              </span>
            </td>

            <!-- Value -->
            <td>
              <span class="font-weight-bold text-slate-800">
                {{ isPercentageDiscount(c.discountType) ? `${c.discountValue}٪` : `${formatPrice(c.discountValue)} تومان` }}
              </span>
            </td>

            <!-- Used count -->
            <td class="text-center">
              <span class="text-caption text-slate-700 font-mono">
                {{ c.timesUsed }} / {{ c.usageLimit || '∞' }}
              </span>
            </td>

            <!-- Per customer -->
            <td class="text-center">
              <span class="text-caption text-slate-600">
                {{ c.perCustomerUsageLimit ? `${c.perCustomerUsageLimit} بار` : 'نامحدود' }}
              </span>
            </td>

            <!-- Min Order -->
            <td>
              <span v-if="c.minOrderAmount" class="text-caption text-slate-700 font-weight-medium">
                {{ formatPrice(c.minOrderAmount) }} ت
              </span>
              <span v-else class="text-slate-400 text-caption">—</span>
            </td>

            <!-- Status -->
            <td class="text-center">
              <v-chip
                size="small"
                variant="tonal"
                :color="c.isActive ? 'success' : 'slate-500'"
                class="font-weight-medium"
              >
                {{ c.isActive ? 'فعال' : 'منقضی شده' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Campaigns Table -->
    <div v-else class="fm-card fm-table-wrapper">
      <table class="fm-table">
        <thead>
          <tr>
            <th class="text-right">عنوان کمپین</th>
            <th class="text-center">اولویت</th>
            <th class="text-right">نوع تخفیف</th>
            <th class="text-right">میزان</th>
            <th class="text-center">ترکیب با کوپن</th>
            <th class="text-center">وضعیت</th>
          </tr>
        </thead>

        <tbody v-if="isLoading">
          <LoadingSkeleton :rows="3" :cols="6" />
        </tbody>

        <tbody v-else-if="campaigns.length === 0">
          <tr>
            <td colspan="6" class="pa-0">
              <EmptyState
                title="کمپینی ثبت نشده است"
                description="کمپین‌های تخفیف خودکار دوره‌ای در مناسبت‌ها اعمال می‌شوند."
              />
            </td>
          </tr>
        </tbody>

        <tbody v-else>
          <tr v-for="camp in campaigns" :key="camp.id">
            <td class="font-weight-bold text-slate-800">{{ camp.name }}</td>
            <td class="text-center font-mono text-caption">{{ camp.priority }}</td>
            <td class="text-caption text-slate-600">
              {{ isPercentageDiscount(camp.discountType) ? 'درصدی (%)' : 'مبلغ ثابت' }}
            </td>
            <td class="font-weight-bold text-slate-800">
              {{ isPercentageDiscount(camp.discountType) ? `${camp.discountValue}٪` : `${formatPrice(camp.discountValue)} تومان` }}
            </td>
            <td class="text-center">
              <v-chip
                size="x-small"
                variant="tonal"
                :color="camp.canCombineWithCoupons ? 'info' : 'slate-500'"
              >
                {{ camp.canCombineWithCoupons ? 'مجاز' : 'غیرمجاز' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-chip
                size="x-small"
                variant="tonal"
                :color="camp.isActive ? 'success' : 'slate-500'"
              >
                {{ camp.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <!-- Create Coupon Dialog -->
    <v-dialog v-model="showCouponDialog" max-width="560">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>تعریف کد تخفیف جدید</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showCouponDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSaveCoupon">
            <v-row dense>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model="couponForm.code"
                  label="کد کوپن *"
                  placeholder="مثال: YALDA1403"
                  variant="outlined"
                  density="comfortable"
                  class="force-ltr mb-3"
                  required
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-select
                  v-model="couponForm.discountType"
                  :items="[
                    { title: 'درصدی (%)', value: 1 },
                    { title: 'مبلغ ثابت (تومان)', value: 2 }
                  ]"
                  item-title="title"
                  item-value="value"
                  label="نوع تخفیف"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-select>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="couponForm.discountValue"
                  label="میزان تخفیف *"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                  required
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="couponForm.perCustomerUsageLimit"
                  label="سقف استفاده هر مشتری"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="couponForm.minOrderAmount"
                  label="حداقل سبد خرید (تومان)"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="couponForm.usageLimit"
                  label="سقف کل دفعات مصرف"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-text-field>
              </v-col>
              <v-col cols="12">
                <v-select
                  v-model="couponForm.eligibilityType"
                  :items="[
                    { title: 'همه مشتریان (عمومی)', value: 1 },
                    { title: 'مشتریان خرید اولی', value: 3 }
                  ]"
                  item-title="title"
                  item-value="value"
                  label="اهلیت مشتری"
                  variant="outlined"
                  density="comfortable"
                  class="mb-3"
                ></v-select>
              </v-col>
            </v-row>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showCouponDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                ایجاد کوپن
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.promotions-view {
  display: flex;
  flex-direction: column;
}
</style>
