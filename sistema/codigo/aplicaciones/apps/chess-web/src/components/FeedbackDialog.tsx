import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'

type FeedbackKind = 'success' | 'error' | 'info' | 'warning' | 'validation' | 'question' | 'loading'
type Feedback = { id: number; kind: FeedbackKind; title: string; message: string; confirmLabel?: string; cancelLabel?: string; durationMs?: number; resolve?: (confirmed: boolean) => void }
type ConfirmOptions = { confirmLabel?: string; cancelLabel?: string }
type FeedbackContextValue = {
  success: (title: string, message: string, durationMs?: number) => void
  error: (title: string, message: string) => void
  info: (title: string, message: string) => void
  warning: (title: string, message: string) => void
  /** Shows a blocking, field-validation-oriented alert without submitting the form. */
  validation: (title: string, message: string) => void
  confirm: (title: string, message: string, options?: ConfirmOptions) => Promise<boolean>
  /** Opens a non-dismissible loading dialog and returns its explicit closer. */
  loading: (title?: string, message?: string) => () => void
}

const FeedbackContext = createContext<FeedbackContextValue | null>(null)

function symbolFor(kind: FeedbackKind) {
  if (kind === 'success') return '✓'
  if (kind === 'error' || kind === 'validation') return '×'
  if (kind === 'warning') return '⚠'
  if (kind === 'question') return '?'
  if (kind === 'loading') return '…'
  return 'i'
}

