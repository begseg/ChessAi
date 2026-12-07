import { describe, expect, it } from 'vitest'
import { fallbackBoardAppearanceCatalog, resolveBoardAppearance, type BoardAppearanceCatalog } from './boardAppearance'
import { defaultUserPreferences } from '../auth/preferences'

const catalog: BoardAppearanceCatalog = {
  boardThemes: [
    { id: 'board-late', code: 'LATE', name: 'Tardío', lightSquareColor: '#ddd', darkSquareColor: '#555', sortOrder: 3 },
    { id: 'board-first', code: 'FIRST', name: 'Inicial', lightSquareColor: '#eee', darkSquareColor: '#333', sortOrder: 1 },
  ],
  pieceCollections: [{ id: 'collection-late', code: 'LATE', name: 'Tardía', sortOrder: 2 }, { id: 'collection-first', code: 'FIRST', name: 'Inicial', sortOrder: 1 }],
  pieceVariants: [
    { id: 'variant-late', pieceCollectionId: 'collection-first', code: 'LATE', name: 'Tardía', sortOrder: 2 },
    { id: 'variant-first', pieceCollectionId: 'collection-first', code: 'FIRST', name: 'Inicial', sortOrder: 1 },
  ],
  pieceAssets: [],
  boardBorders: [{ id: 'border-none', code: 'NONE', name: 'Sin borde', sortOrder: 1 }, { id: 'border-visible', code: 'FOREST', name: 'Bosque', sortOrder: 2 }],
}

describe('resolveBoardAppearance', () => {
  it('uses the first ordered board, collection and variant, leaving the border unset when preferences are absent', () => {
    const resolved = resolveBoardAppearance(defaultUserPreferences(), catalog)
    expect(resolved.boardTheme.id).toBe('board-first')
    expect(resolved.pieceCollection.id).toBe('collection-first')
    expect(resolved.pieceVariant.id).toBe('variant-first')
    expect(resolved.boardBorder).toBeNull()
  })

  it('keeps valid saved selections and falls back when a saved item is no longer active', () => {
    const resolved = resolveBoardAppearance({ ...defaultUserPreferences(), boardThemeId: 'board-late', pieceCollectionId: 'missing', pieceVariantId: 'missing', boardBorderThemeId: 'border-none' }, catalog)
    expect(resolved.boardTheme.id).toBe('board-late')
    expect(resolved.pieceCollection.id).toBe('collection-first')
    expect(resolved.pieceVariant.id).toBe('variant-first')
    expect(resolved.boardBorder?.id).toBe('border-none')
  })

  it('keeps a usable classical appearance when the catalogue cannot be loaded', () => {
    const resolved = resolveBoardAppearance(defaultUserPreferences(), fallbackBoardAppearanceCatalog)
    expect(resolved.boardTheme.code).toBe('CLASSIC')
    expect(resolved.pieceVariant.code).toBe('CLASSIC')
    expect(resolved.pieceAssets).toHaveLength(12)
    expect(resolved.pieceAssets.find(item => item.color === 'White' && item.piece === 'King')?.imagePath).toBe('/assets/chess/pieces/classic/white/King/King.png')
  })

  it('keeps the built-in Classic images when an older active catalogue lacks their asset rows', () => {
    const resolved = resolveBoardAppearance(defaultUserPreferences(), {
      ...fallbackBoardAppearanceCatalog,
      pieceAssets: [{ id: 'other-asset', pieceVariantId: 'other-variant', color: 'White', piece: 'King', imagePath: '/assets/chess/pieces/classic2/white/King/King.png' }],
    })
    expect(resolved.pieceAssets).toHaveLength(12)
  })
})
