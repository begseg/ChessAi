const managedAcademyId = (academyId: string) => academyId.replaceAll('-', '').toLowerCase()

/**
 * Accepts only the local academy media naming contract emitted by the API.
 * It is a client-side defense in depth; server projections remain authoritative.
 */
export const managedAcademyMediaPath = (academyId: string, kind: 'logo' | 'banner', value?: string | null): string | undefined => {
  if (!value) return undefined
  const normalizedId = managedAcademyId(academyId)
  if (!/^[0-9a-f]{32}$/.test(normalizedId)) return undefined
  const prefix = `/uploads/academies/${normalizedId}/`
  if (!value.startsWith(prefix)) return undefined
  const fileName = value.slice(prefix.length)
  const allowedName = new RegExp(`^${kind}(?:-[0-9a-f]{32})?\\.(?:png|jpe?g|webp)$`, 'i')
  return allowedName.test(fileName) ? value : undefined
}
