import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { Provider } from 'react-redux'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../../app/store'
import { authApi } from '../auth/authApi'
import { sessionPreferencesUpdated } from '../auth/authSlice'
import { defaultUserPreferences } from '../auth/preferences'
import { GlobalBoardSettingsDialog } from './GlobalBoardSettingsDialog'

const { catalog } = vi.hoisted(() => ({
  catalog: {
    boardThemes: [
      { id: 'theme-classic', code: 'CLASSIC', name: 'Clásico', lightSquareColor: '#f0d9b5', darkSquareColor: '#b58863', sortOrder: 1 },
      { id: 'theme-grass', code: 'GRASS', name: 'Césped', backgroundImagePath: '/assets/chess/legacy/boards/1.png', lightSquareColor: '#eef0d2', darkSquareColor: '#78985a', sortOrder: 2 },
    ],
    pieceCollections: [
      { id: 'collection-standard', code: 'STANDARD', name: 'Piezas estándar', sortOrder: 1 },
      { id: 'collection-modern', code: 'MODERN', name: 'Piezas modernas', sortOrder: 2 },
    ],
    pieceVariants: [
      { id: 'variant-classic', pieceCollectionId: 'collection-standard', code: 'CLASSIC', name: 'Clásicas', sortOrder: 1 },
      { id: 'variant-blue', pieceCollectionId: 'collection-modern', code: 'BLUE', name: 'Azules', cssFilter: 'hue-rotate(90deg)', sortOrder: 1 },
      { id: 'variant-red', pieceCollectionId: 'collection-modern', code: 'RED', name: 'Rojas', cssFilter: 'hue-rotate(180deg)', sortOrder: 2 },
    ],
    pieceAssets: [
      { id: 'asset-blue-pawn', pieceVariantId: 'variant-blue', color: 'White' as const, piece: 'Pawn' as const, imagePath: '/assets/chess/legacy/pieces/1.png' },
      { id: 'asset-red-pawn', pieceVariantId: 'variant-red', color: 'White' as const, piece: 'Pawn' as const, imagePath: '/assets/chess/legacy/pieces/2.png' },
    ],
    boardBorders: [
      { id: 'border-none', code: 'NONE', name: 'Sin borde', sortOrder: 1 },
      { id: 'border-energy', code: 'ENERGY', name: 'Campos de energía radiante', imagePath: '/assets/chess/legacy/borders/56.png', sortOrder: 2 },
    ],
  },
}))

vi.mock('../auth/authApi', () => ({ authApi: { updatePreferences: vi.fn() } }))
vi.mock('./BoardAppearanceProvider', () => ({ useBoardAppearanceCatalog: () => catalog }))

const updatePreferences = vi.mocked(authApi.updatePreferences)

