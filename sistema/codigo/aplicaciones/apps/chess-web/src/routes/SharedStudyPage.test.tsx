import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { SharedStudyPage } from './SharedStudyPage'

const { get } = vi.hoisted(() => ({ get: vi.fn() }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get } }))
vi.mock('../features/chess/SharedChessBoard', () => ({ SharedChessBoard: ({ title, orientation }: { title: string; orientation: string }) => <div data-testid="study-board">{title} · {orientation}</div> }))

describe('SharedStudyPage', () => {
  it('shows the same safe unavailable state for an invalid, expired or revoked token', async () => {
    get.mockRejectedValueOnce(new Error('not found'))
    render(<MemoryRouter initialEntries={['/estudios/compartido/token-no-valido']}><Routes><Route path="/estudios/compartido/:token" element={<SharedStudyPage />} /></Routes></MemoryRouter>)
    expect(await screen.findByRole('heading', { name: 'Enlace no disponible' })).toBeInTheDocument()
    expect(screen.getByText(/inválido, venció o fue revocado/i)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Volver a Estudios' })).toHaveAttribute('href', '/estudios')
  })

  it('keeps a shared study read-only while allowing chapter navigation and analysis', async () => {
    get.mockResolvedValue({ data: {
      title: 'Finales compartidos', description: 'Dos posiciones', chapters: [
        { id: 'one', name: 'Oposición', fen: '8/8/8/8/8/8/4K3/6k1 w - - 0 1', pgn: '*', orientation: 'white', sortOrder: 2 },
        { id: 'two', name: 'Peón pasado', fen: '8/8/8/8/8/8/4K3/6k1 b - - 0 1', pgn: '1... Kf1', orientation: 'black', sortOrder: 1 },
      ],
    } })
    render(<MemoryRouter initialEntries={['/estudios/compartido/token-seguro']}><Routes><Route path="/estudios/compartido/:token" element={<SharedStudyPage />} /></Routes></MemoryRouter>)
    await screen.findByText('Peón pasado')
    expect(screen.getByTestId('study-board')).toHaveTextContent('Posición de Peón pasado')
    fireEvent.click(screen.getByRole('button', { name: '2. Oposición' }))
    await waitFor(() => expect(screen.getByTestId('study-board')).toHaveTextContent('Posición de Oposición'))
    expect(screen.getByTestId('study-board')).toHaveTextContent('· w')
    fireEvent.click(screen.getByRole('button', { name: 'Girar tablero' }))
    expect(screen.getByTestId('study-board')).toHaveTextContent('· b')
    expect(screen.getByRole('link', { name: 'Analizar esta posición' }).getAttribute('href')).toContain('/estudios/analizar?fen=')
    expect(screen.getByRole('link', { name: 'Analizar esta posición' }).getAttribute('href')).toContain('source=study')
    expect(screen.getByRole('link', { name: 'Analizar esta posición' }).getAttribute('href')).toContain('returnTo=%2Festudios%2Fcompartido%2Ftoken-seguro')
    expect(screen.queryByRole('button', { name: /guardar|editar/i })).toBeNull()
  })
})
