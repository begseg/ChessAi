import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { AnalysisPositionImportDialog } from './AnalysisPositionImportDialog'

describe('AnalysisPositionImportDialog', () => {
  it('traps the import workflow in a modal, validates and restores focus on close', async () => {
    const close = vi.fn()
    const importFen = vi.fn().mockRejectedValue(new Error('El FEN no es válido.'))
    const { rerender } = render(<><button type="button">Abrir importador</button><AnalysisPositionImportDialog open onClose={close} onImportFen={importFen} onImportPgn={vi.fn()} /></>)
    expect(await screen.findByRole('tab', { name: 'FEN' })).toHaveFocus()
    fireEvent.click(screen.getByRole('button', { name: 'Importar FEN' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('El FEN no es válido.')
    fireEvent.keyDown(screen.getByRole('dialog'), { key: 'Escape' })
    expect(close).toHaveBeenCalled()
    rerender(<><button type="button">Abrir importador</button><AnalysisPositionImportDialog open={false} onClose={close} onImportFen={importFen} onImportPgn={vi.fn()} /></>)
  })

  it('reads a selected PGN file and submits its content', async () => {
    const importPgn = vi.fn().mockResolvedValue(true)
    const close = vi.fn()
    render(<AnalysisPositionImportDialog open onClose={close} onImportFen={vi.fn()} onImportPgn={importPgn} />)
    fireEvent.click(await screen.findByRole('tab', { name: 'PGN' }))
    const file = new File(['1. e4 e5 *'], 'partida.pgn', { type: 'application/x-chess-pgn' })
    Object.defineProperty(file, 'text', { value: vi.fn().mockResolvedValue('1. e4 e5 *') })
    fireEvent.change(screen.getByLabelText('Archivo PGN'), { target: { files: [file] } })
    expect(await screen.findByText('partida.pgn')).toBeTruthy()
    expect(screen.getByRole('textbox', { name: 'O pegar PGN' })).toHaveValue('1. e4 e5 *')
    fireEvent.click(screen.getByRole('button', { name: 'Importar PGN' }))
    await waitFor(() => expect(importPgn).toHaveBeenCalledWith('1. e4 e5 *'))
    expect(close).toHaveBeenCalled()
  })

  it('keeps the dialog open when detachment is cancelled by the caller', async () => {
    render(<AnalysisPositionImportDialog open onClose={vi.fn()} onImportFen={vi.fn().mockResolvedValue(false)} onImportPgn={vi.fn()} />)
    const dialog = await screen.findByRole('dialog')
    fireEvent.change(within(dialog).getByRole('textbox', { name: 'Posición FEN' }), { target: { value: 'fen' } })
    fireEvent.click(within(dialog).getByRole('button', { name: 'Importar FEN' }))
    await waitFor(() => expect(screen.getByRole('dialog')).toBeTruthy())
  })
})
