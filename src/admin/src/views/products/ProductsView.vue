<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import AdminPageHeader from '@/components/common/AdminPageHeader.vue'

const storeSettingsStore = useStoreSettingsStore()
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'
import ProductToolbar from '@/components/products/ProductToolbar.vue'
import ProductTable, { type ProductItem } from '@/components/products/ProductTable.vue'
import ProductEditorModal from '@/components/products/ProductEditorModal.vue'

interface Brand {
  id: string
  name: string
}

interface Category {
  id: string
  name: string
}

// Data state
const products = ref<ProductItem[]>([])
const brands = ref<Brand[]>([])
const categories = ref<Category[]>([])
const totalItems = ref(0)
const isLoading = ref(false)

// Query filters & Pagination
const page = ref(1)
const pageSize = ref(10)
const search = ref('')
const categoryId = ref<string | null>(null)
const brandId = ref<string | null>(null)
const status = ref<number | null>(null)
const inStock = ref<boolean | null>(null)
const sortBy = ref('newest')

// Modals state
const showEditorModal = ref(false)
const selectedProductId = ref<string | null>(null)

const showDeleteConfirm = ref(false)
const productToDelete = ref<ProductItem | null>(null)
const isDeleting = ref(false)

// Breadcrumbs
const breadcrumbs = [
  { title: 'داشبورد', to: '/dashboard' },
  { title: 'مدیریت محصولات', disabled: true }
]

// Fetch products from backend API
const loadProducts = async () => {
  isLoading.value = true
  try {
    const params: Record<string, any> = {
      pageNumber: page.value,
      pageSize: pageSize.value
    }

    if (search.value.trim()) params.search = search.value.trim()
    if (categoryId.value) params.categoryId = categoryId.value
    if (brandId.value) params.brandId = brandId.value
    if (status.value !== null) params.status = status.value
    if (inStock.value !== null) params.inStock = inStock.value
    if (sortBy.value) params.sortBy = sortBy.value

    const res = await api.get<PagedList<ProductItem>>('/api/v1/admin/products', params)
    products.value = res.items || []
    totalItems.value = res.totalCount || 0
  } catch (err: any) {
    products.value = []
    totalItems.value = 0
    notify(err.message || 'خطا در بارگذاری فهرست محصولات', 'error')
  } finally {
    isLoading.value = false
  }
}

// Fetch lookups (brands & categories)
const loadLookups = async () => {
  try {
    const [b, c] = await Promise.all([
      api.get<Brand[]>('/api/v1/admin/brands'),
      api.get<Category[]>('/api/v1/admin/categories')
    ])
    brands.value = b || []
    categories.value = c || []
  } catch {
    // Lookups failure handled gracefully
  }
}

onMounted(async () => {
  await Promise.all([loadLookups(), loadProducts()])
})

// Search & Filter Actions
const handleFilterApply = () => {
  page.value = 1
  loadProducts()
}

const handleFilterReset = () => {
  search.value = ''
  categoryId.value = null
  brandId.value = null
  status.value = null
  inStock.value = null
  sortBy.value = 'newest'
  page.value = 1
  loadProducts()
}

const handlePageChange = (newPage: number) => {
  page.value = newPage
  loadProducts()
}

const handlePageSizeChange = (newSize: number) => {
  pageSize.value = newSize
  page.value = 1
  loadProducts()
}

// Create & Edit Actions
const handleCreateProduct = () => {
  selectedProductId.value = null
  showEditorModal.value = true
}

const handleEditProduct = (item: ProductItem) => {
  selectedProductId.value = item.id
  showEditorModal.value = true
}

const handleEditorSaved = () => {
  loadProducts()
}

