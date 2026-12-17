<script setup lang="ts">
import { ref, onMounted, watch } from 'vue'
import { api, notify } from '@/services/api'
import { useStoreSettingsStore } from '@/stores/storeSettings'
import ConfirmDialog from '@/components/common/ConfirmDialog.vue'

const storeSettingsStore = useStoreSettingsStore()

interface AdminMenuItem {
  id: string
  parentId?: string | null
  title: string
  url: string
  icon?: string
  target: string
  displayOrder: number
  isActive: boolean
}

interface AdminMenu {
  id: string
  code: string
  title: string
  language: string
  isActive: boolean
  items: AdminMenuItem[]
}

const menus = ref<AdminMenu[]>([])
const selectedMenuId = ref<string>('')
const isLoading = ref(false)
const selectedLang = ref('fa')

// Menu Dialog (Create Menu)
const isCreateMenuDialogOpen = ref(false)
const menuForm = ref({
  code: '',
  title: '',
  language: 'fa',
  isActive: true
})

// Item Dialog (Create/Edit Item)
const isItemDialogOpen = ref(false)
const isSavingItem = ref(false)
const itemForm = ref<{
  id?: string
  menuId: string
  parentId: string | null
  title: string
  url: string
  icon: string
  target: string
  displayOrder: number
}>({
  menuId: '',
  parentId: null,
  title: '',
  url: '',
  icon: '',
  target: '_self',
  displayOrder: 1
})

// Quick link helpers
const categories = ref<any[]>([])
const cmsPages = ref<any[]>([])

// Delete Dialog
const isConfirmDeleteOpen = ref(false)
const deleteTarget = ref<{ type: 'menu' | 'item'; id: string; name: string } | null>(null)
const isDeleting = ref(false)

const loadMenus = async () => {
  isLoading.value = true
  try {
    const res = await api.get<AdminMenu[]>('/api/v1/admin/cms/menus', { lang: selectedLang.value })
    if (res && res.length > 0) {
      menus.value = res
      if (!selectedMenuId.value || !menus.value.some(m => m.id === selectedMenuId.value)) {
        selectedMenuId.value = res[0].id
      }
    } else {
      menus.value = []
      selectedMenuId.value = ''
    }
  } catch {
    menus.value = []
  } finally {
    isLoading.value = false
  }
}

const loadLinkHelpers = async () => {
  try {
    const [cats, pages] = await Promise.all([
      api.get<any[]>('/api/v1/storefront/catalog/categories').catch(() => []),
      api.get<any[]>('/api/v1/admin/cms/pages', { lang: 'fa' }).catch(() => [])
    ])
    categories.value = cats || []
    cmsPages.value = pages || []
  } catch { }
}

onMounted(() => {
  loadMenus()
  loadLinkHelpers()
})

watch(selectedLang, () => {
  loadMenus()
})

const activeMenu = ref<AdminMenu | null>(null)
watch([menus, selectedMenuId], () => {
  activeMenu.value = menus.value.find(m => m.id === selectedMenuId.value) || null
})

// Build hierarchical items
const getRootItems = () => {
  if (!activeMenu.value) return []
  return (activeMenu.value.items || [])
    .filter(i => !i.parentId)
    .sort((a, b) => a.displayOrder - b.displayOrder)
}

const getChildItems = (parentId: string) => {
  if (!activeMenu.value) return []
  return (activeMenu.value.items || [])
    .filter(i => i.parentId === parentId)
    .sort((a, b) => a.displayOrder - b.displayOrder)
}

const openCreateItem = (parentId: string | null = null) => {
  if (!activeMenu.value) return
  const currentCount = activeMenu.value.items.length
  itemForm.value = {
    menuId: activeMenu.value.id,
    parentId,
    title: '',
    url: '',
    icon: '',
    target: '_self',
    displayOrder: currentCount + 1
  }
  isItemDialogOpen.value = true
}

const openEditItem = (item: AdminMenuItem) => {
  if (!activeMenu.value) return
  itemForm.value = {
    id: item.id,
    menuId: activeMenu.value.id,
    parentId: item.parentId || null,
    title: item.title,
    url: item.url,
    icon: item.icon || '',
    target: item.target || '_self',
    displayOrder: item.displayOrder
  }
  isItemDialogOpen.value = true
}

const applyQuickLink = (url: string, title?: string) => {
  itemForm.value.url = url
  if (title && !itemForm.value.title) {
    itemForm.value.title = title
  }
}

