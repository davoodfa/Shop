<script setup lang="ts">
import { ref, computed, watch } from 'vue'
import { api, notify, resolveAssetUrl } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import PriceDisplay from '@/components/common/PriceDisplay.vue'
import StatusBadge from '@/components/common/StatusBadge.vue'

const storeSettingsStore = useStoreSettingsStore()

interface BrandLookup {
  id: string
  name: string
}

interface CategoryLookup {
  id: string
  name: string
}

interface VariantAttributeItem {
  attributeId: string
  attributeName: string
  attributeValueId: string
  value: string
}

interface VariantItem {
  id: string
  sku: string
  price: number
  compareAtPrice?: number | null
  costPrice?: number | null
  weightKg: number
  isActive: boolean
  isAvailable?: boolean
  attributes?: VariantAttributeItem[]
}

interface ImageItem {
  id: string
  url: string
  altText?: string | null
  isMain: boolean
  displayOrder: number
}

interface AttributeValueLookup {
  id: string
  value: string
  displayOrder: number
}

interface AttributeLookup {
  id: string
  name: string
  displayName: string
  group: string
  usageType: number
  displayOrder: number
  values: AttributeValueLookup[]
}

interface SpecificationItem {
  id?: string
  attributeId?: string | null
  attributeValueId?: string | null
  group: string
  name: string
  value: string
  displayOrder: number
}

interface StockWarehouseItem {
  warehouseName: string
  quantityOnHand: number
  quantityReserved: number
  quantityAvailable: number
  reorderPoint: number
}

interface StockSummary {
  totalOnHand: number
  totalReserved: number
  totalAvailable: number
  warehouses: StockWarehouseItem[]
}

const props = defineProps<{
  modelValue: boolean
  productId: string | null
  brands: BrandLookup[]
  categories: CategoryLookup[]
}>()

const emit = defineEmits<{
  (e: 'update:modelValue', val: boolean): void
  (e: 'saved'): void
}>()

const activeTab = ref(0)
const isLoading = ref(false)
const isSaving = ref(false)
const isUploadingImage = ref(false)

// Form state
const form = ref({
  id: '',
  name: '',
  slug: '',
  shortDescription: '',
  fullDescription: '',
  sku: '',
  basePrice: 0,
  compareAtPrice: 0 as number | null,
  costPrice: 0 as number | null,
  weightKg: 0.5,
  brandId: null as string | null,
  categoryIds: [] as string[],
  primaryCategoryId: null as string | null,
  isFeatured: false,
  status: 0,
  metaTitle: '',
  metaDescription: '',
  metaKeywords: ''
})

// Related data
const variants = ref<VariantItem[]>([])
const images = ref<ImageItem[]>([])
const specifications = ref<SpecificationItem[]>([])
const stockSummary = ref<StockSummary | null>(null)
const allAttributes = ref<AttributeLookup[]>([])

const specAttributes = computed(() =>
  allAttributes.value.filter((a) => a.usageType === 0 || a.usageType === 1)
)
const variantAttributes = computed(() =>
  allAttributes.value.filter((a) => a.usageType === 0 || a.usageType === 2)
)

// Image upload state
const selectedImageFile = ref<File | null>(null)
const imageAltText = ref('')
const imageIsMain = ref(false)
const imagePreviewUrl = ref<string | null>(null)

// New variant state
const showNewVariantRow = ref(false)
const isSavingVariant = ref(false)
const newVariant = ref({
  sku: '',
  price: 0,
  compareAtPrice: null as number | null,
  costPrice: null as number | null,
  weightKg: 0.5,
  selectedAttrValues: {} as Record<string, string>
})

// New specification state
const showNewSpecRow = ref(false)
const newSpec = ref({
  attributeId: '',
  attributeValueId: '',
  displayOrder: 1
})

const selectedSpecAttribute = computed(() =>
  specAttributes.value.find((a) => a.id === newSpec.value.attributeId) || null
)
const specAttributeValues = computed(() => selectedSpecAttribute.value?.values || [])

watch(
  () => newSpec.value.attributeId,
  () => {
    newSpec.value.attributeValueId = ''
  }
)

const loadAttributes = async () => {
  try {
    const data = await api.get<AttributeLookup[]>('/api/v1/admin/attributes')
    allAttributes.value = data || []
  } catch {
    allAttributes.value = []
  }
}

// Auto-generate slug from Persian or English name
const generateSlug = () => {
  if (!form.value.name) return
  const latinTranslit = form.value.name
    .trim()
    .toLowerCase()
    .replace(/[\s\u200c]+/g, '-')
    .replace(/[^a-z0-9\-]/g, '')
    .replace(/-+/g, '-')
    .replace(/^-|-$/g, '')

  form.value.slug = latinTranslit || `item-${Date.now().toString().slice(-6)}`
}

const onNameBlur = () => {
  if (!form.value.slug) {
    generateSlug()
  }
}

// Validation
const errors = ref<Record<string, string>>({})

const validateBasicInfo = (): boolean => {
  errors.value = {}
  if (!form.value.name.trim()) {
    errors.value.name = 'نام کالا الزامی است.'
  }
  if (!form.value.slug.trim()) {
    errors.value.slug = 'نامک (Slug) انگلیسی الزامی است.'
  } else if (!/^[a-z0-9]+(?:-[a-z0-9]+)*$/.test(form.value.slug)) {
    errors.value.slug = 'نامک فقط می‌تواند شامل حروف کوچک انگلیسی، اعداد و خط تیره (-) باشد.'
  }
  if (form.value.basePrice < 0) {
    errors.value.basePrice = 'قیمت پایه نمی‌تواند منفی باشد.'
  }
  if (!form.value.id && !form.value.sku.trim()) {
    errors.value.sku = 'کد یکتای کالا (SKU) الزامی است.'
  }
  return Object.keys(errors.value).length === 0
}

