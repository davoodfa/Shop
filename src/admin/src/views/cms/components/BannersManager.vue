<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'
import MediaPickerModal from './MediaPickerModal.vue'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

interface AdminBanner {
  id: string
  title: string
  subtitle?: string
  imageUrl: string
  linkUrl?: string
  slot: string
  displayOrder: number
  startDateUtc?: string
  endDateUtc?: string
  isActive: boolean
  language: string
  createdAtUtc: string
}

const banners = ref<AdminBanner[]>([])
const isLoading = ref(false)
const selectedSlot = ref('all')
const selectedLang = ref('fa')

// Dialog state
const isBannerDialogOpen = ref(false)
const isSaving = ref(false)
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

// Media Picker
const isMediaPickerOpen = ref(false)

// Delete Dialog
const isConfirmDeleteDialogOpen = ref(false)
const bannerToDelete = ref<AdminBanner | null>(null)
const isDeleting = ref(false)

const slotOptions = [
  { title: 'همه اسلات‌ها', value: 'all' },
  { title: 'اسلایدر هیرو صفحه اول (HomeHero)', value: 'HomeHero' },
  { title: 'بنرهای میانی تبلیغاتی (HomeMid)', value: 'HomeMid' },
  { title: 'بنر بالای صفحه اول (HomeTop)', value: 'HomeTop' },
  { title: 'بنر انتهای صفحه اول (HomeBottom)', value: 'HomeBottom' },
  { title: 'سربرگ دسته‌بندی‌ها (CategoryHeader)', value: 'CategoryHeader' },
  { title: 'صفحات فرود کمپین (CampaignLanding)', value: 'CampaignLanding' }
]

const loadBanners = async () => {
  isLoading.value = true
  try {
    const res = await api.get<AdminBanner[]>('/api/v1/admin/cms/banners', {
      lang: selectedLang.value
    })
    if (res) {
      if (selectedSlot.value && selectedSlot.value !== 'all') {
        banners.value = res.filter(b => b.slot === selectedSlot.value)
      } else {
        banners.value = res
      }
    }
  } catch {
    banners.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadBanners()
})

watch([selectedLang, selectedSlot], () => {
  loadBanners()
})