const saveMenuItem = async () => {
  if (!itemForm.value.title.trim() || !itemForm.value.url.trim()) {
    notify('لطفاً عنوان و پیوند آیتم منو را تکمیل فرمایید.', 'error')
    return
  }

  isSavingItem.value = true
  try {
    if (itemForm.value.id) {
      await api.put(`/api/v1/admin/cms/menus/${itemForm.value.menuId}/items/${itemForm.value.id}`, itemForm.value)
      notify('آیتم منو با موفقیت ویرایش شد.', 'success')
    } else {
      await api.post(`/api/v1/admin/cms/menus/${itemForm.value.menuId}/items`, itemForm.value)
      notify('آیتم جدید به منو افزوده گردید.', 'success')
    }
    isItemDialogOpen.value = false
    await loadMenus()
  } catch (err: any) {
    notify(err?.response?.data?.detail || 'خطا در ثبت آیتم منو.', 'error')
  } finally {
    isSavingItem.value = false
  }
}

const moveItem = async (item: AdminMenuItem, direction: 'up' | 'down') => {
  if (!activeMenu.value) return
  const siblings = (activeMenu.value.items || [])
    .filter(i => (i.parentId || null) === (item.parentId || null))
    .sort((a, b) => a.displayOrder - b.displayOrder)

  const idx = siblings.findIndex(s => s.id === item.id)
  const targetIdx = direction === 'up' ? idx - 1 : idx + 1
  if (targetIdx < 0 || targetIdx >= siblings.length) return

  const otherItem = siblings[targetIdx]
  const oldOrder = item.displayOrder
  const newOrder = otherItem.displayOrder

  try {
    await Promise.all([
      api.put(`/api/v1/admin/cms/menus/${activeMenu.value.id}/items/${item.id}`, {
        ...item,
        displayOrder: newOrder
      }),
      api.put(`/api/v1/admin/cms/menus/${activeMenu.value.id}/items/${otherItem.id}`, {
        ...otherItem,
        displayOrder: oldOrder
      })
    ])
    notify('ترتیب آیتم منو به‌روزرسانی شد.', 'success')
    await loadMenus()
  } catch {
    notify('خطا در تغییر اولویت آیتم منو.', 'error')
  }
}

const promptDeleteItem = (item: AdminMenuItem) => {
  deleteTarget.value = {
    type: 'item',
    id: item.id,
    name: item.title
  }
  isConfirmDeleteOpen.value = true
}

const confirmDeleteAction = async () => {
  if (!deleteTarget.value || !activeMenu.value) return
  isDeleting.value = true
  try {
    if (deleteTarget.value.type === 'item') {
      await api.delete(`/api/v1/admin/cms/menus/${activeMenu.value.id}/items/${deleteTarget.value.id}`)
      notify('آیتم منو با موفقیت حذف شد.', 'success')
    }
    isConfirmDeleteOpen.value = false
    await loadMenus()
  } catch {
    notify('خطا در حذف مورد انتخاب‌شده.', 'error')
  } finally {
    isDeleting.value = false
  }
}

const openCreateMenu = () => {
  menuForm.value = {
    code: '',
    title: '',
    language: selectedLang.value,
    isActive: true
  }
  isCreateMenuDialogOpen.value = true
}

const saveNewMenu = async () => {
  if (!menuForm.value.code.trim() || !menuForm.value.title.trim()) {
    notify('لطفاً عنوان و کد یکتای منو را وارد کنید.', 'error')
    return
  }
  try {
    const res = await api.post<AdminMenu>('/api/v1/admin/cms/menus', menuForm.value)
    notify('منوی جدید با موفقیت ایجاد شد.', 'success')
    isCreateMenuDialogOpen.value = false
    await loadMenus()
    if (res?.id) selectedMenuId.value = res.id
  } catch {
    notify('خطا در ایجاد منو.', 'error')
  }
}
</script>

