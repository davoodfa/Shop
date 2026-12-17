<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { useRouter } from 'vue-router'
import { api, notify } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'

const router = useRouter()
const storeSettingsStore = useStoreSettingsStore()

interface DemoStatus {
  status: number
  statusDescription: string
  seedVersion: string
  seededAtUtc: string | null
  purgedAtUtc: string | null
  purgedBy: string | null
  demoCategoriesCount: number
  totalCategoriesCount: number
  demoBrandsCount: number
  totalBrandsCount: number
  demoProductsCount: number
  totalProductsCount: number
  demoVariantsCount: number
  totalVariantsCount: number
  demoImagesCount: number
  demoBannersCount: number
  demoCmsSectionsCount: number
  demoCouponsCount: number
  realOrdersCount: number
  setupStatus: number
  activeSetupStep: number
  canPurge: boolean
  canReinstall: boolean
  isDevEnvironment: boolean
}

interface DemoPreview {
  categoriesToDelete: number
  brandsToDelete: number
  productsToDelete: number
  productsToArchive: number
  variantsToDelete: number
  variantsToArchive: number
  imagesToDelete: number
  bannersToDelete: number
  couponsToDelete: number
  campaignsToDelete: number
  warehousesToDelete: number
  shippingMethodsToDelete: number
  physicalFilesToDelete: number
  physicalFilesPreserved: number
  sampleFilesToDelete: string[]
  dependencyWarnings: string[]
  hasOrdersReferencingDemoData: boolean
}

const loading = ref(false)
const status = ref<DemoStatus | null>(null)
const preview = ref<DemoPreview | null>(null)
const showPreviewDialog = ref(false)
const showPurgeDialog = ref(false)
const purgeConfirmationText = ref('')
const purging = ref(false)
const reinstalling = ref(false)

const loadStatus = async () => {
  loading.value = true
  try {
    const data = await api.get<DemoStatus>('api/v1/admin/demo-data/status')
    if (data) {
      status.value = data
    }
  } catch (err: any) {
    notify(err.message || 'خطا در بارگذاری وضعیت اطلاعات نمونه', 'error')
  } finally {
    loading.value = false
  }
}

const openPreview = async () => {
  loading.value = true
  try {
    const data = await api.get<DemoPreview>('api/v1/admin/demo-data/preview')
    if (data) {
      preview.value = data
      showPreviewDialog.value = true
    }
  } catch (err: any) {
    notify(err.message || 'خطا در دریافت پیش‌نمایش حذفیات', 'error')
  } finally {
    loading.value = false
  }
}

const executePurge = async () => {
  if (purgeConfirmationText.value.trim() !== 'حذف اطلاعات نمونه') {
    notify('لطفاً عبارت «حذف اطلاعات نمونه» را عیناً تایپ فرمایید.', 'warning')
    return
  }

  purging.value = true
  try {
    await api.post('api/v1/admin/demo-data/purge', {
      confirmationText: purgeConfirmationText.value.trim()
    })
    notify('پاک‌سازی اطلاعات نمونه با موفقیت انجام شد.', 'success')
    showPurgeDialog.value = false
    purgeConfirmationText.value = ''
    await loadStatus()
  } catch (err: any) {
    notify(err.message || 'خطا در عملیات پاک‌سازی', 'error')
  } finally {
    purging.value = false
  }
}

const reinstallDemo = async () => {
  if (!confirm('آیا از بازگردانی اطلاعات نمونه اولیه اطمینان دارید؟')) return

  reinstalling.value = true
  try {
    await api.post('api/v1/admin/demo-data/reinstall')
    notify('اطلاعات نمونه با موفقیت مجدداً نصب گردید.', 'success')
    await loadStatus()
  } catch (err: any) {
    notify(err.message || 'خطا در نصب مجدد اطلاعات نمونه', 'error')
  } finally {
    reinstalling.value = false
  }
}

const goToStoreSetup = () => {
  router.push('/store-setup')
}

