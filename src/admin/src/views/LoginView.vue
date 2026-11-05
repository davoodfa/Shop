<script setup lang="ts">
import { ref } from 'vue'
import { useRouter, useRoute } from 'vue-router'
import { useAuthStore } from '@/stores/auth'

const router = useRouter()
const route = useRoute()
const authStore = useAuthStore()

const email = ref('admin@shop.local')
const password = ref('Admin@123456')
const showPassword = ref(false)
const isLoading = ref(false)
const errorMessage = ref('')

const handleLogin = async () => {
  if (!email.value || !password.value) return
  isLoading.value = true
  errorMessage.value = ''
  try {
    await authStore.login(email.value, password.value)
    const redirect = (route.query.redirect as string) || '/dashboard'
    router.push(redirect)
  } catch (err: any) {
    errorMessage.value = err.message || 'نام کاربری یا رمز عبور اشتباه است.'
  } finally {
    isLoading.value = false
  }
}
</script>

<template>
  <v-container fluid class="fill-height bg-grey-lighten-4">
    <v-row align="center" justify="center">
      <v-col cols="12" sm="8" md="5" lg="4">
        <v-card elevation="8" rounded="xl" class="pa-6">
          <div class="text-center mb-6">
            <v-avatar color="primary" size="64" class="mb-3">
              <v-icon color="white" size="36" icon="mdi-shield-lock"></v-icon>
            </v-avatar>
            <h1 class="text-h5 font-weight-black text-slate-800">ورود به پنل مدیریت</h1>
            <p class="text-caption text-grey-darken-1 mt-1">سامانه متمرکز مدیریت فروشگاه آنلاین</p>
          </div>

          <v-alert
            v-if="errorMessage"
            type="error"
            variant="tonal"
            density="compact"
            class="mb-4"
          >
            {{ errorMessage }}
          </v-alert>

          <v-form @submit.prevent="handleLogin">
            <v-text-field
              v-model="email"
              label="پست الکترونیک (ایمیل)"
              prepend-inner-icon="mdi-email-outline"
              type="email"
              required
              variant="outlined"
              density="comfortable"
              class="mb-3"
            ></v-text-field>

            <v-text-field
              v-model="password"
              label="رمز عبور"
              prepend-inner-icon="mdi-lock-outline"
              :append-inner-icon="showPassword ? 'mdi-eye-off' : 'mdi-eye'"
              :type="showPassword ? 'text' : 'password'"
              @click:append-inner="showPassword = !showPassword"
              required
              variant="outlined"
              density="comfortable"
              class="mb-4"
            ></v-text-field>

            <v-btn
              type="submit"
              color="primary"
              size="large"
              block
              rounded="lg"
              elevation="2"
              :loading="isLoading"
              class="font-weight-bold"
            >
              ورود به سیستم
            </v-btn>
          </v-form>

          <div class="text-center mt-6 text-caption text-grey">
            پیش‌فرض ورود: admin@shop.local / Admin@123456
          </div>
        </v-card>
      </v-col>
    </v-row>
  </v-container>
</template>