describe('GlobalBoardSettingsDialog', () => {
  afterEach(() => {
    updatePreferences.mockReset()
    store.dispatch(sessionPreferencesUpdated(defaultUserPreferences()))
  })

  it('previews and persists every legacy board preference, including complete coordinates', async () => {
    const close = vi.fn()
    updatePreferences.mockResolvedValue({ ...defaultUserPreferences(), boardCoordinates: 'Full', pieceSize: 1.5, autoQueenPromotion: true, showOpponentConfiguration: false })
    render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={close} /></Provider>)

    fireEvent.change(screen.getByLabelText('Tamaño de piezas'), { target: { value: '1.5' } })
    fireEvent.change(screen.getByLabelText('Coordenadas'), { target: { value: 'Full' } })
    fireEvent.click(screen.getByLabelText('Promocionar autodama'))
    fireEvent.click(screen.getByLabelText('Ver tablero del otro jugador'))

    const board = screen.getByRole('grid', { name: 'Vista previa del tablero' })
    expect(board).toHaveAttribute('data-board-coordinates', 'Full')
    expect(board.querySelectorAll('.full-coordinate-label')).toHaveLength(64)
    expect(screen.getByText('1.5')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    await waitFor(() => expect(updatePreferences).toHaveBeenCalledWith(expect.objectContaining({ pieceSize: 1.5, boardCoordinates: 'Full', autoQueenPromotion: true, showOpponentConfiguration: false })))
    await waitFor(() => expect(close).toHaveBeenCalledTimes(1))
  })

  it('does not persist an abandoned draft', () => {
    const close = vi.fn()
    render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={close} /></Provider>)

    fireEvent.change(screen.getByLabelText('Coordenadas'), { target: { value: 'Full' } })
    fireEvent.click(screen.getByRole('button', { name: 'Cancelar' }))

    expect(updatePreferences).not.toHaveBeenCalled()
    expect(close).toHaveBeenCalledTimes(1)
  })

  it('resolves the real default collection and colour and only exposes Cancelar/Guardar', () => {
    render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={vi.fn()} /></Provider>)

    expect(screen.getByLabelText('Piezas')).toHaveValue('collection-standard')
    expect(screen.getByLabelText('Color de piezas')).toBeEnabled()
    expect(screen.getByLabelText('Color de piezas')).toHaveValue('variant-classic')
    expect(screen.getByLabelText('Tema de tablero')).toHaveValue('theme-classic')
    expect(screen.getByLabelText('Borde de tablero')).toHaveValue('')
    expect(screen.queryByRole('button', { name: 'Restaurar predeterminados' })).toBeNull()
    expect(screen.getAllByRole('button', { name: /Cancelar|Guardar/ })).toHaveLength(2)
  })

  it('previews collection, colour, board and border immediately and persists their identifiers', async () => {
    updatePreferences.mockImplementation(async (preferences) => preferences)
    render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={vi.fn()} /></Provider>)

    fireEvent.change(screen.getByLabelText('Piezas'), { target: { value: 'collection-modern' } })
    expect(screen.getByLabelText('Color de piezas')).toHaveValue('variant-blue')
    fireEvent.change(screen.getByLabelText('Color de piezas'), { target: { value: 'variant-red' } })
    fireEvent.change(screen.getByLabelText('Tema de tablero'), { target: { value: 'theme-grass' } })
    fireEvent.change(screen.getByLabelText('Borde de tablero'), { target: { value: 'border-energy' } })

    const board = screen.getByRole('grid', { name: 'Vista previa del tablero' })
    expect(board).toHaveAttribute('data-piece-collection', 'MODERN')
    expect(board).toHaveAttribute('data-piece-variant', 'RED')
    expect(board).toHaveAttribute('data-board-theme', 'GRASS')
    expect(board).toHaveAttribute('data-board-border', 'ENERGY')
    const stage = board.closest('.global-board-preview-stage')
    expect(stage).toHaveClass('has-preview-border')
    expect(stage).toHaveStyle({ '--preview-board-border-image': 'url("/assets/chess/legacy/borders/56.png")' })

    fireEvent.click(screen.getByRole('button', { name: 'Guardar' }))
    await waitFor(() => expect(updatePreferences).toHaveBeenCalledWith(expect.objectContaining({
      pieceCollectionId: 'collection-modern',
      pieceVariantId: 'variant-red',
      boardThemeId: 'theme-grass',
      boardBorderThemeId: 'border-energy',
    })))
  })

  it('closes with Escape without persisting and restores document scrolling', () => {
    const close = vi.fn()
    const view = render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={close} /></Provider>)

    expect(document.body.style.overflow).toBe('hidden')
    fireEvent.keyDown(document, { key: 'Escape' })

    expect(close).toHaveBeenCalledTimes(1)
    expect(updatePreferences).not.toHaveBeenCalled()
    view.unmount()
    expect(document.body.style.overflow).toBe('')
  })

  it('keeps a native selector focused across live parent rerenders and leaves arrow keys to the control', () => {
    const firstClose = vi.fn()
    const secondClose = vi.fn()
    const view = render(<Provider store={store}><GlobalBoardSettingsDialog open onClose={firstClose} /></Provider>)
    const coordinates = screen.getByLabelText('Coordenadas')

    coordinates.focus()
    expect(coordinates).toHaveFocus()

    view.rerender(<Provider store={store}><GlobalBoardSettingsDialog open onClose={secondClose} /></Provider>)
    expect(coordinates).toHaveFocus()

    expect(fireEvent.keyDown(coordinates, { key: 'ArrowDown' })).toBe(true)
    fireEvent.change(coordinates, { target: { value: 'Inner' } })
    expect(coordinates).toHaveValue('Inner')
    expect(firstClose).not.toHaveBeenCalled()
    expect(secondClose).not.toHaveBeenCalled()
  })
})
