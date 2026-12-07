import { describe, expect, it, vi } from 'vitest'
import { fireEvent, render, screen } from '@testing-library/react'
import { BackofficeEditorForm } from './BackofficeEditorForm'
import { FeedbackProvider } from './FeedbackDialog'

describe('BackofficeEditorForm', () => {
  it('does not submit an incomplete record and identifies the validation error', async () => {
    const save = vi.fn()
    render(<FeedbackProvider><BackofficeEditorForm eyebrow="Nuevo" title="Bot" description="Datos" submitLabel="Guardar" onSubmit={save} onCancel={() => undefined}>
      <label>Nombre<input required aria-label="Nombre" /></label>
    </BackofficeEditorForm></FeedbackProvider>)

    fireEvent.click(screen.getByRole('button', { name: 'Guardar' }))

    expect(save).not.toHaveBeenCalled()
    expect(await screen.findByRole('alertdialog')).toHaveTextContent('Datos inconsistentes')
    expect(screen.getByLabelText('Nombre')).toBeInvalid()
  })

  it('submits an administrative record only once while the save is pending', async () => {
    let finishSave: (() => void) | undefined
    const save = vi.fn(() => new Promise<void>(resolve => { finishSave = resolve }))
    render(<FeedbackProvider><BackofficeEditorForm eyebrow="Edición" title="Bot" description="Datos" submitLabel="Guardar" onSubmit={save} onCancel={() => undefined}>
      <label>Nombre<input required aria-label="Nombre" defaultValue="Centinela" /></label>
    </BackofficeEditorForm></FeedbackProvider>)

    const button = screen.getByRole('button', { name: 'Guardar' })
    fireEvent.click(button)
    fireEvent.click(button)

    expect(save).toHaveBeenCalledTimes(1)
    expect(screen.getByRole('button', { name: 'Guardando…' })).toBeDisabled()
    finishSave?.()
  })
})
