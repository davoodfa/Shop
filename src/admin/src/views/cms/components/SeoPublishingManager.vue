<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

const storeSettingsStore = useStoreSettingsStore()

interface SeoGlobalSettings {
  siteTitle: string
  titleTemplate: string
  defaultMetaDescription: string
  canonicalDomain: string
  robotsIndexEnabled: boolean
  sitemapAutoUpdate: boolean
}

interface AdminRedirect {
  id: string
  sourcePath: string
  targetPath: string
  statusCode: number
  isActive: boolean
  hitsCount: number
  notes?: string
  createdAtUtc: string
}

const activeSubTab = ref<'settings' | 'redirects' | 'sitemap'>('settings')

// 1. Settings State
const settingsForm = ref<SeoGlobalSettings>({
  siteTitle: storeSettingsStore.storeName,
  titleTemplate: `%s | ${storeSettingsStore.storeName}`,
  defaultMetaDescription: `${storeSettingsStore.storeName}؛ خرید آسان و سریع محصولات با ارسال اکسپرس.`,
  canonicalDomain: 'http://localhost:3000',
  robotsIndexEnabled: true,
  sitemapAutoUpdate: true
})
const isSettingsLoading = ref(false)
const isSettingsSaving = ref(false)

// 2. Redirects State
const redirects = ref<AdminRedirect[]>([])
const isLoadingRedirects = ref(false)
const redirectSearch = ref('')
const isRedirectDialogOpen = ref(false)
const isRedirectSaving = ref(false)
const redirectForm = ref({
  id: '',
  sourcePath: '',
  targetPath: '',
  statusCode: 301,
  isActive: true,
  notes: ''
})

// Delete Dialog
const isConfirmDeleteOpen = ref(false)
const redirectToDelete = ref<AdminRedirect | null>(null)
const isDeleting = ref(false)

const loadSettings = async () => {
  isSettingsLoading.value = true
  try {
    const data = await api.get<SeoGlobalSettings>('/api/v1/admin/seo/settings')
    if (data) settingsForm.value = { ...data }
  } catch {
    // defaults
  } finally {
    isSettingsLoading.value = false
  }
}

const saveSettings = async () => {
  isSettingsSaving.value = true
  try {
    await api.put('/api/v1/admin/seo/settings', settingsForm.value)
    notify('تنظیمات سراسری سئو با موفقیت ذخیره شد.', 'success')
  } catch {
    notify('خطا در ذخیره تنظیمات سئو.', 'error')
  } finally {
    isSettingsSaving.value = false
  }
}

const loadRedirects = async () => {
  isLoadingRedirects.value = true
  try {
    const res = await api.get<AdminRedirect[]>('/api/v1/admin/seo/redirects', {
      search: redirectSearch.value.trim() || undefined
    })
    redirects.value = res || []
  } catch {
    redirects.value = []
  } finally {
    isLoadingRedirects.value = false
  }
}

onMounted(() => {
  loadSettings()
  loadRedirects()
})

const openCreateRedirect = () => {
  redirectForm.value = {
    id: '',
    sourcePath: '',
    targetPath: '',
    statusCode: 301,
    isActive: true,
    notes: ''
  }
  isRedirectDialogOpen.value = true
}

const openEditRedirect = (r: AdminRedirect) => {
  redirectForm.value = {
    id: r.id,
    sourcePath: r.sourcePath,
    targetPath: r.targetPath,
    statusCode: r.statusCode,
    isActive: r.isActive,
    notes: r.notes || ''
  }
  isRedirectDialogOpen.value = true
}

