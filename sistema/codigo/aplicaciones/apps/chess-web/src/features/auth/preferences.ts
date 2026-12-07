export type UserPreferences = {
  boardOrientation: 'White' | 'Black'
  reducedMotion: boolean
  boardThemeId?: string | null
  boardBorderThemeId?: string | null
  pieceCollectionId?: string | null
  pieceVariantId?: string | null
  pieceSize?: number
  boardCoordinates?: 'None' | 'Inner' | 'Outer' | 'Full'
  autoQueenPromotion?: boolean
  showOpponentConfiguration?: boolean
}

const storageKeyPrefix = 'chessface.preferences.v2.'

export const defaultUserPreferences = (): UserPreferences => ({ boardOrientation: 'White', reducedMotion: false, boardThemeId: null, boardBorderThemeId: null, pieceCollectionId: null, pieceVariantId: null, pieceSize: 1, boardCoordinates: 'Outer', autoQueenPromotion: false, showOpponentConfiguration: true })

export function normalizeUserPreferences(value: unknown): UserPreferences {
  if (!value || typeof value !== 'object') return defaultUserPreferences()
  const candidate = value as Partial<UserPreferences>
  return {
    boardOrientation: candidate.boardOrientation === 'Black' ? 'Black' : 'White',
    reducedMotion: candidate.reducedMotion === true,
    boardThemeId: typeof candidate.boardThemeId === 'string' ? candidate.boardThemeId : null,
    boardBorderThemeId: typeof candidate.boardBorderThemeId === 'string' ? candidate.boardBorderThemeId : null,
    pieceCollectionId: typeof candidate.pieceCollectionId === 'string' ? candidate.pieceCollectionId : null,
    pieceVariantId: typeof candidate.pieceVariantId === 'string' ? candidate.pieceVariantId : null,
    pieceSize: typeof candidate.pieceSize === 'number' && candidate.pieceSize >= .6 && candidate.pieceSize <= 1.5 ? candidate.pieceSize : 1,
    boardCoordinates: candidate.boardCoordinates === 'None' || candidate.boardCoordinates === 'Inner' || candidate.boardCoordinates === 'Full' ? candidate.boardCoordinates : 'Outer',
    autoQueenPromotion: candidate.autoQueenPromotion === true,
    showOpponentConfiguration: candidate.showOpponentConfiguration !== false,
  }
}

/** Only UI preferences are cached; access tokens, roles and account data never use browser storage. */
function storageKeyFor(userId: string) {
  return `${storageKeyPrefix}${encodeURIComponent(userId)}`
}

export function readLocalPreferences(userId?: string | null): UserPreferences {
  if (!userId) return defaultUserPreferences()
  try {
    return normalizeUserPreferences(JSON.parse(globalThis.localStorage?.getItem(storageKeyFor(userId)) ?? 'null'))
  } catch {
    return defaultUserPreferences()
  }
}

export function persistLocalPreferences(preferences: UserPreferences, userId?: string | null) {
  if (!userId) return
  try {
    globalThis.localStorage?.setItem(storageKeyFor(userId), JSON.stringify(normalizeUserPreferences(preferences)))
  } catch {
    // Storage is optional; the in-memory Redux state remains the safe fallback.
  }
}
