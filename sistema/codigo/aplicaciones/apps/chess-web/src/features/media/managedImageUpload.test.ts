import { describe, expect, it } from 'vitest'
import { managedImageUploadError } from './managedImageUpload'

describe('managedImageUploadError', () => {
  it('only accepts the declared local image contract within its size limit', () => {
    expect(managedImageUploadError(new File(['image'], 'academy.webp', { type: 'image/webp' }), 5 * 1024 * 1024)).toBeNull()
    expect(managedImageUploadError(new File(['text'], 'academy.svg', { type: 'image/svg+xml' }), 5 * 1024 * 1024)).toMatch(/PNG/)
    expect(managedImageUploadError(new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'large.jpg', { type: 'image/jpeg' }), 5 * 1024 * 1024)).toMatch(/5 MB/)
  })
})
