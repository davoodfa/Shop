import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { api } from '@/services/api'

export const useStoreSettingsStore = defineStore('admin-store-settings', () => {
  const rawStoreName = ref<string>('')
  const isLoaded = ref(false)
  let loadPromise: Promise<void> | null = null

  const storeName = computed(() => rawStoreName.value.trim() || 'فروشگاه')

  const loadStoreSettings = async (force = false) => {
    if (isLoaded.value && !force) return
    if (loadPromise && !force) return loadPromise

    loadPromise = (async () => {
      try {
        const settings = await api.get<{ storeName?: string }>('/api/v1/admin/settings')
        if (settings?.storeName) {
          rawStoreName.value = settings.storeName
        }
        isLoaded.value = true
      } catch {
        // Keep fallback store name
      } finally {
        loadPromise = null
      }
    })()

    return loadPromise
  }

  const setStoreName = (name: string) => {
    if (name && name.trim()) {
      rawStoreName.value = name.trim()
      isLoaded.value = true
    }
  }

  const formatStoreText = (text?: string | null) => {
    if (!text) return ''
    const name = storeName.value
    return text
      .replace(/سوپرمارکت آنلاین تازه‌چین/g, name)
      .replace(/سوپرمارکت اینترنتی تازه‌چین/g, name)
      .replace(/فروشگاه اینترنتی تازه‌چین/g, name)
      .replace(/سوپرمارکت تازه‌چین/g, name)
      .replace(/سوپرمارکت تازهچین/g, name)
      .replace(/فروشگاه تازه‌چین/g, name)
      .replace(/فروشگاه تازهچین/g, name)
      .replace(/تازه‌چین/g, name)
      .replace(/تازهچین/g, name)
  }

  return {
    storeName,
    isLoaded,
    loadStoreSettings,
    setStoreName,
    formatStoreText
  }
})
