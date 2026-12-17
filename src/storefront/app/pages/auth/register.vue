<script setup lang="ts">
const router = useRouter()
const route = useRoute()

// Redirect to unified login/register page
onMounted(() => {
  const redirect = route.query.redirect as string
  if (redirect) {
    router.replace(`/auth/login?redirect=${encodeURIComponent(redirect)}`)
  } else {
    router.replace('/auth/login')
  }
})
</script>

<template>
  <div class="py-20 text-center text-sm text-slate-500">
    در حال انتقال به صفحه ورود / ثبت‌نام با شماره موبایل...
  </div>
</template>
