<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { useRouter } from 'vue-router'
import { api, notify } from '@/services/api'

const router = useRouter()

const currentStep = ref(1)
const loading = ref(false)
const saving = ref(false)
const publishing = ref(false)
const creatingStarter = ref(false)

const setupStatus = ref<{
  setupStatus: number
  setupStatusDescription: string
  activeStep: number
  completedSteps: number[]
  settings: any
  isReadyForPublication: boolean
  missingRequirements: string[]
} | null>(null)

// Step 1: Identity
const identityForm = ref({
  storeName: '',
  description: '',
  logoUrl: '',
  faviconUrl: '',
  contactPhone: '',
  contactEmail: '',
  address: '',
  domain: ''
})

// Step 2: Financial
const financialForm = ref({
  currency: 'TOMAN',
  displayCurrencyUnit: 'تومان',
  internalCurrencyUnit: 'TOMAN',
  currencyPrecision: 0,
  vatRatePercentage: 10,
  pricesIncludeVat: true
})

// Step 3: Catalog starter
const selectedStarterGroup = ref('grocery')

// Step 4: Inventory
const inventoryForm = ref({
  defaultWarehouseName: 'انبار مرکزی فروشگاه',
  defaultWarehouseCode: 'WH-CENTRAL-01',
  defaultLowStockThreshold: 5,
  notifyOnLowStock: true
})

// Step 5: Shipping
const shippingForm = ref({
  primaryMethodName: 'ارسال با پیک اختصاصی',
  primaryMethodCost: 35000,
  freeShippingThreshold: 500000,
  estimatedDays: 1
})

// Step 6: Payment
const paymentForm = ref({
  provider: 'ZarinPal',
  merchantId: '00000000-0000-0000-0000-000000000000',
  isSandbox: true,
  isActive: true
})

// Step 7: Homepage
const homepageForm = ref({
  heroTitle: 'فروشگاه اینترنتی مدرن',
  heroSubtitle: 'خرید آسان، قیمت مناسب و تحویل سریع درب منزل',
  heroBannerUrl: '/uploads/banners/hero-default.svg',
  featuredCategorySlugs: [] as string[]
})

// Step 8: SEO & Publication
const seoForm = ref({
  siteTitle: 'فروشگاه اینترنتی مدرن | مرجع تخصصی خرید آنلاین',
  metaDescription: 'خرید اینترنتی انواع محصولات با بهترین قیمت، تحویل سریع، ضمانت اصالت و بازگشت کالا',
  defaultKeywords: 'خرید آنلاین, فروشگاه اینترنتی, بهترین قیمت',
  canonicalDomain: 'https://myshop.ir'
})

const isStepCompleted = (stepNum: number) => {
  return setupStatus.value?.completedSteps?.includes(stepNum) ?? false
}

const loadSetupStatus = async () => {
  loading.value = true
  try {
    const res = await api.request<{ isSuccess: boolean; data: any }>('api/v1/admin/store-setup/status')
    if (res.isSuccess) {
      setupStatus.value = res.data
      currentStep.value = res.data.activeStep || 1

      const s = res.data.settings
      if (s) {
        if (s.identity) identityForm.value = { ...identityForm.value, ...s.identity }
        if (s.financial) financialForm.value = { ...financialForm.value, ...s.financial }
        if (s.inventory) inventoryForm.value = { ...inventoryForm.value, ...s.inventory }
        if (s.shipping) shippingForm.value = { ...shippingForm.value, ...s.shipping }
        if (s.payment) paymentForm.value = { ...paymentForm.value, ...s.payment }
        if (s.homepage) homepageForm.value = { ...homepageForm.value, ...s.homepage }
        if (s.seo) seoForm.value = { ...seoForm.value, ...s.seo }
      }
    }
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری وضعیت راه‌اندازی', 'error')
  } finally {
    loading.value = false
  }
}

const saveStep = async (stepNum: number) => {
  saving.value = true
  let payload: any = {}

  switch (stepNum) {
    case 1: payload = identityForm.value; break
    case 2: payload = financialForm.value; break
    case 3: payload = { note: 'Catalog setup reviewed' }; break
    case 4: payload = inventoryForm.value; break
    case 5: payload = shippingForm.value; break
    case 6: payload = paymentForm.value; break
    case 7: payload = homepageForm.value; break
    case 8: payload = seoForm.value; break
  }

  try {
    const res = await api.request<{ isSuccess: boolean; data: any; message: string }>(`api/v1/admin/store-setup/step/${stepNum}`, {
      method: 'POST',
      body: payload
    })
    if (res.isSuccess) {
      notify(res.message || `مرحله ${stepNum} با موفقیت ذخیره شد.`, 'success')
      setupStatus.value = res.data
      if (currentStep.value < 8) {
        currentStep.value++
      }
    }
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره مرحله', 'error')
  } finally {
    saving.value = false
  }
}