const formatDate = (dateStr: string | null) => {
  if (!dateStr) return '-'
  try {
    return new Date(dateStr).toLocaleDateString('fa-IR', {
      year: 'numeric',
      month: 'long',
      day: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    })
  } catch {
    return dateStr
  }
}

onMounted(() => {
  loadStatus()
})
</script>

<template>
  <div class="demo-manager">
    <!-- Header -->
    <div class="d-flex align-center justify-space-between mb-6">
      <div>
        <h1 class="text-h5 font-weight-bold mb-1">مدیریت اطلاعات نمونه و راه‌اندازی فروشگاه</h1>
        <p class="text-body-2 text-medium-emphasis">
          انتقال ایمن از داده‌های نمونه اولیه به فروشگاه واقعی و مستقل بدون تخریب داده‌های سیستمی
        </p>
      </div>

      <div class="d-flex gap-2">
        <v-btn
          color="primary"
          prepend-icon="mdi-wizard-hat"
          variant="flat"
          @click="goToStoreSetup"
        >
          راه‌اندازی فروشگاه جدید
        </v-btn>
        <v-btn
          v-if="status?.canReinstall"
          color="secondary"
          variant="outlined"
          prepend-icon="mdi-restore"
          :loading="reinstalling"
          @click="reinstallDemo"
        >
          نصب مجدد دمو (محیط توسعه)
        </v-btn>
      </div>
    </div>

    <!-- Status Banner Card -->
    <v-card elevation="1" class="mb-6 rounded-lg overflow-hidden border">
      <div class="pa-4 bg-slate-100 border-b d-flex align-center justify-space-between">
        <div class="d-flex align-center gap-3">
          <v-avatar
            :color="status?.status === 1 ? 'info' : (status?.status === 2 ? 'warning' : (status?.status === 3 ? 'success' : 'grey'))"
            size="40"
          >
            <v-icon
              :icon="status?.status === 1 ? 'mdi-database' : (status?.status === 2 ? 'mdi-database-remove' : (status?.status === 3 ? 'mdi-check-decagram' : 'mdi-store-cog-outline'))"
              color="white"
            ></v-icon>
          </v-avatar>
          <div>
            <div class="text-subtitle-1 font-weight-bold">
              وضعیت استقرار سیستم: {{ status?.statusDescription || 'در حال بارگذاری...' }}
            </div>
            <div class="text-caption text-medium-emphasis">
              نسخه سید دمو: {{ status?.seedVersion || '1.0.0' }} | تاریخ استقرار: {{ formatDate(status?.seededAtUtc ?? null) }}
            </div>
          </div>
        </div>

        <div class="d-flex align-center gap-2">
          <v-chip
            :color="status?.status === 1 ? 'info' : (status?.status === 2 ? 'warning' : (status?.status === 3 ? 'success' : 'grey'))"
            size="small"
            class="font-weight-bold"
          >
            {{ status?.status === 1 ? 'دمو فعال' : (status?.status === 2 ? 'دمو پاک‌سازی شده' : (status?.status === 3 ? 'فروشگاه واقعی' : 'راه‌اندازی نشده')) }}
          </v-chip>
        </div>
      </div>

      <!-- Action Buttons Row -->
      <v-card-text class="pa-4">
        <div class="d-flex align-center justify-space-between flex-wrap gap-4">
          <div class="text-body-2">
            جهت شروع پیکربندی فروشگاه واقعی خود، ابتدا اطلاعات نمونه را پاک‌سازی کرده و سپس وارد ویزارد راه‌اندازی شوید.
          </div>

          <div class="d-flex gap-3">
            <v-btn
              color="indigo"
              variant="tonal"
              prepend-icon="mdi-eye-outline"
              :disabled="loading"
              @click="openPreview"
            >
              پیش‌نمایش حذفیات
            </v-btn>

            <v-btn
              v-if="status?.canPurge"
              color="error"
              variant="flat"
              prepend-icon="mdi-delete-sweep"
              :disabled="loading"
              @click="showPurgeDialog = true"
            >
              پاک‌سازی اطلاعات نمونه
            </v-btn>
          </div>
        </div>
      </v-card-text>
    </v-card>

    <!-- Counts Grid -->
    <v-row class="mb-6">
      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">محصولات نمونه</span>
            <v-icon icon="mdi-package-variant-closed" color="primary"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoProductsCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">
            از مجموع {{ status?.totalProductsCount ?? 0 }} کالا در دیتابیس
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">تنوع‌های کالایی (SKU)</span>
            <v-icon icon="mdi-barcode" color="info"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoVariantsCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">
            از مجموع {{ status?.totalVariantsCount ?? 0 }} تنوع ثبت‌شده
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">دسته‌بندی‌های نمونه</span>
            <v-icon icon="mdi-shape" color="success"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoCategoriesCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">
            از مجموع {{ status?.totalCategoriesCount ?? 0 }} گروه کالایی
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">برندهای نمونه</span>
            <v-icon icon="mdi-tag-multiple" color="warning"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoBrandsCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">
            از مجموع {{ status?.totalBrandsCount ?? 0 }} برند ثبت‌شده
          </div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">تصاویر نمونه (SVG)</span>
            <v-icon icon="mdi-image-multiple" color="purple"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoImagesCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">در پوشه uploads محلی</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">بنرها و بخش‌های صفحه اول</span>
            <v-icon icon="mdi-view-carousel" color="teal"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ (status?.demoBannersCount ?? 0) + (status?.demoCmsSectionsCount ?? 0) }}</div>
          <div class="text-caption text-medium-emphasis mt-1">بنر اسلایدر و بخش‌های اختصاصی دمو</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">تخفیف‌ها و کوپن‌های دمو</span>
            <v-icon icon="mdi-ticket-percent" color="deep-orange"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold">{{ status?.demoCouponsCount ?? 0 }}</div>
          <div class="text-caption text-medium-emphasis mt-1">کوپن TAZEH20 و کمپین‌ها</div>
        </v-card>
      </v-col>

      <v-col cols="12" sm="6" md="3">
        <v-card elevation="1" class="rounded-lg pa-4 border">
          <div class="d-flex align-center justify-space-between mb-2">
            <span class="text-caption text-medium-emphasis">سفارش‌های واقعی خریداران</span>
            <v-icon icon="mdi-shield-check" color="success"></v-icon>
          </div>
          <div class="text-h5 font-weight-bold text-success">{{ status?.realOrdersCount ?? 0 }}</div>
          <div class="text-caption text-success mt-1">کاملاً محافظت‌شده و غیرقابل حذف</div>
        </v-card>
      </v-col>
    </v-row>

    <!-- Preview Dialog -->
    <v-dialog v-model="showPreviewDialog" max-width="700">
      <v-card class="rounded-lg overflow-hidden">
        <v-toolbar color="indigo" density="compact" title="پیش‌نمایش تغییرات پاک‌سازی اطلاعات نمونه">
          <v-btn icon @click="showPreviewDialog = false">
            <v-icon icon="mdi-close"></v-icon>
          </v-btn>
        </v-toolbar>

        <v-card-text class="pa-4">
          <v-alert
            v-if="preview?.hasOrdersReferencingDemoData"
            type="warning"
            variant="tonal"
            class="mb-4"
          >
            {{ preview?.dependencyWarnings[0] }}
          </v-alert>

          <v-table density="compact" class="border rounded mb-4">
            <thead>
              <tr>
                <th>نوع موجودیت</th>
                <th>تعداد قابل حذف</th>
                <th>تعداد بایگانی‌شده (حفظ در سفارش)</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td>محصولات کاتالوگ</td>
                <td class="text-error font-weight-bold">{{ preview?.productsToDelete }}</td>
                <td class="text-primary font-weight-bold">{{ preview?.productsToArchive }}</td>
              </tr>
              <tr>
                <td>تنوع‌های کالا (Variants)</td>
                <td class="text-error font-weight-bold">{{ preview?.variantsToDelete }}</td>
                <td class="text-primary font-weight-bold">{{ preview?.variantsToArchive }}</td>
              </tr>
              <tr>
                <td>دسته‌بندی‌های کالا</td>
                <td class="text-error font-weight-bold">{{ preview?.categoriesToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>برندها</td>
                <td class="text-error font-weight-bold">{{ preview?.brandsToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>بنرها و بلوک‌های صفحه اول</td>
                <td class="text-error font-weight-bold">{{ preview?.bannersToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>کوپن‌ها و تخفیف‌ها</td>
                <td class="text-error font-weight-bold">{{ preview?.couponsToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>انبارهای دمو</td>
                <td class="text-error font-weight-bold">{{ preview?.warehousesToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>روش‌های ارسال دمو</td>
                <td class="text-error font-weight-bold">{{ preview?.shippingMethodsToDelete }}</td>
                <td>-</td>
              </tr>
              <tr>
                <td>فایل‌های رسانه فیزیکی (SVG/WebP)</td>
                <td class="text-error font-weight-bold">{{ preview?.physicalFilesToDelete }}</td>
                <td class="text-success font-weight-bold">{{ preview?.physicalFilesPreserved }} (فایل‌های مشترک حفظ می‌شوند)</td>
              </tr>
            </tbody>
          </v-table>

          <div class="text-caption text-medium-emphasis">
            <strong>نکته امنیتی:</strong> حساب‌های مدیران، نقش‌ها، دسترسی‌ها، آدرس‌های مشتریان و سفارش‌های واقعی تحت هیچ شرایطی پاک‌سازی نخواهند شد.
          </div>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 border-t justify-end">
          <v-btn variant="text" @click="showPreviewDialog = false">بستن</v-btn>
          <v-btn color="error" variant="flat" @click="showPreviewDialog = false; showPurgeDialog = true">
            ادامه به مرحله پاک‌سازی
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Two-Step Purge Confirmation Modal -->
    <v-dialog v-model="showPurgeDialog" max-width="600" persistent>
      <v-card class="rounded-lg overflow-hidden border">
        <div class="pa-4 bg-error text-white d-flex align-center gap-3">
          <v-avatar color="white" size="40">
            <v-icon icon="mdi-alert-octagon" color="error" size="28"></v-icon>
          </v-avatar>
          <div>
            <div class="text-h6 font-weight-bold">تأیید نهایی و برگشت‌ناپذیر پاک‌سازی</div>
            <div class="text-caption text-red-lighten-4">عملیات حذف امن اطلاعات نمونه {{ storeSettingsStore.storeName }}</div>
          </div>
        </div>

        <v-card-text class="pa-4">
          <v-alert type="error" variant="tonal" class="mb-4">
            این عملیات تمامی کالاها، دسته‌ها، بنرها و فایل‌های نمونه اولیه را به صورت کامل و ایمن پاک خواهد کرد.
            حساب‌های ادمین و سفارش‌های ثبت‌شده مشتریان حفظ خواهند شد.
          </v-alert>

          <p class="text-body-2 font-weight-bold mb-2">
            جهت تأیید نهایی، لطفاً عبارت <span class="text-error font-weight-black">حذف اطلاعات نمونه</span> را در کادر زیر وارد فرمایید:
          </p>

          <v-text-field
            v-model="purgeConfirmationText"
            placeholder="حذف اطلاعات نمونه"
            variant="outlined"
            density="comfortable"
            color="error"
            dir="rtl"
            autofocus
            class="mb-2"
          ></v-text-field>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 border-t justify-end gap-2">
          <v-btn
            variant="text"
            :disabled="purging"
            @click="showPurgeDialog = false; purgeConfirmationText = ''"
          >
            انصراف
          </v-btn>
          <v-btn
            color="error"
            variant="flat"
            :loading="purging"
            :disabled="purgeConfirmationText.trim() !== 'حذف اطلاعات نمونه'"
            @click="executePurge"
          >
            تأیید قطعی و پاک‌سازی
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.gap-2 { gap: 8px; }
.gap-3 { gap: 12px; }
.gap-4 { gap: 16px; }
</style>
