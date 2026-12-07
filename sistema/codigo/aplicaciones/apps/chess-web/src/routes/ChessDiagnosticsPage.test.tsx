import { fireEvent, render, screen } from '@testing-library/react'
import { Provider } from 'react-redux'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { store } from '../app/store'
import { FeedbackProvider } from '../components/FeedbackDialog'
import { ChessDiagnosticsPage } from './ChessDiagnosticsPage'

vi.mock('../features/chess/SharedChessBoard', () => ({ SharedChessBoard: ({ orientation }: { orientation: string }) => <div data-testid="diagnostic-board">Orientación {orientation}</div> }))

function renderPage() {
  return render(<MemoryRouter><Provider store={store}><FeedbackProvider><ChessDiagnosticsPage /></FeedbackProvider></Provider></MemoryRouter>)
}

describe('ChessDiagnosticsPage', () => {
  it('loads a local FEN/PGN diagnostic without creating a game', () => {
    renderPage()
    fireEvent.change(screen.getByRole('textbox', { name: 'FEN inicial de prueba' }), { target: { value: 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1' } })
    fireEvent.change(screen.getByRole('textbox', { name: 'PGN de prueba' }), { target: { value: '' } })
    fireEvent.click(screen.getByRole('button', { name: 'Cargar FEN/PGN' }))

    expect(screen.getByTestId('diagnostic-board').textContent).toContain('Orientación w')
    expect(screen.getByText('Posición inicial · 1/1')).toBeTruthy()
    expect(screen.getByText('Datos de diagnóstico')).toBeTruthy()
  })

  it('simulates local and external rating inputs without a remote player lookup', () => {
    renderPage()
    fireEvent.click(screen.getByRole('tab', { name: 'Elo local' }))
    fireEvent.change(screen.getByRole('spinbutton', { name: 'Rating del jugador' }), { target: { value: '1600' } })
    fireEvent.change(screen.getByRole('spinbutton', { name: 'Rating rival' }), { target: { value: '1400' } })
    expect(screen.getByText('Cambio de rating')).toBeTruthy()
    expect(screen.getByText('Nueva volatilidad')).toBeTruthy()
    fireEvent.click(screen.getByRole('tab', { name: 'Elo externo' }))
    expect(screen.getByText(/no consulta ni sincroniza proveedores/i)).toBeTruthy()
  })
})
