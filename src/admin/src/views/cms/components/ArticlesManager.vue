<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { useDisplay } from 'vuetify'
import { api, notify, resolveAssetUrl } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import RichTextEditor from './RichTextEditor.vue'
import MediaPickerModal from './MediaPickerModal.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

const { smAndDown } = useDisplay()
const storeSettingsStore = useStoreSettingsStore()

interface AdminArticle {
  id: string
  title: string
  slug: string
  summary: string
  content?: string
  featuredImageUrl?: string
  imageAlt?: string
  category: string
  tags?: string
  author: string
  readingTimeMinutes: number
  status: number // 0: Draft, 1: Published, 2: Scheduled, 3: Archived
  publishedAtUtc?: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  language: string
  viewCount: number
  createdAtUtc: string
  updatedAtUtc?: string
}

interface PagedList<T> {
  items: T[]
  totalCount: number
  pageNumber: number
  pageSize: number
  totalPages: number
}

// State
const articles = ref<AdminArticle[]>([])
const isLoading = ref(false)
const totalCount = ref(0)
const pageNumber = ref(1)
const pageSize = ref(12)
const totalPages = ref(1)

// Filters
const search = ref('')
const selectedCategory = ref<string | null>(null)
const selectedStatus = ref<number | null>(null)
const sortBy = ref('newest')
const selectedLang = ref('fa')

const categories = [
  'خواربار و غلات',
  'آبزیان و سلامت',
  'ترفندهای خانه',
  'تغذیه سالم',
  'میوه و سبزیجات',
  'لبنیات و پروتئین',
  'سبک زندگی'
]

const statusOptions = [
  { title: 'همه وضعیت‌ها', value: null },
  { title: 'پیش‌نویس (Draft)', value: 0 },
  { title: 'منتشر شده (Published)', value: 1 },
  { title: 'زمان‌بندی شده (Scheduled)', value: 2 },
  { title: 'بایگانی شده (Archived)', value: 3 }
]

// Modal & Editor state
const isArticleDialogOpen = ref(false)
const isSaving = ref(false)
const isMediaPickerOpen = ref(false)
const articleForm = ref({
  id: '',
  title: '',
  slug: '',
  summary: '',
  content: '<p>متن مقاله را اینجا بنویسید...</p>',
  featuredImageUrl: '',
  imageAlt: '',
  category: 'خواربار و غلات',
  tags: '',
  author: `تحریریه ${storeSettingsStore.storeName}`,
  readingTimeMinutes: 5,
  status: 1,
  publishedAtUtc: new Date().toISOString(),
  metaTitle: '',
  metaDescription: '',
  canonicalUrl: '',
  language: 'fa'
})

// Preview Modal
const isPreviewOpen = ref(false)
const previewArticle = ref<AdminArticle | null>(null)

// Delete Dialog
const isConfirmDeleteDialogOpen = ref(false)
const articleToDelete = ref<AdminArticle | null>(null)
const isDeleting = ref(false)

const loadArticles = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: pageNumber.value,
      pageSize: pageSize.value,
      sortBy: sortBy.value,
      lang: selectedLang.value
    }
    if (search.value.trim()) params.search = search.value.trim()
    if (selectedCategory.value) params.category = selectedCategory.value
    if (selectedStatus.value !== null) params.status = selectedStatus.value

    const res = await api.get<PagedList<AdminArticle>>('/api/v1/admin/cms/articles', params)
    if (res) {
      articles.value = res.items || []
      totalCount.value = res.totalCount || 0
      totalPages.value = res.totalPages || 1
    }
  } catch {
    articles.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadArticles()
})

watch([search, selectedCategory, selectedStatus, sortBy, selectedLang], () => {
  pageNumber.value = 1
  loadArticles()
})

