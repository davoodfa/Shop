<script setup lang="ts">
import { ref, onMounted, computed } from 'vue'
import { useRouter } from 'vue-router'
import { api, notify } from '@/services/api'
import MediaPickerModal from '@/views/cms/components/MediaPickerModal.vue'

const router = useRouter()

interface StoreSetupStatusData {
  setupStatus: number
  setupStatusDescription: string
  activeStep: number
  completedSteps: number[]
  settings: any
  isReadyForPublication: boolean
  missingRequirements: string[]
}

const currentStep = ref(1)
const loading = ref(false)
const saving = ref(false)
const publishing = ref(false)
const creatingStarter = ref(false)
const importingCsv = ref(false)
const csvFile = ref<File | null>(null)
const categoriesList = ref<Array<{ name: string; slug: string }>>([])

// Media picker state
const mediaPickerOpen = ref(false)
const mediaPickerTarget = ref<'logo' | 'favicon' | 'heroBanner'>('logo')

const setupStatus = ref<StoreSetupStatusData | null>(null)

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
  provider: 'Zibal',
  merchantId: '',
  terminalId: '',
  apiKey: '',
  displayName: '',
  isSandbox: true,
  isActive: true
})

// Step 7: Homepage
const homepageForm = ref({
  heroTitle: 'فروشگاه اینترنتی مدرن',
  heroSubtitle: 'خرید آسان، قیمت مناسب و تحویل سریع درب منزل',
  heroBannerUrl: '/uploads/banners/banner-hero-fresh.webp',
  featuredCategorySlugs: [] as string[]
})

// Step 8: SEO & Publication
const seoForm = ref({
  siteTitle: 'فروشگاه اینترنتی مدرن | مرجع تخصصی خرید آنلاین',
  metaDescription: 'خرید اینترنتی انواع محصولات با بهترین قیمت، تحویل سریع، ضمانت اصالت و بازگشت کالا',
  defaultKeywords: 'خرید آنلاین, فروشگاه اینترنتی, بهترین قیمت',
  canonicalDomain: 'https://myshop.ir'
})

const currencyUnitLabel = computed(() => financialForm.value.displayCurrencyUnit || 'تومان')

const isStepCompleted = (stepNum: number) => {
  return setupStatus.value?.completedSteps?.includes(stepNum) ?? false
}

const openMediaPicker = (target: 'logo' | 'favicon' | 'heroBanner') => {
  mediaPickerTarget.value = target
  mediaPickerOpen.value = true
}

const onMediaSelected = (item: { url: string }) => {
  if (mediaPickerTarget.value === 'logo') {
    identityForm.value.logoUrl = item.url
  } else if (mediaPickerTarget.value === 'favicon') {
    identityForm.value.faviconUrl = item.url
  } else if (mediaPickerTarget.value === 'heroBanner') {
    homepageForm.value.heroBannerUrl = item.url
  }
}

const loadCategories = async () => {
  try {
    const res = await api.get<any[]>('api/v1/admin/categories')
    if (Array.isArray(res)) {
      const flat: Array<{ name: string; slug: string }> = []
      const walk = (items: any[]) => {
        for (const c of items) {
          flat.push({ name: c.name, slug: c.slug })
          if (Array.isArray(c.subCategories) && c.subCategories.length > 0) {
            walk(c.subCategories)
          }
        }
      }
      walk(res)
      categoriesList.value = flat
    }
  } catch {
    categoriesList.value = []
  }
}

const loadSetupStatus = async (preserveCurrentStep = false) => {
  loading.value = true
  try {
    const data = await api.get<StoreSetupStatusData>('api/v1/admin/store-setup/status')
    if (data) {
      setupStatus.value = data
      if (!preserveCurrentStep) {
        currentStep.value = data.activeStep || 1
      }

      const s = data.settings
      if (s) {
        if (s.identity) identityForm.value = { ...identityForm.value, ...s.identity }
        if (s.financial) financialForm.value = { ...financialForm.value, ...s.financial }
        if (s.inventory) inventoryForm.value = { ...inventoryForm.value, ...s.inventory }
        if (s.shipping) shippingForm.value = { ...shippingForm.value, ...s.shipping }
        if (s.payment) paymentForm.value = { ...paymentForm.value, ...s.payment }
        if (s.homepage) {
          homepageForm.value = {
            ...homepageForm.value,
            ...s.homepage,
            featuredCategorySlugs: Array.isArray(s.homepage.featuredCategorySlugs) ? s.homepage.featuredCategorySlugs : []
          }
        }
        if (s.seo) seoForm.value = { ...seoForm.value, ...s.seo }
      }
    }
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری وضعیت راه‌اندازی', 'error')
  } finally {
    loading.value = false
  }
}

