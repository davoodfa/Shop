<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'
import EmptyState from '@/components/common/EmptyState.vue'

interface AttributeValue {
  id: string
  value: string
  displayOrder: number
}

type AttributeUsageType = 0 | 1 | 2

interface AttributeItem {
  id: string
  name: string
  displayName: string
  group: string
  usageType: AttributeUsageType
  displayOrder: number
  values: AttributeValue[]
}

const usageTypeOptions = [
  { value: 0 as AttributeUsageType, title: 'مشخصات فنی و تنوع کالا', color: 'primary' },
  { value: 1 as AttributeUsageType, title: 'فقط مشخصات فنی (جدول ویژگی‌ها)', color: 'info' },
  { value: 2 as AttributeUsageType, title: 'فقط تنوع کالا (SKU / قیمت)', color: 'warning' }
]

const getUsageMeta = (usageType: AttributeUsageType) => {
  return usageTypeOptions.find((u) => u.value === usageType) || usageTypeOptions[0]
}

const attributes = ref<AttributeItem[]>([])
const isLoading = ref(false)
const showDialog = ref(false)
const showValueDialog = ref(false)
const isSaving = ref(false)
const editingAttributeId = ref<string | null>(null)
const selectedAttribute = ref<AttributeItem | null>(null)

const attrForm = ref<{
  name: string
  displayName: string
  group: string
  usageType: AttributeUsageType
  displayOrder: number
}>({
  name: '',
  displayName: '',
  group: 'مشخصات کلی',
  usageType: 0,
  displayOrder: 0
})
const valForm = ref({ value: '', displayOrder: 1 })

const breadcrumbs = [
  { title: 'پیشخوان', to: '/dashboard' },
  { title: 'محصولات', to: '/products' },
  { title: 'ویژگی‌های کالا', to: '/attributes' }
]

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

const openCreateDialog = () => {
  editingAttributeId.value = null
  attrForm.value = {
    name: '',
    displayName: '',
    group: 'مشخصات کلی',
    usageType: 0,
    displayOrder: attributes.value.length + 1
  }
  showDialog.value = true
}

const openEditDialog = (attr: AttributeItem) => {
  editingAttributeId.value = attr.id
  attrForm.value = {
    name: attr.name,
    displayName: attr.displayName || attr.name,
    group: attr.group || 'مشخصات کلی',
    usageType: attr.usageType ?? 0,
    displayOrder: attr.displayOrder ?? 0
  }
  showDialog.value = true
}

