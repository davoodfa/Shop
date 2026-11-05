<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface AttributeValue {
  id: string
  value: string
  displayOrder: number
}

interface AttributeItem {
  id: string
  name: string
  description?: string
  displayOrder: number
  values: AttributeValue[]
}

const attributes = ref<AttributeItem[]>([])
const isLoading = ref(false)
const showDialog = ref(false)
const showValueDialog = ref(false)
const selectedAttribute = ref<AttributeItem | null>(null)

const attrForm = ref({ name: '', description: '', displayOrder: 1 })
const valForm = ref({ value: '', displayOrder: 1 })

const loadData = async () => {
  isLoading.value = true
  try {
    const data = await api.get<AttributeItem[]>('/api/v1/admin/attributes')
    attributes.value = data || []
  } catch {
    attributes.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleCreateAttr = async () => {
  if (!attrForm.value.name) return
  try {
    await api.post('/api/v1/admin/attributes', attrForm.value)
    notify('ویژگی با موفقیت ایجاد شد.', 'success')
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت ویژگی', 'error')
  }
}

const openAddValue = (attr: AttributeItem) => {
  selectedAttribute.value = attr
  valForm.value = { value: '', displayOrder: attr.values.length + 1 }
  showValueDialog.value = true
}

const handleAddValue = async () => {
  if (!selectedAttribute.value || !valForm.value.value) return
  try {
    await api.post(`/api/v1/admin/attributes/${selectedAttribute.value.id}/values`, valForm.value)
    notify('مقدار با موفقیت اضافه گردید.', 'success')
    showValueDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در افزودن مقدار', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">ویژگی‌های کالا (Attributes)</h1>
        <p class="text-caption text-grey">مدیریت ویژگی‌های تنوع محصول نظیر رنگ، سایز و گارانتی</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="showDialog = true">
        تعریف ویژگی جدید
      </v-btn>
    </div>

    <v-row>
      <v-col v-for="attr in attributes" :key="attr.id" cols="12" md="6">
        <v-card elevation="2" rounded="xl" class="pa-4">
          <div class="d-flex align-center justify-space-between mb-3">
            <div>
              <h3 class="text-subtitle-1 font-weight-bold">{{ attr.name }}</h3>
              <span class="text-caption text-grey">{{ attr.description || 'بدون توضیحات' }}</span>
            </div>
            <v-btn size="small" variant="tonal" color="primary" prepend-icon="mdi-plus" @click="openAddValue(attr)">
              افزودن مقدار
            </v-btn>
          </div>

          <v-divider class="my-2"></v-divider>

          <div class="d-flex flex-wrap gap-2 pt-2">
            <v-chip
              v-for="val in attr.values"
              :key="val.id"
              color="blue-grey-lighten-4"
              class="font-weight-medium text-slate-800"
            >
              {{ val.value }}
            </v-chip>
            <span v-if="attr.values.length === 0" class="text-caption text-grey py-2">
              هنوز مقداری برای این ویژگی ثبت نشده است.
            </span>
          </div>
        </v-card>
      </v-col>
    </v-row>

    <!-- Create Attr Dialog -->
    <v-dialog v-model="showDialog" max-width="450">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تعریف ویژگی جدید</v-card-title>
        <v-card-text>
          <v-text-field v-model="attrForm.name" label="نام ویژگی (مثال: رنگ، سایز) *" variant="outlined" density="compact" class="mb-3"></v-text-field>
          <v-text-field v-model="attrForm.description" label="توضیح مختصر" variant="outlined" density="compact"></v-text-field>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleCreateAttr">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Add Value Dialog -->
    <v-dialog v-model="showValueDialog" max-width="400">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">افزودن مقدار برای "{{ selectedAttribute?.name }}"</v-card-title>
        <v-card-text>
          <v-text-field v-model="valForm.value" label="مقدار (مثال: قرمز، آبی، XL) *" variant="outlined" density="compact"></v-text-field>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showValueDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleAddValue">افزودن</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
