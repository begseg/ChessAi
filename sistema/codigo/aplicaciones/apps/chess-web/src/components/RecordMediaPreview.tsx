import { useState } from 'react'

type Props = {
  value?: string | null
  alt: string
  fallback: string
  variant?: 'tile' | 'detail'
}

/**
 * Visual presentation of a media field explicitly declared by its legacy table.
 * Callers must provide the allowed field names; this component must never infer
 * that an arbitrary administrative record has an image.
 */
export function RecordMediaPreview({ value, alt, fallback, variant = 'tile' }: Props) {
  const [failed, setFailed] = useState(false)
  const source = safeMediaSource(value)

  if (!source || failed) return <span className={`record-media-fallback record-media-${variant}`} aria-label={`${alt}: sin imagen`}>{fallback}</span>
  return <img className={`record-media-preview record-media-${variant}`} src={source} alt={alt} onError={() => setFailed(true)} />
}

export function recordMediaValue(details: Record<string, string> | undefined, fieldNames: readonly string[]): string | undefined {
  const value = fieldNames.map(fieldName => details?.[fieldName]).find(candidate => candidate && candidate !== 'No registrado')
  return value && value !== 'No registrado' ? value : undefined
}

function safeMediaSource(value?: string | null): string | undefined {
  if (!value || value === 'No registrado') return undefined
  const candidate = value.trim()
  if (candidate.startsWith('/')) return candidate
  try {
    const url = new URL(candidate)
    return url.protocol === 'https:' || url.protocol === 'http:' ? url.toString() : undefined
  } catch {
    return undefined
  }
}
