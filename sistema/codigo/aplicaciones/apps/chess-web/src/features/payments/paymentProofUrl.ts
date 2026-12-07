export function paymentProofUrl(value?: string | null) {
  const candidate = value?.trim()
  if (!candidate || candidate.length > 1000) return null
  try {
    const url = new URL(candidate)
    return url.protocol === 'https:' && !url.username && !url.password ? url.href : null
  } catch {
    return null
  }
}
