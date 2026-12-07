import { act, fireEvent, render, screen, waitFor } from '@testing-library/react'
import { useState } from 'react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { FeedbackProvider, useFeedback } from './FeedbackDialog'

function FeedbackTrigger() {
  const feedback = useFeedback()
  return <button type="button" onClick={() => feedback.success('Guardado', 'Los cambios se realizaron correctamente.')}>Mostrar confirmación</button>
}

function FeedbackContractTrigger() {
  const feedback = useFeedback()
  const [answer, setAnswer] = useState('')
  const [stopLoading, setStopLoading] = useState<(() => void) | null>(null)
  return <>
    <button type="button" onClick={() => { feedback.error('Error de prueba', 'Primer mensaje'); feedback.warning('Advertencia de prueba', 'Segundo mensaje') }}>Encolar avisos</button>
    <button type="button" onClick={() => feedback.validation('Datos inconsistentes', 'Completa los campos obligatorios.')}>Mostrar validación</button>
    <button type="button" onClick={() => { void feedback.confirm('Eliminar registro', 'Esta acción no se puede deshacer.', { confirmLabel: 'Eliminar', cancelLabel: 'Conservar' }).then((confirmed) => setAnswer(String(confirmed))) }}>Confirmar eliminación</button>
    <button type="button" onClick={() => setStopLoading(() => feedback.loading('Guardando cambios', 'No cierres esta ventana.'))}>Mostrar carga</button>
    <button type="button" onClick={() => stopLoading?.()} disabled={!stopLoading}>Cerrar carga</button>
    <output aria-label="Resultado de confirmación">{answer}</output>
  </>
}

describe('FeedbackDialog', () => {
  afterEach(() => vi.useRealTimers())

  it('muestra éxito temporal y respeta el bloqueo global de Escape y backdrop de SweetAlert', async () => {
    vi.useFakeTimers()
    render(<FeedbackProvider><FeedbackTrigger /></FeedbackProvider>)

    const trigger = screen.getByRole('button', { name: 'Mostrar confirmación' })
    trigger.focus()
    fireEvent.click(trigger)

    expect(screen.getByRole('alertdialog')).toHaveTextContent('Guardado')
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Los cambios se realizaron correctamente.')
    const dialog = screen.getByRole('alertdialog')
    expect(dialog).toHaveFocus()
    expect(screen.queryByRole('button', { name: 'Aceptar' })).not.toBeInTheDocument()

    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()
    fireEvent.mouseDown(screen.getByRole('presentation'))
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()
    act(() => vi.advanceTimersByTime(1999))
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()
    act(() => vi.advanceTimersByTime(1))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Mostrar confirmación' })).toHaveFocus()
  })

  it('serializa avisos y conserva confirmación, cancelación, foco y bloqueo global', async () => {
    render(<FeedbackProvider><FeedbackContractTrigger /></FeedbackProvider>)

    fireEvent.click(screen.getByRole('button', { name: 'Encolar avisos' }))
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Error de prueba')
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))
    expect(screen.getByRole('alertdialog')).toHaveTextContent('Advertencia de prueba')
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))

    fireEvent.click(screen.getByRole('button', { name: 'Confirmar eliminación' }))
    expect(screen.getByRole('dialog')).toHaveTextContent('Eliminar registro')
    const confirm = screen.getByRole('button', { name: 'Eliminar' })
    const cancel = screen.getByRole('button', { name: 'Conservar' })
    expect(confirm).toHaveFocus()
    fireEvent.keyDown(confirm, { key: 'Tab' })
    expect(cancel).toHaveFocus()
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.getByRole('dialog')).toBeInTheDocument()
    fireEvent.mouseDown(screen.getByRole('presentation'))
    expect(screen.getByRole('dialog')).toBeInTheDocument()
    fireEvent.click(cancel)
    await waitFor(() => expect(screen.getByLabelText('Resultado de confirmación')).toHaveTextContent('false'))
  })

  it('bloquea Escape durante carga hasta que el flujo la cierre explícitamente', () => {
    render(<FeedbackProvider><FeedbackContractTrigger /></FeedbackProvider>)
    fireEvent.click(screen.getByRole('button', { name: 'Mostrar carga' }))
    const dialog = screen.getByRole('dialog')
    expect(dialog).toHaveTextContent('Guardando cambios')
    expect(dialog).toHaveAttribute('aria-busy', 'true')
    expect(screen.queryByRole('button', { name: 'Aceptar' })).not.toBeInTheDocument()
    fireEvent.keyDown(dialog, { key: 'Escape' })
    expect(screen.getByRole('dialog')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Cerrar carga' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('distingue la validación del error técnico y bloquea el scroll mientras el modal está abierto', () => {
    render(<FeedbackProvider><FeedbackContractTrigger /></FeedbackProvider>)

    fireEvent.click(screen.getByRole('button', { name: 'Mostrar validación' }))
    const dialog = screen.getByRole('alertdialog')
    expect(dialog).toHaveClass('feedback-dialog-validation')
    expect(dialog).toHaveAttribute('aria-live', 'assertive')
    expect(document.body.style.overflow).toBe('hidden')
    fireEvent.keyDown(document, { key: 'Escape' })
    expect(screen.getByRole('alertdialog')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Aceptar' })).toHaveClass('button-gold')
    fireEvent.click(screen.getByRole('button', { name: 'Aceptar' }))
    expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument()
    expect(document.body.style.overflow).toBe('')
  })
})