const saveStep = async (stepNum: number, advanceStep = true): Promise<boolean> => {
  saving.value = true
  let payload: any = {}

  if (stepNum === 1 && identityForm.value.domain && seoForm.value.canonicalDomain === 'https://myshop.ir') {
    seoForm.value.canonicalDomain = identityForm.value.domain
  }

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
    const data = await api.post<StoreSetupStatusData>(`api/v1/admin/store-setup/step/${stepNum}`, payload)
    setupStatus.value = data
    notify(`اطلاعات مرحله ${stepNum} با موفقیت ذخیره شد.`, 'success')
    if (advanceStep && currentStep.value < 8) {
      currentStep.value++
    }
    return true
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره مرحله', 'error')
    return false
  } finally {
    saving.value = false
  }
}

const createStarterCategories = async () => {
  creatingStarter.value = true
  try {
    const count = await api.post<number>('api/v1/admin/store-setup/starter-categories', {
      templateGroup: selectedStarterGroup.value
    })
    notify(`تعداد ${count ?? 0} دسته‌بندی پایه ایجاد گردید.`, 'success')
    await Promise.all([loadSetupStatus(true), loadCategories()])
  } catch (err: any) {
    notify(err.message || 'خطا در ایجاد دسته‌بندی‌های الگو', 'error')
  } finally {
    creatingStarter.value = false
  }
}

const onCsvFileChange = (event: Event) => {
  const target = event.target as HTMLInputElement
  csvFile.value = target.files?.[0] ?? null
}

const downloadCsvTemplate = () => {
  const csvContent = '\uFEFFname,slug,price,sku,category,stock\nسیب قرمز، درجه یک,red-apple,35000,SKU-APPLE-01,میوه تازه,50\nبرنج طارم هاشمی,tarom-rice,125000,SKU-RICE-01,خواربار و خشکبار,25\n'
  const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' })
  const url = URL.createObjectURL(blob)
  const link = document.createElement('a')
  link.href = url
  link.download = 'catalog-template.csv'
  link.click()
  URL.revokeObjectURL(url)
}

const importCatalogCsv = async () => {
  if (!csvFile.value) {
    notify('لطفاً ابتدا یک فایل CSV انتخاب فرمایید.', 'warning')
    return
  }

  importingCsv.value = true
  try {
    const formData = new FormData()
    formData.append('file', csvFile.value)
    const count = await api.post<number>('api/v1/admin/store-setup/import-catalog', formData, true)
    notify(`تعداد ${count ?? 0} کالا با موفقیت وارد سامانه شد.`, 'success')
    csvFile.value = null
    await Promise.all([loadSetupStatus(true), loadCategories()])
  } catch (err: any) {
    notify(err.message || 'خطا در ورود فایل CSV کالاها', 'error')
  } finally {
    importingCsv.value = false
  }
}

const publishStore = async () => {
  publishing.value = true
  try {
    // Always save Step 8 SEO data before publishing so edits are never discarded
    const step8Saved = await saveStep(8, false)
    if (!step8Saved) {
      return
    }

    await api.post<boolean>('api/v1/admin/store-setup/publish')
    notify('فروشگاه واقعی با موفقیت منتشر و فعال شد!', 'success')
    router.push('/dashboard')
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
  loadCategories()
})
</script>