const createStarterCategories = async () => {
  creatingStarter.value = true
  try {
    const res = await api.request<{ isSuccess: boolean; data: number; message: string }>('api/v1/admin/store-setup/starter-categories', {
      method: 'POST',
      body: { templateGroup: selectedStarterGroup.value }
    })
    if (res.isSuccess) {
      notify(res.message || 'دسته‌بندی‌های پایه ایجاد شدند.', 'success')
      await loadSetupStatus()
    }
  } catch (err: any) {
    notify(err.message || 'خطا در ایجاد دسته‌بندی‌های الگو', 'error')
  } finally {
    creatingStarter.value = false
  }
}

const publishStore = async () => {
  publishing.value = true
  try {
    const res = await api.request<{ isSuccess: boolean; message: string }>('api/v1/admin/store-setup/publish', {
      method: 'POST'
    })
    if (res.isSuccess) {
      notify(res.message || 'فروشگاه واقعی با موفقیت منتشر شد!', 'success')
      router.push('/dashboard')
    }
  } catch (err: any) {
    notify(err.message || 'خطا در انتشار فروشگاه', 'error')
  } finally {
    publishing.value = false
  }
}

const onCurrencyChange = (val: string) => {
  financialForm.value.currency = val
  if (val === 'TOMAN') {
    financialForm.value.displayCurrencyUnit = 'تومان'
    financialForm.value.internalCurrencyUnit = 'TOMAN'
    financialForm.value.currencyPrecision = 0
  } else {
    financialForm.value.displayCurrencyUnit = 'ریال'
    financialForm.value.internalCurrencyUnit = 'IRR'
    financialForm.value.currencyPrecision = 0
  }
}

onMounted(() => {
  loadSetupStatus()
})
</script>

