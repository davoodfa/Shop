<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { api, notify, type PagedList } from '@/services/api'

interface StaffUser {
  id: string
  email: string
  firstName: string
  lastName: string
  roles: string[]
  isActive: boolean
  isLockedOut: boolean
}

interface RoleItem {
  id: string
  name: string
  description?: string
  permissions: string[]
}

const users = ref<StaffUser[]>([])
const roles = ref<RoleItem[]>([])
const allPermissions = ref<string[]>([])
const activeTab = ref('users')
const isLoading = ref(false)

// Modals
const showCreateUser = ref(false)
const userForm = ref({
  email: '',
  password: '',
  firstName: '',
  lastName: '',
  roles: ['StoreAdmin']
})

const showRolePermissions = ref(false)
const selectedRole = ref<RoleItem | null>(null)
const selectedPermissions = ref<string[]>([])

const loadData = async () => {
  isLoading.value = true
  try {
    const [uRes, rRes, pRes] = await Promise.all([
      api.get<PagedList<StaffUser>>('/api/v1/admin/users', { pageSize: 50 }),
      api.get<RoleItem[]>('/api/v1/admin/roles'),
      api.get<string[]>('/api/v1/admin/permissions')
    ])
    // Filter staff only
    users.value = (uRes.items || []).filter((u) => !u.roles.includes('Customer') || u.roles.length > 1)
    roles.value = rRes || []
    allPermissions.value = pRes || []
  } catch {
    users.value = []
    roles.value = []
  } finally {
    isLoading.value = false
  }
}

onMounted(() => loadData())

const handleCreateUser = async () => {
  if (!userForm.value.email || !userForm.value.password) return
  try {
    await api.post('/api/v1/admin/users', userForm.value)
    notify('کاربر مدیر جدید با موفقیت ایجاد گردید.', 'success')
    showCreateUser.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ایجاد کاربر', 'error')
  }
}

const openEditPermissions = (role: RoleItem) => {
  selectedRole.value = role
  selectedPermissions.value = [...role.permissions]
  showRolePermissions.value = true
}

const handleSavePermissions = async () => {
  if (!selectedRole.value) return
  try {
    await api.put(`/api/v1/admin/roles/${selectedRole.value.id}/permissions`, {
      permissions: selectedPermissions.value
    })
    notify(`دسترسی‌های نقش ${selectedRole.value.name} با موفقیت به‌روزرسانی شد.`, 'success')
    showRolePermissions.value = false
    await loadData()
  } catch (err: any) {
    notify(err.message || 'خطا در ذخیره دسترسی‌ها', 'error')
  }
}
</script>