// Load Product Detail
const loadProductDetails = async (id: string) => {
  isLoading.value = true
  try {
    const res = await api.get<any>(`/api/v1/admin/products/${id}`)
    if (res) {
      form.value = {
        id: res.id,
        name: res.name || '',
        slug: res.slug || '',
        shortDescription: res.shortDescription || '',
        fullDescription: res.fullDescription || '',
        sku: res.variants?.[0]?.sku || '',
        basePrice: res.basePrice || 0,
        compareAtPrice: res.compareAtPrice || null,
        costPrice: res.variants?.[0]?.costPrice || null,
        weightKg: res.variants?.[0]?.weightKg || 0.5,
        brandId: res.brandId || null,
        categoryIds: res.categories ? res.categories.map((c: any) => c.categoryId) : [],
        primaryCategoryId: res.categories?.find((c: any) => c.isPrimary)?.categoryId || res.categories?.[0]?.categoryId || null,
        isFeatured: res.isFeatured || false,
        status: res.status ?? 0,
        metaTitle: res.metaTitle || '',
        metaDescription: res.metaDescription || '',
        metaKeywords: res.metaKeywords || ''
      }

      variants.value = res.variants || []
      images.value = res.images || []
      specifications.value = res.specifications || []

      // If variants exist, fetch stock summary for the primary variant
      if (res.variants?.[0]?.id) {
        loadStockSummary(res.variants[0].id)
      }
    }
  } catch (err: any) {
    notify('خطا در بارگذاری جزئیات محصول: ' + (err.message || ''), 'error')
  } finally {
    isLoading.value = false
  }
}

// Load stock summary
const loadStockSummary = async (variantId: string) => {
  try {
    const res = await api.get<StockSummary>(`/api/v1/admin/inventory/stock/${variantId}`)
    stockSummary.value = res
  } catch {
    stockSummary.value = null
  }
}

// Reset form for creation
const resetForm = () => {
  form.value = {
    id: '',
    name: '',
    slug: '',
    shortDescription: '',
    fullDescription: '',
    sku: `SKU-${Date.now().toString().slice(-6)}`,
    basePrice: 50000,
    compareAtPrice: null,
    costPrice: null,
    weightKg: 0.5,
    brandId: props.brands[0]?.id || null,
    categoryIds: props.categories[0] ? [props.categories[0].id] : [],
    primaryCategoryId: props.categories[0]?.id || null,
    isFeatured: false,
    status: 0,
    metaTitle: '',
    metaDescription: '',
    metaKeywords: ''
  }
  variants.value = []
  images.value = []
  specifications.value = []
  stockSummary.value = null
  selectedImageFile.value = null
  imagePreviewUrl.value = null
  errors.value = {}
  activeTab.value = 0
}

watch(
  () => props.modelValue,
  (open) => {
    if (open) {
      loadAttributes()
    }
  },
  { immediate: true }
)

watch(
  () => props.productId,
  (newId) => {
    if (newId) {
      loadProductDetails(newId)
    } else {
      resetForm()
    }
  },
  { immediate: true }
)

// Handle Save
const handleSave = async () => {
  if (!validateBasicInfo()) {
    activeTab.value = 0
    notify('لطفاً فیلدهای الزامی را به درستی تکمیل کنید.', 'warning')
    return
  }

  isSaving.value = true
  try {
    if (!form.value.id) {
      // Create new product
      const created = await api.post<any>('/api/v1/admin/products', {
        name: form.value.name.trim(),
        slug: form.value.slug.trim().toLowerCase(),
        basePrice: form.value.basePrice,
        shortDescription: form.value.shortDescription?.trim() || null,
        fullDescription: form.value.fullDescription?.trim() || null,
        brandId: form.value.brandId || null,
        isFeatured: form.value.isFeatured,
        metaTitle: form.value.metaTitle?.trim() || null,
        metaDescription: form.value.metaDescription?.trim() || null,
        categoryIds: form.value.categoryIds,
        primaryCategoryId: form.value.primaryCategoryId || form.value.categoryIds[0] || null
      })

      form.value.id = created.id

      // Create default primary variant with the given SKU
      if (form.value.sku) {
        await api.post(`/api/v1/admin/products/${created.id}/variants`, {
          sku: form.value.sku.trim().toUpperCase(),
          price: form.value.basePrice,
          compareAtPrice: form.value.compareAtPrice || null,
          costPrice: form.value.costPrice || null,
          weightKg: form.value.weightKg || 0
        })
      }

      // If an image was selected before creating, upload it now
      if (selectedImageFile.value) {
        await uploadImageFile(created.id)
      }

      // If specifications were added before creating, sync them now
      if (specifications.value.length > 0) {
        await syncSpecifications(created.id)
      }

      notify('محصول جدید با موفقیت ایجاد گردید.', 'success')
    } else {
      // Update existing product
      await api.put(`/api/v1/admin/products/${form.value.id}`, {
        name: form.value.name.trim(),
        slug: form.value.slug.trim().toLowerCase(),
        basePrice: form.value.basePrice,
        shortDescription: form.value.shortDescription?.trim() || null,
        fullDescription: form.value.fullDescription?.trim() || null,
        brandId: form.value.brandId || null,
        isFeatured: form.value.isFeatured,
        metaTitle: form.value.metaTitle?.trim() || null,
        metaDescription: form.value.metaDescription?.trim() || null,
        metaKeywords: form.value.metaKeywords?.trim() || null,
        categoryIds: form.value.categoryIds,
        primaryCategoryId: form.value.primaryCategoryId || form.value.categoryIds[0] || null
      })

      // Only sync primary variant from basic-info fields when the product has a single default variant.
      // Multi-variant products manage each variant's SKU and price independently in the Variants tab.
      if (variants.value.length === 1 && variants.value[0]?.id) {
        await api.put(`/api/v1/admin/products/${form.value.id}/variants/${variants.value[0].id}`, {
          sku: form.value.sku.trim().toUpperCase() || variants.value[0].sku,
          price: form.value.basePrice,
          compareAtPrice: form.value.compareAtPrice || null,
          costPrice: form.value.costPrice || null,
          weightKg: form.value.weightKg || 0,
          isActive: variants.value[0].isActive
        })
      }

      notify('اطلاعات کالا با موفقیت به‌روزرسانی شد.', 'success')
    }

    emit('saved')
    emit('update:modelValue', false)
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره اطلاعات کالا', 'error')
  } finally {
    isSaving.value = false
  }
}

