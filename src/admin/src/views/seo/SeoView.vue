<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'

const activeTab = ref('settings')

// ==========================================
// 1. Global SEO Settings
// ==========================================
const settingsForm = ref({
  siteTitle: '',
  titleTemplate: '',
  defaultMetaDescription: '',
  canonicalDomain: '',
  robotsIndexEnabled: true,
  sitemapAutoUpdate: true
})
const isSettingsSaving = ref(false)

const loadSettings = async () => {
  try {
    const data = await api.get<any>('/api/v1/admin/seo/settings')
    if (data) {
      settingsForm.value = { ...data }
    }
  } catch {}
}

const saveSettings = async () => {
  isSettingsSaving.value = true
  try {
    await api.put('/api/v1/admin/seo/settings', settingsForm.value)
    notify('تنظیمات سئو با موفقیت ذخیره شد.', 'success')
  } finally {
    isSettingsSaving.value = false
  }
}

// ==========================================
// 2. Redirects Management
// ==========================================
interface AdminRedirect {
  id: string
  sourcePath: string
  targetPath: string
  statusCode: number
  isActive: boolean
  hitsCount: number
  notes?: string
}

const redirects = ref<AdminRedirect[]>([])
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

const loadRedirects = async () => {
  try {
    redirects.value = await api.get<AdminRedirect[]>('/api/v1/admin/seo/redirects') || []
  } catch {
    redirects.value = []
  }
}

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
  if (!redirectForm.value.sourcePath || !redirectForm.value.targetPath) {
    notify('لطفاً مسیر مبدا و مقصد را وارد کنید.', 'error')
    return
  }
  isRedirectSaving.value = true
  try {
    if (redirectForm.value.id) {
      await api.put(`/api/v1/admin/seo/redirects/${redirectForm.value.id}`, redirectForm.value)
      notify('ریدایرکت به‌روزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/seo/redirects', redirectForm.value)
      notify('ریدایرکت جدید افزوده شد.', 'success')
    }
    isRedirectDialogOpen.value = false
    await loadRedirects()
  } finally {
    isRedirectSaving.value = false
  }
}