<template>
  <div class="store-setup-wizard">
    <!-- Header -->
    <div class="d-flex align-center justify-space-between mb-6">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">ویزارد راه‌اندازی فروشگاه جدید</h1>
        <p class="text-body-2 text-medium-emphasis">
          راهنمای گام‌به‌گام ۸ مرحله‌ای جهت پیکربندی هویت، مسائل مالی، کاتالوگ، انبار، ارسال، پرداخت و سئو
        </p>
      </div>

      <v-btn
        variant="outlined"
        color="secondary"
        prepend-icon="mdi-arrow-right"
        to="/demo-data"
      >
        بازگشت به مدیریت دمو
      </v-btn>
    </div>

    <!-- Stepper Navigation -->
    <v-card elevation="1" class="mb-6 rounded-lg pa-4 border">
      <div class="stepper-nav d-flex flex-wrap gap-2 justify-space-between">
        <v-btn
          v-for="step in 8"
          :key="step"
          size="small"
          :variant="currentStep === step ? 'flat' : (isStepCompleted(step) ? 'tonal' : 'outlined')"
          :color="currentStep === step ? 'primary' : (isStepCompleted(step) ? 'success' : 'grey')"
          @click="currentStep = step"
          class="font-weight-bold"
        >
          <v-icon
            :icon="isStepCompleted(step) ? 'mdi-check-circle' : 'mdi-circle-outline'"
            start
            size="16"
          ></v-icon>
          گام {{ step }}
        </v-btn>
      </div>
    </v-card>

    <!-- Step Forms Container -->
    <v-card elevation="1" class="rounded-lg pa-6 border">
      <!-- Step 1: Store Identity -->
      <div v-if="currentStep === 1">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-store" color="primary"></v-icon>
          گام اول: هویت و مشخصات عمومی فروشگاه
        </h2>
        <v-row>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.storeName"
              label="نام رسمی فروشگاه *"
              variant="outlined"
              density="comfortable"
              placeholder="مثال: فروشگاه تازهچین"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.domain"
              label="دامنه اصلی وب‌سایت"
              variant="outlined"
              density="comfortable"
              placeholder="مثال: https://myshop.ir"
            ></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-textarea
              v-model="identityForm.description"
              label="توضیحات و شعار فروشگاه"
              variant="outlined"
              rows="2"
              placeholder="شرح کوتاه درباره مأموریت و ارزش‌های فروشگاه"
            ></v-textarea>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.contactPhone"
              label="تلفن پشتیبانی"
              variant="outlined"
              density="comfortable"
              placeholder="۰۲۱-۸۸۸۸۸۸۸۸"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.contactEmail"
              label="ایمیل سازمانی"
              variant="outlined"
              density="comfortable"
              placeholder="support@myshop.ir"
            ></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-text-field
              v-model="identityForm.address"
              label="نشانی فیزیکی دفتر یا انبار مرکزی"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
        </v-row>
      </div>

      <!-- Step 2: Financial Configuration -->
      <div v-if="currentStep === 2">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-cash-register" color="primary"></v-icon>
          گام دوم: تنظیمات مالی و واحد پولی (تومان و ریال)
        </h2>
        <v-alert type="info" variant="tonal" class="mb-4">
          سیستم به صورت صریح میان «تومان» و «ریال» تمایز قائل شده و هیچ‌گونه تبدیل خودکار و ضمنی رخ نخواهد داد.
        </v-alert>

        <v-row>
          <v-col cols="12" md="6">
            <v-select
              :model-value="financialForm.currency"
              @update:model-value="onCurrencyChange"
              :items="[
                { title: 'تومان (توصیه‌شده برای فروشگاه‌های ایران)', value: 'TOMAN' },
                { title: 'ریال ایران (IRR)', value: 'IRR' }
              ]"
              item-title="title"
              item-value="value"
              label="واحد پولی اصلی *"
              variant="outlined"
              density="comfortable"
            ></v-select>
          </v-col>

          <v-col cols="12" md="6">
            <v-text-field
              v-model="financialForm.displayCurrencyUnit"
              label="پسوند نمایش قیمت در سایت"
              variant="outlined"
              density="comfortable"
              readonly
            ></v-text-field>
          </v-col>

          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="financialForm.vatRatePercentage"
              label="نرخ مالیات بر ارزش افزوده (VAT) به درصد"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>

          <v-col cols="12" md="6">
            <v-switch
              v-model="financialForm.pricesIncludeVat"
              color="primary"
              label="قیمت‌های درج‌شده کالاها شامل مالیات بر ارزش افزوده هستند"
              hide-details
            ></v-switch>
          </v-col>
        </v-row>
      </div>

      <!-- Step 3: Catalog Setup -->
      <div v-if="currentStep === 3">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-shape" color="primary"></v-icon>
          گام سوم: ایجاد کاتالوگ و دسته‌بندی‌ها
        </h2>

        <v-card variant="outlined" class="pa-4 mb-4 rounded-lg bg-slate-50">
          <h3 class="text-subtitle-1 font-weight-bold mb-2">قالب‌های دسته‌بندی اختیاری (Starter Templates)</h3>
          <p class="text-body-2 text-medium-emphasis mb-3">
            می‌توانید برای تسریع کار، یک ساختار دسته‌بندی استاندارد بدون کالای جعلی انتخاب فرمایید:
          </p>
          <div class="d-flex align-center gap-3">
            <v-select
              v-model="selectedStarterGroup"
              :items="[
                { title: 'سوپرمارکت و مواد غذایی', value: 'grocery' },
                { title: 'کالای دیجیتال و الکترونیک', value: 'digital' },
                { title: 'مد و پوشاک', value: 'fashion' },
                { title: 'فروشگاه عمومی', value: 'general' }
              ]"
              item-title="title"
              item-value="value"
              density="compact"
              variant="outlined"
              style="max-width: 280px"
              hide-details
            ></v-select>

            <v-btn
              color="primary"
              variant="tonal"
              :loading="creatingStarter"
              @click="createStarterCategories"
            >
              افزودن دسته‌های الگو
            </v-btn>
          </div>
        </v-card>

        <div class="d-flex gap-3">
          <v-btn color="secondary" variant="outlined" prepend-icon="mdi-plus" to="/categories">
            مدیریت دستی دسته‌بندی‌ها
          </v-btn>
          <v-btn color="secondary" variant="outlined" prepend-icon="mdi-plus" to="/products">
            افزودن کالا به کاتالوگ
          </v-btn>
        </div>
      </div>

      <!-- Step 4: Inventory -->
      <div v-if="currentStep === 4">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-warehouse" color="primary"></v-icon>
          گام چهارم: انبار و سیستم موجودی
        </h2>
        <v-row>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="inventoryForm.defaultWarehouseName"
              label="نام انبار پیش‌فرض *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="inventoryForm.defaultWarehouseCode"
              label="کد انبار *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="inventoryForm.defaultLowStockThreshold"
              label="آستانه هشدار کسری موجودی"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-switch
              v-model="inventoryForm.notifyOnLowStock"
              color="primary"
              label="ارسال هشدار سیستمی هنگام اتمام موجودی انبار"
              hide-details
            ></v-switch>
          </v-col>
        </v-row>
      </div>

      <!-- Step 5: Shipping -->
      <div v-if="currentStep === 5">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-truck-delivery" color="primary"></v-icon>
          گام پنجم: روش‌ها و هزینه ارسال
        </h2>
        <v-row>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="shippingForm.primaryMethodName"
              label="نام شیوه ارسال اصلی *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="shippingForm.primaryMethodCost"
              label="هزینه ثابت ارسال (تومان) *"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="shippingForm.freeShippingThreshold"
              label="سقف خرید جهت ارسال رایگان (تومان)"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="shippingForm.estimatedDays"
              label="مدت زمان تخمینی تحویل (روز کاری)"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>
        </v-row>
      </div>

      <!-- Step 6: Payment -->
      <div v-if="currentStep === 6">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-credit-card-check" color="primary"></v-icon>
          گام ششم: درگاه پرداخت الکترونیک
        </h2>
        <v-row>
          <v-col cols="12" md="6">
            <v-select
              v-model="paymentForm.provider"
              :items="[
                { title: 'زرین‌پال (ZarinPal IPG)', value: 'ZarinPal' },
                { title: 'پرداخت الکترونیک سداد (Sadad)', value: 'Sadad' },
                { title: 'پرداخت در محل / کارت‌به‌کارت', value: 'Manual' }
              ]"
              item-title="title"
              item-value="value"
              label="ارائه‌دهنده درگاه پرداخت *"
              variant="outlined"
              density="comfortable"
            ></v-select>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="paymentForm.merchantId"
              label="مرچنت‌آیدی / شناسه درگاه *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-switch
              v-model="paymentForm.isSandbox"
              color="warning"
              label="حالت تستی / سندباکس درگاه پرداخت"
              hide-details
            ></v-switch>
          </v-col>
          <v-col cols="12" md="6">
            <v-switch
              v-model="paymentForm.isActive"
              color="success"
              label="فعال‌سازی درگاه پرداخت در سبد خرید"
              hide-details
            ></v-switch>
          </v-col>
        </v-row>
      </div>

      <!-- Step 7: Homepage -->
      <div v-if="currentStep === 7">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-view-dashboard-outline" color="primary"></v-icon>
          گام هفتم: طراحی و بخش‌های صفحه اول
        </h2>
        <v-row>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="homepageForm.heroTitle"
              label="تیتر بنر اصلی صفحه اول"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="homepageForm.heroSubtitle"
              label="زیرتیتر بنر اصلی"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-text-field
              v-model="homepageForm.heroBannerUrl"
              label="آدرس فایل بنر اصلی"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
        </v-row>
      </div>

      <!-- Step 8: SEO & Publication -->
      <div v-if="currentStep === 8">
        <h2 class="text-h6 font-weight-bold mb-4 d-flex align-center gap-2">
          <v-icon icon="mdi-rocket-launch" color="primary"></v-icon>
          گام هشتم: سئو و انتشار رسمی فروشگاه
        </h2>

        <v-alert
          v-if="!setupStatus?.isReadyForPublication"
          type="warning"
          variant="tonal"
          class="mb-4"
        >
          <div class="font-weight-bold mb-1">موارد الزامی جهت انتشار رسمی هنوز تکمیل نشده است:</div>
          <ul class="me-4">
            <li v-for="item in setupStatus?.missingRequirements" :key="item">{{ item }}</li>
          </ul>
        </v-alert>

        <v-alert
          v-else
          type="success"
          variant="tonal"
          class="mb-4"
        >
          تمامی اطلاعات الزامی فروشگاه تکمیل شده است و فروشگاه آماده انتشار رسمی است.
        </v-alert>

        <v-row>
          <v-col cols="12">
            <v-text-field
              v-model="seoForm.siteTitle"
              label="عنوان متا (Meta Title) صفحه اول *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-textarea
              v-model="seoForm.metaDescription"
              label="توضیحات متا (Meta Description)"
              variant="outlined"
              rows="2"
            ></v-textarea>
          </v-col>
          <v-col cols="12">
            <v-text-field
              v-model="seoForm.canonicalDomain"
              label="آدرس کانونیکال دامنه (Canonical URL)"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
        </v-row>
      </div>

      <!-- Bottom Step Actions -->
      <v-divider class="my-6"></v-divider>

      <div class="d-flex align-center justify-space-between">
        <v-btn
          variant="outlined"
          :disabled="currentStep === 1 || saving"
          @click="currentStep--"
        >
          مرحله قبل
        </v-btn>

        <div class="d-flex gap-2">
          <v-btn
            v-if="currentStep < 8"
            color="primary"
            variant="flat"
            :loading="saving"
            @click="saveStep(currentStep)"
          >
            ذخیره و مرحله بعد
          </v-btn>

          <v-btn
            v-else
            color="success"
            variant="flat"
            size="large"
            prepend-icon="mdi-check-decagram"
            :disabled="!setupStatus?.isReadyForPublication || publishing"
            :loading="publishing"
            @click="publishStore"
          >
            انتشار رسمی فروشگاه
          </v-btn>
        </div>
      </div>
    </v-card>
  </div>
</template>

<style scoped>
.gap-2 { gap: 8px; }
.gap-3 { gap: 12px; }
.gap-4 { gap: 16px; }
</style>