// Image handling
const onFileSelected = (event: Event) => {
  const target = event.target as HTMLInputElement
  if (target.files && target.files[0]) {
    const file = target.files[0]
    selectedImageFile.value = file
    imagePreviewUrl.value = URL.createObjectURL(file)
    if (!imageAltText.value) {
      imageAltText.value = form.value.name || file.name
    }
  }
}

const uploadImageFile = async (prodId: string) => {
  if (!selectedImageFile.value) return
  isUploadingImage.value = true
  try {
    const formData = new FormData()
    formData.append('file', selectedImageFile.value)
    if (imageAltText.value) formData.append('altText', imageAltText.value)
    formData.append('isMain', String(imageIsMain.value || images.value.length === 0))
    formData.append('displayOrder', String(images.value.length))

    const newImage = await api.post<ImageItem>(`/api/v1/admin/products/${prodId}/images`, formData, true)
    if (newImage) {
      images.value.push(newImage)
      selectedImageFile.value = null
      imagePreviewUrl.value = null
      imageAltText.value = ''
      notify('تصویر با موفقیت بارگذاری شد.', 'success')
    }
  } catch (err: any) {
    notify('خطا در بارگذاری تصویر: ' + (err.message || ''), 'error')
  } finally {
    isUploadingImage.value = false
  }
}

const handleSetMainImage = async (imageId: string) => {
  if (!form.value.id) return
  try {
    await api.put(`/api/v1/admin/products/${form.value.id}/images/${imageId}/main`)
    images.value.forEach((img) => (img.isMain = img.id === imageId))
    notify('تصویر شاخص تغییر یافت.', 'success')
  } catch (err: any) {
    notify('خطا در تغییر تصویر شاخص: ' + (err.message || ''), 'error')
  }
}

const handleDeleteImage = async (imageId: string) => {
  if (!form.value.id) return
  try {
    await api.delete(`/api/v1/admin/products/${form.value.id}/images/${imageId}`)
    images.value = images.value.filter((img) => img.id !== imageId)
    notify('تصویر حذف شد.', 'success')
  } catch (err: any) {
    notify('خطا در حذف تصویر: ' + (err.message || ''), 'error')
  }
}

// Specifications Handling (Attribute-driven)
const handleAddSpecification = async () => {
  if (!newSpec.value.attributeId || !newSpec.value.attributeValueId) {
    notify('انتخاب ویژگی و مقدار مجاز الزامی است.', 'warning')
    return
  }

  const attr = specAttributes.value.find((a) => a.id === newSpec.value.attributeId)
  const attrVal = attr?.values.find((v) => v.id === newSpec.value.attributeValueId)
  if (!attr || !attrVal) {
    notify('ویژگی یا مقدار انتخاب‌شده معتبر نیست.', 'warning')
    return
  }

  const duplicate = specifications.value.some(
    (s) => s.attributeId === attr.id && s.attributeValueId === attrVal.id
  )
  if (duplicate) {
    notify('این ویژگی با همین مقدار قبلاً اضافه شده است.', 'warning')
    return
  }

  specifications.value.push({
    attributeId: attr.id,
    attributeValueId: attrVal.id,
    group: attr.group || 'مشخصات کلی',
    name: attr.displayName || attr.name,
    value: attrVal.value,
    displayOrder: specifications.value.length + 1
  })

  newSpec.value = {
    attributeId: '',
    attributeValueId: '',
    displayOrder: specifications.value.length + 1
  }
  showNewSpecRow.value = false

  // If existing product, sync to backend
  if (form.value.id) {
    await syncSpecifications(form.value.id)
  }
}

const handleRemoveSpecification = async (index: number) => {
  specifications.value.splice(index, 1)
  if (form.value.id) {
    await syncSpecifications(form.value.id)
  }
}

const syncSpecifications = async (productId = form.value.id) => {
  if (!productId) return
  try {
    const payload = specifications.value
      .filter((s) => s.attributeId && s.attributeValueId)
      .map((s, idx) => ({
        attributeId: s.attributeId,
        attributeValueId: s.attributeValueId,
        displayOrder: idx + 1
      }))
    await api.put(`/api/v1/admin/products/${productId}/specifications`, payload)
    notify('مشخصات فنی ذخیره شد.', 'success')
  } catch (err: any) {
    notify('خطا در ذخیره مشخصات: ' + (err.message || ''), 'error')
  }
}

// Variant Handling
const openNewVariant = () => {
  newVariant.value = {
    sku: `${form.value.sku || 'SKU'}-${variants.value.length + 1}`,
    price: form.value.basePrice || 0,
    compareAtPrice: form.value.compareAtPrice || null,
    costPrice: form.value.costPrice || null,
    weightKg: form.value.weightKg || 0.5,
    selectedAttrValues: {}
  }
  showNewVariantRow.value = !showNewVariantRow.value
}

const handleAddVariant = async () => {
  if (!form.value.id) {
    notify('ابتدا محصول را ذخیره کنید تا بتوانید تنوع جدید اضافه کنید.', 'warning')
    return
  }
  if (!newVariant.value.sku.trim()) {
    notify('کد SKU الزامی است.', 'warning')
    return
  }

  const attributeValueIds = Object.values(newVariant.value.selectedAttrValues).filter(Boolean)
  isSavingVariant.value = true
  try {
    const created = await api.post<VariantItem>(`/api/v1/admin/products/${form.value.id}/variants`, {
      sku: newVariant.value.sku.trim().toUpperCase(),
      price: Number(newVariant.value.price) || 0,
      compareAtPrice: newVariant.value.compareAtPrice || null,
      costPrice: newVariant.value.costPrice || null,
      weightKg: Number(newVariant.value.weightKg) || 0,
      attributeValueIds
    })
    if (created) {
      variants.value.push(created)
      showNewVariantRow.value = false
      notify('تنوع جدید با موفقیت اضافه شد.', 'success')
    }
  } catch (err: any) {
    notify('خطا در ثبت تنوع: ' + (err.message || ''), 'error')
  } finally {
    isSavingVariant.value = false
  }
}