// Toggle Publish / Unpublish
const handleTogglePublish = async (item: ProductItem) => {
  const isCurrentlyPublished = item.status === 'Published' || item.status === 1
  const endpoint = isCurrentlyPublished
    ? `/api/v1/admin/products/${item.id}/unpublish`
    : `/api/v1/admin/products/${item.id}/publish`

  try {
    await api.post(endpoint)
    notify(
      isCurrentlyPublished
        ? `محصول «${item.name}» به حالت پیش‌نویس تغییر یافت.`
        : `محصول «${item.name}» با موفقیت منتشر گردید.`,
      'success'
    )
    await loadProducts()
  } catch (err: any) {
    notify(err.message || 'خطا در تغییر وضعیت انتشار محصول', 'error')
  }
}

// Delete Confirmation & Execution
const confirmDelete = (item: ProductItem) => {
  productToDelete.value = item
  showDeleteConfirm.value = true
}

const handleDelete = async () => {
  if (!productToDelete.value) return
  isDeleting.value = true
  try {
    await api.delete(`/api/v1/admin/products/${productToDelete.value.id}`)
    notify(`محصول «${productToDelete.value.name}» با موفقیت حذف گردید.`, 'success')
    showDeleteConfirm.value = false
    productToDelete.value = null
    await loadProducts()
  } catch (err: any) {
    notify(err.message || 'خطا در حذف محصول', 'error')
  } finally {
    isDeleting.value = false
  }
}
</script>

<template>
  <div class="product-management-page">
    <!-- Page Header -->
    <AdminPageHeader
      title="مدیریت محصولات"
      :description="`مشاهده، تعریف، جستجو و ویرایش کالاهای ${storeSettingsStore.storeName}`"
      :breadcrumbs="breadcrumbs"
      :badge-text="totalItems"
    >
      <template #actions>
        <v-btn
          variant="outlined"
          color="secondary"
          prepend-icon="mdi-refresh"
          :loading="isLoading"
          class="font-weight-medium me-2"
          @click="loadProducts"
        >
          تازه‌سازی
        </v-btn>

        <v-btn
          color="primary"
          variant="flat"
          prepend-icon="mdi-plus"
          class="font-weight-bold"
          @click="handleCreateProduct"
        >
          افزودن محصول جدید
        </v-btn>
      </template>
    </AdminPageHeader>

    <!-- Toolbar / Search & Filters -->
    <ProductToolbar
      v-model:search="search"
      v-model:category-id="categoryId"
      v-model:brand-id="brandId"
      v-model:status="status"
      v-model:in-stock="inStock"
      v-model:sort-by="sortBy"
      :categories="categories"
      :brands="brands"
      :loading="isLoading"
      @apply="handleFilterApply"
      @reset="handleFilterReset"
    />

    <!-- Product Data Table -->
    <ProductTable
      :products="products"
      :loading="isLoading"
      :total-items="totalItems"
      :page="page"
      :page-size="pageSize"
      @update:page="handlePageChange"
      @update:page-size="handlePageSizeChange"
      @edit="handleEditProduct"
      @delete="confirmDelete"
      @toggle-publish="handleTogglePublish"
      @create="handleCreateProduct"
    />

    <!-- Complete 5-Tab Product Editor Modal -->
    <ProductEditorModal
      v-model="showEditorModal"
      :product-id="selectedProductId"
      :brands="brands"
      :categories="categories"
      @saved="handleEditorSaved"
    />

    <!-- Destructive Delete Confirmation Dialog -->
    <ConfirmDialog
      v-model="showDeleteConfirm"
      title="آیا از حذف این کالا اطمینان دارید؟"
      :message="productToDelete ? `کالای «${productToDelete.name}» از فروشگاه حذف خواهد شد.` : ''"
      sub-message="این عملیات به صورت Soft Delete انجام می‌شود و سوابق سفارشات قبلی دست‌نخورده باقی می‌ماند."
      confirm-text="بله، حذف شود"
      cancel-text="انصراف"
      :danger="true"
      :loading="isDeleting"
      @confirm="handleDelete"
    />
  </div>
</template>

<style scoped>
.product-management-page {
  animation: fadeIn 0.2s ease-in-out;
}

@keyframes fadeIn {
  from {
    opacity: 0;
    transform: translateY(4px);
  }
  to {
    opacity: 1;
    transform: translateY(0);
  }
}
</style>
