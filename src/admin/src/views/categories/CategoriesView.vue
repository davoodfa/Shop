<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface CategoryItem {
  id: string
  name: string
  slug: string
  description?: string
  parentCategoryId?: string
  displayOrder: number
}

const categories = ref<CategoryItem[]>([])
const isLoading = ref(false)
const showDialog = ref(false)
const showDeleteConfirm = ref(false)
const selectedCategory = ref<CategoryItem | null>(null)
const isSaving = ref(false)

const form = ref({
  id: '',
  name: '',
  slug: '',
  description: '',
  parentCategoryId: null as string | null,
  displayOrder: 1
})

const loadData = async () => {
  isLoading.value = true
  try {
    const data = await api.get<CategoryItem[]>('/api/v1/admin/categories')
    categories.value = data || []
  } catch {
    categories.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => {
  loadData()
})

const openCreateDialog = () => {
  form.value = {
    id: '',
    name: '',
    slug: '',
    description: '',
    parentCategoryId: null,
    displayOrder: categories.value.length + 1
  }
  showDialog.value = true
}

const openEditDialog = (item: CategoryItem) => {
  form.value = {
    id: item.id,
    name: item.name,
    slug: item.slug,
    description: item.description || '',
    parentCategoryId: item.parentCategoryId || null,
    displayOrder: item.displayOrder
  }
  showDialog.value = true
}

const handleSave = async () => {
  if (!form.value.name) {
    notify('نام دسته‌بندی الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: form.value.name,
      slug: form.value.slug || form.value.name.toLowerCase().replace(/\s+/g, '-'),
      description: form.value.description,
      parentCategoryId: form.value.parentCategoryId,
      displayOrder: form.value.displayOrder
    }

    if (!form.value.id) {
      await api.post('/api/v1/admin/categories', payload)
      notify('دسته‌بندی با موفقیت ایجاد شد.', 'success')
    } else {
      await api.put(`/api/v1/admin/categories/${form.value.id}`, payload)
      notify('دسته‌بندی به‌روزرسانی شد.', 'success')
    }
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره دسته‌بندی', 'error')
  } finally {
    isSaving.value = false
  }
}

const confirmDelete = (item: CategoryItem) => {
  selectedCategory.value = item
  showDeleteConfirm.value = true
}

const handleDelete = async () => {
  if (!selectedCategory.value) return
  try {
    await api.delete(`/api/v1/admin/categories/${selectedCategory.value.id}`)
    notify('دسته‌بندی با موفقیت حذف شد.', 'success')
    showDeleteConfirm.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف دسته‌بندی', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">دسته‌بندی‌های کاتالوگ</h1>
        <p class="text-caption text-grey">مدیریت ساختار درختی و سلسله‌مراتبی دسته‌های محصولات</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="openCreateDialog">
        افزودن دسته‌بندی
      </v-btn>
    </div>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">نام دسته‌بندی</th>
            <th class="text-right">اسلاگ URL</th>
            <th class="text-right">دسته مادر</th>
            <th class="text-right">ترتیب نمایش</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="5" class="text-center py-6">در حال بارگذاری اطلاعات...</td>
          </tr>
          <tr v-else-if="categories.length === 0">
            <td colspan="5" class="text-center py-6 text-grey">دسته‌بندی‌ای یافت نشد.</td>
          </tr>
          <tr v-for="cat in categories" :key="cat.id">
            <td class="font-weight-bold">{{ cat.name }}</td>
            <td class="font-mono text-caption text-slate-500">{{ cat.slug }}</td>
            <td class="text-caption">
              {{ categories.find(c => c.id === cat.parentCategoryId)?.name || 'ریشه (Root)' }}
            </td>
            <td>{{ cat.displayOrder }}</td>
            <td class="text-center">
              <v-btn
                icon="mdi-pencil-outline"
                size="small"
                variant="text"
                color="primary"
                @click="openEditDialog(cat)"
              ></v-btn>
              <v-btn
                icon="mdi-delete-outline"
                size="small"
                variant="text"
                color="error"
                @click="confirmDelete(cat)"
              ></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Dialog -->
    <v-dialog v-model="showDialog" max-width="500">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">
          {{ form.id ? 'ویرایش دسته‌بندی' : 'افزودن دسته‌بندی جدید' }}
        </v-card-title>
        <v-card-text>
          <v-form @submit.prevent="handleSave">
            <v-text-field
              v-model="form.name"
              label="نام دسته‌بندی *"
              variant="outlined"
              density="compact"
              class="mb-3"
              required
            ></v-text-field>

            <v-text-field
              v-model="form.slug"
              label="اسلاگ URL"
              variant="outlined"
              density="compact"
              class="mb-3"
            ></v-text-field>

            <v-select
              v-model="form.parentCategoryId"
              :items="categories.filter(c => c.id !== form.id)"
              item-title="name"
              item-value="id"
              label="دسته والد (اختیاری)"
              variant="outlined"
              density="compact"
              clearable
              class="mb-3"
            ></v-select>

            <v-text-field
              v-model.number="form.displayOrder"
              label="ترتیب نمایش"
              type="number"
              variant="outlined"
              density="compact"
              class="mb-3"
            ></v-text-field>

            <v-textarea
              v-model="form.description"
              label="توضیحات کوتاه"
              rows="2"
              variant="outlined"
              density="compact"
            ></v-textarea>
          </v-form>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showDialog = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSaving" @click="handleSave">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm -->
    <v-dialog v-model="showDeleteConfirm" max-width="400">
      <v-card rounded="xl" class="pa-4 text-center">
        <v-card-title class="font-weight-bold justify-center">حذف دسته‌بندی</v-card-title>
        <v-card-text>آیا از حذف دسته‌بندی "{{ selectedCategory?.name }}" اطمینان دارید؟</v-card-text>
        <v-card-actions class="justify-center gap-2">
          <v-btn variant="text" @click="showDeleteConfirm = false">انصراف</v-btn>
          <v-btn color="error" variant="flat" @click="handleDelete">حذف</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
