<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

const form = ref({
  siteTitle: '',
  titleTemplate: '',
  defaultMetaDescription: '',
  canonicalDomain: '',
  robotsIndexEnabled: true,
  sitemapAutoUpdate: true
})
const isSaving = ref(false)

onMounted(async () => {
  try {
    const data = await api.get<any>('/api/v1/admin/seo')
    if (data) {
      form.value = { ...data }
    }
  } catch {
    // Ignore fallback
  }
})

const handleSave = async () => {
  isSaving.value = true
  try {
    await api.put('/api/v1/admin/seo', form.value)
    notify('تنظیمات سئو با موفقیت به‌روزرسانی شد.', 'success')
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره تنظیمات سئو', 'error')
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">تنظیمات سئو (Search Engine Optimization)</h1>
        <p class="text-caption text-grey">پیکربندی متاداده‌های پیش‌فرض، ساختار عنوان‌ها، فایل robots.txt و نقشه سایت</p>
      </div>
    </div>

    <v-card elevation="2" rounded="xl" class="pa-6 max-w-3xl">
      <v-form @submit.prevent="handleSave">
        <v-text-field
          v-model="form.siteTitle"
          label="عنوان پیش‌فرض سایت (Meta Title) *"
          variant="outlined"
          density="compact"
          class="mb-3"
          required
        ></v-text-field>

        <v-text-field
          v-model="form.titleTemplate"
          label="الگوی ساخت عنوان صفحات (Title Template) *"
          hint="مثال: %s | فروشگاه اینترنتی مدرن"
          persistent-hint
          variant="outlined"
          density="compact"
          class="mb-4"
          required
        ></v-text-field>

        <v-textarea
          v-model="form.defaultMetaDescription"
          label="توضیحات پیش‌فرض سایت (Meta Description) *"
          rows="3"
          variant="outlined"
          density="compact"
          class="mb-3"
          required
        ></v-textarea>

        <v-text-field
          v-model="form.canonicalDomain"
          label="دامنه اصلی کانونیکال (Canonical Domain) *"
          hint="مثال: https://myshop.com"
          persistent-hint
          variant="outlined"
          density="compact"
          class="mb-4"
          required
        ></v-text-field>

        <v-row class="mb-4">
          <v-col cols="12" sm="6">
            <v-switch
              v-model="form.robotsIndexEnabled"
              label="اجازه ایندکس به موتورهای جستجو (Robots Index)"
              color="primary"
            ></v-switch>
          </v-col>
          <v-col cols="12" sm="6">
            <v-switch
              v-model="form.sitemapAutoUpdate"
              label="بروزرسانی خودکار sitemap.xml"
              color="primary"
            ></v-switch>
          </v-col>
        </v-row>

        <div class="d-flex justify-end">
          <v-btn color="primary" :loading="isSaving" prepend-icon="mdi-content-save" type="submit">
            ذخیره تنظیمات سئو
          </v-btn>
        </div>
      </v-form>
    </v-card>
  </div>
</template>
