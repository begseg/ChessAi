import { fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { LandingPage, studyPosition } from './LandingPage'

const { authState } = vi.hoisted(() => ({ authState: { user: null as { displayName: string } | null } }))
vi.mock('../app/hooks', () => ({ useAppSelector: (selector: (state: { auth: { user: unknown } }) => unknown) => selector({ auth: authState }) }))

describe('LandingPage', () => {
  it('preserves the approved ChessLandingPlay primary journey', async () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    expect(screen.getByRole('heading', { name: /Juega, aprende y compite en ajedrez online/i })).toBeInTheDocument()
    expect(document.title).toBe('Juega, aprende y compite en ajedrez | ChessFace')
    expect(screen.getByRole('link', { name: /Jugar ahora/i })).toHaveAttribute('href', '/login?returnUrl=%2Fjugar')
    expect(screen.getByRole('link', { name: /Explorar torneos/i })).toHaveAttribute('href', '#torneos')
    expect(screen.getAllByText('100+')).toHaveLength(2)
    expect(screen.getByText('50+')).toBeInTheDocument()
    expect(screen.getByText('Partidas hoy')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Ver todo' })).toHaveAttribute('href', '/ranking')
    expect(screen.getByText('Jugador Elite')).toBeInTheDocument()
    expect(screen.getByText('2884')).toBeInTheDocument()
    expect(screen.getByText('Torneo Arena')).toBeInTheDocument()
    expect(screen.getByText('1,200')).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /Un camino de aprendizaje diseñado para ti/i })).toBeInTheDocument()
    expect(screen.getByRole('heading', { name: /Compite y alcanza la cima/i })).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Crear mi academia/i })).toHaveAttribute('href', '/registro')
    expect(screen.getByRole('link', { name: /Regístrate gratis/i })).toHaveAttribute('href', '/registro')
    const brand = screen.getByRole('link', { name: 'ChessFace' })
    expect(brand).toHaveAttribute('href', '#home')
    expect(brand.querySelector('img[src="/assets/brand/chessface-original.png"]')).toBeInTheDocument()
  })

  it('preserves the decorative tactical position declared by the legacy landing template', () => {
    expect(studyPosition).toHaveLength(64)
    expect(studyPosition.slice(32, 40)).toEqual(['', '', '♕', '', '♗', '', '', ''])
    expect(studyPosition.slice(56, 64)).toEqual(['♖', '♘', '♗', '♕', '♔', '', '', '♖'])
  })

  it('preserves the two final CTA chess pieces from the legacy template', () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    expect(document.querySelector('.cf-piece-left')).toHaveTextContent('♔')
    expect(document.querySelector('.cf-piece-right')).toHaveTextContent('♚')
  })

  it('moves focus to the approved tournament section from the hero CTA', () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    const tournaments = document.getElementById('torneos') as HTMLElement
    fireEvent.click(screen.getByRole('link', { name: /Explorar torneos/i }))

    expect(window.location.hash).toBe('#torneos')
    expect(tournaments).toHaveFocus()
    window.history.replaceState(null, '', '/')
  })

  it('restaura la transición de entrada declarada por ChessLandingPlay', () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    expect(document.querySelectorAll('.xt-ef-bot-top')).toHaveLength(2)
  })

  it('conserva el gate de sesión de verificarInicio para todos los CTA de aplicación', () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    expect(screen.getAllByRole('link', { name: 'Saber más →' })[0]).toHaveAttribute('href', '/login?returnUrl=%2Fjugar')
    expect(screen.getByRole('link', { name: 'Resolver reto' })).toHaveAttribute('href', '/login?returnUrl=%2Fentrenar')
    expect(screen.getByRole('link', { name: /Ver todos los torneos/i })).toHaveAttribute('href', '/login?returnUrl=%2Ftorneos')
    expect(screen.getByRole('link', { name: /Ver calendario/i })).toHaveAttribute('href', '/login?returnUrl=%2Ftorneos')
  })

  it('conserva el ranking, eventos y piezas finales declarados por el template legacy', () => {
    render(<MemoryRouter><LandingPage /></MemoryRouter>)

    expect(screen.getByText('Maestro Blitz')).toBeInTheDocument()
    expect(screen.getByText('Arena Blitz')).toBeInTheDocument()
    expect(screen.getByText('Hoy, 18:00')).toBeInTheDocument()
    expect(document.querySelector('.cf-piece-right')).toHaveTextContent('♚')
  })

  it('redirige una sesión activa al inicio autenticado, como ChessInicio en legacy', () => {
    authState.user = { displayName: 'Ana' }
    render(<MemoryRouter initialEntries={['/']}><Routes><Route path="/" element={<LandingPage />} /><Route path="/inicio" element={<p>Inicio autenticado</p>} /></Routes></MemoryRouter>)

    expect(screen.getByText('Inicio autenticado')).toBeInTheDocument()
    authState.user = null
  })
})