<template>
  <div class="menus-manager" dir="rtl">
    <!-- Header Controls -->
    <v-card class="mb-6 rounded-2xl elevation-0 border pa-4">
      <div class="d-flex flex-wrap align-center justify-between gap-4">
        <div>
          <div class="d-flex align-center gap-2">
            <v-icon color="primary" size="28">mdi-menu</v-icon>
            <h2 class="text-h6 font-weight-bold text-slate-800">مدیریت منوهای ناوبری (Navigation Menus)</h2>
          </div>
          <p class="text-caption text-slate-500 mt-1">
            ویرایشگر درختی پیوندهای سربرگ (هدر اصلی)، پاورقی (فوتر)، دسته‌بندی‌ها و لینک‌های خارجی بدون نیاز به تغییر کد.
          </p>
        </div>

        <div class="d-flex gap-2">
          <v-btn
            color="primary"
            variant="tonal"
            prepend-icon="mdi-plus"
            class="rounded-xl px-4"
            @click="openCreateMenu"
          >
            ایجاد منوی جدید
          </v-btn>
          <v-btn
            color="primary"
            variant="flat"
            prepend-icon="mdi-link-plus"
            class="rounded-xl px-5"
            :disabled="!activeMenu"
            @click="openCreateItem(null)"
          >
            افزودن آیتم ریشه به منو
          </v-btn>
        </div>
      </div>

      <v-divider class="my-4"></v-divider>

      <!-- Menu Selector Tabs & Language -->
      <div class="d-flex flex-wrap align-center gap-4">
        <div class="d-flex align-center gap-2">
          <span class="text-caption font-weight-bold text-slate-600">انتخاب منو برای ویرایش:</span>
          <v-btn-toggle
            v-model="selectedMenuId"
            mandatory
            density="compact"
            color="primary"
            class="rounded-xl border"
          >
            <v-btn
              v-for="m in menus"
              :key="m.id"
              :value="m.id"
              class="text-caption font-weight-bold"
            >
              {{ m.title }} ({{ m.code }})
            </v-btn>
          </v-btn-toggle>
        </div>

        <v-spacer></v-spacer>

        <v-btn-toggle
          v-model="selectedLang"
          mandatory
          density="compact"
          color="primary"
          class="rounded-xl border"
        >
          <v-btn value="fa" class="text-caption">فارسی</v-btn>
          <v-btn value="en" class="text-caption font-mono">EN</v-btn>
        </v-btn-toggle>
      </div>
    </v-card>

    <!-- Visual Tree of Menu Items -->
    <v-card v-if="activeMenu" class="rounded-2xl elevation-0 border p-6 min-h-[360px]">
      <div class="d-flex align-center justify-between border-b pb-4 mb-4">
        <div>
          <h3 class="text-base font-bold text-slate-900">ساختار سلسله‌مراتبی منوی «{{ activeMenu.title }}»</h3>
          <span class="text-caption font-mono text-slate-400" dir="ltr">کد سیستمی: {{ activeMenu.code }}</span>
        </div>

        <div class="text-caption text-slate-500">
          تعداد پیوندها: <strong>{{ activeMenu.items.length }}</strong> آیتم
        </div>
      </div>

      <div v-if="getRootItems().length === 0" class="text-center py-16 text-slate-400">
        <v-icon size="64" color="slate-300">mdi-format-list-bulleted-type</v-icon>
        <div class="text-subtitle-2 font-weight-bold mt-2 text-slate-600">این منو هیچ آیتمی ندارد</div>
        <p class="text-caption text-slate-400 mt-1">با کلیک روی «افزودن آیتم ریشه به منو» اولین پیوند را تعریف کنید.</p>
      </div>

      <div v-else class="space-y-3">
        <!-- Root Level Items -->
        <div
          v-for="(rootItem, idx) in getRootItems()"
          :key="rootItem.id"
          class="menu-tree-node border rounded-2xl bg-white shadow-sm overflow-hidden"
        >
          <!-- Root Row -->
          <div class="d-flex align-center justify-between p-3 bg-slate-50 border-b">
            <div class="d-flex align-center gap-2">
              <v-icon size="20" color="primary">{{ rootItem.icon || 'mdi-link-variant' }}</v-icon>
              <span class="font-weight-bold text-slate-900 text-sm">{{ rootItem.title }}</span>
              <span class="text-xs font-mono text-slate-400 bg-white px-2 py-0.5 rounded-lg border" dir="ltr">{{ rootItem.url }}</span>
              <v-chip v-if="rootItem.target === '_blank'" size="x-small" variant="tonal" color="info">تب جدید</v-chip>
            </div>

            <div class="d-flex align-center gap-1">
              <v-btn
                icon="mdi-arrow-up"
                size="x-small"
                variant="text"
                :disabled="idx === 0"
                @click="moveItem(rootItem, 'up')"
              ></v-btn>
              <v-btn
                icon="mdi-arrow-down"
                size="x-small"
                variant="text"
                :disabled="idx === getRootItems().length - 1"
                @click="moveItem(rootItem, 'down')"
              ></v-btn>
              <v-btn
                size="x-small"
                variant="text"
                color="primary"
                prepend-icon="mdi-plus"
                class="text-caption"
                @click="openCreateItem(rootItem.id)"
              >
                افزودن زیرمنو
              </v-btn>
              <v-btn icon="mdi-pencil" size="x-small" variant="text" color="primary" @click="openEditItem(rootItem)"></v-btn>
              <v-btn icon="mdi-delete" size="x-small" variant="text" color="error" @click="promptDeleteItem(rootItem)"></v-btn>
            </div>
          </div>

          <!-- Nested Children -->
          <div v-if="getChildItems(rootItem.id).length > 0" class="p-3 pr-8 space-y-2 bg-white">
            <div
              v-for="(child, cIdx) in getChildItems(rootItem.id)"
              :key="child.id"
              class="d-flex align-center justify-between p-2 rounded-xl border bg-slate-50/50 hover:bg-slate-100/60 transition"
            >
              <div class="d-flex align-center gap-2">
                <v-icon size="16" color="secondary">mdi-subdirectory-arrow-left</v-icon>
                <v-icon v-if="child.icon" size="16" color="slate-500">{{ child.icon }}</v-icon>
                <span class="font-weight-bold text-xs text-slate-800">{{ child.title }}</span>
                <span class="text-[11px] font-mono text-slate-400" dir="ltr">{{ child.url }}</span>
              </div>

              <div class="d-flex align-center gap-1">
                <v-btn
                  icon="mdi-arrow-up"
                  size="x-small"
                  variant="text"
                  :disabled="cIdx === 0"
                  @click="moveItem(child, 'up')"
                ></v-btn>
                <v-btn
                  icon="mdi-arrow-down"
                  size="x-small"
                  variant="text"
                  :disabled="cIdx === getChildItems(rootItem.id).length - 1"
                  @click="moveItem(child, 'down')"
                ></v-btn>
                <v-btn icon="mdi-pencil" size="x-small" variant="text" color="primary" @click="openEditItem(child)"></v-btn>
                <v-btn icon="mdi-delete" size="x-small" variant="text" color="error" @click="promptDeleteItem(child)"></v-btn>
              </div>
            </div>
          </div>
        </div>
      </div>
    </v-card>

    <!-- Create / Edit Item Dialog -->
    <v-dialog v-model="isItemDialogOpen" max-width="600" persistent>
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-icon color="primary" class="me-2">mdi-link-edit</v-icon>
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">
            {{ itemForm.id ? 'ویرایش آیتم منو' : 'افزودن پیوند جدید به منو' }}
          </v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isItemDialogOpen = false"></v-btn>
        </v-toolbar>

        <v-card-text class="pa-6">
          <div class="space-y-4">
            <!-- Parent Selector -->
            <v-select
              v-model="itemForm.parentId"
              :items="[
                { title: 'بدون والد (آیتم اصلی ریشه)', value: null },
                ...getRootItems().filter(i => i.id !== itemForm.id).map(i => ({ title: i.title, value: i.id }))
              ]"
              label="جایگاه والد آیتم (سطح منو)"
              variant="outlined"
              density="compact"
            ></v-select>

            <!-- Title -->
            <v-text-field
              v-model="itemForm.title"
              label="عنوان پیوند *"
              variant="outlined"
              density="compact"
              placeholder="مثلاً: محصولات، درباره ما، مجله"
            ></v-text-field>

            <!-- URL -->
            <v-text-field
              v-model="itemForm.url"
              label="آدرس مقصد پیوند (URL) *"
              variant="outlined"
              density="compact"
              dir="ltr"
              placeholder="/products یا https://..."
            ></v-text-field>

            <!-- Quick Link Helpers -->
            <div class="pa-3 bg-slate-50 rounded-xl border">
              <div class="text-caption font-weight-bold text-slate-700 mb-2">میانبرهای انتخاب سریع پیوند داخلی:</div>
              <div class="d-flex flex-wrap gap-1.5 mb-2">
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/', 'صفحه اصلی')">خانه (/)</v-btn>
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/products', 'همه محصولات')">محصولات (/products)</v-btn>
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/blog', `مجله ${storeSettingsStore.storeName}`)">مجله (/blog)</v-btn>
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/cart', 'سبد خرید')">سبد خرید (/cart)</v-btn>
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/contact', 'تماس با ما')">تماس (/contact)</v-btn>
                <v-btn size="x-small" variant="tonal" color="primary" @click="applyQuickLink('/profile/orders', 'پیگیری سفارشات')">سفارشات</v-btn>
              </div>

              <!-- Categories Dropdown Helper -->
              <v-menu v-if="categories.length > 0">
                <template #activator="{ props: catMenuProps }">
                  <v-btn v-bind="catMenuProps" size="x-small" variant="outlined" color="secondary" class="me-2">
                    انتخاب دسته کاتالوگ...
                  </v-btn>
                </template>
                <v-list density="compact" max-height="200">
                  <v-list-item v-for="c in categories" :key="c.id" @click="applyQuickLink(`/c/${c.slug}`, c.name)">
                    <v-list-item-title class="text-caption">{{ c.name }}</v-list-item-title>
                  </v-list-item>
                </v-list>
              </v-menu>

              <!-- CMS Pages Dropdown Helper -->
              <v-menu v-if="cmsPages.length > 0">
                <template #activator="{ props: pageMenuProps }">
                  <v-btn v-bind="pageMenuProps" size="x-small" variant="outlined" color="secondary">
                    انتخاب برگه CMS...
                  </v-btn>
                </template>
                <v-list density="compact" max-height="200">
                  <v-list-item v-for="p in cmsPages" :key="p.id" @click="applyQuickLink(`/page/${p.slug}`, p.title)">
                    <v-list-item-title class="text-caption">{{ p.title }}</v-list-item-title>
                  </v-list-item>
                </v-list>
              </v-menu>
            </div>

            <!-- Icon & Target -->
            <v-row>
              <v-col cols="12" md="6">
                <v-text-field
                  v-model="itemForm.icon"
                  label="آیکون وکتور (MDI)"
                  variant="outlined"
                  density="compact"
                  dir="ltr"
                  placeholder="mdi-home یا mdi-shopping"
                ></v-text-field>
              </v-col>

              <v-col cols="12" md="6">
                <v-select
                  v-model="itemForm.target"
                  :items="[
                    { title: 'باز شدن در همان پنجره (_self)', value: '_self' },
                    { title: 'باز شدن در تب جدید (_blank)', value: '_blank' }
                  ]"
                  label="نحوه باز شدن پیوند"
                  variant="outlined"
                  density="compact"
                ></v-select>
              </v-col>
            </v-row>
          </div>
        </v-card-text>

        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isItemDialogOpen = false">انصراف</v-btn>
          <v-btn
            color="primary"
            variant="flat"
            :loading="isSavingItem"
            prepend-icon="mdi-content-save"
            @click="saveMenuItem"
          >
            ذخیره آیتم منو
          </v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Create Menu Dialog -->
    <v-dialog v-model="isCreateMenuDialogOpen" max-width="480">
      <v-card class="rounded-2xl" dir="rtl">
        <v-toolbar color="surface" density="compact" class="px-4 border-b">
          <v-toolbar-title class="text-subtitle-1 font-weight-bold">تعریف منوی جدید</v-toolbar-title>
          <v-spacer></v-spacer>
          <v-btn icon="mdi-close" variant="text" size="small" @click="isCreateMenuDialogOpen = false"></v-btn>
        </v-toolbar>
        <v-card-text class="pa-6 space-y-4">
          <v-text-field
            v-model="menuForm.title"
            label="عنوان منو *"
            variant="outlined"
            density="compact"
            placeholder="مثلاً: منوی پاورقی شبکه‌های اجتماعی"
          ></v-text-field>
          <v-text-field
            v-model="menuForm.code"
            label="کد انگلیسی یکتا (Code) *"
            variant="outlined"
            density="compact"
            dir="ltr"
            placeholder="social-links"
          ></v-text-field>
        </v-card-text>
        <v-card-actions class="pa-4 bg-slate-50 d-flex justify-end gap-2 border-t">
          <v-btn variant="outlined" color="secondary" @click="isCreateMenuDialogOpen = false">انصراف</v-btn>
          <v-btn color="primary" variant="flat" @click="saveNewMenu">ایجاد منو</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Delete Confirm -->
    <ConfirmDialog
      v-model="isConfirmDeleteOpen"
      title="حذف آیتم منو"
      :message="`آیا از حذف آیتم «${deleteTarget?.name}» اطمینان دارید؟`"
      confirm-text="تأیید و حذف"
      cancel-text="انصراف"
      confirm-color="error"
      :loading="isDeleting"
      @confirm="confirmDeleteAction"
    />
  </div>
</template>
