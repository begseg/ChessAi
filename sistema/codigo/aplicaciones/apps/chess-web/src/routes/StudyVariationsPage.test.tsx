import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { Provider } from 'react-redux'
import { describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import { StudyVariationsPage } from './StudyVariationsPage'

vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get: vi.fn(), post: vi.fn(), put: vi.fn(), delete: vi.fn() } }))

const renderPage = () => render(<Provider store={store}><MemoryRouter><FeedbackProvider><StudyVariationsPage /></FeedbackProvider></MemoryRouter></Provider>)

describe('StudyVariationsPage', () => {
  it('loads an own chapter and persists a selected parent variation', async () => {
    const study = { id: 'study', title: 'Estudio propio', status: 'Active', chapters: [{ id: 'chapter', name: 'Capítulo', fen: 'fen', pgn: '*', orientation: 'white', sortOrder: 0, variations: [{ id: 'parent', parentVariationId: null, name: 'Principal', fen: 'fen', pgn: '1. e4', orientation: 'white', sortOrder: 0 }] }] }
    vi.mocked(apiClient.get).mockResolvedValue({ data: [study] })
    vi.mocked(apiClient.post).mockResolvedValue({ data: study })
    renderPage()
    await screen.findByText('Estudio propio')
    fireEvent.change(screen.getByLabelText('Estudio'), { target: { value: 'study' } })
    fireEvent.change(screen.getByLabelText('Capítulo'), { target: { value: 'chapter' } })
    fireEvent.change(screen.getByLabelText('Línea padre'), { target: { value: 'parent' } })
    fireEvent.change(screen.getByLabelText('Nombre'), { target: { value: 'Alternativa' } })
    fireEvent.change(screen.getByLabelText('FEN'), { target: { value: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar variante' }))
    await waitFor(() => expect(apiClient.post).toHaveBeenCalledWith('/studies/study/chapters/chapter/variations', expect.objectContaining({ parentVariationId: 'parent', name: 'Alternativa' })))
  })
  it('edits the selected variation through its authorized route', async () => {
    const study = { id: 'study', title: 'Estudio propio', status: 'Active', chapters: [{ id: 'chapter', name: 'Capítulo', fen: 'fen', pgn: '*', orientation: 'white', sortOrder: 0, variations: [{ id: 'parent', parentVariationId: null, name: 'Principal', fen: 'fen', pgn: '1. e4', orientation: 'white', sortOrder: 0 }] }] }
    vi.mocked(apiClient.get).mockResolvedValue({ data: [study] }); vi.mocked(apiClient.put).mockResolvedValue({ data: study })
    renderPage()
    await screen.findByText('Estudio propio')
    fireEvent.change(screen.getByLabelText('Estudio'), { target: { value: 'study' } }); fireEvent.change(screen.getByLabelText('Capítulo'), { target: { value: 'chapter' } })
    fireEvent.click(screen.getByRole('button', { name: 'Editar' })); fireEvent.change(screen.getByLabelText('Nombre'), { target: { value: 'Principal corregida' } }); fireEvent.click(screen.getByRole('button', { name: 'Actualizar variante' }))
    await waitFor(() => expect(apiClient.put).toHaveBeenCalledWith('/studies/study/chapters/chapter/variations/parent', expect.objectContaining({ name: 'Principal corregida' })))
  })

  it('renders child lines as a nested tree and excludes descendants as a new parent while editing', async () => {
    const study = {
      id: 'study', title: 'Estudio propio', status: 'Active', chapters: [{
        id: 'chapter', name: 'Capítulo', fen: 'fen', pgn: '*', orientation: 'white', sortOrder: 0,
        variations: [
          { id: 'root', parentVariationId: null, name: 'Principal', fen: 'fen', pgn: '1. e4', orientation: 'white', sortOrder: 0 },
          { id: 'child', parentVariationId: 'root', name: 'Respuesta', fen: 'fen', pgn: '1... c5', orientation: 'black', sortOrder: 0 },
        ],
      }],
    }
    vi.mocked(apiClient.get).mockResolvedValue({ data: [study] })
    renderPage()
    await screen.findByText('Estudio propio')
    fireEvent.change(screen.getByLabelText('Estudio'), { target: { value: 'study' } })
    fireEvent.change(screen.getByLabelText('Capítulo'), { target: { value: 'chapter' } })

    const tree = screen.getByLabelText('Árbol de variantes')
    expect(tree.querySelector('.variation-tree-nested')).not.toBeNull()
    fireEvent.click(screen.getAllByRole('button', { name: 'Editar' })[0])
    expect(screen.getByLabelText('Línea padre')).not.toHaveTextContent('Principal')
    expect(screen.getByLabelText('Línea padre')).not.toHaveTextContent('Respuesta')
  })

  it('uses SAN from the visual board as the chapter variation PGN without replacing its initial FEN', async () => {
    const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
    const study = {
      id: 'study', title: 'Estudio propio', status: 'Active', chapters: [{
        id: 'chapter', name: 'Capítulo', fen: initialFen, pgn: '*', orientation: 'white', sortOrder: 0,
        variations: [{ id: 'root', parentVariationId: null, name: 'Principal', fen: initialFen, pgn: '*', orientation: 'white', sortOrder: 0 }],
      }],
    }
    vi.mocked(apiClient.get).mockResolvedValue({ data: [study] })
    renderPage()
    await screen.findByText('Estudio propio')
    fireEvent.change(screen.getByLabelText('Estudio'), { target: { value: 'study' } })
    fireEvent.change(screen.getByLabelText('Capítulo'), { target: { value: 'chapter' } })
    fireEvent.click(screen.getByRole('button', { name: 'Editar' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Peón blanco en e2' }))
    fireEvent.click(screen.getByRole('gridcell', { name: 'Casilla e4' }))
    await screen.findByRole('gridcell', { name: 'Peón blanco en e4' })
    fireEvent.click(screen.getByRole('button', { name: 'Usar línea del tablero' }))

    expect(screen.getByLabelText('PGN')).toHaveValue('e4')
    expect(screen.getByLabelText('FEN')).toHaveValue(initialFen)
  })
})