<template>
  <div class="space-y-6">
    <div class="d-flex align-center justify-space-between mb-4">
      <div>
        <h1 class="text-h5 font-weight-black text-slate-800">مدیریت کاربران و دسترسی‌ها (IAM)</h1>
        <p class="text-caption text-grey">تعریف کارکنان، تخصیص نقش‌های سیستمی و ماتریس مجوزها</p>
      </div>

      <v-btn color="primary" prepend-icon="mdi-account-plus" rounded="lg" @click="showCreateUser = true">
        تعریف مدیر / کارمند جدید
      </v-btn>
    </div>

    <v-tabs v-model="activeTab" color="primary" class="mb-4">
      <v-tab value="users">کاربران ستادی و مدیران</v-tab>
      <v-tab value="roles">نقش‌ها و ماتریس دسترسی‌ها</v-tab>
    </v-tabs>

    <!-- Users Table -->
    <v-card v-if="activeTab === 'users'" elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">نام و نام خانوادگی</th>
            <th class="text-right">ایمیل سازمانی</th>
            <th class="text-right">نقش‌های منسوب</th>
            <th class="text-right">وضعیت</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="u in users" :key="u.id">
            <td class="font-weight-bold">{{ u.firstName }} {{ u.lastName }}</td>
            <td class="font-mono text-caption">{{ u.email }}</td>
            <td>
              <div class="d-flex gap-1 flex-wrap">
                <v-chip v-for="r in u.roles" :key="r" size="x-small" color="primary" class="font-weight-bold">
                  {{ r }}
                </v-chip>
              </div>
            </td>
            <td>
              <v-chip size="x-small" :color="u.isActive ? 'success' : 'error'">
                {{ u.isActive ? 'فعال' : 'غیرفعال' }}
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn size="small" variant="text" color="primary">ویرایش نقش‌ها</v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Roles Table -->
    <v-card v-else elevation="2" rounded="xl">
      <v-table hover density="comfortable">
        <thead>
          <tr>
            <th class="text-right">عنوان نقش</th>
            <th class="text-right">توضیحات</th>
            <th class="text-right">تعداد مجوزهای فعال</th>
            <th class="text-center">عملیات</th>
          </tr>
        </thead>
        <tbody>
          <tr v-for="r in roles" :key="r.id">
            <td class="font-weight-bold text-primary">{{ r.name }}</td>
            <td class="text-caption text-grey">{{ r.description || '-' }}</td>
            <td>
              <v-chip size="small" color="info" class="font-weight-bold">
                {{ r.permissions.length }} مجوز
              </v-chip>
            </td>
            <td class="text-center">
              <v-btn
                prepend-icon="mdi-shield-check"
                size="small"
                variant="tonal"
                color="primary"
                @click="openEditPermissions(r)"
              >
                تخصیص مجوزها
              </v-btn>
            </td>
          </tr>
        </tbody>
      </v-table>
    </v-card>

    <!-- Create Staff Dialog -->
    <v-dialog v-model="showCreateUser" max-width="500">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">تعریف کارمند جدید</v-card-title>
        <v-card-text>
          <v-row>
            <v-col cols="6">
              <v-text-field v-model="userForm.firstName" label="نام *" variant="outlined" density="compact" required></v-text-field>
            </v-col>
            <v-col cols="6">
              <v-text-field v-model="userForm.lastName" label="نام خانوادگی *" variant="outlined" density="compact" required></v-text-field>
            </v-col>
            <v-col cols="12">
              <v-text-field v-model="userForm.email" label="پست الکترونیک (ایمیل) *" type="email" variant="outlined" density="compact" required></v-text-field>
            </v-col>
            <v-col cols="12">
              <v-text-field v-model="userForm.password" label="رمز عبور اولیه *" type="password" variant="outlined" density="compact" required></v-text-field>
            </v-col>
            <v-col cols="12">
              <v-select
                v-model="userForm.roles"
                :items="roles.map(r => r.name)"
                multiple
                chips
                label="نقش‌های سازمانی *"
                variant="outlined"
                density="compact"
              ></v-select>
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showCreateUser = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleCreateUser">ایجاد کاربر</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>

    <!-- Edit Permissions Dialog -->
    <v-dialog v-model="showRolePermissions" max-width="600">
      <v-card rounded="xl" class="pa-4">
        <v-card-title class="font-weight-bold">
          ماتریس مجوزهای نقش: {{ selectedRole?.name }}
        </v-card-title>
        <v-card-text style="max-height: 400px; overflow-y: auto;">
          <v-row>
            <v-col v-for="perm in allPermissions" :key="perm" cols="12" sm="6">
              <v-checkbox
                v-model="selectedPermissions"
                :value="perm"
                :label="perm"
                density="compact"
                hide-details
                color="primary"
              ></v-checkbox>
            </v-col>
          </v-row>
        </v-card-text>
        <v-card-actions class="justify-end gap-2">
          <v-btn variant="text" @click="showRolePermissions = false">انصراف</v-btn>
          <v-btn color="primary" @click="handleSavePermissions">ذخیره مجوزها</v-btn>
        </v-card-actions>
      </v-card>
    </v-dialog>
  </div>
</template>
