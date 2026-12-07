export function academyWebsiteUrl(value?: string | null): string | undefined {
  if (!value?.trim() || value.trim().length > 1000) return undefined
  try {
    const url = new URL(value.trim())
    return (url.protocol === 'http:' || url.protocol === 'https:') && !url.username && !url.password ? url.href : undefined
  } catch {
    return undefined
  }
}