const saveRedirect = async () => {
  if (!redirectForm.value.sourcePath.trim() || !redirectForm.value.targetPath.trim()) {
    notify('لطفاً مسیر مبدا و مقصد ریدایرکت را وارد فرمایید.', 'error')
    return
  }

  isRedirectSaving.value = true
  try {
    if (redirectForm.value.id) {
      await api.put(`/api/v1/admin/seo/redirects/${redirectForm.value.id}`, redirectForm.value)
      notify('ریدایرکت با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/seo/redirects', redirectForm.value)
      notify('ریدایرکت جدید با موفقیت ثبت شد.', 'success')
    }
    isRedirectDialogOpen.value = false
    await loadRedirects()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت ریدایرکت.', 'error')
  } finally {
    isRedirectSaving.value = false
  }
}

const promptDeleteRedirect = (r: AdminRedirect) => {
  redirectToDelete.value = r
  isConfirmDeleteOpen.value = true
}

const confirmDeleteRedirect = async () => {
  if (!redirectToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/seo/redirects/${redirectToDelete.value.id}`)
    notify('ریدایرکت حذف شد.', 'success')
    isConfirmDeleteOpen.value = false
    await loadRedirects()
  } catch {
    notify('خطا در حذف ریدایرکت.', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="seo-publishing-manager" dir="rtl">
    <!-- Header Card -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-google</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">سئو، متادیتا و قواعد انتشار (SEO & Publishing)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            پیکربندی هوشمند عنوان‌های سایت، توضیحات متا پیش‌فرض، نقشه سایت (Sitemap)، فایل Robots و تغییر مسیرهای ۳۰۱/۳۰۲ (URL Redirects).
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn-toggle
            v-model="activeSubTab"
            mandatory
            density="compact"
            color="primary"
            class="rounded-xl border"
          >
            <v-btn value="settings" class="text-caption font-weight-bold">تنظیمات سراسری</v-btn>
            <v-btn value="redirects" class="text-caption font-weight-bold">تغییر مسیرها (Redirects)</v-btn>
            <v-btn value="sitemap" class="text-caption font-weight-bold">نقشه سایت و روبات‌ها</v-btn>
          </v-btn-toggle>
        </div>
      </div>
    </v-card>

    <!-- SubTab 1: Global Settings -->
    <v-card v-if="activeSubTab === 'settings'" class="rounded-2xl elevation-0 border pa-6">
      <h3 class="text-subtitle-1 font-weight-bold text-slate-900 mb-4">تنظیمات پایه‌ای بهینه‌سازی موتورهای جستجو</h3>
      <v-row>
        <v-col cols="12" md="6">
          <v-text-field
            v-model="settingsForm.siteTitle"
            label="عنوان اصلی وب‌سایت *"
            variant="outlined"
            density="compact"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="settingsForm.titleTemplate"
            label="قالب تولید تایتل صفحات (Title Template)"
            variant="outlined"
            density="compact"
            dir="ltr"
            hint="از %s به عنوان متغیر عنوان هر برگه استفاده فرمایید"
            persistent-hint
          ></v-text-field>
        </v-col>

        <v-col cols="12">
          <v-textarea
            v-model="settingsForm.defaultMetaDescription"
            label="توضیحات متای پیش‌فرض صفحه اصلی (Meta Description) *"
            rows="3"
            variant="outlined"
            density="compact"
          ></v-textarea>
        </v-col>

        <v-col cols="12" md="6">
          <v-text-field
            v-model="settingsForm.canonicalDomain"
            label="دامنه اصلی فروشگاه (Canonical Base URL)"
            variant="outlined"
            density="compact"
            dir="ltr"
          ></v-text-field>
        </v-col>

        <v-col cols="12" md="3">
          <v-switch
            v-model="settingsForm.robotsIndexEnabled"
            color="success"
            label="مجوز نمایه روبات‌ها (Index Enabled)"
            density="compact"
            hide-details
          ></v-switch>
        </v-col>

        <v-col cols="12" md="3">
          <v-switch
            v-model="settingsForm.sitemapAutoUpdate"
            color="primary"
            label="بروزرسانی خودکار سایت‌مپ"
            density="compact"
            hide-details
          ></v-switch>
        </v-col>
      </v-row>

      <div class="d-flex justify-end mt-6">
        <v-btn
          color="primary"
          variant="flat"
          :loading="isSettingsSaving"
          prepend-icon="mdi-content-save"
          class="rounded-xl px-6"
          @click="saveSettings"
        >
          ذخیره تنظیمات سئو
        </v-btn>
      </div>
    </v-card>

    <!-- SubTab 2: Redirects Manager -->
    <v-card v-else-if="activeSubTab === 'redirects'" class="rounded-2xl elevation-0 border p-4 space-y-4">
      <div class="d-flex align-center justify-between">
        <div>
          <h3 class="text-subtitle-1 font-weight-bold text-slate-900">مدیریت تغییر مسیر پیوندها (URL Redirects)</h3>
          <p class="text-caption text-slate-500">برای حفظ ارزش سئوی لینک‌های قدیمی و جلوگیری از خطای ۴۰۴.</p>
        </div>
        <v-btn
          color="primary"
          prepend-icon="mdi-plus"
          size="small"
          class="rounded-xl"
          @click="openCreateRedirect"
        >
          ثبت تغییر مسیر جدید
        </v-btn>
      </div>

      <v-table hover class="border rounded-2xl overflow-hidden">
        <thead class="bg-slate-50 border-b">
          <tr>
            <th class="text-right py-3 text-xs font-bold text-slate-700">مسیر مبدا (Source Path)</th>
            <th class="text-right py-3 text-xs font-bold text-slate-700">مسیر مقصد (Target Path)</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">کد وضعیت</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">تعداد ارجاع (Hits)</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">وضعیت</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoadingRedirects">
            <td colspan="6" class="text-center py-10">
              <v-progress-circular indeterminate color="primary"></v-progress-circular>
            </td>
          </tr>
          <tr v-else-if="redirects.length === 0">
            <td colspan="6" class="text-center py-10 text-slate-400">
              هیچ تغییر مسیری ثبت نشده است.
            </td>
          </tr>
          <tr v-for="r in redirects" :key="r.id" class="border-b">
            <td class="font-mono text-xs text-slate-800" dir="ltr">{{ r.sourcePath }}</td>
            <td class="font-mono text-xs text-primary" dir="ltr">{{ r.targetPath }}</td>
            <td class="text-center">
              <v-chip size="x-small" :color="r.statusCode === 301 ? 'primary' : 'warning'" variant="tonal">
                {{ r.statusCode === 301 ? '301 دائمی' : '302 موقت' }}
              </v-chip>
            </td>
            <td class="text-center font-mono text-xs font-bold">{{ r.hitsCount }}</td>
            <td class="text-center">
              <v-chip size="x-small" :color="r.isActive ? 'success' : 'slate'" variant="flat">
                {{ r.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <div class="d-flex justify-center gap-1">
                <v-btn icon="mdi-pencil" size="x-small" variant="text" color="primary" @click="openEditRedirect(r)"></v-btn>
                <v-btn icon="mdi-delete" size="x-small" variant="text" color="error" @click="promptDeleteRedirect(r)"></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- SubTab 3: Sitemap & Robots -->
    <v-card v-else class="rounded-2xl elevation-0 border pa-6 space-y-6">
      <div>
        <h3 class="text-subtitle-1 font-weight-bold text-slate-900">وضعیت فایل‌های استاندارد خزشگرها</h3>
        <p class="text-caption text-slate-500 mt-1">
          سوپرمارکت تازه‌چین نقشه سایت XML و فایل Robots.txt را به صورت خودکار و زنده بر اساس مقالات، صفحات و کاتالوگ تولید می‌کند.
        </p>
      </div>

      <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
        <!-- Sitemap Box -->
        <div class="p-4 border rounded-2xl bg-slate-50 space-y-3">
          <div class="d-flex align-center justify-between">
            <div class="d-flex align-center gap-2">
              <v-icon color="primary">mdi-sitemap</v-icon>
              <strong class="text-sm text-slate-800">نقشه سایت XML (Sitemap.xml)</strong>
            </div>
            <v-chip size="x-small" color="success">پویا و فعال</v-chip>
          </div>
          <p class="text-xs text-slate-600 leading-relaxed">
            شامل آدرس صفحه اول، لیست کاتالوگ محصولات، تمامی دسته‌بندی‌ها، صفحات برگه CMS و مقالات مجله تازه‌چین.
          </p>
          <div class="pt-2">
            <v-btn
              href="http://localhost:3000/sitemap.xml"
              target="_blank"
              variant="outlined"
              color="primary"
              size="small"
              prepend-icon="mdi-open-in-new"
              class="rounded-xl"
            >
              مشاهده sitemap.xml
            </v-btn>
          </div>
        </div>

        <!-- Robots Box -->
        <div class="p-4 border rounded-2xl bg-slate-50 space-y-3">
          <div class="d-flex align-center justify-between">
            <div class="d-flex align-center gap-2">
              <v-icon color="secondary">mdi-robot</v-icon>
              <strong class="text-sm text-slate-800">فایل هدایت روبات‌ها (Robots.txt)</strong>
            </div>
            <v-chip size="x-small" color="success">پویا و فعال</v-chip>
          </div>
          <p class="text-xs text-slate-600 leading-relaxed">
            هدایت موتورهای گوگل و بینگ به نقشه سایت و جلوگیری از ایندکس صفحات پیش‌نویس، سبد خرید، حساب کاربری و تسویه‌حساب.
          </p>
          <div class="pt-2">
            <v-btn
              href="http://localhost:3000/robots.txt"
              target="_blank"
              variant="outlined"
              color="secondary"
              size="small"
              prepend-icon="mdi-open-in-new"
              class="rounded-xl"
            >
              مشاهده robots.txt
            </v-btn>
          </div>
        </div>
      </div>
    </v-card>

    <!-- Create/Edit Redirect Dialog -->
    <v-dialog v-model="isRedirectDialogOpen" max-width="500">
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar density="compact" color="surface" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ redirectForm.id ? 'ویرایش تغییر مسیر' : 'تعریف تغییر مسیر جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isRedirectDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6 space-y-4">
          <v-text-field
            v-model="redirectForm.sourcePath"
            label="مسیر مبدا (قدیمی) *"
            placeholder="/old-page"
            variant="outlined"
            density="compact"
            dir="ltr"
          ></v-text-field>

          <v-text-field
            v-model="redirectForm.targetPath"
            label="مسیر مقصد (جدید) *"
            placeholder="/page/about-us یا /products"
            variant="outlined"
            density="compact"
            dir="ltr"
          ></v-text-field>

          <v-select
            v-model="redirectForm.statusCode"
            :items="[
              { title: '301 Moved Permanently (انتقال دائمی - استاندارد سئو)', value: 301 },
              { title: '302 Found (انتقال موقت)', value: 302 }
            ]"
            label="نوع کد پاسخ ریدایرکت *"
            variant="outlined"
            density="compact"
          ></v-select>

          <v-text-field
            v-model="redirectForm.notes"
            label="یادداشت یا دلیل تغییر مسیر"
            variant="outlined"
            density="compact"
            placeholder="مثلاً: مهاجرت از ساختار قبلی سایت"
          ></v-text-field>

          <v-switch
            v-model="redirectForm.isActive"
            color="success"
            label="تغییر مسیر فعال باشد"
            density="compact"
            hide-details
          ></v-switch>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isRedirectDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" variant="flat" :loading="isRedirectSaving" @click="saveRedirect">ذخیره ریدایرکت</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm -->
    <ConfirmDialog
      v-model="isConfirmDeleteOpen"
      title="حذف تغییر مسیر (Redirect)"
      :message="`آیا از حذف ریدایرکت «${redirectToDelete?.sourcePath}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDeleteRedirect"
    />
  </div>
</template>
