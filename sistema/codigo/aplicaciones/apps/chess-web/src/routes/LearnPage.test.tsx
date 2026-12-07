import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LearnPage } from './LearnPage'

const { get, feedback } = vi.hoisted(() => ({ get: vi.fn(), feedback: { error: vi.fn() } }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))
vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))

const category = { id: 'category-1', code: 'BAS', name: 'Fundamentos', description: 'Bases', iconUrl: null, audioUrl: null, sortOrder: 0 }
const lessons = [
  { id: 'lesson-1', categoryId: 'category-1', categoryName: 'Fundamentos', code: 'BAS-01', name: 'El tablero', description: 'Conoce las casillas.', fen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', maximumMoves: 4 },
  { id: 'lesson-2', categoryId: 'category-1', categoryName: 'Fundamentos', code: 'BAS-02', name: 'Los peones', description: 'Aprende el avance.', fen: 'rnbqkbnr/pppppppp/8/8/8/8/8/PPPPPPPP w KQkq - 0 1', maximumMoves: 2 },
]

afterEach(() => { get.mockReset(); feedback.error.mockClear(); localStorage.clear() })

describe('LearnPage', () => {
  it('organizes lessons beneath the active legacy-style category and links to its dedicated detail workspace', async () => {
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: [category] }) : Promise.resolve({ data: lessons }))
    render(<MemoryRouter><LearnPage /></MemoryRouter>)

    expect(await screen.findByRole('button', { name: /Fundamentos/i })).toBeTruthy()
    expect(screen.getByRole('heading', { name: 'Fundamentos' })).toBeTruthy()
    const lessonLink = screen.getByRole('link', { name: /El tablero/i })
    expect(lessonLink.getAttribute('href')).toBe('/aprender/lecciones/lesson-1')
  })

  it('filters lessons locally without requesting content outside the authorized catalog', async () => {
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: [category] }) : Promise.resolve({ data: lessons }))
    render(<MemoryRouter><LearnPage /></MemoryRouter>)
    await screen.findByRole('heading', { name: 'Fundamentos' })
    fireEvent.change(screen.getByRole('textbox', { name: 'Buscar lecciones' }), { target: { value: 'peones' } })
    expect(screen.getByRole('link', { name: /Los peones/i })).toBeTruthy()
    expect(screen.queryByRole('link', { name: /El tablero/i })).toBeNull()
    await waitFor(() => expect(get).toHaveBeenCalledTimes(2))
  })

  it('paginates the category catalogue as the legacy workspace does', async () => {
    const categoryCatalog = Array.from({ length: 6 }, (_, index) => ({ ...category, id: `category-${index + 1}`, name: `Categoría ${index + 1}` }))
    get.mockImplementation((path: string) => path === '/public/lesson-categories' ? Promise.resolve({ data: categoryCatalog }) : Promise.resolve({ data: lessons }))
    render(<MemoryRouter><LearnPage /></MemoryRouter>)

    expect(await screen.findByRole('button', { name: /Categoría 1/i })).toBeTruthy()
    expect(screen.queryByRole('button', { name: /Categoría 6/i })).toBeNull()
    fireEvent.click(screen.getByRole('button', { name: 'Siguiente' }))
    expect(screen.getByRole('button', { name: /Categoría 6/i })).toBeTruthy()
  })

})
