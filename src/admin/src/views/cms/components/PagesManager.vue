<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import RichTextEditor from './RichTextEditor.vue'

const storeSettingsStore = useStoreSettingsStore()
import MediaPickerModal from './MediaPickerModal.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

interface AdminCmsPage {
  id: string
  slug: string
  title: string
  content: string
  language: string
  isPublished: boolean
  publishedAtUtc?: string
  metaTitle?: string
  metaDescription?: string
  canonicalUrl?: string
  robotsNoIndex: boolean
  createdAtUtc: string
  updatedAtUtc?: string
}

const pages = ref<AdminCmsPage[]>([])
const isLoading = ref(false)
const search = ref('')
const selectedLang = ref('fa')

// Edit / Create Dialog
const isPageDialogOpen = ref(false)
const isSaving = ref(false)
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

// Preview Modal
const isPreviewOpen = ref(false)
const previewPage = ref<AdminCmsPage | null>(null)

// Media Picker for featured image
const isMediaPickerOpen = ref(false)

// Delete Dialog
const isConfirmDeleteDialogOpen = ref(false)
const pageToDelete = ref<AdminCmsPage | null>(null)
const isDeleting = ref(false)

const loadPages = async () => {
  isLoading.value = true
  try {
    pages.value = await api.get<AdminCmsPage[]>('/api/v1/admin/cms/pages', {
      lang: selectedLang.value,
      search: search.value.trim() || undefined
    }) || []
  } catch {
    pages.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadPages()
})

watch([selectedLang, search], () => {
  loadPages()
})

const openCreatePage = () => {
  pageForm.value = {
    id: '',
    slug: '',
    title: '',
    content: '<p>متن خود را اینجا وارد کنید...</p>',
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
    canonicalUrl: p.canonicalUrl || '',
    robotsNoIndex: p.robotsNoIndex || false
  }
  isPageDialogOpen.value = true
}

const generateSlug = () => {
  if (pageForm.value.title && !pageForm.value.id) {
    pageForm.value.slug = pageForm.value.title
      .trim()
      .toLowerCase()
      .replace(/[\s_]+/g, '-')
      .replace(/[^\u0600-\u06FFa-z0-9-]/g, '')
  }
}

const savePage = async () => {
  if (!pageForm.value.title.trim() || !pageForm.value.slug.trim()) {
    notify('لطفاً عنوان صفحه و شناسه URL را تکمیل فرمایید.', 'error')
    return
  }

  isSaving.value = true
  try {
    if (pageForm.value.id) {
      await api.put(`/api/v1/admin/cms/pages/${pageForm.value.id}`, pageForm.value)
      notify('صفحه با موفقیت به‌روزرسانی شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/pages', pageForm.value)
      notify('صفحه جدید با موفقیت ایجاد گردید.', 'success')
    }
    isPageDialogOpen.value = false
    await loadPages()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت اطلاعات صفحه.', 'error')
  } finally {
    isSaving.value = false
  }
}

const togglePublish = async (p: AdminCmsPage) => {
  try {
    await api.put(`/api/v1/admin/cms/pages/${p.id}`, {
      title: p.title,
      content: p.content,
      language: p.language,
      isPublished: !p.isPublished,
      metaTitle: p.metaTitle,
      metaDescription: p.metaDescription,
      canonicalUrl: p.canonicalUrl,
      robotsNoIndex: p.robotsNoIndex
    })
    notify(p.isPublished ? 'صفحه از حالت انتشار خارج شد.' : 'صفحه با موفقیت منتشر گردید.', 'success')
    await loadPages()
  } catch {
    notify('خطا در تغییر وضعیت انتشار صفحه.', 'error')
  }
}

const openPreview = (p: AdminCmsPage) => {
  previewPage.value = p
  isPreviewOpen.value = true
}

const promptDelete = (p: AdminCmsPage) => {
  pageToDelete.value = p
  isConfirmDeleteDialogOpen.value = true
}