const handleDeleteVariant = async (variantId: string) => {
  if (!form.value.id) return
  try {
    await api.delete(`/api/v1/admin/products/${form.value.id}/variants/${variantId}`)
    variants.value = variants.value.filter((v) => v.id !== variantId)
    notify('تنوع حذف شد.', 'success')
  } catch (err: any) {
    notify('خطا در حذف تنوع: ' + (err.message || ''), 'error')
  }
}

// Formatters
const formatPrice = (val: number) => new Intl.NumberFormat('fa-IR').format(val)
</script>

<template>
  <v-dialog
    :model-value="modelValue"
    max-width="960"
    scrollable
    persistent
    @update:model-value="emit('update:modelValue', $event)"
  >
    <v-card class="fm-card border-0">
      <!-- Modal Header -->
      <v-card-title class="pa-4 d-flex align-center justify-space-between border-b">
        <div class="d-flex align-center gap-3">
          <v-avatar color="primary" variant="tonal" size="38" rounded="lg">
            <v-icon :icon="form.id ? 'mdi-pencil-box-outline' : 'mdi-plus-box-outline'" size="22"></v-icon>
          </v-avatar>
          <div>
            <h2 class="text-h6 font-weight-bold ma-0">
              {{ form.id ? `ویرایش محصول: ${form.name}` : 'تعریف محصول جدید' }}
            </h2>
            <div class="text-caption text-slate-500">
              {{ storeSettingsStore.storeName }} — کاتالوگ مرکزی کالاها
            </div>
          </div>
        </div>

        <div class="d-flex align-center gap-2">
          <StatusBadge v-if="form.id" type="publication" :status="form.status" size="small" />
          <v-btn icon="mdi-close" variant="text" size="small" @click="emit('update:modelValue', false)"></v-btn>
        </div>
      </v-card-title>

      <!-- Tabs Navigation -->
      <v-tabs v-model="activeTab" color="primary" align-tabs="start" class="border-b px-4">
        <v-tab :value="0" prepend-icon="mdi-information-outline">اطلاعات اصلی</v-tab>
        <v-tab :value="1" prepend-icon="mdi-cash-multiple">قیمت و موجودی</v-tab>
        <v-tab :value="2" prepend-icon="mdi-image-multiple-outline">
          تصاویر
          <v-badge v-if="images.length > 0" :content="images.length" inline color="primary" class="ms-1"></v-badge>
        </v-tab>
        <v-tab :value="3" prepend-icon="mdi-format-list-bulleted-type">مشخصات و تنوع‌ها</v-tab>
        <v-tab :value="4" prepend-icon="mdi-google">سئو و موتورهای جستجو</v-tab>
      </v-tabs>

      <!-- Modal Body / Content -->
      <v-card-text class="pa-6" style="max-height: 70vh;">
        <div v-if="isLoading" class="text-center py-12">
          <v-progress-circular indeterminate color="primary" size="48"></v-progress-circular>
          <p class="text-body-2 text-slate-500 mt-4">در حال فراخوانی مشخصات کالا...</p>
        </div>

        <v-window v-else v-model="activeTab">
          <!-- TAB 1: MAIN INFO -->
          <v-window-item :value="0">
            <v-row>
              <!-- Product Name -->
              <v-col cols="12" md="8">
                <v-text-field
                  v-model="form.name"
                  label="نام کالا *"
                  placeholder="مثال: کاهو پیچ رسمی تازه"
                  variant="outlined"
                  density="comfortable"
                  :error-messages="errors.name"
                  required
                  @blur="onNameBlur"
                ></v-text-field>
              </v-col>

              <!-- SKU -->
              <v-col cols="12" md="4">
                <v-text-field
                  v-model="form.sku"
                  label="کد یکتا کالا (SKU) *"
                  placeholder="مثال: SKU-VEG-001"
                  variant="outlined"
                  density="comfortable"
                  class="force-ltr"
                  :error-messages="errors.sku"
                  required
                ></v-text-field>
              </v-col>

              <!-- English Slug -->
              <v-col cols="12" md="6">
                <v-text-field
                  v-model="form.slug"
                  label="نامک انگلیسی (Slug) *"
                  placeholder="iceberg-lettuce"
                  variant="outlined"
                  density="comfortable"
                  class="force-ltr"
                  :error-messages="errors.slug"
                  hint="در آدرس اینترنتی صفحه محصول استفاده می‌شود"
                  persistent-hint
                  required
                >
                  <template #append-inner>
                    <v-btn icon="mdi-auto-fix" variant="text" size="small" title="تولید خودکار" @click="generateSlug"></v-btn>
                  </template>
                </v-text-field>
              </v-col>

              <!-- Brand -->
              <v-col cols="12" md="6">
                <v-select
                  v-model="form.brandId"
                  :items="brands"
                  item-title="name"
                  item-value="id"
                  label="برند سازنده"
                  variant="outlined"
                  density="comfortable"
                  clearable
                  placeholder="انتخاب برند"
                ></v-select>
              </v-col>

              <!-- Categories -->
              <v-col cols="12" md="8">
                <v-select
                  v-model="form.categoryIds"
                  :items="categories"
                  item-title="name"
                  item-value="id"
                  label="دسته‌بندی‌ها"
                  multiple
                  chips
                  closable-chips
                  variant="outlined"
                  density="comfortable"
                  placeholder="انتخاب دسته‌بندی‌های کالا"
                ></v-select>
              </v-col>

              <!-- Is Featured Switch -->
              <v-col cols="12" md="4" class="d-flex align-center">
                <v-switch
                  v-model="form.isFeatured"
                  color="primary"
                  label="کالای ویژه (نمایش در صفحه نخست)"
                  hide-details
                ></v-switch>
              </v-col>

              <!-- Short Description -->
              <v-col cols="12">
                <v-textarea
                  v-model="form.shortDescription"
                  label="توضیح کوتاه کالا"
                  placeholder="خلاصه ویژگی‌های کلیدی در یک یا دو جمله..."
                  rows="2"
                  variant="outlined"
                  density="comfortable"
                ></v-textarea>
              </v-col>

              <!-- Full Description -->
              <v-col cols="12">
                <v-textarea
                  v-model="form.fullDescription"
                  label="نقد، بررسی و توضیحات جامع"
                  placeholder="توضیحات تکمیلی، نحوه مصرف، مشخصات طعم و کیفیت..."
                  rows="4"
                  variant="outlined"
                  density="comfortable"
                ></v-textarea>
              </v-col>
            </v-row>
          </v-window-item>

          <!-- TAB 2: PRICE & INVENTORY -->
          <v-window-item :value="1">
            <v-row>
              <!-- Base Price -->
              <v-col cols="12" sm="6" md="4">
                <v-text-field
                  v-model.number="form.basePrice"
                  label="قیمت فروش (تومان) *"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  prefix="تومان"
                  :error-messages="errors.basePrice"
                  required
                ></v-text-field>
              </v-col>

              <!-- Compare At Price (Discount) -->
              <v-col cols="12" sm="6" md="4">
                <v-text-field
                  v-model.number="form.compareAtPrice"
                  label="قیمت قبل از تخفیف (اختیاری)"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  prefix="تومان"
                  hint="در صورت پر بودن، تخفیف دار نمایش داده می‌شود"
                  persistent-hint
                ></v-text-field>
              </v-col>

              <!-- Cost Price -->
              <v-col cols="12" sm="6" md="4">
                <v-text-field
                  v-model.number="form.costPrice"
                  label="قیمت تمام‌شده / خرید (تومان)"
                  type="number"
                  variant="outlined"
                  density="comfortable"
                  prefix="تومان"
                  hint="برای محاسبه سود فروشگاه (فقط مدیران)"
                  persistent-hint
                ></v-text-field>
              </v-col>

              <!-- Weight -->
              <v-col cols="12" sm="6" md="4">
                <v-text-field
                  v-model.number="form.weightKg"
                  label="وزن تقریبی بسته (کیلوگرم)"
                  type="number"
                  step="0.1"
                  variant="outlined"
                  density="comfortable"
                  hint="برای محاسبه هزینه حمل و نقل"
                  persistent-hint
                ></v-text-field>
              </v-col>

              <!-- Price Preview Card -->
              <v-col cols="12" sm="12" md="8">
                <div class="fm-card-subtle pa-4 d-flex align-center justify-space-between">
                  <div>
                    <span class="text-caption text-slate-500 d-block">پیش‌نمایش قیمت نهایی:</span>
                    <PriceDisplay :price="form.basePrice" :compare-at-price="form.compareAtPrice" size="large" />
                  </div>
                  <v-chip color="success" size="small" variant="tonal" class="font-weight-bold">
                    واحد پولی رسمی: تومان
                  </v-chip>
                </div>
              </v-col>

              <!-- Live Inventory Section -->
              <v-col cols="12" class="mt-4">
                <div class="fm-card pa-4">
                  <div class="d-flex align-center justify-space-between mb-3 border-b pb-2">
                    <div class="d-flex align-center gap-2">
                      <v-icon icon="mdi-warehouse" color="primary"></v-icon>
                      <h4 class="text-subtitle-1 font-weight-bold ma-0">وضعیت موجودی در انبارها</h4>
                    </div>

                    <StatusBadge
                      type="stock"
                      :is-available="Boolean(stockSummary && stockSummary.totalAvailable > 0)"
                      :quantity="stockSummary?.totalAvailable"
                    />
                  </div>

                  <div v-if="stockSummary" class="d-flex flex-column gap-3">
                    <div class="d-flex align-center justify-space-around text-center py-2 bg-slate-50 rounded-lg">
                      <div>
                        <div class="text-caption text-slate-500">موجودی کل فیزیکی:</div>
                        <div class="text-h6 font-weight-bold text-slate-800">
                          {{ formatPrice(stockSummary.totalOnHand) }} عدد
                        </div>
                      </div>
                      <v-divider vertical></v-divider>
                      <div>
                        <div class="text-caption text-slate-500">رزرو شده در سبدها:</div>
                        <div class="text-h6 font-weight-bold text-warning">
                          {{ formatPrice(stockSummary.totalReserved) }} عدد
                        </div>
                      </div>
                      <v-divider vertical></v-divider>
                      <div>
                        <div class="text-caption text-slate-500">قابل فروش فوری:</div>
                        <div class="text-h6 font-weight-bold text-success">
                          {{ formatPrice(stockSummary.totalAvailable) }} عدد
                        </div>
                      </div>
                    </div>

                    <!-- Warehouse List -->
                    <div v-if="stockSummary.warehouses && stockSummary.warehouses.length > 0" class="mt-2">
                      <span class="text-caption text-slate-500 mb-2 d-block">تفکیک بر اساس انبار:</span>
                      <v-table density="compact" class="border rounded-lg">
                        <thead>
                          <tr>
                            <th>نام انبار</th>
                            <th class="text-center">موجودی</th>
                            <th class="text-center">رزرو</th>
                            <th class="text-center">آستانه سفارش مجدد</th>
                          </tr>
                        </thead>
                        <tbody>
                          <tr v-for="(wh, idx) in stockSummary.warehouses" :key="idx">
                            <td>{{ wh.warehouseName }}</td>
                            <td class="text-center font-weight-bold">{{ formatPrice(wh.quantityOnHand) }}</td>
                            <td class="text-center">{{ formatPrice(wh.quantityReserved) }}</td>
                            <td class="text-center text-slate-500">{{ formatPrice(wh.reorderPoint) }}</td>
                          </tr>
                        </tbody>
                      </v-table>
                    </div>
                  </div>

                  <div v-else class="text-center py-4 text-slate-500 text-caption">
                    اطلاعات موجودی انبار برای این کالا ثبت نشده یا کالا هنوز ذخیره نگردیده است.
                  </div>
                </div>
              </v-col>
            </v-row>
          </v-window-item>

          <!-- TAB 3: PRODUCT IMAGES -->
          <v-window-item :value="2">
            <!-- Upload Box -->
            <div class="fm-card-subtle pa-5 mb-6">
              <h4 class="text-subtitle-1 font-weight-bold mb-3 d-flex align-center gap-2">
                <v-icon icon="mdi-cloud-upload-outline" color="primary"></v-icon>
                بارگذاری تصویر جدید در سرور
              </h4>

              <v-row align="center">
                <v-col cols="12" md="6">
                  <input
                    type="file"
                    accept="image/png, image/jpeg, image/webp, image/gif"
                    class="d-none"
                    id="productImageInput"
                    @change="onFileSelected"
                  />
                  <label for="productImageInput" class="upload-dropzone">
                    <v-icon icon="mdi-camera-plus-outline" size="28" color="primary" class="mb-1"></v-icon>
                    <span class="text-body-2 font-weight-bold">برای انتخاب فایل تصویر کلیک کنید</span>
                    <span class="text-caption text-slate-400">فرمت‌های مجاز: WebP, PNG, JPG (حداکثر ۵ مگابایت)</span>
                  </label>
                </v-col>

                <v-col cols="12" md="6" v-if="selectedImageFile">
                  <div class="selected-file-card pa-3 d-flex align-center gap-3">
                    <img v-if="imagePreviewUrl" :src="imagePreviewUrl" class="preview-thumb" alt="Preview" />
                    <div class="flex-grow-1">
                      <div class="text-body-2 font-weight-bold text-truncate">{{ selectedImageFile.name }}</div>
                      <v-text-field
                        v-model="imageAltText"
                        label="متن جایگزین تصویر (Alt)"
                        variant="outlined"
                        density="compact"
                        hide-details
                        class="mt-2"
                      ></v-text-field>
                      <v-checkbox
                        v-model="imageIsMain"
                        label="تنظیم به عنوان تصویر اصلی (شاخص)"
                        density="compact"
                        hide-details
                        color="primary"
                        class="mt-1"
                      ></v-checkbox>
                    </div>

                    <v-btn
                      v-if="form.id"
                      color="primary"
                      variant="flat"
                      size="small"
                      :loading="isUploadingImage"
                      @click="uploadImageFile(form.id)"
                    >
                      آپلود به سرور
                    </v-btn>
                  </div>
                </v-col>
              </v-row>
            </div>

            <!-- Existing Images Gallery -->
            <div>
              <h4 class="text-subtitle-1 font-weight-bold mb-3 d-flex align-center gap-2">
                <v-icon icon="mdi-view-grid-outline" color="primary"></v-icon>
                گالری تصاویر کالا ({{ images.length }} تصویر)
              </h4>

              <div v-if="images.length === 0" class="text-center py-8 text-slate-400 border rounded-lg">
                <v-icon icon="mdi-image-off-outline" size="36" class="mb-2"></v-icon>
                <p class="ma-0 text-caption">هنوز هیچ تصویری برای این کالا بارگذاری نشده است.</p>
              </div>

              <v-row v-else dense>
                <v-col v-for="img in images" :key="img.id" cols="6" sm="4" md="3">
                  <div class="image-gallery-card fm-card overflow-hidden">
                    <div class="gallery-img-wrapper position-relative">
                      <img :src="resolveAssetUrl(img.url)" :alt="img.altText || form.name" class="gallery-img" />
                      <span v-if="img.isMain" class="main-badge">شاخص</span>
                    </div>

                    <div class="pa-2 d-flex align-center justify-space-between bg-white">
                      <v-btn
                        v-if="!img.isMain && form.id"
                        size="x-small"
                        variant="tonal"
                        color="primary"
                        @click="handleSetMainImage(img.id)"
                      >
                        اصلی شود
                      </v-btn>
                      <span v-else class="text-caption text-success font-weight-bold">تصویر اصلی</span>

                      <v-btn
                        icon="mdi-trash-can-outline"
                        size="x-small"
                        variant="text"
                        color="error"
                        title="حذف تصویر"
                        @click="handleDeleteImage(img.id)"
                      ></v-btn>
                    </div>
                  </div>
                </v-col>
              </v-row>
            </div>
          </v-window-item>

          <!-- TAB 4: SPECIFICATIONS & VARIANTS -->
          <v-window-item :value="3">
            <!-- Specifications -->
            <div class="mb-6">
              <div class="d-flex align-center justify-space-between mb-3 border-b pb-2">
                <h4 class="text-subtitle-1 font-weight-bold ma-0 d-flex align-center gap-2">
                  <v-icon icon="mdi-tune" color="primary"></v-icon>
                  مشخصات فنی و جدول ویژگی‌ها
                </h4>
                <v-btn
                  size="small"
                  variant="tonal"
                  color="primary"
                  prepend-icon="mdi-plus"
                  @click="showNewSpecRow = !showNewSpecRow"
                >
                  افزودن مشخصه
                </v-btn>
              </div>

              <!-- Add Spec Input Row (Select from defined attributes only) -->
              <v-expand-transition>
                <div v-show="showNewSpecRow" class="fm-card-subtle pa-4 mb-4">
                  <div v-if="specAttributes.length === 0" class="text-caption text-warning">
                    هنوز ویژگی مناسب مشخصات فنی تعریف نشده است. ابتدا از منوی «ویژگی‌های کالا» ویژگی و مقادیر آن را تعریف کنید.
                  </div>
                  <v-row v-else dense align="center">
                    <v-col cols="12" sm="3">
                      <v-text-field
                        :model-value="selectedSpecAttribute?.group || '—'"
                        label="گروه مشخصه"
                        variant="outlined"
                        density="compact"
                        readonly
                        hide-details
                      ></v-text-field>
                    </v-col>
                    <v-col cols="12" sm="4">
                      <v-select
                        v-model="newSpec.attributeId"
                        :items="specAttributes"
                        item-title="displayName"
                        item-value="id"
                        label="انتخاب ویژگی *"
                        variant="outlined"
                        density="compact"
                        no-data-text="ویژگی‌ای یافت نشد"
                        hide-details
                      ></v-select>
                    </v-col>
                    <v-col cols="12" sm="4">
                      <v-select
                        v-model="newSpec.attributeValueId"
                        :items="specAttributeValues"
                        item-title="value"
                        item-value="id"
                        label="انتخاب مقدار *"
                        variant="outlined"
                        density="compact"
                        :disabled="!newSpec.attributeId"
                        no-data-text="ابتدا در منوی ویژگی‌ها مقدار تعریف کنید"
                        hide-details
                      ></v-select>
                    </v-col>
                    <v-col cols="12" sm="1" class="text-end">
                      <v-btn icon="mdi-check" color="primary" size="small" @click="handleAddSpecification"></v-btn>
                    </v-col>
                  </v-row>
                </div>
              </v-expand-transition>

              <!-- Specifications List Table -->
              <v-table v-if="specifications.length > 0" density="comfortable" class="border rounded-lg">
                <thead>
                  <tr>
                    <th style="width: 160px;">گروه</th>
                    <th style="width: 220px;">عنوان مشخصه</th>
                    <th>مقدار مشخصه</th>
                    <th style="width: 60px;" class="text-center">عملیات</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="(spec, idx) in specifications" :key="idx">
                    <td class="text-slate-500 font-weight-medium">{{ spec.group || 'مشخصات کلی' }}</td>
                    <td class="font-weight-bold">{{ spec.name }}</td>
                    <td>{{ spec.value }}</td>
                    <td class="text-center">
                      <v-btn
                        icon="mdi-close"
                        size="x-small"
                        variant="text"
                        color="error"
                        @click="handleRemoveSpecification(idx)"
                      ></v-btn>
                    </td>
                  </tr>
                </tbody>
              </v-table>
              <div v-else class="text-center py-6 text-slate-400 border rounded-lg text-caption">
                مشخصه فنی برای این کالا تعریف نشده است.
              </div>
            </div>

            <!-- Existing Variants List -->
            <div>
              <div class="d-flex align-center justify-space-between mb-3 border-b pb-2">
                <h4 class="text-subtitle-1 font-weight-bold ma-0 d-flex align-center gap-2">
                  <v-icon icon="mdi-layers-outline" color="primary"></v-icon>
                  تنوع‌های کالا (Variants)
                </h4>
                <v-btn
                  v-if="form.id"
                  size="small"
                  variant="tonal"
                  color="primary"
                  prepend-icon="mdi-plus"
                  @click="openNewVariant"
                >
                  افزودن تنوع
                </v-btn>
              </div>

              <!-- Add Variant Row -->
              <v-expand-transition>
                <div v-show="showNewVariantRow" class="fm-card-subtle pa-4 mb-4">
                  <v-row dense align="center">
                    <v-col cols="12" sm="4">
                      <v-text-field
                        v-model="newVariant.sku"
                        label="کد SKU *"
                        variant="outlined"
                        density="compact"
                        hide-details
                      ></v-text-field>
                    </v-col>
                    <v-col cols="12" sm="4">
                      <v-text-field
                        v-model.number="newVariant.price"
                        type="number"
                        label="قیمت فروش (تومان) *"
                        variant="outlined"
                        density="compact"
                        hide-details
                      ></v-text-field>
                    </v-col>
                    <v-col cols="12" sm="4">
                      <v-text-field
                        v-model.number="newVariant.weightKg"
                        type="number"
                        step="0.01"
                        label="وزن (کیلوگرم)"
                        variant="outlined"
                        density="compact"
                        hide-details
                      ></v-text-field>
                    </v-col>

                    <v-col
                      v-for="vAttr in variantAttributes"
                      :key="vAttr.id"
                      cols="12"
                      sm="4"
                    >
                      <v-select
                        v-model="newVariant.selectedAttrValues[vAttr.id]"
                        :items="vAttr.values"
                        item-title="value"
                        item-value="id"
                        :label="vAttr.displayName || vAttr.name"
                        variant="outlined"
                        density="compact"
                        clearable
                        hide-details
                      ></v-select>
                    </v-col>

                    <v-col cols="12" class="text-end mt-2">
                      <v-btn
                        color="primary"
                        size="small"
                        :loading="isSavingVariant"
                        prepend-icon="mdi-check"
                        @click="handleAddVariant"
                      >
                        ثبت تنوع
                      </v-btn>
                    </v-col>
                  </v-row>
                </div>
              </v-expand-transition>

              <v-table v-if="variants.length > 0" density="comfortable" class="border rounded-lg">
                <thead>
                  <tr>
                    <th>کد SKU</th>
                    <th>ویژگی‌های تنوع</th>
                    <th>قیمت فروش</th>
                    <th>قیمت خرید</th>
                    <th>وزن (کیلوگرم)</th>
                    <th class="text-center">وضعیت</th>
                    <th style="width: 60px;" class="text-center">عملیات</th>
                  </tr>
                </thead>
                <tbody>
                  <tr v-for="v in variants" :key="v.id">
                    <td class="sku-badge">{{ v.sku }}</td>
                    <td>
                      <div v-if="v.attributes && v.attributes.length > 0" class="d-flex flex-wrap gap-1">
                        <v-chip
                          v-for="a in v.attributes"
                          :key="a.attributeValueId"
                          size="x-small"
                          variant="tonal"
                          color="primary"
                        >
                          {{ a.attributeName }}: {{ a.value }}
                        </v-chip>
                      </div>
                      <span v-else class="text-caption text-slate-400">پیش‌فرض</span>
                    </td>
                    <td class="font-weight-bold">{{ formatPrice(v.price) }} ت</td>
                    <td class="text-slate-500">{{ v.costPrice ? formatPrice(v.costPrice) + ' ت' : '—' }}</td>
                    <td>{{ v.weightKg }} kg</td>
                    <td class="text-center">
                      <v-chip :color="v.isActive ? 'success' : 'grey'" size="x-small">
                        {{ v.isActive ? 'فعال' : 'غیرفعال' }}
                      </v-chip>
                    </td>
                    <td class="text-center">
                      <v-btn
                        v-if="variants.length > 1"
                        icon="mdi-delete-outline"
                        size="x-small"
                        variant="text"
                        color="error"
                        title="حذف تنوع"
                        @click="handleDeleteVariant(v.id)"
                      ></v-btn>
                    </td>
                  </tr>
                </tbody>
              </v-table>
              <div v-else class="text-center py-6 text-slate-400 border rounded-lg text-caption">
                تنوعی برای این کالا ایجاد نشده است. تنوع پیش‌فرض پس از ذخیره اولیه ساخته خواهد شد.
              </div>
            </div>
          </v-window-item>

          <!-- TAB 5: SEO -->
          <v-window-item :value="4">
            <v-row>
              <v-col cols="12">
                <v-text-field
                  v-model="form.metaTitle"
                  label="عنوان سئو (Meta Title)"
                  :placeholder="`مثال: خرید آنلاین کاهو پیچ رسمی تازه | ${storeSettingsStore.storeName}`"
                  variant="outlined"
                  density="comfortable"
                  hint="طول مطلوب بین ۵۰ تا ۶۰ کاراکتر"
                  persistent-hint
                ></v-text-field>
              </v-col>

              <v-col cols="12">
                <v-textarea
                  v-model="form.metaDescription"
                  label="توضیحات متا سئو (Meta Description)"
                  placeholder="خرید اینترنتی کاهو پیچ رسمی تازه با تحویل فوری زیر ۲ ساعت و تضمین کیفیت..."
                  rows="3"
                  variant="outlined"
                  density="comfortable"
                  hint="طول مطلوب بین ۱۲۰ تا ۱۶۰ کاراکتر"
                  persistent-hint
                ></v-textarea>
              </v-col>

              <v-col cols="12">
                <v-text-field
                  v-model="form.metaKeywords"
                  label="کلمات کلیدی متا (جدا شده با کاما)"
                  placeholder="کاهو، سبزیجات تازه، خرید اینترنتی میوه"
                  variant="outlined"
                  density="comfortable"
                ></v-text-field>
              </v-col>

              <!-- Google SERP Live Search Preview -->
              <v-col cols="12" class="mt-2">
                <div class="fm-card pa-4">
                  <span class="text-caption text-slate-500 mb-2 d-block">پیش‌نمایش در نتایج جستجوی گوگل (SERP):</span>
                  <div class="google-serp-preview pa-3 rounded-lg">
                    <div class="serp-url text-caption dir-ltr">
                      https://freshmart.ir/products/{{ form.slug || 'product-slug' }}
                    </div>
                    <div class="serp-title text-subtitle-1 font-weight-bold text-primary mt-1">
                      {{ form.metaTitle || form.name || 'عنوان صفحه محصول' }}
                    </div>
                    <div class="serp-desc text-caption text-slate-600 mt-1">
                      {{ form.metaDescription || form.shortDescription || 'توضیحات متای این کالا که در موتورهای جستجو به نمایش درمی‌آید...' }}
                    </div>
                  </div>
                </div>
              </v-col>
            </v-row>
          </v-window-item>
        </v-window>
      </v-card-text>

      <!-- Modal Actions -->
      <v-card-actions class="pa-4 border-t d-flex align-center justify-space-between">
        <v-btn variant="text" color="secondary" :disabled="isSaving" @click="emit('update:modelValue', false)">
          انصراف
        </v-btn>

        <div class="d-flex align-center gap-2">
          <v-btn
            color="primary"
            variant="flat"
            class="font-weight-bold px-6"
            :loading="isSaving"
            prepend-icon="mdi-check"
            @click="handleSave"
          >
            {{ form.id ? 'به‌روزرسانی کالا' : 'ایجاد و ذخیره کالا' }}
          </v-btn>
        </div>
      </v-card-actions>
    </v-card>
  </v-dialog>
