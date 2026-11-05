<script setup lang="ts">
// Global App Setup
</script>

<template>
  <div class="min-h-screen flex flex-col bg-slate-50 text-slate-900 font-sans">
    <NuxtLoadingIndicator color="#2563eb" :height="3" />
    <TheHeader />
    <main class="flex-1">
      <NuxtPage />
    </main>
    <TheFooter />
  </div>
</template>
