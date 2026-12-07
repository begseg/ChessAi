import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LessonDetailPage } from './LessonDetailPage'

const { get, feedback } = vi.hoisted(() => ({ get: vi.fn(), feedback: { error: vi.fn() } }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../features/chess/SharedChessBoard', () => ({ SharedChessBoard: ({ game, onSquareSelect }: { game: { fen: () => string }; onSquareSelect?: (square: 'd2' | 'd5') => void }) => <div data-testid="lesson-detail-board" data-fen={game.fen()}><button type="button" onClick={() => onSquareSelect?.('d2')}>Seleccionar torre d2</button><button type="button" onClick={() => onSquareSelect?.('d5')}>Mover torre a d5</button></div> }))

const category = { id: 'category-1', code: 'MOV', name: 'Movimiento de la Torre', description: 'Bases', sortOrder: 0 }
const lesson = { id: 'lesson-1', categoryId: 'category-1', categoryName: 'Movimiento de la Torre', code: 'LEC-11', name: 'Captura con la torre', description: 'Debes capturar todas las piezas', fen: '8/1p4n1/8/3p2b1/8/5p2/3R4/1b3n2 w - - 0 1', maximumMoves: 10 }

afterEach(() => { get.mockReset(); feedback.error.mockClear() })

describe('LessonDetailPage', () => {
  it('uses the legacy LessonDetail composition and accepts a partial pedagogical FEN', async () => {
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: [category] }) : Promise.resolve({ data: [lesson] }))
    render(<MemoryRouter initialEntries={['/aprender/lecciones/lesson-1']}><Routes><Route path="/aprender/lecciones/:lessonId" element={<LessonDetailPage />} /></Routes></MemoryRouter>)

    expect((await screen.findAllByRole('heading', { name: 'Captura con la torre' })).length).toBe(2)
    expect(screen.getByText('Movimiento de la Torre')).toBeTruthy()
    expect(screen.getByText('Lección 1 de 1')).toBeTruthy()
    expect(await screen.findByTestId('lesson-detail-board')).toBeTruthy()
    expect(screen.queryByRole('alert')).toBeNull()
    expect(screen.getByText(/Movimientos: 0 \/ 10/)).toBeTruthy()
    expect(screen.getByRole('button', { name: /Reintentar posición/i })).toBeTruthy()
  })

  it('keeps a lesson playable when legacy data has no movement cap', async () => {
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: [category] }) : Promise.resolve({ data: [{ ...lesson, maximumMoves: 0 }] }))
    render(<MemoryRouter initialEntries={['/aprender/lecciones/lesson-1']}><Routes><Route path="/aprender/lecciones/:lessonId" element={<LessonDetailPage />} /></Routes></MemoryRouter>)

    expect(await screen.findByText(/Movimientos: 0/)).toBeTruthy()
    expect(screen.getByText(/sin límite/i)).toBeTruthy()
    expect(await screen.findByTestId('lesson-detail-board')).toBeTruthy()
  })

  it('moves the selected piece when the legal destination is chosen with a second click', async () => {
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: [category] }) : Promise.resolve({ data: [lesson] }))
    render(<MemoryRouter initialEntries={['/aprender/lecciones/lesson-1']}><Routes><Route path="/aprender/lecciones/:lessonId" element={<LessonDetailPage />} /></Routes></MemoryRouter>)

    await screen.findByTestId('lesson-detail-board')
    fireEvent.click(screen.getByRole('button', { name: 'Seleccionar torre d2' }))
    fireEvent.click(screen.getByRole('button', { name: 'Mover torre a d5' }))

    expect(await screen.findByText('Movimiento Rxd5 registrado.')).toBeTruthy()
    expect(screen.getByTestId('lesson-detail-board')).toHaveAttribute('data-fen', expect.stringContaining('3R2b1'))
  })
})
