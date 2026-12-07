import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { StudiesPage } from './StudiesPage'

const { feedback, get, put, remove } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn() },
  get: vi.fn(),
  put: vi.fn(),
  remove: vi.fn(),
}))
const authenticatedUser = { userId: 'owner-1', displayName: 'Autora' }

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, put, post: vi.fn(), delete: remove } }))
vi.mock('../app/hooks', () => ({ useAppSelector: () => authenticatedUser }))

afterEach(() => {
  feedback.error.mockReset()
  feedback.success.mockReset()
  get.mockReset()
  put.mockReset()
  remove.mockReset()
})

describe('StudiesPage', () => {
  it('archives and restores the owner study with its current configuration', async () => {
    const study = { id: 'study-1', title: 'Estudio público', description: 'Contenido preservado', visibility: 'Public', status: 'Active', createdAtUtc: '2026-11-03T00:00:00Z', chapters: [] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/studies/mine' ? [study] : path.startsWith('/studies/public/discover') ? { items: [study], page: 1, pageSize: 12, totalCount: 1 } : [study] }))
    put.mockResolvedValue({ data: { ...study, status: 'Archived' } })

    render(<MemoryRouter><StudiesPage /></MemoryRouter>)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Archivar' })).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Archivar' }))
    await waitFor(() => expect(put).toHaveBeenCalledWith('/studies/study-1', { title: 'Estudio público', description: 'Contenido preservado', visibility: 'Public', status: 'Archived' }))
    expect(feedback.success).toHaveBeenCalledWith('Estudio archivado', expect.stringContaining('catálogo público'))
  })

  it('searches the public catalog through the paged public endpoint', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path.startsWith('/studies/public/discover') ? { items: [], page: 1, pageSize: 12, totalCount: 0 } : [] }))
    render(<MemoryRouter initialEntries={['/estudios?estudio=study-1']}><StudiesPage /></MemoryRouter>)
    await waitFor(() => expect(get).toHaveBeenCalledWith('/studies/public/discover?page=1&pageSize=12'))
    fireEvent.click(screen.getByRole('tab', { name: /Públicos/i }))
    fireEvent.change(screen.getByRole('textbox', { name: 'Buscar estudios' }), { target: { value: 'Siciliana' } })
    fireEvent.click(screen.getByRole('button', { name: 'Buscar' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith('/studies/public/discover?page=1&pageSize=12&search=Siciliana'))
    expect(screen.getByText('No encontramos estudios con esa búsqueda')).toBeTruthy()
  })

  it('edits study metadata and removes a chapter through owner-only routes', async () => {
    const chapter = { id: 'chapter-1', name: 'Inicial', fen: 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1', pgn: '*', orientation: 'white', sortOrder: 0, variations: [] }
    const study = { id: 'study-1', title: 'Estudio privado', description: 'Borrador', visibility: 'Private', status: 'Active', createdAtUtc: '2026-11-03T00:00:00Z', chapters: [chapter] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/studies/mine' ? [study] : path.startsWith('/studies/public/discover') ? { items: [], page: 1, pageSize: 12, totalCount: 0 } : [] }))
    put.mockResolvedValue({ data: study }); remove.mockResolvedValue({ data: study })
    render(<MemoryRouter initialEntries={['/estudios?estudio=study-1']}><StudiesPage /></MemoryRouter>)
    fireEvent.click(await screen.findByRole('button', { name: 'Información' }))
    await screen.findByRole('button', { name: 'Editar estudio' })
    fireEvent.click(screen.getByRole('button', { name: 'Editar estudio' }))
    fireEvent.change(screen.getByRole('textbox', { name: 'Título de Estudio privado' }), { target: { value: 'Estudio publicado' } })
    fireEvent.change(screen.getByRole('combobox', { name: 'Visibilidad de Estudio privado' }), { target: { value: 'Public' } })
    fireEvent.click(screen.getByRole('button', { name: 'Guardar estudio' }))
    await waitFor(() => expect(put).toHaveBeenCalledWith('/studies/study-1', expect.objectContaining({ title: 'Estudio publicado', visibility: 'Public', status: 'Active' })))
    fireEvent.click(screen.getByRole('button', { name: 'Capítulos 1' }))
    fireEvent.click(screen.getByRole('button', { name: 'Eliminar' }))
    await waitFor(() => expect(remove).toHaveBeenCalledWith('/studies/study-1/chapters/chapter-1'))
  })

  it('opens the chapter editor in a modal from the study action', async () => {
    const study = { id: 'study-1', title: 'Estudio privado', description: 'Borrador', visibility: 'Private', status: 'Active', createdAtUtc: '2026-11-03T00:00:00Z', chapters: [] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/studies/mine' ? [study] : path.startsWith('/studies/public/discover') ? { items: [], page: 1, pageSize: 12, totalCount: 0 } : [] }))

    render(<MemoryRouter initialEntries={['/estudios?estudio=study-1']}><StudiesPage /></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: /agregar capítulo/i }))
    expect(screen.getByRole('dialog', { name: 'Agregar capítulo' })).toBeTruthy()
    expect(screen.getByRole('textbox', { name: /nombre del capítulo/i })).toBeTruthy()
  })

  it('keeps server matches found by user name in the collaborator results', async () => {
    const study = { id: 'study-1', title: 'Estudio privado', description: 'Borrador', visibility: 'Private', status: 'Active', createdAtUtc: '2026-11-03T00:00:00Z', chapters: [] }
    get.mockImplementation((path: string) => {
      if (path === '/studies/mine') return Promise.resolve({ data: [study] })
      if (path.startsWith('/studies/public/discover')) return Promise.resolve({ data: { items: [], page: 1, pageSize: 12, totalCount: 0 } })
      if (path === '/studies/study-1/guests') return Promise.resolve({ data: [] })
      if (path === '/game-challenges/players?search=usuario.prueba') return Promise.resolve({ data: [{ userId: 'guest-1', displayName: 'Nombre no coincidente' }] })
      return Promise.resolve({ data: [] })
    })

    render(<MemoryRouter initialEntries={['/estudios?estudio=study-1']}><StudiesPage /></MemoryRouter>)

    fireEvent.click(await screen.findByRole('button', { name: 'Colaboradores' }))
    fireEvent.click(screen.getByRole('button', { name: /invitar colaborador/i }))
    const dialog = screen.getByRole('dialog', { name: /invitar colaborador/i })
    expect(dialog.parentElement).toBe(document.body)
    expect(document.body.style.overflow).toBe('hidden')
    fireEvent.change(screen.getByRole('textbox', { name: /buscar usuario para estudio privado/i }), { target: { value: 'usuario.prueba' } })

    await waitFor(() => expect(get).toHaveBeenCalledWith('/game-challenges/players?search=usuario.prueba'))
    expect(await screen.findByRole('button', { name: /Nombre no coincidente/i })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Cerrar invitación' }))
    expect(document.body.style.overflow).toBe('')
  })
})
