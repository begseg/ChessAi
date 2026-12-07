import type { UserPreferences } from '../auth/preferences'

export type BoardThemeAppearance = {
  id: string
  code: string
  name: string
  backgroundImagePath?: string | null
  lightSquareColor: string
  darkSquareColor: string
  sortOrder: number
}

export type PieceCollectionAppearance = { id: string; code: string; name: string; sortOrder: number }
export type PieceVariantAppearance = { id: string; pieceCollectionId: string; code: string; name: string; cssFilter?: string; sortOrder: number }
export type PieceAssetAppearance = { id: string; pieceVariantId: string; color: 'White' | 'Black'; piece: 'Pawn' | 'Knight' | 'Bishop' | 'Rook' | 'Queen' | 'King'; imagePath: string }
export type BoardBorderAppearance = { id: string; code: string; name: string; imagePath?: string | null; sortOrder: number }

export type BoardAppearanceCatalog = {
  boardThemes: BoardThemeAppearance[]
  pieceCollections: PieceCollectionAppearance[]
  pieceVariants: PieceVariantAppearance[]
  pieceAssets: PieceAssetAppearance[]
  boardBorders: BoardBorderAppearance[]
}

export type ResolvedBoardAppearance = {
  boardTheme: BoardThemeAppearance
  pieceCollection: PieceCollectionAppearance
  pieceVariant: PieceVariantAppearance
  boardBorder: BoardBorderAppearance | null
  pieceAssets: PieceAssetAppearance[]
}

const classicPieceNames = ['Pawn', 'Knight', 'Bishop', 'Rook', 'Queen', 'King'] as const
const classicPieceColors = ['White', 'Black'] as const
const classicVariantId = 'a2000000-0000-0000-0000-000000000001'

// The reference application always has a built-in Classic collection, even
// before any Backoffice appearance records are selected. Keep that guarantee
// in the first paint and when an older local catalogue lacks those rows.
const builtInClassicPieceAssets: PieceAssetAppearance[] = classicPieceColors.flatMap((color) =>
  classicPieceNames.map((piece) => ({
    id: `built-in-classic-${color.toLowerCase()}-${piece.toLowerCase()}`,
    pieceVariantId: classicVariantId,
    color,
    piece,
    imagePath: `/assets/chess/pieces/classic/${color.toLowerCase()}/${piece}/${piece}.png`,
  })),
)

// These values are only a safe first paint.  Once /appearance is available,
// the active catalogue (and therefore its Backoffice sort order) is used.
export const fallbackBoardAppearanceCatalog: BoardAppearanceCatalog = {
  boardThemes: [{ id: 'a0000000-0000-0000-0000-000000000001', code: 'CLASSIC', name: 'Clásico', lightSquareColor: '#f0d9b5', darkSquareColor: '#b58863', sortOrder: 1 }],
  pieceCollections: [{ id: 'a1000000-0000-0000-0000-000000000001', code: 'STANDARD', name: 'Piezas estándar', sortOrder: 1 }],
  pieceVariants: [{ id: classicVariantId, pieceCollectionId: 'a1000000-0000-0000-0000-000000000001', code: 'CLASSIC', name: 'Clásicas', sortOrder: 1 }],
  pieceAssets: builtInClassicPieceAssets,
  boardBorders: [{ id: 'a3000000-0000-0000-0000-000000000001', code: 'NONE', name: 'Sin borde', sortOrder: 1 }],
}

function ordered<T extends { sortOrder: number }>(items: readonly T[]) {
  return [...items].sort((left, right) => left.sortOrder - right.sortOrder)
}

function firstOr<T>(items: readonly T[], fallback: T) {
  return items[0] ?? fallback
}

/**
 * Matches the observable legacy selector behavior: a valid saved choice wins;
 * otherwise the first ordered catalogue item wins. A board border differs from
 * the other appearance selectors: legacy leaves the board unframed until the
 * player explicitly selects one.
 */
export function resolveBoardAppearance(preferences: UserPreferences, catalog: BoardAppearanceCatalog): ResolvedBoardAppearance {
  const safeCatalog: BoardAppearanceCatalog = {
    boardThemes: catalog.boardThemes.length ? catalog.boardThemes : fallbackBoardAppearanceCatalog.boardThemes,
    pieceCollections: catalog.pieceCollections.length ? catalog.pieceCollections : fallbackBoardAppearanceCatalog.pieceCollections,
    pieceVariants: catalog.pieceVariants.length ? catalog.pieceVariants : fallbackBoardAppearanceCatalog.pieceVariants,
    pieceAssets: catalog.pieceAssets,
    boardBorders: catalog.boardBorders.length ? catalog.boardBorders : fallbackBoardAppearanceCatalog.boardBorders,
  }
  const themes = ordered(safeCatalog.boardThemes)
  const collections = ordered(safeCatalog.pieceCollections)
  const borders = ordered(safeCatalog.boardBorders)
  const boardTheme = themes.find((item) => item.id === preferences.boardThemeId) ?? firstOr(themes, fallbackBoardAppearanceCatalog.boardThemes[0])
  const pieceCollection = collections.find((item) => item.id === preferences.pieceCollectionId) ?? firstOr(collections, fallbackBoardAppearanceCatalog.pieceCollections[0])
  const collectionVariants = ordered(safeCatalog.pieceVariants.filter((item) => item.pieceCollectionId === pieceCollection.id))
  const pieceVariant = collectionVariants.find((item) => item.id === preferences.pieceVariantId)
    ?? firstOr(collectionVariants, fallbackBoardAppearanceCatalog.pieceVariants[0])
  const boardBorder = preferences.boardBorderThemeId
    ? borders.find((item) => item.id === preferences.boardBorderThemeId) ?? null
    : null

  return {
    boardTheme,
    pieceCollection,
    pieceVariant,
    boardBorder,
    // Catalog assets win. The built-in legacy-compatible collection fills only
    // missing individual pieces, so a partially configured catalog never
    // falls back to Unicode glyphs on the default board.
    pieceAssets: [...new Map([
      ...(pieceVariant.code === 'CLASSIC' ? builtInClassicPieceAssets : []),
      ...safeCatalog.pieceAssets.filter((item) => item.pieceVariantId === pieceVariant.id),
    ].map((item) => [`${item.color}:${item.piece}`, item])).values()],
  }
}

export function managedBoardAssetPath(path?: string | null) {
  return path && /^\/assets\/chess\/[a-z0-9/_\-.]+$/i.test(path) ? path : null
}