<template>
  <div class="store-setup-wizard">
    <!-- Header -->
    <div class="d-flex align-center justify-space-between mb-6 flex-wrap gap-3">
      <div>
        <div class="d-flex align-center gap-2 mb-1">
          <h1 class="text-h5 font-weight-bold">ویزارد راه‌اندازی فروشگاه جدید</h1>
          <v-chip
            v-if="setupStatus?.setupStatus === 3"
            color="success"
            size="small"
            variant="flat"
            prepend-icon="mdi-check-decagram"
          >
            منتشر شده
          </v-chip>
        </div>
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
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.logoUrl"
              label="آدرس لوگوی فروشگاه"
              variant="outlined"
              density="comfortable"
              placeholder="/uploads/general/logo.png"
              append-inner-icon="mdi-image-search-outline"
              @click:append-inner="openMediaPicker('logo')"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model="identityForm.faviconUrl"
              label="آدرس فاوآیکون (Favicon)"
              variant="outlined"
              density="comfortable"
              placeholder="/favicon.png"
              append-inner-icon="mdi-image-search-outline"
              @click:append-inner="openMediaPicker('favicon')"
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
          سیستم به صورت صریح میان «تومان» و «ریال» تمایز قائل شده و تنظیمات مالیات بر ارزش افزوده به قوانین مالیاتی فروشگاه اعمال می‌شود.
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
          <h3 class="text-subtitle-1 font-weight-bold mb-2">۱. قالب‌های دسته‌بندی اختیاری (Starter Templates)</h3>
          <p class="text-body-2 text-medium-emphasis mb-3">
            می‌توانید برای تسریع کار، یک ساختار دسته‌بندی استاندارد بدون کالای جعلی انتخاب فرمایید:
          </p>
          <div class="d-flex align-center gap-3 flex-wrap">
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
              style="min-width: 240px; max-width: 280px"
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

        <v-card variant="outlined" class="pa-4 mb-4 rounded-lg">
          <h3 class="text-subtitle-1 font-weight-bold mb-2">۲. ورود دسته‌جمعی کالاها با فایل CSV</h3>
          <p class="text-body-2 text-medium-emphasis mb-3">
            ستون‌های فایل CSV به ترتیب: <code>name, slug, price, sku, category, stock</code> (ستون‌های <code>sku</code>، <code>category</code> و <code>stock</code> اختیاری هستند).
          </p>
          <div class="d-flex align-center gap-3 flex-wrap">
            <input
              type="file"
              accept=".csv,text/csv"
              class="text-body-2"
              @change="onCsvFileChange"
            />
            <v-btn
              color="primary"
              variant="flat"
              prepend-icon="mdi-upload"
              :loading="importingCsv"
              :disabled="!csvFile"
              @click="importCatalogCsv"
            >
              بارگذاری فایل CSV
            </v-btn>
            <v-btn
              variant="text"
              color="secondary"
              prepend-icon="mdi-download"
              @click="downloadCsvTemplate"
            >
              دانلود فایل نمونه
            </v-btn>
          </div>
        </v-card>

        <div class="d-flex gap-3 flex-wrap">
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
              :label="`هزینه ثابت ارسال (${currencyUnitLabel}) *`"
              variant="outlined"
              type="number"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
            <v-text-field
              v-model.number="shippingForm.freeShippingThreshold"
              :label="`سقف خرید جهت ارسال رایگان (${currencyUnitLabel})`"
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
                { title: 'زیبال (Zibal - پیشنهادی)', value: 'Zibal' },
                { title: 'زرین‌پال (ZarinPal IPG)', value: 'ZarinPal' },
                { title: 'پرداخت الکترونیک سداد (Sadad)', value: 'Sadad' },
                { title: 'آسان‌پرداخت (آپ)', value: 'AsanPardakht' },
                { title: 'سامان‌کیش (SEP)', value: 'Saman' },
                { title: 'به‌پرداخت ملت', value: 'Mellat' },
                { title: 'پارسیان (PEC)', value: 'Parsian' },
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
              label="مرچنت‌آیدی / شناسه پذیرنده *"
              variant="outlined"
              density="comfortable"
              placeholder="مثال: zibal (در حالت تست زیبال) یا شناسه اختصاصی درگاه"
            ></v-text-field>
          </v-col>
          <v-col v-if="['Sadad', 'Saman', 'Mellat', 'Parsian'].includes(paymentForm.provider)" cols="12" md="6">
            <v-text-field
              v-model="paymentForm.terminalId"
              label="شماره ترمینال (Terminal ID) *"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col v-if="paymentForm.provider === 'AsanPardakht'" cols="12" md="6">
            <v-text-field
              v-model="paymentForm.apiKey"
              label="کلید API درگاه *"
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
              label="تیتر بنر اصلی صفحه اول *"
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
              append-inner-icon="mdi-image-search-outline"
              @click:append-inner="openMediaPicker('heroBanner')"
            ></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-select
              v-model="homepageForm.featuredCategorySlugs"
              :items="categoriesList"
              item-title="name"
              item-value="slug"
              label="دسته‌بندی‌های برگزیده صفحه اول"
              variant="outlined"
              density="comfortable"
              multiple
              chips
              closable-chips
            ></v-select>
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
          <v-col cols="12" md="6">
            <v-text-field
              v-model="seoForm.defaultKeywords"
              label="کلمات کلیدی پیش‌فرض (با ویرگول جدا کنید)"
              variant="outlined"
              density="comfortable"
            ></v-text-field>
          </v-col>
          <v-col cols="12" md="6">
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

      <div class="d-flex align-center justify-space-between flex-wrap gap-2">
        <v-btn
          variant="outlined"
          :disabled="currentStep === 1 || saving || publishing"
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

          <template v-else>
            <v-btn
              color="primary"
              variant="outlined"
              :loading="saving"
              :disabled="publishing"
              @click="saveStep(8, false)"
            >
              ذخیره تنظیمات سئو
            </v-btn>

            <v-btn
              color="success"
              variant="flat"
              size="large"
              prepend-icon="mdi-check-decagram"
              :disabled="!setupStatus?.isReadyForPublication || publishing || saving"
              :loading="publishing"
              @click="publishStore"
            >
              {{ setupStatus?.setupStatus === 3 ? 'بروزرسانی و انتشار مجدد' : 'انتشار رسمی فروشگاه' }}
            </v-btn>
          </template>
        </div>
      </div>
    </v-card>

    <MediaPickerModal
      v-model="mediaPickerOpen"
      title="انتخاب تصویر از کتابخانه رسانه"
      @select="onMediaSelected"
    />
  </div>
</template>

<style scoped>
.gap-2 { gap: 8px; }
.gap-3 { gap: 12px; }
.gap-4 { gap: 16px; }
</style>