const openCreateArticle = () => {
  articleForm.value = {
    id: '',
    title: '',
    slug: '',
    summary: '',
    content: '<h2>مقدمه</h2><p>متن کامل راهنما یا مقاله...</p>',
    featuredImageUrl: '/uploads/articles/guide-rice.webp',
    imageAlt: '',
    category: 'خواربار و غلات',
    tags: `راهنمای خرید, ${storeSettingsStore.storeName}`,
    author: `تحریریه ${storeSettingsStore.storeName}`,
    readingTimeMinutes: 5,
    status: 1,
    publishedAtUtc: new Date().toISOString(),
    metaTitle: '',
    metaDescription: '',
    canonicalUrl: '',
    language: selectedLang.value
  }
  isArticleDialogOpen.value = true
}

const openEditArticle = async (item: AdminArticle) => {
  try {
    // Fetch full detail with content
    const detail = await api.get<any>(`/api/v1/admin/cms/articles/${item.id}`)
    if (detail) {
      articleForm.value = {
        id: detail.id,
        title: detail.title,
        slug: detail.slug,
        summary: detail.summary,
        content: detail.content,
        featuredImageUrl: detail.featuredImageUrl || '',
        imageAlt: detail.imageAlt || '',
        category: detail.category || 'خواربار و غلات',
        tags: detail.tags || '',
        author: detail.author || `تحریریه ${storeSettingsStore.storeName}`,
        readingTimeMinutes: detail.readingTimeMinutes || 5,
        status: detail.status,
        publishedAtUtc: detail.publishedAtUtc || new Date().toISOString(),
        metaTitle: detail.metaTitle || '',
        metaDescription: detail.metaDescription || '',
        canonicalUrl: detail.canonicalUrl || '',
        language: detail.language || 'fa'
      }
      isArticleDialogOpen.value = true
    }
  } catch {
    notify('خطا در بارگذاری اطلاعات تفصیلی مقاله.', 'error')
  }
}

const generateSlug = () => {
  if (articleForm.value.title && !articleForm.value.id) {
    articleForm.value.slug = articleForm.value.title
      .trim()
      .toLowerCase()
      .replace(/[\s_]+/g, '-')
      .replace(/[^\u0600-\u06FFa-z0-9-]/g, '')
  }
}

const autoCalculateReadingTime = () => {
  if (articleForm.value.content) {
    const textOnly = articleForm.value.content.replace(/<[^>]*>/g, ' ')
    const words = textOnly.trim().split(/\s+/).length
    // Average Persian reading speed: ~200 words per minute
    articleForm.value.readingTimeMinutes = Math.max(1, Math.round(words / 200))
  }
}

const saveArticle = async () => {
  if (!articleForm.value.title.trim() || !articleForm.value.slug.trim()) {
    notify('لطفاً عنوان و شناسه یکتای مقاله را وارد فرمایید.', 'error')
    return
  }

  isSaving.value = true
  try {
    if (articleForm.value.id) {
      await api.put(`/api/v1/admin/cms/articles/${articleForm.value.id}`, articleForm.value)
      notify('مقاله با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/articles', articleForm.value)
      notify('مقاله جدید با موفقیت ایجاد گردید.', 'success')
    }
    isArticleDialogOpen.value = false
    await loadArticles()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ذخیره مقاله.', 'error')
  } finally {
    isSaving.value = false
  }
}

const changeStatus = async (item: AdminArticle, newStatus: number) => {
  try {
    await api.patch(`/api/v1/admin/cms/articles/${item.id}/status`, {
      status: newStatus,
      publishedAtUtc: newStatus === 1 ? new Date().toISOString() : item.publishedAtUtc
    })
    item.status = newStatus
    notify('وضعیت انتشار مقاله به‌روزرسانی شد.', 'success')
  } catch {
    notify('خطا در تغییر وضعیت مقاله.', 'error')
  }
}

const openPreview = async (item: AdminArticle) => {
  try {
    const detail = await api.get<any>(`/api/v1/admin/cms/articles/${item.id}`)
    previewArticle.value = detail
    isPreviewOpen.value = true
  } catch {
    notify('خطا در دریافت پیش‌نمایش.', 'error')
  }
}

