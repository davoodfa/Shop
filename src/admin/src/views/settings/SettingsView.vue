<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify } from '@/services/api'

const form = ref({
  storeName: '',
  contactEmail: '',
  contactPhone: '',
  address: '',
  currency: 'IRR',
  defaultWarehouse: 'انبار مرکزی تهران',
  taxPercentage: 9.0,
  freeShippingThreshold: 2000000
})
const isSaving = ref(false)

onMounted(async () => {
  try {
    const data = await api.get<any>('/api/v1/admin/settings')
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
    await api.put('/api/v1/admin/settings', form.value)
    notify('تنظیمات فروشگاه با موفقیت ذخیره گردید.', 'success')
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره تنظیمات', 'error')
  } finally {
    isSaving.value = false
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">تنظیمات عمومی فروشگاه</h1>
        <p class="text-caption text-grey">اطلاعات کسب‌وکار، واحد پولی، مالیات و پیکربندی‌های اصلی سیستم</p>
      </div>
    </div>

    <v-card elevation="2" rounded="xl" class="pa-6 max-w-3xl">
      <v-form @submit.prevent="handleSave">
        <v-row>
          <v-col cols="12" sm="6">
            <v-text-field v-model="form.storeName" label="نام رسمی فروشگاه *" variant="outlined" density="compact" required></v-text-field>
          </v-col>
          <v-col cols="12" sm="6">
            <v-text-field v-model="form.currency" label="واحد پول پایه *" variant="outlined" density="compact" disabled></v-text-field>
          </v-col>
          <v-col cols="12" sm="6">
            <v-text-field v-model="form.contactPhone" label="تلفن پشتیبانی *" variant="outlined" density="compact" required></v-text-field>
          </v-col>
          <v-col cols="12" sm="6">
            <v-text-field v-model="form.contactEmail" label="پست الکترونیک رسمی *" type="email" variant="outlined" density="compact" required></v-text-field>
          </v-col>
          <v-col cols="12">
            <v-textarea v-model="form.address" label="آدرس فیزیکی دفتر مرکزی *" rows="2" variant="outlined" density="compact" required></v-textarea>
          </v-col>
          <v-col cols="12" sm="6">
            <v-text-field v-model.number="form.taxPercentage" label="نرخ مالیات بر ارزش افزوده (درصد) *" type="number" variant="outlined" density="compact" required></v-text-field>
          </v-col>
          <v-col cols="12" sm="6">
            <v-text-field v-model.number="form.freeShippingThreshold" label="حداقل سبد برای ارسال رایگان (تومان) *" type="number" variant="outlined" density="compact" required></v-text-field>
          </v-col>
        </v-row>

        <div class="d-flex justify-end mt-4">
          <v-btn color="primary" :loading="isSaving" prepend-icon="mdi-content-save" type="submit">
            ذخیره تنظیمات
          </v-btn>
        </div>
      </v-form>
    </v-card>
  </div>
</template>
