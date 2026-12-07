import { useRef, useState, type FormEvent, type ReactNode } from 'react'
import { useFeedback } from './FeedbackDialog'

type BackofficeEditorFormProps = {
  eyebrow: string
  title: string
  description: string
  submitLabel: string
  onSubmit: (event: FormEvent<HTMLFormElement>) => void | Promise<void>
  onCancel: () => void
  children: ReactNode
}

/**
 * Shared editor shell for backoffice records. It retains the useful parts of
 * the legacy Edit contract: native required/type validation, focus on the
 * first invalid field and an explicit confirmation before discarding edits.
 */
export function BackofficeEditorForm({ eyebrow, title, description, submitLabel, onSubmit, onCancel, children }: BackofficeEditorFormProps) {
  const feedback = useFeedback()
  const formRef = useRef<HTMLFormElement>(null)
  const submittingRef = useRef(false)
  const [dirty, setDirty] = useState(false)
  const [submitting, setSubmitting] = useState(false)

  const validateAndSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = formRef.current
    if (form && !form.checkValidity()) {
      const firstInvalid = Array.from(form.elements).find((element): element is HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement =>
        element instanceof HTMLInputElement || element instanceof HTMLSelectElement || element instanceof HTMLTextAreaElement
          ? !element.disabled && !element.validity.valid
          : false,
      )
      firstInvalid?.focus()
      form.reportValidity()
      feedback.validation('Datos inconsistentes', 'Revisa los campos obligatorios y los formatos señalados antes de guardar.')
      return
    }
    // State is rendered asynchronously.  Keep a synchronous guard as well so
    // two quick clicks cannot submit the same administrative change twice.
    if (submittingRef.current) return
    submittingRef.current = true
    setSubmitting(true)
    try {
      await onSubmit(event)
      setDirty(false)
    } finally {
      submittingRef.current = false
      setSubmitting(false)
    }
  }

  const cancel = async () => {
    if (dirty && !await feedback.confirm('Cambios sin guardar', 'Hay cambios que todavía no se han guardado. ¿Deseas descartarlos?', { confirmLabel: 'Descartar cambios' })) return
    onCancel()
  }

  return <form ref={formRef} className="catalog-form backoffice-editor-form" onSubmit={event => void validateAndSubmit(event)} onChange={() => setDirty(true)} noValidate>
    <header className="record-editor-heading">
      <div><span>{eyebrow}</span><h2>{title}</h2><p>{description}</p></div>
      <button type="button" disabled={submitting} className="button button-small button-ghost" onClick={() => void cancel()}>Cancelar</button>
    </header>
    <div className="backoffice-editor-fields">{children}</div>
    <div className="record-editor-actions">
      <button type="button" disabled={submitting} className="button button-ghost" onClick={() => void cancel()}>Cancelar</button>
      <button disabled={submitting} className="button button-green" type="submit">{submitting ? 'Guardando…' : submitLabel}</button>
    </div>
  </form>
}

type BackofficeFormSectionProps = { title: string; description?: string; children: ReactNode }

export function BackofficeFormSection({ title, description, children }: BackofficeFormSectionProps) {
  return <fieldset className="backoffice-form-section">
    <legend>{title}</legend>{description && <p>{description}</p>}
    <div className="backoffice-form-section-fields">{children}</div>
  </fieldset>
}

export function BackofficeReadOnlyField({ label, value, helper }: { label: string; value: ReactNode; helper?: string }) {
  return <div className="backoffice-readonly-field"><span>{label}</span><output>{value || 'No registrado'}</output>{helper && <small>{helper}</small>}</div>
}
