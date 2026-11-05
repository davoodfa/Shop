<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

interface ShippingMethod {
  id: string
  name: string
  cost: number
  estimatedDays: number
  freeThreshold?: number
  isActive: boolean
}

interface ShippingZone {
  id: string
  name: string
  country?: string
  province?: string
  city?: string
  postalCodePattern?: string
  isActive: boolean
}

const methods = ref<ShippingMethod[]>([])
const zones = ref<ShippingZone[]>([])
const activeTab = ref('methods')
const isLoading = ref(false)

const showMethodDialog = ref(false)
const methodForm = ref({
  name: '',
  description: '',
  cost: 45000,
  estimatedDays: 2,
  freeThreshold: 2000000,
  isActive: true
})

const loadData = async () => {
  isLoading.value = true
  try {
    const [mRes, zRes] = await Promise.all([
      api.get<ShippingMethod[]>('/api/v1/admin/shipping-methods'),
      api.get<ShippingZone[]>('/api/v1/admin/shipping-zones')
    ])
    methods.value = mRes || []
    zones.value = zRes || []
  } catch {
    methods.value = []
    zones.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleSaveMethod = async () => {
  if (!methodForm.value.name) return
  try {
    await api.post('/api/v1/admin/shipping-methods', methodForm.value)
    notify('روش ارسال با موفقیت ایجاد شد.', 'success')
    showMethodDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت روش ارسال', 'error')
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">روش‌ها و مناطق ارسال (Logistics)</h1>
        <p class="text-caption text-grey">پیکربندی ناوگان حمل‌ونقل، زون‌های پستی و آستانه ارسال رایگان</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="showMethodDialog = true">
        افزودن روش ارسال
      </v-btn>
    </div>

    <v-tabs v-model="activeTab" color="primary" class="mb-4">
      <v-tab value="methods">روش‌های ارسال کالا</v-tab>
      <v-tab value="zones">مناطق و زون‌های جغرافیایی</v-tab>
    </v-tabs>

    <!-- Methods Table -->
    <v-card v-if="activeTab === 'methods'" elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">عنوان روش ارسال</th>
            <th class="text-right">هزینه پایه</th>
            <th class="text-right">مدت تحویل تقریبی</th>
            <th class="text-right">سقف ارسال رایگان</th>
            <th class="text-right">وضعیت</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="5" class="text-center py-6">در حال بارگذاری...</td>
          </tr>
          <tr v-else-if="methods.length === 0">
            <td colspan="5" class="text-center py-6 text-grey">روش ارسالی تعریف نشده است.</td>
          </tr>
          <tr v-for="m in methods" :key="m.id">
            <td class="font-weight-bold">{{ m.name }}</td>
            <td class="font-weight-bold">{{ formatPrice(m.cost) }} تومان</td>
            <td>{{ m.estimatedDays }} روز کاری</td>
            <td>{{ m.freeThreshold ? `${formatPrice(m.freeThreshold)} ت` : 'ندارد' }}</td>
            <td>
              <v-chip size="x-small" :color="m.isActive ? 'success' : 'grey'">
                {{ m.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Zones Table -->
    <v-card v-else elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">نام منطقه</th>
            <th class="text-right">استان</th>
            <th class="text-right">شهر</th>
            <th class="text-right">الگوی کد پستی</th>
            <th class="text-right">وضعیت</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="zones.length === 0">
            <td colspan="5" class="text-center py-6 text-grey">زونی ثبت نشده است.</td>
          </tr>
          <tr v-for="z in zones" :key="z.id">
            <td class="font-weight-bold">{{ z.name }}</td>
            <td>{{ z.province || 'سراسری' }}</td>
            <td>{{ z.city || 'همه شهرها' }}</td>
            <td class="font-mono text-caption">{{ z.postalCodePattern || '*' }}</td>
            <td>
              <v-chip size="x-small" :color="z.isActive ? 'success' : 'grey'">
                {{ z.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create Dialog -->
    <v-dialog v-model="showMethodDialog" max-width="500">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تعریف روش ارسال جدید</v-card-title>
        <v-card-text>
          <v-text-field v-model="methodForm.name" label="عنوان روش ارسال *" variant="outlined" density="compact" class="mb-3" required></v-text-field>
          <v-text-field v-model.number="methodForm.cost" label="هزینه ثابت (تومان) *" type="number" variant="outlined" density="compact" class="mb-3" required></v-text-field>
          <v-text-field v-model.number="methodForm.estimatedDays" label="تخمین زمان ارسال (روز) *" type="number" variant="outlined" density="compact" class="mb-3" required></v-text-field>
          <v-text-field v-model.number="methodForm.freeThreshold" label="ارسال رایگان برای خریدهای بالای (تومان)" type="number" variant="outlined" density="compact" class="mb-3"></v-text-field>
          <v-switch v-model="methodForm.isActive" label="روش ارسال فعال باشد" color="primary"></v-switch>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showMethodDialog = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleSaveMethod">ذخیره</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
