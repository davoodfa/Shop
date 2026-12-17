<script setup lang="ts">
const { settings, loadStoreSettings, resolveAssetUrl } = useStoreSettings()

await useAsyncData('public-store-settings', () => loadStoreSettings())

useHead(() => {
  const title = settings.value.siteTitle || settings.value.storeName || 'فروشگاه اینترنتی'
  const favicon = resolveAssetUrl(settings.value.faviconUrl, '/favicon.png')
  return {
    titleTemplate: (pageTitle?: string) => (pageTitle ? `${pageTitle} | ${title}` : title),
    meta: settings.value.metaDescription
      ? [{ name: 'description', content: settings.value.metaDescription }]
      : [],
    link: [{ rel: 'icon', type: 'image/png', href: favicon }]
  }
})
</script>

<template>
  <div class="min-h-screen flex flex-col bg-slate-50 text-slate-900 font-sans pb-16 md:pb-0">
    <NuxtLoadingIndicator color="#16a34a" :height="3" />
    <TheHeader />
    <main class="flex-1">
      <NuxtPage />
    </main>
    <TheFooter />
    <MobileNavigation />
  </div>
</template>
