<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'

const activeTab = ref('pages')
const selectedLang = ref('fa')

// ==========================================
// 1. Pages
// ==========================================
interface AdminCmsPage {
  id: string
  slug: string
  title: string
  content: string
  language: string
  isPublished: boolean
  metaTitle?: string
  metaDescription?: string
}

const pages = ref<AdminCmsPage[]>([])
const isPageDialogOpen = ref(false)
const isPageSaving = ref(false)
const pageForm = ref({
  id: '',
  slug: '',
  title: '',
  content: '',
  language: 'fa',
  isPublished: true,
  metaTitle: '',
  metaDescription: '',
  canonicalUrl: '',
  robotsNoIndex: false
})

const loadPages = async () => {
  try {
    pages.value = await api.get<AdminCmsPage[]>('/api/v1/admin/cms/pages', { lang: selectedLang.value }) || []
  } catch {
    pages.value = []
  }
}

const openCreatePage = () => {
  pageForm.value = {
    id: '',
    slug: '',
    title: '',
    content: '',
    language: selectedLang.value,
    isPublished: true,
    metaTitle: '',
    metaDescription: '',
    canonicalUrl: '',
    robotsNoIndex: false
  }
  isPageDialogOpen.value = true
}

const openEditPage = (p: AdminCmsPage) => {
  pageForm.value = {
    id: p.id,
    slug: p.slug,
    title: p.title,
    content: p.content,
    language: p.language,
    isPublished: p.isPublished,
    metaTitle: p.metaTitle || '',
    metaDescription: p.metaDescription || '',
    canonicalUrl: '',
    robotsNoIndex: false
  }
  isPageDialogOpen.value = true
}

const savePage = async () => {
  if (!pageForm.value.title || !pageForm.value.slug) {
    notify('لطفاً عنوان و شناسه URL صفحه را وارد کنید.', 'error')
    return
  }
  isPageSaving.value = true
  try {
    if (pageForm.value.id) {
      await api.put(`/api/v1/admin/cms/pages/${pageForm.value.id}`, pageForm.value)
      notify('صفحه با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/pages', pageForm.value)
      notify('صفحه جدید با موفقیت ایجاد شد.', 'success')
    }
    isPageDialogOpen.value = false
    await loadPages()
  } finally {
    isPageSaving.value = false
  }
}

