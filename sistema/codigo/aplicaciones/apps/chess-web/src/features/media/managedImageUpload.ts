const allowedTypes = new Set(['image/png', 'image/jpeg', 'image/webp'])

export function managedImageUploadError(file: File | null | undefined, maximumBytes: number): string | null {
  if (!file) return null
  if (!allowedTypes.has(file.type)) return 'Selecciona una imagen PNG, JPEG o WebP.'
  if (file.size > maximumBytes) return `La imagen no puede superar ${Math.floor(maximumBytes / (1024 * 1024))} MB.`
  return null
}