const openCreateBanner = () => {
  bannerForm.value = {
    id: '',
    title: '',
    subtitle: '',
    imageUrl: '',
    linkUrl: '',
    slot: selectedSlot.value !== 'all' ? selectedSlot.value : 'HomeHero',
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
  if (!bannerForm.value.title.trim() || !bannerForm.value.imageUrl.trim()) {
    notify('لطفاً عنوان و تصویر بنر را تکمیل کنید.', 'error')
    return
  }

  isSaving.value = true
  try {
    if (bannerForm.value.id) {
      await api.put(`/api/v1/admin/cms/banners/${bannerForm.value.id}`, bannerForm.value)
      notify('بنر با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/cms/banners', bannerForm.value)
      notify('بنر جدید با موفقیت ایجاد گردید.', 'success')
    }
    isBannerDialogOpen.value = false
    await loadBanners()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت بنر.', 'error')
  } finally {
    isSaving.value = false
  }
}

const toggleActive = async (b: AdminBanner) => {
  try {
    await api.patch(`/api/v1/admin/cms/banners/${b.id}/status`, { isActive: !b.isActive })
    b.isActive = !b.isActive
    notify(b.isActive ? 'بنر فعال شد.' : 'بنر غیرفعال شد.', 'success')
  } catch {
    notify('خطا در تغییر وضعیت بنر.', 'error')
  }
}

const onMediaSelected = (media: { url: string }) => {
  bannerForm.value.imageUrl = media.url
  isMediaPickerOpen.value = false
}

const promptDelete = (b: AdminBanner) => {
  bannerToDelete.value = b
  isConfirmDeleteDialogOpen.value = true
}

const confirmDelete = async () => {
  if (!bannerToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/cms/banners/${bannerToDelete.value.id}`)
    notify('بنر با موفقیت حذف گردید.', 'success')
    isConfirmDeleteDialogOpen.value = false
    await loadBanners()
  } catch {
    notify('خطا در حذف بنر.', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="banners-manager" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-image-multiple-outline</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">مدیریت بنرها و کمپین‌ها (Banners & Campaigns)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            تعریف و زمان‌بندی بنرهای تبلیغاتی در جایگاه‌های مختلف سایت (اسلایدر بالا، بنرهای میانی، دسته‌بندی و لندینگ).
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            prepend-icon="mdi-plus"
            class="rounded-xl px-5"
            @click="openCreateBanner"
          >
            ایجاد بنر جدید
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Filters -->
      <div class="d-flex flex-wrap align-center gap-3">
        <v-select
          v-model="selectedSlot"
          :items="slotOptions"
          label="جایگاه نمایشی (Slot)"
          density="compact"
          variant="outlined"
          hide-details
          style="min-width: 240px;"
          class="bg-white"
        ></v-select>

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
          تعداد بنرها: <strong>{{ banners.length }}</strong> مورد
        </span>
      </div>
    </v-card>

    <!-- Banners Table -->
    <v-card class="rounded-2xl elevation-0 border overflow-hidden">
      <v-table hover>
        <thead class="bg-slate-50 border-b">
          <tr>
            <th class="text-right py-3 text-xs font-bold text-slate-700">تصویر</th>
            <th class="text-right py-3 text-xs font-bold text-slate-700">عنوان و زیرعنوان</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">جایگاه</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">اولویت</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">وضعیت</th>
            <th class="text-center py-3 text-xs font-bold text-slate-700">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="6" class="text-center py-12">
              <v-progress-circular indeterminate color="primary"></v-progress-circular>
            </td>
          </tr>
          <tr v-else-if="banners.length === 0">
            <td colspan="6" class="text-center py-12 text-slate-400">
              بنری در این جایگاه ثبت نشده است.
            </td>
          </tr>
          <tr v-for="b in banners" :key="b.id" class="border-b hover:bg-slate-50/80 transition">
            <td class="py-2" style="width: 120px;">
              <div class="w-24 h-12 rounded-xl bg-slate-100 border overflow-hidden">
                <img :src="resolveAssetUrl(b.imageUrl)" :alt="b.title" class="w-full h-full object-cover" />
              </div>
            </td>
            <td>
              <div class="font-weight-bold text-slate-900 text-sm">{{ b.title }}</div>
              <div v-if="b.subtitle" class="text-xs text-slate-500 mt-0.5 line-clamp-1">{{ b.subtitle }}</div>
              <div v-if="b.linkUrl" class="text-[11px] font-mono text-primary mt-1" dir="ltr">{{ b.linkUrl }}</div>
            </td>
            <td class="text-center">
              <v-chip size="x-small" variant="tonal" color="primary">
                {{ b.slot }}
              </v-chip>
            </td>
            <td class="text-center font-mono text-xs font-bold text-slate-700">
              {{ b.displayOrder }}
            </td>
            <td class="text-center">
              <v-chip
                size="x-small"
                :color="b.isActive ? 'success' : 'slate'"
                variant="flat"
                class="font-weight-bold cursor-pointer"
                @click="toggleActive(b)"
              >
                {{ b.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <div class="d-flex justify-center gap-1">
                <v-btn
                  icon="mdi-pencil"
                  size="small"
                  variant="text"
                  color="primary"
                  @click="openEditBanner(b)"
                ></v-btn>
                <v-btn
                  icon="mdi-delete"
                  size="small"
                  variant="text"
                  color="error"
                  @click="promptDelete(b)"
                ></v-btn>
              </div>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create / Edit Dialog -->
    <v-dialog v-model="isBannerDialogOpen" max-width="640" persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-image-edit</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ bannerForm.id ? 'ویرایش بنر تبلیغاتی' : 'ایجاد بنر جدید' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isBannerDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <v-row>
            <v-col cols="12">
              <v-text-field
                v-model="bannerForm.title"
                label="عنوان بنر *"
                variant="outlined"
                density="compact"
                placeholder="مثلاً: طراوت و تازگی مواد غذایی"
              ></v-text-field>
            </v-col>

            <v-col cols="12">
              <v-text-field
                v-model="bannerForm.subtitle"
                label="زیرعنوان یا برچسب بنر"
                variant="outlined"
                density="compact"
                placeholder="مثلاً: ارسال اکسپرس زیر ۲ ساعت در تهران"
              ></v-text-field>
            </v-col>

            <!-- Image Picker -->
            <v-col cols="12">
              <div class="space-y-2">
                <div class="d-flex justify-between align-center">
                  <span class="text-caption font-weight-bold text-slate-700">آدرس تصویر بنر *</span>
                  <v-btn
                    size="x-small"
                    color="primary"
                    variant="text"
                    prepend-icon="mdi-image-search"
                    @click="isMediaPickerOpen = true"
                  >
                    انتخاب از کتابخانه رسانه
                  </v-btn>
                </div>
                <div class="d-flex align-center gap-3">
                  <div class="w-24 h-12 rounded-xl bg-slate-100 border overflow-hidden flex-shrink-0">
                    <img v-if="bannerForm.imageUrl" :src="resolveAssetUrl(bannerForm.imageUrl)" class="w-full h-full object-cover" />
                  </div>
                  <v-text-field
                    v-model="bannerForm.imageUrl"
                    density="compact"
                    variant="outlined"
                    hide-details
                    dir="ltr"
                    placeholder="/uploads/banners/..."
                  ></v-text-field>
                </div>
              </div>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model="bannerForm.linkUrl"
                label="آدرس مقصد کلیک (URL)"
                variant="outlined"
                density="compact"
                dir="ltr"
                placeholder="/products یا /c/dairy-and-eggs"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-select
                v-model="bannerForm.slot"
                :items="slotOptions.filter(s => s.value !== 'all')"
                label="جایگاه نمایشی *"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>

            <v-col cols="12" md="6">
              <v-text-field
                v-model.number="bannerForm.displayOrder"
                type="number"
                label="اولویت نمایش (ترتیب)"
                variant="outlined"
                density="compact"
              ></v-text-field>
            </v-col>

            <v-col cols="12" md="6">
              <v-switch
                v-model="bannerForm.isActive"
                color="success"
                label="بنر فعال و آماده نمایش باشد"
                density="compact"
                hide-details
              ></v-switch>
            </v-col>
          </v-row>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isBannerDialogOpen = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isSaving"
            prepend-icon="mdi-content-save"
            @click="saveBanner"
          >
            ذخیره بنر
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Media Picker Modal -->
    <MediaPickerModal
      v-model="isMediaPickerOpen"
      title="انتخاب تصویر بنر از کتابخانه رسانه"
      @select="onMediaSelected"
    />

    <!-- Delete Confirmation -->
    <ConfirmDialog
      v-model="isConfirmDeleteDialogOpen"
      title="حذف بنر تبلیغاتی"
      :message="`آیا از حذف بنر «${bannerToDelete?.title}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDelete"
    />
  </div>
</template>
