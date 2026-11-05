<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface CmsPage {
  slug: string
  title: string
  content: string
  isPublished: boolean
  updatedAtUtc: string
}

const pages = ref<CmsPage[]>([])
const selectedPage = ref<CmsPage | null>(null)
const editTitle = ref('')
const editContent = ref('')
const editPublished = ref(true)
const isSaving = ref(false)

const loadData = async () => {
  try {
    const data = await api.get<CmsPage[]>('/api/v1/admin/cms/pages')
    pages.value = data || []
    if (pages.value.length > 0 && !selectedPage.value) {
      selectPage(pages.value[0])
    }
  } catch {
    pages.value = []
  }
}

onMounted(() => loadData())

const selectPage = (p: CmsPage) => {
  selectedPage.value = p
  editTitle.value = p.title
  editContent.value = p.content
  editPublished.value = p.isPublished
}

const handleSave = async () => {
  if (!selectedPage.value) return
  isSaving.value = true
  try {
    await api.put(`/api/v1/admin/cms/pages/${selectedPage.value.slug}`, {
      title: editTitle.value,
      content: editContent.value,
      isPublished: editPublished.value
    })
    notify('محتوای صفحه با موفقیت به‌روزرسانی شد.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره صفحه', 'error')
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت صفحات محتوایی (CMS)</h1>
        <p class="text-caption text-grey">ویرایش صفحات عمومی نظیر درباره ما، قوانین، حریم خصوصی و راهنما</p>
      </div>
    </div>

    <v-row>
      <!-- Pages List -->
      <v-col cols="12" md="4">
        <v-card elevation="2" rounded="xl" class="pa-2">
          <v-list density="compact" nav>
            <v-list-item
              v-for="p in pages"
              :key="p.slug"
              :title="p.title"
              :subtitle="`/page/${p.slug}`"
              :active="selectedPage?.slug === p.slug"
              color="primary"
              rounded="lg"
              class="mb-1"
              @click="selectPage(p)"
            >
              <template #prepend>
                <v-icon icon="mdi-file-document-outline"></v-icon>
              </template>
            </v-list-item>
          </v-list>
        </v-card>
      </v-col>

      <!-- Editor -->
      <v-col cols="12" md="8">
        <v-card v-if="selectedPage" elevation="2" rounded="xl" class="pa-6">
          <div class="d-flex align-center justify-space-between mb-4 pb-2 border-b">
            <h2 class="text-subtitle-1 font-weight-bold">ویرایش: {{ selectedPage.title }}</h2>
            <v-switch v-model="editPublished" label="صفحه منتشر باشد" color="primary" density="compact" hide-details></v-switch>
          </div>

          <v-text-field
            v-model="editTitle"
            label="عنوان صفحه *"
            variant="outlined"
            density="compact"
            class="mb-3"
            required
          ></v-text-field>

          <v-textarea
            v-model="editContent"
            label="محتوای متنی صفحه *"
            rows="12"
            variant="outlined"
            density="comfortable"
            class="mb-4"
            required
          ></v-textarea>

          <div class="d-flex justify-end">
            <v-btn color="primary" :loading="isSaving" prepend-icon="mdi-content-save" @click="handleSave">
              ذخیره تغییرات
            </v-btn>
          </div>
        </v-card>
      </v-col>
    </v-row>
  </div>
</template>