/** Local, accessible replacement for the legacy shared SweetAlert contract. */
export function FeedbackProvider({ children }: { children: ReactNode }) {
  const [feedback, setFeedback] = useState<Feedback | null>(null)
  const queue = useRef<Feedback[]>([])
  const sequence = useRef(0)
  const primaryAction = useRef<HTMLButtonElement>(null)
  const cancelAction = useRef<HTMLButtonElement>(null)
  const dialog = useRef<HTMLElement>(null)
  const previousFocus = useRef<HTMLElement | null>(null)

  const enqueue = useCallback((request: Omit<Feedback, 'id'>) => {
    const next = { ...request, id: ++sequence.current }
    setFeedback((current) => {
      if (!current && !previousFocus.current && document.activeElement instanceof HTMLElement) previousFocus.current = document.activeElement
      if (current) { queue.current.push(next); return current }
      return next
    })
    return next.id
  }, [])
  const finish = useCallback((confirmed: boolean) => {
    feedback?.resolve?.(confirmed)
    setFeedback((current) => {
      if (!current) return null
      return queue.current.shift() ?? null
    })
  }, [feedback])
  const dismissLoading = useCallback((id: number) => {
    setFeedback((current) => {
      if (current?.id === id) return queue.current.shift() ?? null
      queue.current = queue.current.filter((item) => item.id !== id)
      return current
    })
  }, [])

  useEffect(() => {
    if (!feedback) return
    // Legacy SweetAlert dialogs lock the page and only expose a focused action
    // when one exists. Success and loading have no action, so the dialog itself
    // receives focus instead of leaving it on hidden page content.
    if (feedback.kind === 'question' || (feedback.kind !== 'success' && feedback.kind !== 'loading')) primaryAction.current?.focus()
    else dialog.current?.focus()
    if (feedback.kind !== 'success') return
    const timer = window.setTimeout(() => finish(true), feedback.durationMs ?? 2000)
    return () => window.clearTimeout(timer)
  }, [feedback, finish])
  useEffect(() => {
    if (!feedback) return
    const previousOverflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => { document.body.style.overflow = previousOverflow }
  }, [feedback])
  useEffect(() => {
    if (!feedback) return
    const closeWithEscape = (event: KeyboardEvent) => {
      if (event.key !== 'Escape') return
      // ChessGlobal.withChessSwalTheme applies allowEscapeKey:false to every
      // shared SweetAlert dialog, including alerts and confirmations.
      event.preventDefault()
    }
    document.addEventListener('keydown', closeWithEscape)
    return () => document.removeEventListener('keydown', closeWithEscape)
  }, [feedback, finish])
  useEffect(() => {
    if (feedback || !previousFocus.current) return
    previousFocus.current.focus()
    previousFocus.current = null
  }, [feedback])

  const onKeyDown = (event: React.KeyboardEvent<HTMLElement>) => {
    if (!feedback) return
    if (event.key !== 'Tab') return
    event.preventDefault()
    if (feedback.kind === 'question') {
      if (document.activeElement === primaryAction.current) cancelAction.current?.focus()
      else primaryAction.current?.focus()
      return
    }
    primaryAction.current?.focus()
  }

  const value = useMemo<FeedbackContextValue>(() => ({
    success: (title, message, durationMs = 2000) => { enqueue({ kind: 'success', title, message, durationMs }) },
    error: (title, message) => { enqueue({ kind: 'error', title, message }) },
    info: (title, message) => { enqueue({ kind: 'info', title, message }) },
    warning: (title, message) => { enqueue({ kind: 'warning', title, message }) },
    validation: (title, message) => { enqueue({ kind: 'validation', title, message }) },
    confirm: (title, message, options) => new Promise<boolean>((resolve) => enqueue({ kind: 'question', title, message, confirmLabel: options?.confirmLabel ?? 'Aceptar', cancelLabel: options?.cancelLabel ?? 'Cancelar', resolve })),
    loading: (title = 'Cargando...', message = 'Por favor espere') => {
      const id = enqueue({ kind: 'loading', title, message })
      return () => dismissLoading(id)
    },
  }), [dismissLoading, enqueue])

  const isQuestion = feedback?.kind === 'question'
  const isLoading = feedback?.kind === 'loading'
  const isTimedSuccess = feedback?.kind === 'success'
  const dialogRole = isQuestion || isLoading ? 'dialog' : 'alertdialog'
  const classroomTheme = typeof document !== 'undefined'
    && Boolean(document.querySelector('.teacher-classroom-page, .academy-classroom-page'))

  return <FeedbackContext.Provider value={value}>
    {children}
    {feedback && <div className={`feedback-backdrop${classroomTheme ? ' feedback-backdrop-classroom' : ''}`} role="presentation">
      <section ref={dialog} tabIndex={-1} className={`feedback-dialog feedback-dialog-${feedback.kind} ${isTimedSuccess ? 'feedback-dialog-timed' : ''}${classroomTheme ? ' feedback-dialog-classroom' : ''}`} role={dialogRole} aria-modal="true" aria-live={isQuestion || isLoading ? undefined : 'assertive'} aria-busy={isLoading || undefined} aria-labelledby="feedback-title" aria-describedby="feedback-message" onKeyDown={onKeyDown}>
        <div className="feedback-header">
          {!isLoading && <span className="feedback-symbol" aria-hidden="true">{symbolFor(feedback.kind)}</span>}
          <h2 id="feedback-title">{feedback.title}</h2>
        </div>
        {isLoading
          ? <div id="feedback-message" className="feedback-loading-content"><span className="feedback-spinner" aria-hidden="true" /><span>{feedback.message}</span></div>
          : <p id="feedback-message" className="feedback-message">{feedback.message}</p>}
        {!isLoading && !isTimedSuccess && <div className="feedback-actions">
          {isQuestion && classroomTheme && <button ref={cancelAction} className="button button-ghost feedback-cancel" type="button" onClick={() => finish(false)}>{feedback.cancelLabel}</button>}
          <button ref={primaryAction} className="button button-gold feedback-close" type="button" onClick={() => finish(true)}>{isQuestion ? feedback.confirmLabel : 'Aceptar'}</button>
          {isQuestion && !classroomTheme && <button ref={cancelAction} className="button button-ghost feedback-cancel" type="button" onClick={() => finish(false)}>{feedback.cancelLabel}</button>}
        </div>}
      </section>
    </div>}
  </FeedbackContext.Provider>
}

export function useFeedback() {
  const feedback = useContext(FeedbackContext)
  if (!feedback) throw new Error('useFeedback debe utilizarse dentro de FeedbackProvider.')
  return feedback
}