const deletePage = async (id: string) => {
  if (!confirm('آیا از حذف این صفحه اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/admin/cms/pages/${id}`)
    notify('صفحه حذف شد.', 'success')
    await loadPages()
  } catch {}
}

// ==========================================
// 2. Banners
// ==========================================
interface AdminBanner {
  id: string
  title: string
  subtitle?: string
  imageUrl: string
  linkUrl?: string
  slot: string
  displayOrder: number
  isActive: boolean
  language: string
}

const banners = ref<AdminBanner[]>([])
const isBannerDialogOpen = ref(false)
const isBannerSaving = ref(false)
const bannerForm = ref({
  id: '',
  title: '',
  subtitle: '',
  imageUrl: '',
  linkUrl: '',
  slot: 'HomeHero',
  displayOrder: 1,
  isActive: true,
  language: 'fa'
})

const loadBanners = async () => {
  try {
    banners.value = await api.get<AdminBanner[]>('/api/v1/admin/cms/banners', { lang: selectedLang.value }) || []
  } catch {
    banners.value = []
  }
}

const openCreateBanner = () => {
  bannerForm.value = {
    id: '',
    title: '',
    subtitle: '',
    imageUrl: '',
    linkUrl: '',
    slot: 'HomeHero',
    displayOrder: banners.value.length + 1,
    isActive: true,
    language: selectedLang.value
  }
  isBannerDialogOpen.value = true
}

const openEditBanner = (b: AdminBanner) => {
  bannerForm.value = {
    id: b.id,
    title: b.title,
    subtitle: b.subtitle || '',
    imageUrl: b.imageUrl,
    linkUrl: b.linkUrl || '',
    slot: b.slot,
    displayOrder: b.displayOrder,
    isActive: b.isActive,
    language: b.language
  }
  isBannerDialogOpen.value = true
}

const saveBanner = async () => {
  if (!bannerForm.value.title || !bannerForm.value.imageUrl) {
    notify('لطفاً عنوان و تصویر بنر را وارد کنید.', 'error')
    return
  }
  isBannerSaving.value = true
  try {
    if (bannerForm.value.id) {
      await api.put(`/api/v1/admin/cms/banners/${bannerForm.value.id}`, bannerForm.value)
      notify('بنر با موفقیت به‌روزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/banners', bannerForm.value)
      notify('بنر جدید افزوده شد.', 'success')
    }
    isBannerDialogOpen.value = false
    await loadBanners()
  } finally {
    isBannerSaving.value = false
  }
}

const deleteBanner = async (id: string) => {
  if (!confirm('آیا از حذف این بنر اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/admin/cms/banners/${id}`)
    notify('بنر حذف شد.', 'success')
    await loadBanners()
  } catch {}
}

// ==========================================
// 3. Menus
// ==========================================
interface AdminMenuItem {
  id: string
  title: string
  url: string
  icon?: string
  target: string
  displayOrder: number
}

interface AdminMenu {
  id: string
  code: string
  title: string
  language: string
  isActive: boolean
  items: AdminMenuItem[]
}

const menus = ref<AdminMenu[]>([])
const loadMenus = async () => {
  try {
    menus.value = await api.get<AdminMenu[]>('/api/v1/admin/cms/menus', { lang: selectedLang.value }) || []
  } catch {
    menus.value = []
  }
}

// ==========================================
// 4. Home Sections
// ==========================================
interface AdminHomeSection {
  id: string
  sectionType: string
  title: string
  subtitle?: string
  displayOrder: number
  isActive: boolean
}

const homeSections = ref<AdminHomeSection[]>([])
const loadHomeSections = async () => {
  try {
    homeSections.value = await api.get<AdminHomeSection[]>('/api/v1/admin/cms/home-sections', { lang: selectedLang.value }) || []
  } catch {
    homeSections.value = []
  }
}

// ==========================================
// 5. Landing Pages
// ==========================================
interface AdminLandingPage {
  id: string
  slug: string
  title: string
  heroTitle?: string
  heroSubtitle?: string
  heroImageUrl?: string
  ctaText?: string
  isPublished: boolean
}

const landingPages = ref<AdminLandingPage[]>([])
const loadLandingPages = async () => {
  try {
    landingPages.value = await api.get<AdminLandingPage[]>('/api/v1/admin/cms/landing-pages', { lang: selectedLang.value }) || []
  } catch {
    landingPages.value = []
  }
}

const reloadCurrentTab = async () => {
  if (activeTab.value === 'pages') await loadPages()
  else if (activeTab.value === 'banners') await loadBanners()
  else if (activeTab.value === 'menus') await loadMenus()
  else if (activeTab.value === 'home') await loadHomeSections()
  else if (activeTab.value === 'landing') await loadLandingPages()
}

watch([activeTab, selectedLang], () => reloadCurrentTab())
onMounted(() => loadPages())
</script>

<template>
  <div>
    <!-- Header -->
    <div class="d-flex flex-wrap align-center justify-space-between gap-4 mb-6">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">سیستم مدیریت محتوا (CMS)</h1>
        <p class="text-body-2 text-slate-500 mt-1">مدیریت یکپارچه صفحات، بنرها، منوهای ناوبری، صفحه اول و صفحات فرود</p>
      </div>

      <!-- Language Switcher -->
      <div class="d-flex align-center gap-2">
        <v-btn-toggle v-model="selectedLang" mandatory color="primary" variant="outlined" density="comfortable">
          <v-btn value="fa">فارسی</v-btn>
          <v-btn value="en">English</v-btn>
        </v-btn-toggle>
      </div>
    </div>

    <!-- Tabs Navigation -->
    <v-card class="rounded-xl border shadow-sm mb-6">
      <v-tabs v-model="activeTab" color="primary">
        <v-tab value="pages">
          <v-icon start>mdi-file-document-outline</v-icon>
          مدیریت صفحات
        </v-tab>
        <v-tab value="banners">
          <v-icon start>mdi-image-multiple-outline</v-icon>
          مدیریت بنرها و اسلایدر
        </v-tab>
        <v-tab value="menus">
          <v-icon start>mdi-menu</v-icon>
          مدیریت منوها
        </v-tab>
        <v-tab value="home">
          <v-icon start>mdi-view-dashboard-outline</v-icon>
          محتوای صفحه اصلی
        </v-tab>
        <v-tab value="landing">
          <v-icon start>mdi-rocket-launch-outline</v-icon>
          صفحات فرود
        </v-tab>
      </v-tabs>
    </v-card>

    <!-- Tab 1: Pages -->
    <div v-if="activeTab === 'pages'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4 d-flex align-center justify-space-between">
          <span class="text-subtitle-1 font-weight-bold">صفحات اطلاعاتی و متنی</span>
          <v-btn color="primary" prepend-icon="mdi-plus" @click="openCreatePage">افزودن صفحه جدید</v-btn>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">عنوان</th>
              <th class="text-right">شناسه URL (Slug)</th>
              <th class="text-right">زبان</th>
              <th class="text-center">وضعیت انتشار</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="p in pages" :key="p.id">
              <td class="font-weight-medium">{{ p.title }}</td>
              <td class="text-caption text-slate-500 font-mono">/page/{{ p.slug }}</td>
              <td><v-chip size="small" variant="tonal">{{ p.language }}</v-chip></td>
              <td class="text-center">
                <v-chip size="small" :color="p.isPublished ? 'success' : 'grey'" variant="tonal">
                  {{ p.isPublished ? 'منتشر شده' : 'پیش‌نویس' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-btn icon="mdi-pencil" variant="text" size="small" color="primary" @click="openEditPage(p)" />
                <v-btn icon="mdi-delete" variant="text" size="small" color="error" @click="deletePage(p.id)" />
              </td>
            </tr>
            <tr v-if="pages.length === 0">
              <td colspan="5" class="text-center pa-6 text-slate-400">صفحه‌ای یافت نشد.</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 2: Banners -->
    <div v-if="activeTab === 'banners'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4 d-flex align-center justify-space-between">
          <span class="text-subtitle-1 font-weight-bold">بنرها و جشنواره‌های تبلیغاتی</span>
          <v-btn color="primary" prepend-icon="mdi-plus" @click="openCreateBanner">افزودن بنر جدید</v-btn>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">تصویر</th>
              <th class="text-right">عنوان بنر</th>
              <th class="text-right">جایگاه (Slot)</th>
              <th class="text-right">لینک مقصد</th>
              <th class="text-center">ترتیب</th>
              <th class="text-center">وضعیت</th>
              <th class="text-center">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="b in banners" :key="b.id">
              <td>
                <img :src="b.imageUrl" alt="" class="rounded-lg object-cover" style="width: 70px; height: 40px;" />
              </td>
              <td class="font-weight-medium">{{ b.title }}</td>
              <td><v-chip size="small" color="primary" variant="outlined">{{ b.slot }}</v-chip></td>
              <td class="text-caption text-slate-500 font-mono">{{ b.linkUrl || '-' }}</td>
              <td class="text-center">{{ b.displayOrder }}</td>
              <td class="text-center">
                <v-chip size="small" :color="b.isActive ? 'success' : 'grey'" variant="tonal">
                  {{ b.isActive ? 'فعال' : 'غیرفعال' }}
                </v-chip>
              </td>
              <td class="text-center">
                <v-btn icon="mdi-pencil" variant="text" size="small" color="primary" @click="openEditBanner(b)" />
                <v-btn icon="mdi-delete" variant="text" size="small" color="error" @click="deleteBanner(b.id)" />
              </td>
            </tr>
            <tr v-if="banners.length === 0">
              <td colspan="7" class="text-center pa-6 text-slate-400">بنری یافت نشد.</td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 3: Menus -->
    <div v-if="activeTab === 'menus'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4">
          <span class="text-subtitle-1 font-weight-bold">منوهای ناوبری سایت</span>
        </v-card-title>
        <v-divider />

        <div class="pa-4">
          <v-expansion-panels variant="accordion">
            <v-expansion-panel v-for="m in menus" :key="m.id" :title="`${m.title} (${m.code})`">
              <v-expansion-panel-text>
                <v-list density="compact">
                  <v-list-item v-for="item in m.items" :key="item.id" :title="item.title" :subtitle="item.url">
                    <template #prepend>
                      <v-icon :icon="item.icon || 'mdi-link'" class="me-2 text-primary" />
                    </template>
                  </v-list-item>
                </v-list>
              </v-expansion-panel-text>
            </v-expansion-panel>
          </v-expansion-panels>
        </div>
      </v-card>
    </div>

    <!-- Tab 4: Home Sections -->
    <div v-if="activeTab === 'home'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4">
          <span class="text-subtitle-1 font-weight-bold">بلوک‌ها و سکشن‌های صفحه نخست</span>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">نوع سکشن</th>
              <th class="text-right">عنوان</th>
              <th class="text-right">توضیح</th>
              <th class="text-center">ترتیب نمایش</th>
              <th class="text-center">وضعیت</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="s in homeSections" :key="s.id">
              <td><v-chip size="small" color="indigo" variant="tonal">{{ s.sectionType }}</v-chip></td>
              <td class="font-weight-medium">{{ s.title }}</td>
              <td class="text-caption text-slate-500">{{ s.subtitle || '-' }}</td>
              <td class="text-center font-weight-bold">{{ s.displayOrder }}</td>
              <td class="text-center">
                <v-chip size="small" :color="s.isActive ? 'success' : 'grey'" variant="tonal">
                  {{ s.isActive ? 'فعال' : 'غیرفعال' }}
                </v-chip>
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Tab 5: Landing Pages -->
    <div v-if="activeTab === 'landing'">
      <v-card class="rounded-xl border shadow-sm">
        <v-card-title class="pa-4">
          <span class="text-subtitle-1 font-weight-bold">کمپین‌ها و صفحات فرود اختصاصی</span>
        </v-card-title>
        <v-divider />

        <v-table>
          <thead>
            <tr>
              <th class="text-right">عنوان صفحه فرود</th>
              <th class="text-right">شناسه URL</th>
              <th class="text-right">دکمه Call to Action</th>
              <th class="text-center">وضعیت انتشار</th>
            </tr>
          </thead>
          <tbody>
            <tr v-for="l in landingPages" :key="l.id">
              <td class="font-weight-medium">{{ l.title }}</td>
              <td class="text-caption text-slate-500 font-mono">/landing/{{ l.slug }}</td>
              <td><v-chip size="small" color="primary" variant="outlined">{{ l.ctaText || 'مشاهده' }}</v-chip></td>
              <td class="text-center">
                <v-chip size="small" :color="l.isPublished ? 'success' : 'grey'" variant="tonal">
                  {{ l.isPublished ? 'منتشر شده' : 'پیش‌نویس' }}
                </v-chip>
              </td>
            </tr>
          </tbody>
        </v-table>
      </v-card>
    </div>

    <!-- Dialog: Create/Edit Page -->
    <v-dialog v-model="isPageDialogOpen" max-width="800">
      <v-card class="rounded-2xl pa-4">
        <v-card-title class="font-weight-bold text-h6">
          {{ pageForm.id ? 'ویرایش صفحه' : 'افزودن صفحه جدید' }}
        </v-card-title>
        <v-card-text class="space-y-4">
          <v-row dense>
            <v-col cols="12" md="6">
              <v-text-field v-model="pageForm.title" label="عنوان صفحه *" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12" md="6">
              <v-text-field v-model="pageForm.slug" label="شناسه URL (Slug) *" variant="outlined" density="comfortable" :disabled="!!pageForm.id" />
            </v-col>
            <v-col cols="12" md="6">
              <v-text-field v-model="pageForm.metaTitle" label="عنوان سئو (Meta Title)" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12" md="6">
              <v-text-field v-model="pageForm.metaDescription" label="توضیح سئو (Meta Description)" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12">
              <v-textarea v-model="pageForm.content" label="محتوای صفحه (Markdown / HTML) *" variant="outlined" rows="8" />
            </v-col>
            <v-col cols="12">
              <v-switch v-model="pageForm.isPublished" label="انتشار عمومی در وب‌سایت" color="primary" />
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="isPageDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isPageSaving" @click="savePage">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Dialog: Create/Edit Banner -->
    <v-dialog v-model="isBannerDialogOpen" max-width="600">
      <v-card class="rounded-2xl pa-4">
        <v-card-title class="font-weight-bold text-h6">
          {{ bannerForm.id ? 'ویرایش بنر' : 'افزودن بنر جدید' }}
        </v-card-title>
        <v-card-text class="space-y-4">
          <v-row dense>
            <v-col cols="12">
              <v-text-field v-model="bannerForm.title" label="عنوان بنر *" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12">
              <v-text-field v-model="bannerForm.subtitle" label="زیرعنوان یا متن تخفیف" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12">
              <v-text-field v-model="bannerForm.imageUrl" label="آدرس تصویر (URL) *" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12" md="6">
              <v-select
                v-model="bannerForm.slot"
                label="جایگاه بنر"
                :items="['HomeHero', 'HomeMid', 'HomeBottom', 'Sidebar', 'CategoryHeader']"
                variant="outlined"
                density="comfortable"
              />
            </v-col>
            <v-col cols="12" md="6">
              <v-text-field v-model.number="bannerForm.displayOrder" label="ترتیب نمایش" type="number" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12">
              <v-text-field v-model="bannerForm.linkUrl" label="لینک کلیک بنر (URL)" variant="outlined" density="comfortable" />
            </v-col>
            <v-col cols="12">
              <v-switch v-model="bannerForm.isActive" label="وضعیت فعال" color="primary" />
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="isBannerDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isBannerSaving" @click="saveBanner">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