const deleteRedirect = async (id: string) => {
  if (!confirm('آیا از حذف این ریدایرکت اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/admin/seo/redirects/${id}`)
    notify('ریدایرکت حذف شد.', 'success')
    await loadRedirects()
  } catch {}
}

// ==========================================
// 3. SEO Templates
// ==========================================
interface AdminSeoTemplate {
  id: string
  entityType: string
  titlePattern: string
  descriptionPattern: string
  keywordsPattern?: string
  language: string
  isActive: boolean
}

const templates = ref<AdminSeoTemplate[]>([])
const loadTemplates = async () => {
  try {
    templates.value = await api.get<AdminSeoTemplate[]>('/api/v1/admin/seo/templates') || []
  } catch {
    templates.value = []
  }
}

// ==========================================
// 4. Sitemap Entries
// ==========================================
interface AdminSitemapEntry {
  id: string
  url: string
  priority: number
  changeFrequency: string
  lastModifiedUtc: string
  isActive: boolean
  isCustom: boolean
}

const sitemapEntries = ref<AdminSitemapEntry[]>([])
const isSitemapDialogOpen = ref(false)
const sitemapForm = ref({
  url: '',
  priority: 0.8,
  changeFrequency: 'weekly',
  isActive: true
})

const loadSitemapEntries = async () => {
  try {
    sitemapEntries.value = await api.get<AdminSitemapEntry[]>('/api/v1/admin/seo/sitemap/entries') || []
  } catch {
    sitemapEntries.value = []
  }
}

const saveSitemapEntry = async () => {
  if (!sitemapForm.value.url) {
    notify('لطفاً آدرس URL را وارد کنید.', 'error')
    return
  }
  try {
    await api.post('/api/v1/admin/seo/sitemap/entries', sitemapForm.value)
    notify('ورودی جدید به نقشه سایت اضافه شد.', 'success')
    isSitemapDialogOpen.value = false
    await loadSitemapEntries()
  } catch {}
}

const deleteSitemapEntry = async (id: string) => {
  if (!confirm('آیا از حذف این ورودی نقشه سایت اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/admin/seo/sitemap/entries/${id}`)
    notify('ورودی حذف شد.', 'success')
    await loadSitemapEntries()
  } catch {}
}

const reloadTab = async () => {
  if (activeTab.value === 'settings') await loadSettings()
  else if (activeTab.value === 'redirects') await loadRedirects()
  else if (activeTab.value === 'templates') await loadTemplates()
  else if (activeTab.value === 'sitemap') await loadSitemapEntries()
}

watch(activeTab, () => reloadTab())
onMounted(() => loadSettings())
</script>

<template>
  <div>
    <!-- Header -->
    <div class="d-flex align-center justify-space-between mb-6">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت موتورهای جستجو و SEO</h1>
        <p class="text-body-2 text-slate-500 mt-1">مدیریت متاداده‌ها، الگوهای عنوان، ریدایرکت‌های ۳۰۱/۳۰۲ و ساختار نقشه سایت (Sitemap)</p>
      </div>
    </div>

    <!-- Tabs Navigation -->
    <v-card class="rounded-xl border shadow-sm mb-6">
      <v-tabs v-model="activeTab" color="primary">
        <v-tab value="settings">
          <v-icon start>mdi-cog-outline</v-icon>
          تنظیمات عمومی سئو
        </v-tab>
        <v-tab value="redirects">
          <v-icon start>mdi-directions-fork</v-icon>
          مدیریت ریدایرکت‌ها (Redirects)
        </v-tab>
        <v-tab value="templates">
          <v-icon start>mdi-code-tags</v-icon>
          الگوهای خودکار سئو (SEO Templates)
        </v-tab>
        <v-tab value="sitemap">
          <v-icon start>mdi-sitemap-outline</v-icon>
          نقشه سایت (Sitemap Entries)
        </v-tab>
      </v-tabs>
    </v-card>

    <!-- Tab 1: Global Settings -->
    <div v-if="activeTab === 'settings'">
      <v-card class="rounded-xl border shadow-sm pa-6 max-w-3xl">
        <v-form @submit.prevent="saveSettings">
          <v-text-field
            v-model="settingsForm.siteTitle"
            label="عنوان اصلی وب‌سایت (Site Title)"
            variant="outlined"
            density="comfortable"
            class="mb-3"
          />
          <v-text-field
            v-model="settingsForm.titleTemplate"
            label="الگوی عنوان صفحات (Title Template)"
            hint="از %s برای جایگذاری عنوان هر صفحه استفاده کنید. مثال: %s | فروشگاه مدرن"
            persistent-hint
            variant="outlined"
            density="comfortable"
            class="mb-3"
          />
          <v-textarea
            v-model="settingsForm.defaultMetaDescription"
            label="توضیحات پیش‌فرض سئو (Meta Description)"
            rows="3"
            variant="outlined"
            class="mb-3"
          />
          <v-text-field
            v-model="settingsForm.canonicalDomain"
            label="دامنه اصلی کنونیکال (Canonical Domain)"
            hint="مثال: https://myshop.com"
            persistent-hint
            variant="outlined"
            density="comfortable"
            class="mb-4"
          />
          <v-switch
            v-model="settingsForm.robotsIndexEnabled"
            label="مجوز ایندکس شدن به موتورهای جستجو (robots.txt index, follow)"
            color="primary"
            class="mb-2"
          />
          <v-switch
            v-model="settingsForm.sitemapAutoUpdate"
            label="به‌روزرسانی خودکار نقشه سایت در هر تغییر محصول/دسته"
            color="primary"
            class="mb-4"
          />
          <v-btn color="primary" type="submit" :loading="isSettingsSaving" size="large">
            ذخیره تنظیمات سئو
          </v-btn>
        </v-form>
      </v-card>
    </div>

    <!-- Tab 2: Redirects -->
    <div v-if="activeTab === 'redirects'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4 d-flex align-center justify-space-between">
          <span class="text-subtitle-1 font-weight-bold">ریدایرکت‌های آدرس (URL Redirects)</span>
          <v-btn color="primary" prepend-icon="mdi-plus" @click="openCreateRedirect">افزودن ریدایرکت جدید</v-btn>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">آدرس مبدأ (Source)</th>
              <th class="text-right">آدرس مقصد (Target)</th>
              <th class="text-center">کد وضعیت</th>
              <th class="text-center">تعداد بازدید (Hits)</th>
              <th class="text-center">وضعیت</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="r in redirects" :key="r.id">
              <td class="font-mono text-caption text-primary">{{ r.sourcePath }}</td>
              <td class="font-mono text-caption text-slate-600">{{ r.targetPath }}</td>
              <td class="text-center">
                <v-chip size="small" :color="r.statusCode === 301 ? 'purple' : 'amber'" variant="tonal">
                  {{ r.statusCode === 301 ? '301 دائمی' : '302 موقت' }}
                </v-chip>
              </td>
              <td class="text-center font-weight-bold">{{ r.hitsCount }}</td>
              <td class="text-center">
                <v-chip size="small" :color="r.isActive ? 'success' : 'grey'" variant="tonal">
                  {{ r.isActive ? 'فعال' : 'غیرفعال' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-btn icon="mdi-pencil" variant="text" size="small" color="primary" @click="openEditRedirect(r)" />
                <v-btn icon="mdi-delete" variant="text" size="small" color="error" @click="deleteRedirect(r.id)" />
              </td>
            </tr>
            <tr v-if="redirects.length === 0">
              <td colspan="6" class="text-center pa-6 text-slate-400">ریدایرکتی ثبت نشده است.</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 3: SEO Templates -->
    <div v-if="activeTab === 'templates'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4">
          <span class="text-subtitle-1 font-weight-bold">الگوهای عنوان و متاداده برای محصولات و دسته‌ها</span>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">نوع موجودیت</th>
              <th class="text-right">الگوی عنوان (Title Pattern)</th>
              <th class="text-right">الگوی توضیحات (Description Pattern)</th>
              <th class="text-center">زبان</th>
              <th class="text-center">وضعیت</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="t in templates" :key="t.id">
              <td><v-chip size="small" color="blue" variant="tonal">{{ t.entityType }}</v-chip></td>
              <td class="font-weight-medium text-body-2">{{ t.titlePattern }}</td>
              <td class="text-caption text-slate-500">{{ t.descriptionPattern }}</td>
              <td class="text-center"><v-chip size="small" variant="outlined">{{ t.language }}</v-chip></td>
              <td class="text-center">
                <v-chip size="small" :color="t.isActive ? 'success' : 'grey'" variant="tonal">
                  {{ t.isActive ? 'فعال' : 'غیرفعال' }}
                </v-chip>
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 4: Sitemap Entries -->
    <div v-if="activeTab === 'sitemap'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4 d-flex align-center justify-space-between">
          <span class="text-subtitle-1 font-weight-bold">ورودی‌های نقشه سایت (XML Sitemap)</span>
          <v-btn color="primary" prepend-icon="mdi-plus" @click="isSitemapDialogOpen = true">افزودن آدرس جدید</v-btn>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">آدرس صفحه (URL)</th>
              <th class="text-center">اولویت (Priority)</th>
              <th class="text-center">دوره تغییرات</th>
              <th class="text-center">نوع</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="s in sitemapEntries" :key="s.id">
              <td class="font-mono text-caption text-slate-700">{{ s.url }}</td>
              <td class="text-center font-weight-bold">{{ s.priority }}</td>
              <td class="text-center"><v-chip size="small" variant="tonal">{{ s.changeFrequency }}</v-chip></td>
              <td class="text-center">
                <v-chip size="small" :color="s.isCustom ? 'indigo' : 'grey'" variant="tonal">
                  {{ s.isCustom ? 'دستی' : 'خودکار' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-btn icon="mdi-delete" variant="text" size="small" color="error" @click="deleteSitemapEntry(s.id)" />
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Dialog: Create/Edit Redirect -->
    <v-dialog v-model="isRedirectDialogOpen" max-width="500">
      <v-card class="rounded-2xl pa-4">
        <v-card-title class="font-weight-bold text-h6">
          {{ redirectForm.id ? 'ویرایش ریدایرکت' : 'افزودن ریدایرکت جدید' }}
        </v-card-title>
        <v-card-text class="space-y-4">
          <v-text-field v-model="redirectForm.sourcePath" label="آدرس مبدأ (Source Path) *" placeholder="/old-slug" variant="outlined" density="comfortable" />
          <v-text-field v-model="redirectForm.targetPath" label="آدرس مقصد (Target Path) *" placeholder="/p/new-slug" variant="outlined" density="comfortable" />
          <v-select
            v-model="redirectForm.statusCode"
            label="نوع ریدایرکت"
            :items="[
              { title: '301 دائمی (Permanent Redirect)', value: 301 },
              { title: '302 موقت (Temporary Redirect)', value: 302 }
            ]"
            item-title="title"
            item-value="value"
            variant="outlined"
            density="comfortable"
          />
          <v-text-field v-model="redirectForm.notes" label="یادداشت / دلیل انتقال" variant="outlined" density="comfortable" />
          <v-switch v-model="redirectForm.isActive" label="وضعیت فعال" color="primary" />
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="isRedirectDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isRedirectSaving" @click="saveRedirect">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Dialog: Create Sitemap Entry -->
    <v-dialog v-model="isSitemapDialogOpen" max-width="500">
      <v-card class="rounded-2xl pa-4">
        <v-card-title class="font-weight-bold text-h6">افزودن ورودی نقشه سایت</v-card-title>
        <v-card-text class="space-y-4">
          <v-text-field v-model="sitemapForm.url" label="مسیر صفحه *" placeholder="/campaign/special" variant="outlined" density="comfortable" />
          <v-text-field v-model.number="sitemapForm.priority" label="اولویت (۰.۱ تا ۱.۰)" type="number" step="0.1" min="0.1" max="1.0" variant="outlined" density="comfortable" />
          <v-select
            v-model="sitemapForm.changeFrequency"
            label="دوره تغییرات"
            :items="['always', 'hourly', 'daily', 'weekly', 'monthly', 'yearly']"
            variant="outlined"
            density="comfortable"
          />
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="isSitemapDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" @click="saveSitemapEntry">افزودن</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
