export const useMediaUrl = () => {
  const config = useRuntimeConfig()

  const resolveImage = (url: string | undefined | null): string => {
    if (!url) return '/images/placeholder.svg'
    let clean = url.trim()
    if (!clean) return '/images/placeholder.svg'

    if (clean.endsWith('.svg') && !clean.includes('/brands/') && !clean.includes('/images/')) {
      clean = clean.replace(/\.svg$/, '.webp')
    }

    if (clean.startsWith('http://') || clean.startsWith('https://') || clean.startsWith('data:')) {
      return clean
    }

    if (clean.startsWith('/uploads/')) {
      return `${config.public.apiBaseUrl}${clean}`
    }

    return clean
  }

  return { resolveImage }
}