</template>

<style scoped>
.border-b {
  border-bottom: 1px solid var(--fm-border-color);
}

.border-t {
  border-top: 1px solid var(--fm-border-color);
}

.upload-dropzone {
  border: 2px dashed var(--fm-color-primary-light);
  border-radius: var(--fm-radius-lg);
  padding: 24px;
  text-align: center;
  background-color: white;
  cursor: pointer;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  transition: all 0.2s ease;
}

.upload-dropzone:hover {
  background-color: var(--fm-color-primary-50);
  border-color: var(--fm-color-primary);
}

.selected-file-card {
  border: 1px solid var(--fm-border-color);
  border-radius: var(--fm-radius-lg);
  background-color: white;
}

.preview-thumb {
  width: 72px;
  height: 72px;
  object-fit: cover;
  border-radius: var(--fm-radius-md);
  border: 1px solid var(--fm-border-color);
}

.image-gallery-card {
  border: 1px solid var(--fm-border-color);
  border-radius: var(--fm-radius-lg);
}

.gallery-img-wrapper {
  height: 140px;
  background-color: #f8fafc;
  display: flex;
  align-items: center;
  justify-content: center;
}

.gallery-img {
  max-width: 100%;
  max-height: 100%;
  object-fit: cover;
}

.main-badge {
  position: absolute;
  top: 8px;
  right: 8px;
  background-color: var(--fm-color-primary);
  color: white;
  font-size: 0.65rem;
  font-weight: 700;
  padding: 2px 8px;
  border-radius: var(--fm-radius-full);
}

.google-serp-preview {
  background-color: #ffffff;
  border: 1px solid #dfe1e5;
  font-family: Arial, sans-serif;
}

.serp-url {
  color: #202124;
  font-size: 0.75rem;
}

.serp-title {
  color: #1a0dab;
  cursor: pointer;
}

.serp-title:hover {
  text-decoration: underline;
}

.serp-desc {
  color: #4d5156;
  line-height: 1.5;
}
</style>
