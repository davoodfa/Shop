<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface BrandItem {
  id: string
  name: string
  slug: string
  logoUrl?: string
  websiteUrl?: string
  isActive: boolean
}

const brands = ref<BrandItem[]>([])
const isLoading = ref(false)
const showDialog = ref(false)
const isSaving = ref(false)

const form = ref({
  id: '',
  name: '',
  slug: '',
  logoUrl: '',
  websiteUrl: '',
  isActive: true
})

const loadData = async () => {
  isLoading.value = true
  try {
    const data = await api.get<BrandItem[]>('/api/v1/admin/brands')
    brands.value = data || []
  } catch {
    brands.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const openCreate = () => {
  form.value = { id: '', name: '', slug: '', logoUrl: '', websiteUrl: '', isActive: true }
  showDialog.value = true
}

const openEdit = (b: BrandItem) => {
  form.value = {
    id: b.id,
    name: b.name,
    slug: b.slug,
    logoUrl: b.logoUrl || '',
    websiteUrl: b.websiteUrl || '',
    isActive: b.isActive
  }
  showDialog.value = true
}

const handleSave = async () => {
  if (!form.value.name) {
    notify('نام برند الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name: form.value.name,
      slug: form.value.slug || form.value.name.toLowerCase().replace(/\s+/g, '-'),
      logoUrl: form.value.logoUrl || null,
      websiteUrl: form.value.websiteUrl || null,
      isActive: form.value.isActive
    }

    if (!form.value.id) {
      await api.post('/api/v1/admin/brands', payload)
      notify('برند با موفقیت ایجاد گردید.', 'success')
    } else {
      await api.put(`/api/v1/admin/brands/${form.value.id}`, payload)
      notify('اطلاعات برند به‌روزرسانی شد.', 'success')
    }
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره برند', 'error')
  } finally {
    isSaving.value = false
  }
}

const handleDelete = async (id: string) => {
  if (!confirm('آیا از حذف این برند اطمینان دارید؟')) return
  try {
    await api.delete(`/api/v1/admin/brands/${id}`)
    notify('برند با موفقیت حذف گردید.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف برند', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">برندهای تجاری</h1>
        <p class="text-caption text-grey">مدیریت برندها و تولیدکنندگان محصولات</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="openCreate">
        افزودن برند جدید
      </v-btn>
    </div>

    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">لوگو</th>
            <th class="text-right">نام برند</th>
            <th class="text-right">اسلاگ</th>
            <th class="text-right">وب‌سایت</th>
            <th class="text-right">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="6" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="brands.length === 0">
            <td colspan="6" class="text-center py-6 text-grey">برندی ثبت نشده است.</td>
          </tr>
          <tr v-for="b in brands" :key="b.id">
            <td>
              <v-avatar rounded="lg" size="36" color="grey-lighten-3">
                <v-img v-if="b.logoUrl" :src="b.logoUrl"></v-img>
                <v-icon v-else icon="mdi-tag-outline" color="grey"></v-icon>
              </v-avatar>
            </td>
            <td class="font-weight-bold">{{ b.name }}</td>
            <td class="font-mono text-caption">{{ b.slug }}</td>
            <td class="font-mono text-caption">{{ b.websiteUrl || '-' }}</td>
            <td>
              <v-chip size="x-small" :color="b.isActive ? 'success' : 'grey'">
                {{ b.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn icon="mdi-pencil-outline" size="small" variant="text" color="primary" @click="openEdit(b)"></v-btn>
              <v-btn icon="mdi-delete-outline" size="small" variant="text" color="error" @click="handleDelete(b.id)"></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Dialog -->
    <v-dialog v-model="showDialog" max-width="500">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">{{ form.id ? 'ویرایش برند' : 'افزودن برند' }}</v-card-title>
        <v-card-text>
          <v-text-field v-model="form.name" label="نام برند *" variant="outlined" density="compact" class="mb-3" required></v-text-field>
          <v-text-field v-model="form.slug" label="اسلاگ URL" variant="outlined" density="compact" class="mb-3"></v-text-field>
          <v-text-field v-model="form.logoUrl" label="آدرس لوگو (URL)" variant="outlined" density="compact" class="mb-3"></v-text-field>
          <v-text-field v-model="form.websiteUrl" label="آدرس وب‌سایت رسمی" variant="outlined" density="compact" class="mb-3"></v-text-field>
          <v-switch v-model="form.isActive" label="برند فعال باشد" color="primary"></v-switch>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showDialog = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSaving" @click="handleSave">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