const onMediaSelected = (media: { url: string; altText?: string }) => {
  articleForm.value.featuredImageUrl = media.url
  if (media.altText && !articleForm.value.imageAlt) {
    articleForm.value.imageAlt = media.altText
  }
  isMediaPickerOpen.value = false
}

const promptDelete = (item: AdminArticle) => {
  articleToDelete.value = item
  isConfirmDeleteDialogOpen.value = true
}

const confirmDelete = async () => {
  if (!articleToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/articles/${articleToDelete.value.id}`)
    notify('مقاله با موفقیت حذف گردید.', 'success')
    isConfirmDeleteDialogOpen.value = false
    await loadArticles()
  } catch {
    notify('خطا در حذف مقاله.', 'error')
  } finally {
    isDeleting.value = false
  }
}

const formatDate = (dateStr?: string) => {
  if (!dateStr) return '-'
  return new Date(dateStr).toLocaleDateString('fa-IR', {
    year: 'numeric',
    month: 'short',
    day: 'numeric'
  })
}

const getStatusBadge = (status: number) => {
  switch (status) {
    case 1:
      return { text: 'منتشر شده', color: 'success' }
    case 2:
      return { text: 'زمان‌بندی شده', color: 'info' }
    case 3:
      return { text: 'بایگانی شده', color: 'secondary' }
    default:
      return { text: 'پیش‌نویس', color: 'warning' }
  }
}
</script>

<template>
  <div class="articles-manager" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-newspaper-variant-outline</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">مدیریت مجله و مقالات (Blog & Articles)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            نگارش مقالات تخصصی تغذیه، سلامت، راهنماهای پخت و نگهداری مواد غذایی برای {{ storeSettingsStore.storeName }} با اتصال به صفحه عمومی `/blog`.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-plus"
            class="rounded-xl px-5"
            @click="openCreateArticle"
          >
            نگارش مقاله جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Filters Row -->
      <div class="d-flex flex-wrap align-center gap-3">
        <v-text-field
          v-model="search"
          prepend-inner-icon="mdi-magnify"
          placeholder="جستجو در عنوان یا چکیده مقالات..."
          density="compact"
          variant="outlined"
          hide-details
          clearable
          style="min-width: 260px;"
          class="bg-white"
        ></v-text-field>

        <v-select
          v-model="selectedCategory"
          :items="[{ title: 'همه موضوعات', value: null }, ...categories.map(c => ({ title: c, value: c }))]"
          label="دسته‌بندی موضوعی"
          density="compact"
          variant="outlined"
          hide-details
          style="min-width: 180px;"
          class="bg-white"
        ></v-select>

        <v-select
          v-model="selectedStatus"
          :items="statusOptions"
          label="وضعیت انتشار"
          density="compact"
          variant="outlined"
          hide-details
          style="min-width: 170px;"
          class="bg-white"
        ></v-select>

        <v-spacer></v-spacer>

        <span class="text-caption text-slate-500">
          مجموع مقالات: <strong>{{ totalCount }}</strong> مورد
        </span>
      </div>
    </v-card>

    <!-- Articles Presentation (Responsive Card/List for Mobile, Polished Table for Desktop) -->
    <!-- Mobile Card View -->
    <div v-if="smAndDown" class="d-flex flex-column gap-3 mb-6">
      <div v-if="isLoading" class="text-center py-12 bg-white rounded-2xl border">
        <v-progress-circular indeterminate color="primary" size="36" />
        <div class="text-caption text-slate-500 mt-2">در حال بارگذاری مقالات...</div>
      </div>

      <div v-else-if="articles.length === 0" class="text-center py-12 bg-white rounded-2xl border">
        <v-icon icon="mdi-newspaper-variant-outline" size="48" class="text-slate-300 mb-2" />
        <div class="font-weight-bold text-slate-700">مقاله‌ای یافت نشد</div>
        <p class="text-caption text-slate-400 mt-1 mb-4">می‌توانید مقاله جدیدی ایجاد کنید.</p>
        <v-btn color="primary" variant="tonal" size="small" prepend-icon="mdi-plus" @click="openCreateArticle">
          نگارش مقاله جدید
        </v-btn>
      </div>

      <v-card
        v-for="art in articles"
        :key="art.id"
        class="rounded-2xl border shadow-sm pa-3 bg-white"
      >
        <div class="d-flex gap-3">
          <!-- 130x90 Thumbnail -->
          <div class="article-thumb-container" style="width: 110px; height: 80px; min-width: 110px;">
            <img
              v-if="art.featuredImageUrl"
              :src="resolveAssetUrl(art.featuredImageUrl)"
              :alt="art.imageAlt || art.title"
              class="article-thumb-img"
              loading="lazy"
            />
            <v-icon v-else icon="mdi-image-off-outline" size="24" color="grey-lighten-1" />
          </div>

          <div class="flex-grow-1 overflow-hidden" style="min-width: 0;">
            <div class="article-table-title text-sm mb-1" :title="art.title">
              {{ art.title }}
            </div>
            <div class="d-flex flex-wrap align-center gap-1 mb-1">
              <v-chip size="x-small" variant="tonal" color="primary">
                {{ art.category }}
              </v-chip>
              <v-chip
                size="x-small"
                :color="getStatusBadge(art.status).color"
                variant="flat"
                class="font-weight-bold"
              >
                {{ getStatusBadge(art.status).text }}
              </v-chip>
            </div>
            <div class="text-[11px] text-slate-500 d-flex align-center gap-2">
              <span>{{ art.author }}</span>
              <span>•</span>
              <span>{{ art.readingTimeMinutes }} دقیقه</span>
            </div>
          </div>
        </div>

        <v-divider class="my-2"></v-divider>

        <div class="d-flex align-center justify-between">
          <div class="article-table-slug text-caption font-mono" dir="ltr" style="max-width: 150px;">
            <v-icon icon="mdi-link-variant" size="12" class="me-1" />
            <span class="text-truncate">/blog/{{ art.slug }}</span>
          </div>

          <div class="d-flex align-center gap-1">
            <v-btn icon="mdi-eye" size="small" variant="text" color="secondary" title="پیش‌نمایش" @click="openPreview(art)" />
            <v-btn icon="mdi-pencil" size="small" variant="text" color="primary" title="ویرایش" @click="openEditArticle(art)" />
            <v-btn icon="mdi-delete" size="small" variant="text" color="error" title="حذف" @click="promptDelete(art)" />
          </div>
        </div>
      </v-card>
    </div>

    <!-- Desktop Table -->
    <v-card v-else class="rounded-2xl elevation-0 border overflow-hidden">
      <div class="table-responsive" style="overflow-x: auto;">
        <v-table hover class="article-table">
          <thead class="bg-slate-50 border-b">
            <tr>
              <th class="text-right py-3 text-xs font-bold text-slate-700" style="width: 150px; min-width: 150px;">تصویر</th>
              <th class="text-right py-3 text-xs font-bold text-slate-700" style="min-width: 220px;">عنوان و چکیده مقاله</th>
              <th class="text-center py-3 text-xs font-bold text-slate-700" style="width: 120px; min-width: 120px;">موضوع</th>
              <th class="text-center py-3 text-xs font-bold text-slate-700" style="width: 150px; min-width: 150px;">نویسنده و زمان</th>
              <th class="text-center py-3 text-xs font-bold text-slate-700" style="width: 120px; min-width: 120px;">وضعیت</th>
              <th class="text-center py-3 text-xs font-bold text-slate-700" style="width: 80px; min-width: 80px;">بازدید</th>
              <th class="text-center py-3 text-xs font-bold text-slate-700" style="width: 170px; min-width: 170px;">عملیات</th>
            </tr>
          </thead>
          <tbody>
            <tr v-if="isLoading">
              <td colspan="7" class="text-center py-16">
                <v-progress-circular indeterminate color="primary"></v-progress-circular>
              </td>
            </tr>
            <tr v-else-if="articles.length === 0">
              <td colspan="7" class="text-center py-16 text-slate-400">
                مقاله‌ای یافت نشد.
              </td>
            </tr>
            <tr v-for="art in articles" :key="art.id" class="border-b hover:bg-slate-50/80 transition">
              <!-- 130x90 Thumbnail -->
              <td class="py-3" style="width: 150px; min-width: 150px; vertical-align: middle;">
                <div class="article-thumb-container">
                  <img
                    v-if="art.featuredImageUrl"
                    :src="resolveAssetUrl(art.featuredImageUrl)"
                    :alt="art.imageAlt || art.title"
                    class="article-thumb-img"
                    loading="lazy"
                  />
                  <v-icon v-else icon="mdi-image-off-outline" size="24" color="grey-lighten-1" />
                </div>
              </td>
              <td style="vertical-align: middle;" class="article-table-title-cell">
                <a
                  :href="`/blog/${art.slug}`"
                  target="_blank"
                  class="article-table-title text-decoration-none hover:text-primary transition"
                  :title="art.title"
                >
                  {{ art.title }}
                </a>
                <div class="text-xs text-slate-500 mt-1 line-clamp-1">{{ art.summary }}</div>
                <div class="article-table-slug mt-1" dir="ltr">
                  <v-icon icon="mdi-link-variant" size="12" class="me-1 flex-shrink-0" />
                  <span class="text-truncate">/blog/{{ art.slug }}</span>
                </div>
              </td>
              <td class="text-center" style="vertical-align: middle; white-space: nowrap;">
                <v-chip size="x-small" variant="tonal" color="primary">
                  {{ art.category }}
                </v-chip>
              </td>
              <td class="text-center text-xs text-slate-600" style="vertical-align: middle; white-space: nowrap;">
                <div>{{ art.author }}</div>
                <div class="text-slate-400 font-mono mt-0.5">{{ art.readingTimeMinutes }} دقیقه مطالعه</div>
              </td>
              <td class="text-center" style="vertical-align: middle; white-space: nowrap;">
                <v-menu>
                  <template #activator="{ props: menuProps }">
                    <v-chip
                      v-bind="menuProps"
                      size="x-small"
                      :color="getStatusBadge(art.status).color"
                      variant="flat"
                      class="font-weight-bold cursor-pointer"
                    >
                      {{ getStatusBadge(art.status).text }}
                      <v-icon end size="12">mdi-chevron-down</v-icon>
                    </v-chip>
                  </template>
                  <v-list density="compact">
                    <v-list-item @click="changeStatus(art, 1)">
                      <v-list-item-title class="text-caption text-success font-weight-bold">انتشار عمومی</v-list-item-title>
                    </v-list-item>
                    <v-list-item @click="changeStatus(art, 0)">
                      <v-list-item-title class="text-caption text-warning">تبدیل به پیش‌نویس</v-list-item-title>
                    </v-list-item>
                    <v-list-item @click="changeStatus(art, 3)">
                      <v-list-item-title class="text-caption text-secondary">بایگانی</v-list-item-title>
                    </v-list-item>
                  </v-list>
                </v-menu>
              </td>
              <td class="text-center font-mono text-xs font-bold text-slate-700" style="vertical-align: middle; white-space: nowrap;">
                {{ art.viewCount }}
              </td>
              <td class="text-center article-table-actions" style="vertical-align: middle;">
                <div class="d-flex justify-center gap-1">
                  <v-btn
                    icon="mdi-eye"
                    size="small"
                    variant="text"
                    color="secondary"
                    title="پیش‌نمایش مقاله"
                    @click="openPreview(art)"
                  ></v-btn>
                  <v-btn
                    icon="mdi-pencil"
                    size="small"
                    variant="text"
                    color="primary"
                    title="ویرایش مقاله"
                    @click="openEditArticle(art)"
                  ></v-btn>
                  <v-btn
                    icon="mdi-delete"
                    size="small"
                    variant="text"
                    color="error"
                    title="حذف مقاله"
                    @click="promptDelete(art)"
                  ></v-btn>
                </div>
              </td>
            </tr>
          </tbody>
        </v-table>
      </div>

      <!-- Pagination -->
      <div v-if="totalPages > 1" class="d-flex justify-center pa-4 bg-slate-50 border-t">
        <v-pagination
          v-model="pageNumber"
          :length="totalPages"
          density="compact"
          color="primary"
          @update:model-value="loadArticles"
        ></v-pagination>
      </div>
    </v-card>

    <!-- Create / Edit Fullscreen Dialog -->
    <v-dialog v-model="isArticleDialogOpen" max-width="1000" scrollable persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-newspaper-plus</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ articleForm.id ? 'ویرایش مقاله مجله' : 'نگارش مقاله جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isArticleDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row>
            <!-- Title -->
            <v-col cols="12" md="8">
              <v-text-field
                v-model="articleForm.title"
                label="عنوان جذاب مقاله *"
                variant="outlined"
                density="compact"
                placeholder="مثلاً: راهنمای جامع خرید و پخت برنج اصیل ایرانی"
                @blur="generateSlug"
              ></v-text-field>
            </v-col>

            <!-- Slug -->
            <v-col cols="12" md="4">
              <v-text-field
                v-model="articleForm.slug"
                label="شناسه یکتای آدرس (Slug) *"
                variant="outlined"
                density="compact"
                dir="ltr"
                prefix="/blog/"
                placeholder="guide-rice"
              ></v-text-field>
            </v-col>

            <!-- Summary / Excerpt -->
            <v-col cols="12">
              <v-textarea
                v-model="articleForm.summary"
                label="چکیده کوتاه مقاله (جهت نمایش در کارت مجله و صفحه اصلی) *"
                rows="2"
                variant="outlined"
                density="compact"
                placeholder="خلاصه ۲ تا ۳ جمله‌ای از مقاله..."
              ></v-textarea>
            </v-col>

            <!-- Featured Image -->
            <v-col cols="12" md="8">
              <div class="space-y-2">
                <div class="d-flex justify-between align-center">
                  <span class="text-caption font-weight-bold text-slate-700">تصویر شاخص مقاله (نسبت ۴:۳ پیشنهادی)</span>
                  <v-btn size="x-small" color="primary" variant="text" prepend-icon="mdi-image-search" @click="isMediaPickerOpen = true">
                    انتخاب از کتابخانه رسانه
                  </v-btn>
                </div>
                <div class="d-flex align-center gap-3">
                  <div class="w-20 h-14 rounded-xl bg-slate-100 border overflow-hidden flex-shrink-0">
                    <img v-if="articleForm.featuredImageUrl" :src="resolveAssetUrl(articleForm.featuredImageUrl)" class="w-full h-full object-cover" />
                  </div>
                  <v-text-field
                    v-model="articleForm.featuredImageUrl"
                    density="compact"
                    variant="outlined"
                    hide-details
                    dir="ltr"
                  ></v-text-field>
                </div>
              </div>
            </v-col>

            <v-col cols="12" md="4">
              <v-text-field
                v-model="articleForm.imageAlt"
                label="متن جایگزین تصویر (Alt Text)"
                variant="outlined"
                density="compact"
                placeholder="توضیح تصویر برای سئو"
                class="mt-6"
              ></v-text-field>
            </v-col>

            <!-- Full Rich Content -->
            <v-col cols="12">
              <RichTextEditor
                v-model="articleForm.content"
                label="متن کامل و بدنه مقاله *"
                min-height="320px"
                @update:model-value="autoCalculateReadingTime"
              />
            </v-col>

            <!-- Meta: Category, Author, Reading Time, Tags -->
            <v-col cols="12" md="3">
              <v-combobox
                v-model="articleForm.category"
                :items="categories"
                label="موضوع / دسته‌بندی *"
                variant="outlined"
                density="compact"
              ></v-combobox>
            </v-col>

            <v-col cols="12" md="3">
              <v-text-field
                v-model="articleForm.author"
                label="نام نویسنده *"
                variant="outlined"
                density="compact"
                :placeholder="`تحریریه ${storeSettingsStore.storeName}`"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="3">
              <v-text-field
                v-model.number="articleForm.readingTimeMinutes"
                type="number"
                label="زمان تخمینی مطالعه (دقیقه)"
                variant="outlined"
                density="compact"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="3">
              <v-select
                v-model="articleForm.status"
                :items="statusOptions.filter(s => s.value !== null)"
                label="وضعیت انتشار *"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>

            <v-col cols="12">
              <v-text-field
                v-model="articleForm.tags"
                label="برچسب‌ها (با کاما جدا کنید)"
                variant="outlined"
                density="compact"
                placeholder="برنج ایرانی, آشپزی سنتی, راهنمای خرید"
              ></v-text-field>
            </v-col>

            <!-- SEO Settings -->
            <v-col cols="12">
              <v-expansion-panels variant="accordion" class="border rounded-2xl overflow-hidden">
                <v-expansion-panel title="تنظیمات بهینه‌سازی سئو مقاله (SEO Meta)">
                  <v-expansion-panel-text class="pa-4 space-y-4">
                    <v-text-field
                      v-model="articleForm.metaTitle"
                      label="عنوان سئو (Meta Title)"
                      variant="outlined"
                      density="compact"
                      :placeholder="`پیش‌فرض: عنوان مقاله | مجله ${storeSettingsStore.storeName}`"
                    ></v-text-field>

                    <v-textarea
                      v-model="articleForm.metaDescription"
                      label="توضیحات سئو (Meta Description)"
                      variant="outlined"
                      density="compact"
                      rows="2"
                    ></v-textarea>

                    <v-text-field
                      v-model="articleForm.canonicalUrl"
                      label="آدرس یکتای متعارف (Canonical URL)"
                      variant="outlined"
                      density="compact"
                      dir="ltr"
                      placeholder="/blog/..."
                    ></v-text-field>
                  </v-expansion-panel-text>
                </v-expansion-panel>
              </v-expansion-panels>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isArticleDialogOpen = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isSaving"
            prepend-icon="mdi-content-save"
            @click="saveArticle"
          >
            ذخیره مقاله
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Preview Dialog -->
    <v-dialog v-model="isPreviewOpen" max-width="850">
      <v-card v-if="previewArticle" class="rounded-3xl overflow-hidden" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            پیش‌نمایش مقاله: {{ previewArticle.title }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isPreviewOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-8 bg-slate-50">
          <div class="bg-white rounded-3xl p-8 border shadow-sm max-w-3xl mx-auto space-y-6">
            <div class="space-y-3 border-b pb-4">
              <v-chip size="small" color="primary">{{ previewArticle.category }}</v-chip>
              <h1 class="text-2xl font-black text-slate-900 leading-tight">{{ previewArticle.title }}</h1>
              <div class="d-flex align-center gap-4 text-xs text-slate-400">
                <span>نویسنده: {{ previewArticle.author }}</span>
                <span>•</span>
                <span>زمان مطالعه: {{ previewArticle.readingTimeMinutes }} دقیقه</span>
                <span>•</span>
                <span>تاریخ: {{ formatDate(previewArticle.publishedAtUtc) }}</span>
              </div>
            </div>

            <div v-if="previewArticle.featuredImageUrl" class="rounded-2xl overflow-hidden border max-h-[380px]">
              <img :src="resolveAssetUrl(previewArticle.featuredImageUrl)" class="w-full h-full object-cover" />
            </div>

            <div class="prose max-w-none text-slate-700 leading-relaxed" v-html="previewArticle.content"></div>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر شاخص مقاله از کتابخانه رسانه"
      @select="onMediaSelected"
    />

    <!-- Delete Confirmation -->
    <ConfirmDialog
      v-model="isConfirmDeleteDialogOpen"
      title="حذف مقاله مجله"
      :message="`آیا از حذف مقاله «${articleToDelete?.title}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDelete"
    />
  </div>
</template>
