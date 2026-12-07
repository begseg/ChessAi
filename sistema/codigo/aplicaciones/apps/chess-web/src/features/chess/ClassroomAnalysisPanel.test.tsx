import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

const stockfish = vi.hoisted(() => ({
  analyzeClassroom: vi.fn(),
  construct: vi.fn(),
  dispose: vi.fn(),
}))

vi.mock('./stockfishEngine', () => ({
  StockfishEngine: class {
    constructor() { stockfish.construct() }
    analyzeClassroom(fen: string) { return stockfish.analyzeClassroom(fen) }
    dispose() { stockfish.dispose() }
  },
}))

import { ClassroomAnalysisPanel } from './ClassroomAnalysisPanel'

const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
const nextFen = 'rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq - 0 1'

describe('ClassroomAnalysisPanel', () => {
  beforeEach(() => {
    vi.useFakeTimers()
    stockfish.analyzeClassroom.mockReset().mockResolvedValue({
      evaluator: 'Stockfish 19 Lite',
      depth: 16,
      lines: [
        { evaluation: '+0.31', tone: 'positive', san: 'e4', continuation: 'e5 Nf3 Nc6 Bb5' },
        { evaluation: '+0.20', tone: 'positive', san: 'd4', continuation: 'd5 c4 e6 Nc3' },
        { evaluation: '0.00', tone: 'neutral', san: 'Nf3', continuation: 'd5 d4 Nf6 c4' },
      ],
    })
  })

  afterEach(() => vi.useRealTimers())

  it('starts immediately, renders three legacy lines and restarts after the 300 ms navigation debounce', async () => {
    const view = render(<ClassroomAnalysisPanel fen={initialFen} />)

    await act(async () => {
      await vi.advanceTimersByTimeAsync(0)
      await Promise.resolve()
    })
    expect(stockfish.analyzeClassroom).toHaveBeenCalledWith(initialFen)
    expect(screen.getByText('Stockfish 19 Lite · Profundidad: 16')).toBeInTheDocument()
    expect(screen.getAllByText(/^\+0\.|0\.00$/)).toHaveLength(3)

    view.rerender(<ClassroomAnalysisPanel fen={nextFen} />)
    expect(stockfish.dispose).toHaveBeenCalledTimes(1)
    await act(() => vi.advanceTimersByTimeAsync(299))
    expect(stockfish.analyzeClassroom).toHaveBeenCalledTimes(1)
    await act(() => vi.advanceTimersByTimeAsync(1))
    expect(stockfish.analyzeClassroom).toHaveBeenLastCalledWith(nextFen)
  })

  it('does not create Stockfish for a terminal position', () => {
    render(<ClassroomAnalysisPanel fen="7k/6Q1/6K1/8/8/8/8/8 b - - 0 1" />)

    expect(screen.getByText('Jaque mate. No hay jugadas legales.')).toBeInTheDocument()
    expect(stockfish.construct).not.toHaveBeenCalled()
  })

  it('shows an explicit position evaluation when requested by a replay', async () => {
    render(<ClassroomAnalysisPanel fen={initialFen} showPositionEvaluation />)

    await act(async () => {
      await vi.advanceTimersByTimeAsync(0)
      await Promise.resolve()
    })

    const evaluation = screen.getByLabelText('Evaluación de la posición')
    expect(evaluation).toHaveTextContent('Evaluación de la posición')
    expect(evaluation).toHaveTextContent('+0.31')
    expect(evaluation).toHaveTextContent('favorece a blancas')
  })
})