const confirmDelete = async () => {
  if (!pageToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/pages/${pageToDelete.value.id}`)
    notify('صفحه حذف گردید.', 'success')
    isConfirmDeleteDialogOpen.value = false
    await loadPages()
  } catch {
    notify('خطا در حذف صفحه.', 'error')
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
</script>

<template>
  <div class="pages-manager" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-file-document-multiple-outline</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">مدیریت صفحات سازمانی و ایستا (Site Pages)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            ایجاد و ویرایش صفحات مستقل مانند درباره ما، قوانین و مقررات، حریم خصوصی و پرسش‌های متداول با سئو اختصاصی و متن غنی.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-plus"
            class="rounded-xl px-5"
            @click="openCreatePage"
          >
            ایجاد برگه جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Filter Row -->
      <div class="d-flex flex-wrap align-center gap-3">
        <v-text-field
          v-model="search"
          prepend-inner-icon="mdi-magnify"
          placeholder="جستجوی نام یا شناسه آدرس صفحه..."
          density="compact"
          variant="outlined"
          hide-details
          clearable
          style="min-width: 280px;"
          class="bg-white"
        ></v-text-field>

        <v-btn-toggle
          v-model="selectedLang"
          mandatory
          density="compact"
          color="primary"
          class="rounded-xl border"
        >
          <v-btn value="fa" class="text-caption">فارسی</v-btn>
          <v-btn value="en" class="text-caption font-mono">English</v-btn>
        </v-btn-toggle>

        <v-spacer></v-spacer>

        <span class="text-caption text-slate-500">
          تعداد کل برگه‌ها: <strong>{{ pages.length }}</strong> مورد
        </span>
      </div>
    </v-card>

    <!-- Table of Pages -->
    <v-card class="rounded-2xl elevation-0 border overflow-hidden">
      <v-table hover>
        <thead class="bg-slate-50 border-b">
          <tr>
            <th class="text-right py-3 text-xs font-bold text-slate-700">عنوان برگه</th>
            <th class="text-right py-3 text-xs font-bold text-slate-700">مسیر عمومی (Slug)</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">زبان</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">وضعیت انتشار</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">تاریخ انتشار</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="6" class="text-center py-12">
              <v-progress-circular indeterminate color="primary"></v-progress-circular>
            </td>
          </tr>
          <tr v-else-if="pages.length === 0">
            <td colspan="6" class="text-center py-12 text-slate-400">
              صفحه‌ای برای نمایش یافت نشد.
            </td>
          </tr>
          <tr v-for="p in pages" :key="p.id" class="border-b hover:bg-slate-50/80 transition">
            <td class="font-weight-bold text-slate-900 py-3">
              <div class="d-flex align-center gap-2">
                <v-icon size="18" color="slate-400">mdi-file-document-outline</v-icon>
                <span>{{ p.title }}</span>
              </div>
            </td>
            <td>
              <NuxtLink
                :to="`/page/${p.slug}`"
                target="_blank"
                class="font-mono text-xs text-primary hover:underline"
                dir="ltr"
              >
                /page/{{ p.slug }}
              </NuxtLink>
            </td>
            <td class="text-center">
              <v-chip size="x-small" variant="tonal" :color="p.language === 'fa' ? 'primary' : 'info'">
                {{ p.language === 'fa' ? 'فارسی' : 'EN' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-chip
                size="x-small"
                :color="p.isPublished ? 'success' : 'warning'"
                variant="flat"
                class="font-weight-bold cursor-pointer"
                @click="togglePublish(p)"
              >
                {{ p.isPublished ? 'منتشر شده' : 'پیش‌نویس' }}
              </v-chip>
            </td>
            <td class="text-center text-xs text-slate-500 font-mono">
              {{ formatDate(p.publishedAtUtc || p.createdAtUtc) }}
            </td>
            <td class="text-center">
              <div class="d-flex justify-center gap-1">
                <v-btn
                  icon="mdi-eye"
                  size="small"
                  variant="text"
                  color="secondary"
                  title="پیش‌نمایش برگه"
                  @click="openPreview(p)"
                ></v-btn>
                <v-btn
                  icon="mdi-pencil"
                  size="small"
                  variant="text"
                  color="primary"
                  title="ویرایش محتوا"
                  @click="openEditPage(p)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete"
                  size="small"
                  variant="text"
                  color="error"
                  title="حذف برگه"
                  @click="promptDelete(p)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create / Edit Fullscreen/Large Dialog -->
    <v-dialog v-model="isPageDialogOpen" max-width="980" scrollable persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-file-document-edit</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ pageForm.id ? 'ویرایش برگه محتوا' : 'ایجاد برگه محتوای جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isPageDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row>
            <!-- Title -->
            <v-col cols="12" md="8">
              <v-text-field
                v-model="pageForm.title"
                label="عنوان صفحه (فارسی) *"
                variant="outlined"
                density="compact"
                :placeholder="`مثلاً: درباره ${storeSettingsStore.storeName}`"
                @blur="generateSlug"
              ></v-text-field>
            </v-col>

            <!-- Slug -->
            <v-col cols="12" md="4">
              <v-text-field
                v-model="pageForm.slug"
                label="شناسه مسیر URL (Slug) *"
                variant="outlined"
                density="compact"
                dir="ltr"
                prefix="/page/"
                placeholder="about-us"
              ></v-text-field>
            </v-col>

            <!-- Rich Text Editor for Content -->
            <v-col cols="12">
              <RichTextEditor
                v-model="pageForm.content"
                label="متن کامل و ساختار محتوای برگه *"
                min-height="280px"
              />
            </v-col>

            <!-- Publishing & Language Controls -->
            <v-col cols="12" md="4">
              <v-select
                v-model="pageForm.language"
                :items="[ { title: 'فارسی (fa)', value: 'fa' }, { title: 'انگلیسی (en)', value: 'en' } ]"
                label="زبان برگه"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>

            <v-col cols="12" md="4">
              <v-switch
                v-model="pageForm.isPublished"
                color="success"
                label="وضعیت انتشار عمومی"
                density="compact"
                hide-details
              ></v-switch>
            </v-col>

            <v-col cols="12" md="4">
              <v-switch
                v-model="pageForm.robotsNoIndex"
                color="warning"
                label="عدم نمایه در موتورهای جستجو (NoIndex)"
                density="compact"
                hide-details
              ></v-switch>
            </v-col>

            <!-- SEO Accordion / Fields -->
            <v-col cols="12">
              <v-expansion-panels variant="accordion" class="border rounded-2xl overflow-hidden">
                <v-expansion-panel title="تنظیمات بهینه‌سازی سئو (SEO Metadata)">
                  <v-expansion-panel-text class="pa-4 space-y-4">
                    <v-text-field
                      v-model="pageForm.metaTitle"
                      label="عنوان سئو (Meta Title)"
                      variant="outlined"
                      density="compact"
                      placeholder="پیش‌فرض: همان عنوان صفحه"
                    ></v-text-field>

                    <v-textarea
                      v-model="pageForm.metaDescription"
                      label="توضیحات سئو (Meta Description)"
                      variant="outlined"
                      density="compact"
                      rows="2"
                      placeholder="خلاصه ۱۵۰ تا ۱۶۰ حرفی جهت نمایش در نتایج گوگل"
                    ></v-textarea>

                    <v-text-field
                      v-model="pageForm.canonicalUrl"
                      label="آدرس یکتای متعارف (Canonical URL)"
                      variant="outlined"
                      density="compact"
                      dir="ltr"
                      placeholder="https://freshmart.ir/page/..."
                    ></v-text-field>
                  </v-expansion-panel-text>
                </v-expansion-panel>
              </v-expansion-panels>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isPageDialogOpen = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isSaving"
            prepend-icon="mdi-content-save"
            @click="savePage"
          >
            ذخیره برگه
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Preview Modal -->
    <v-dialog v-model="isPreviewOpen" max-width="850">
      <v-card v-if="previewPage" class="rounded-3xl overflow-hidden" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-eye</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            پیش‌نمایش زنده برگه: {{ previewPage.title }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isPreviewOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-8 bg-slate-50">
          <div class="bg-white rounded-3xl p-8 border shadow-sm max-w-3xl mx-auto space-y-6">
            <div class="border-b pb-4">
              <span class="text-xs font-bold text-primary">{{ storeSettingsStore.storeName }}</span>
              <h1 class="text-2xl sm:text-3xl font-black text-slate-900 mt-2">{{ previewPage.title }}</h1>
              <div class="text-xs text-slate-400 mt-2 font-mono">
                مسیر برگه: /page/{{ previewPage.slug }} • آخرین بروزرسانی: {{ formatDate(previewPage.updatedAtUtc || previewPage.createdAtUtc) }}
              </div>
            </div>

            <!-- Page HTML Content -->
            <div class="prose max-w-none text-slate-700 leading-relaxed" v-html="previewPage.content"></div>
          </div>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Delete Confirmation -->
    <ConfirmDialog
      v-model="isConfirmDeleteDialogOpen"
      title="حذف برگه محتوا"
      :message="`آیا از حذف دائمی برگه «${pageToDelete?.title}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDelete"
    />
  </div>
</template>