const handleSaveAttr = async () => {
  const displayName = attrForm.value.displayName.trim() || attrForm.value.name.trim()
  const name = attrForm.value.name.trim() || displayName

  if (!displayName) {
    notify('نام ویژگی الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    const payload = {
      name,
      displayName,
      group: attrForm.value.group.trim() || 'مشخصات کلی',
      usageType: attrForm.value.usageType,
      displayOrder: Number(attrForm.value.displayOrder) || 0
    }

    if (editingAttributeId.value) {
      await api.put(`/api/v1/admin/attributes/${editingAttributeId.value}`, payload)
      notify('ویژگی با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post('/api/v1/admin/attributes', payload)
      notify('ویژگی با موفقیت ایجاد شد.', 'success')
    }

    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت ویژگی', 'error')
  } finally {
    isSaving.value = false
  }
}

const handleDeleteValue = async (attrId: string, valueId: string) => {
  try {
    await api.delete(`/api/v1/admin/attributes/${attrId}/values/${valueId}`)
    notify('مقدار حذف شد.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف مقدار', 'error')
  }
}

const openAddValue = (attr: AttributeItem) => {
  selectedAttribute.value = attr
  valForm.value = { value: '', displayOrder: (attr.values?.length || 0) + 1 }
  showValueDialog.value = true
}

const handleAddValue = async () => {
  if (!selectedAttribute.value || !valForm.value.value.trim()) {
    notify('مقدار ویژگی الزامی است.', 'warning')
    return
  }

  isSaving.value = true
  try {
    await api.post(`/api/v1/admin/attributes/${selectedAttribute.value.id}/values`, valForm.value)
    notify('مقدار با موفقیت افزوده شد.', 'success')
    showValueDialog.value = false
    valForm.value = { value: '', displayOrder: 1 }
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در افزودن مقدار', 'error')
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div class="attributes-view">
    <!-- Header -->
    <AdminPageHeader
      title="ویژگی‌های کالا (Attributes)"
      description="مدیریت متمرکز ویژگی‌ها و مقادیر مجاز برای جدول مشخصات فنی و تنوع‌های محصول"
      :breadcrumbs="breadcrumbs"
      :count="attributes.length"
      count-label="ویژگی"
    >
      <template #actions>
        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-plus"
          class="font-weight-bold"
          @click="openCreateDialog"
        >
          تعریف ویژگی جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Empty State -->
    <div v-if="!isLoading && attributes.length === 0" class="fm-card pa-8">
      <EmptyState
        title="هنوز ویژگی‌ای تعریف نشده است"
        description="ویژگی‌هایی مانند «رنگ»، «سایز»، «وزن» یا «کشور سازنده» را تعریف کنید تا در مشخصات فنی و تنوع محصولات انتخاب شوند."
        action-text="تعریف اولین ویژگی"
        @action="openCreateDialog"
      />
    </div>

    <!-- Attributes Cards Grid -->
    <v-row v-else>
      <v-col v-for="attr in attributes" :key="attr.id" cols="12" md="6" lg="4">
        <div class="fm-card h-100 pa-5 d-flex flex-column justify-space-between">
          <div>
            <div class="d-flex align-center justify-space-between mb-2">
              <div class="d-flex align-center gap-2">
                <v-icon icon="mdi-shape-outline" color="primary" size="20"></v-icon>
                <h3 class="text-subtitle-1 font-weight-bold text-slate-800">{{ attr.displayName || attr.name }}</h3>
              </div>
              <div class="d-flex align-center gap-1">
                <v-btn
                  icon="mdi-pencil-outline"
                  size="x-small"
                  variant="text"
                  color="slate-600"
                  title="ویرایش ویژگی"
                  @click="openEditDialog(attr)"
                ></v-btn>
                <v-btn
                  size="small"
                  variant="tonal"
                  color="primary"
                  prepend-icon="mdi-plus"
                  class="font-weight-medium"
                  @click="openAddValue(attr)"
                >
                  افزودن مقدار
                </v-btn>
              </div>
            </div>

            <div class="d-flex flex-wrap align-center gap-2 mb-4">
              <v-chip size="x-small" variant="outlined" color="slate-600">
                گروه: {{ attr.group || 'مشخصات کلی' }}
              </v-chip>
              <v-chip size="x-small" variant="tonal" :color="getUsageMeta(attr.usageType).color">
                {{ getUsageMeta(attr.usageType).title }}
              </v-chip>
            </div>
          </div>

          <div class="pt-3 border-t border-slate-100">
            <span class="text-xs text-slate-400 d-block mb-2 font-weight-medium">مقادیر مجاز:</span>
            <div class="d-flex flex-wrap gap-1">
              <v-chip
                v-for="val in attr.values"
                :key="val.id"
                size="small"
                variant="tonal"
                color="slate-700"
                class="font-weight-medium"
                closable
                @click:close="handleDeleteValue(attr.id, val.id)"
              >
                {{ val.value }}
              </v-chip>
              <span v-if="!attr.values || attr.values.length === 0" class="text-caption text-slate-400">
                هنوز مقداری ثبت نشده است.
              </span>
            </div>
          </div>
        </div>
      </v-col>
    </v-row>

    <!-- Create/Edit Attr Dialog -->
    <v-dialog v-model="showDialog" max-width="520">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span>{{ editingAttributeId ? 'ویرایش ویژگی' : 'تعریف ویژگی جدید' }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleSaveAttr">
            <v-text-field
              v-model="attrForm.displayName"
              label="عنوان نمایشی ویژگی *"
              placeholder="مثال: رنگ، وزن بسته‌بندی، کشور سازنده"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
            ></v-text-field>

            <v-text-field
              v-model="attrForm.name"
              label="نام کلید / سیستمی *"
              placeholder="مثال: color یا رنگ"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-text-field
              v-model="attrForm.group"
              label="گروه مشخصه"
              placeholder="مثال: مشخصات کلی، مشخصات فیزیکی"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-select
              v-model="attrForm.usageType"
              :items="usageTypeOptions"
              item-title="title"
              item-value="value"
              label="کاربرد در محصولات"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-select>

            <v-text-field
              v-model.number="attrForm.displayOrder"
              type="number"
              label="ترتیب نمایش"
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                {{ editingAttributeId ? 'ذخیره تغییرات' : 'ثبت ویژگی' }}
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>

    <!-- Add Value Dialog -->
    <v-dialog v-model="showValueDialog" max-width="440">
      <v-card class="fm-card border-0 pa-6">
        <v-card-title class="pa-0 mb-4 font-weight-bold text-h6 d-flex align-center justify-space-between">
          <span class="text-truncate">افزودن مقدار به {{ selectedAttribute?.name }}</span>
          <v-btn icon="mdi-close" variant="text" size="small" @click="showValueDialog = false"></v-btn>
        </v-card-title>

        <v-card-text class="pa-0">
          <v-form @submit.prevent="handleAddValue">
            <v-text-field
              v-model="valForm.value"
              label="مقدار مشخصه *"
              placeholder="مثال: قرمز، ۱ کیلوگرم، XL"
              variant="outlined"
              density="comfortable"
              class="mb-3"
              required
            ></v-text-field>

            <div class="d-flex align-center justify-end gap-2 mt-4">
              <v-btn variant="text" @click="showValueDialog = false">انصراف</v-btn>
              <v-btn color="primary" type="submit" :loading="isSaving" class="font-weight-bold">
                افزودن مقدار
              </v-btn>
            </div>
          </v-form>
        </v-card-text>
      </v-card>
    </v-dialog>
  </div>
</template>

<style scoped>
.attributes-view {
  display: flex;
  flex-direction: column;
}
</style>
