<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface ProductItem {
  id: string
  name: string
  slug: string
  sku: string
  price: number
  compareAtPrice?: number
  isAvailable: boolean
  status: string
  primaryCategoryName?: string
  brandName?: string
  mainImageUrl?: string
  createdAtUtc: string
}

interface Brand {
  id: string
  name: string
}

interface Category {
  id: string
  name: string
}

const products = ref<ProductItem[]>([])
const brands = ref<Brand[]>([])
const categories = ref<Category[]>([])
const totalItems = ref(0)
const page = ref(1)
const pageSize = ref(10)
const search = ref('')
const isLoading = ref(false)

// Modals
const showDialog = ref(false)
const showDeleteConfirm = ref(false)
const selectedProduct = ref<ProductItem | null>(null)
const isSaving = ref(false)

const form = ref({
  id: '',
  name: '',
  slug: '',
  shortDescription: '',
  fullDescription: '',
  sku: '',
  price: 0,
  compareAtPrice: 0,
  weightKg: 0.5,
  brandId: '',
  categoryIds: [] as string[]
})

const loadData = async () => {
  isLoading.value = true
  try {
    const res = await api.get<PagedList<ProductItem>>('/api/v1/admin/products', {
      pageNumber: page.value,
      pageSize: pageSize.value,
      search: search.value || undefined
    })
    products.value = res.items || []
    totalItems.value = res.totalCount || 0
  } catch {
    products.value = []
  } finally {
    isLoading.value = false
  }
}

const loadLookups = async () => {
  try {
    const [b, c] = await Promise.all([
      api.get<Brand[]>('/api/v1/admin/brands'),
      api.get<Category[]>('/api/v1/admin/categories')
    ])
    brands.value = b || []
    categories.value = c || []
  } catch {
    // Ignore lookup failures
  }
}

onMounted(async () => {
  await loadLookups()
  await loadData()
})

const openCreateDialog = () => {
  form.value = {
    id: '',
    name: '',
    slug: '',
    shortDescription: '',
    fullDescription: '',
    sku: `SKU-${Date.now().toString().slice(-6)}`,
    price: 100000,
    compareAtPrice: 0,
    weightKg: 0.5,
    brandId: brands.value[0]?.id || '',
    categoryIds: categories.value[0] ? [categories.value[0].id] : []
  }
  showDialog.value = true
}

const openEditDialog = (item: ProductItem) => {
  form.value = {
    id: item.id,
    name: item.name,
    slug: item.slug,
    shortDescription: '',
    fullDescription: '',
    sku: item.sku,
    price: item.price,
    compareAtPrice: item.compareAtPrice || 0,
    weightKg: 0.5,
    brandId: '',
    categoryIds: []
  }
  showDialog.value = true
}

const handleSave = async () => {
  if (!form.value.name || !form.value.sku || form.value.price <= 0) {
    notify('لطفاً فیلدهای الزامی نام کالا، SKU و قیمت را تکمیل کنید.', 'warning')
    return
  }

  isSaving.value = true
  try {
    if (!form.value.id) {
      // Create product
      await api.post('/api/v1/admin/products', {
        name: form.value.name,
        slug: form.value.slug || form.value.name.toLowerCase().replace(/\s+/g, '-'),
        shortDescription: form.value.shortDescription,
        fullDescription: form.value.fullDescription,
        sku: form.value.sku,
        price: form.value.price,
        compareAtPrice: form.value.compareAtPrice || null,
        weightKg: form.value.weightKg,
        brandId: form.value.brandId || null,
        categoryIds: form.value.categoryIds
      })
      notify('محصول جدید با موفقیت ایجاد گردید.', 'success')
    } else {
      // Update product
      await api.put(`/api/v1/admin/products/${form.value.id}`, {
        name: form.value.name,
        slug: form.value.slug,
        shortDescription: form.value.shortDescription,
        fullDescription: form.value.fullDescription,
        brandId: form.value.brandId || null,
        categoryIds: form.value.categoryIds
      })
      notify('اطلاعات محصول به‌روزرسانی شد.', 'success')
    }
    showDialog.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ثبت اطلاعات محصول', 'error')
  } finally {
    isSaving.value = false
  }
}

const togglePublish = async (item: ProductItem) => {
  try {
    const endpoint = item.status === 'Published'
      ? `/api/v1/admin/products/${item.id}/unpublish`
      : `/api/v1/admin/products/${item.id}/publish`
    await api.post(endpoint)
    notify(item.status === 'Published' ? 'محصول از حالت انتشار خارج شد.' : 'محصول منتشر گردید.', 'success')
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت محصول', 'error')
  }
}

const confirmDelete = (item: ProductItem) => {
  selectedProduct.value = item
  showDeleteConfirm.value = true
}

const handleDelete = async () => {
  if (!selectedProduct.value) return
  try {
    await api.delete(`/api/v1/admin/products/${selectedProduct.value.id}`)
    notify('محصول با موفقیت حذف گردید.', 'success')
    showDeleteConfirm.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف محصول', 'error')
  }
}

const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <div class="space-y-6">
    <!-- Header -->
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت محصولات</h1>
        <p class="text-caption text-grey">مشاهده، تعریف و ویرایش کالاهای فروشگاه</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-plus" rounded="lg" @click="openCreateDialog">
        افزودن محصول جدید
      </v-btn>
    </div>

    <!-- Filter & Search Toolbar -->
    <v-card elevation="2" rounded="xl" class="pa-4 mb-4">
      <v-row align="center">
        <v-col cols="12" md="6">
          <v-text-field
            v-model="search"
            prepend-inner-icon="mdi-magnify"
            label="جستجوی نام کالا یا SKU..."
            variant="outlined"
            density="compact"
            hide-details
            clearable
            @keyup.enter="loadData"
            @click:clear="loadData"
          ></v-text-field>
        </v-col>
        <v-col cols="12" md="3">
          <v-btn color="primary" variant="tonal" prepend-icon="mdi-filter" block @click="loadData">
            اعمال فیلتر
          </v-btn>
        </v-col>
      </v-row>
    </v-card>

    <!-- Products Data Table -->
    <v-card elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">تصویر</th>
            <th class="text-right">نام کالا</th>
            <th class="text-right">SKU</th>
            <th class="text-right">دسته‌بندی</th>
            <th class="text-right">قیمت پایه</th>
            <th class="text-right">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="isLoading">
            <td colspan="7" class="text-center py-6">در حال بارگذاری اطلاعات...</td>
          </tr>
          <tr v-else-if="products.length === 0">
            <td colspan="7" class="text-center py-6 text-grey">کالایی یافت نشد.</td>
          </tr>
          <tr v-for="item in products" :key="item.id">
            <td>
              <v-avatar rounded="lg" size="44" color="grey-lighten-3">
                <v-img v-if="item.mainImageUrl" :src="item.mainImageUrl" cover></v-img>
                <v-icon v-else icon="mdi-image-outline" color="grey"></v-icon>
              </v-avatar>
            </td>
            <td class="font-weight-bold">{{ item.name }}</td>
            <td class="font-mono text-caption">{{ item.sku }}</td>
            <td class="text-caption">{{ item.primaryCategoryName || 'عمومی' }}</td>
            <td class="font-weight-bold">{{ formatPrice(item.price) }} ت</td>
            <td>
              <v-chip
                size="x-small"
                :color="item.status === 'Published' ? 'success' : 'grey'"
                class="font-weight-bold"
              >
                {{ item.status === 'Published' ? 'منتشر شده' : 'پیش‌نویس' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn
                icon="mdi-pencil-outline"
                size="small"
                variant="text"
                color="primary"
                @click="openEditDialog(item)"
                title="ویرایش"
              ></v-btn>
              <v-btn
                :icon="item.status === 'Published' ? 'mdi-eye-off-outline' : 'mdi-eye-outline'"
                size="small"
                variant="text"
                :color="item.status === 'Published' ? 'warning' : 'success'"
                @click="togglePublish(item)"
                :title="item.status === 'Published' ? 'عدم انتشار' : 'انتشار'"
              ></v-btn>
              <v-btn
                icon="mdi-delete-outline"
                size="small"
                variant="text"
                color="error"
                @click="confirmDelete(item)"
                title="حذف"
              ></v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create / Edit Dialog -->
    <v-dialog v-model="showDialog" max-width="700">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">
          {{ form.id ? 'ویرایش کالا' : 'تعریف کالای جدید' }}
        </v-card-title>
        <v-card-text>
          <v-form @submit.prevent="handleSave">
            <v-row>
              <v-col cols="12" sm="8">
                <v-text-field
                  v-model="form.name"
                  label="نام کالا *"
                  variant="outlined"
                  density="compact"
                  required
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="4">
                <v-text-field
                  v-model="form.sku"
                  label="کد یکتا SKU *"
                  variant="outlined"
                  density="compact"
                  required
                  :disabled="!!form.id"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="form.price"
                  label="قیمت پایه (تومان) *"
                  type="number"
                  variant="outlined"
                  density="compact"
                  required
                  :disabled="!!form.id"
                ></v-text-field>
              </v-col>
              <v-col cols="12" sm="6">
                <v-text-field
                  v-model.number="form.compareAtPrice"
                  label="قیمت قبل از تخفیف (اختیاری)"
                  type="number"
                  variant="outlined"
                  density="compact"
                  :disabled="!!form.id"
                ></v-text-field>
              </v-col>
              <v-col cols="12">
                <v-textarea
                  v-model="form.shortDescription"
                  label="توضیح مختصر کالا"
                  rows="2"
                  variant="outlined"
                  density="compact"
                ></v-textarea>
              </v-col>
              <v-col cols="12">
                <v-textarea
                  v-model="form.fullDescription"
                  label="توضیحات تکمیلی و نقد و بررسی"
                  rows="4"
                  variant="outlined"
                  density="compact"
                ></v-textarea>
              </v-col>
            </v-row>
          </v-form>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showDialog = false">انصراف</v-btn>
          <v-btn color="primary" :loading="isSaving" @click="handleSave">ذخیره اطلاعات</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Delete Confirmation Dialog -->
    <v-dialog v-model="showDeleteConfirm" max-width="450">
      <v-card rounded="xl" class="pa-4 text-center">
        <v-avatar color="error" size="56" class="mx-auto mb-3">
          <v-icon color="white" size="32" icon="mdi-alert-outline"></v-icon>
        </v-avatar>
        <v-card-title class="font-weight-bold justify-center">آیا از حذف این کالا اطمینان دارید؟</v-card-title>
        <v-card-text class="text-caption text-grey">
          این کالا به صورت Soft Delete آرشیو می‌گردد تا سوابق سفارشات قبلی حفظ شود.
        </v-card-text>
        <v-card-actions class="justify-center gap-3">
          <v-btn variant="text" @click="showDeleteConfirm = false">انصراف</v-btn>
          <v-btn color="error" variant="flat" @click="handleDelete">بله، حذف شود</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
