import { useEffect, useRef, type ReactNode } from 'react'

type Props = {
  eyebrow: string
  title: string
  subtitle?: string
  onBack: () => void
  actions?: ReactNode
  children: ReactNode
}

export function AdminRecordDetailPage({ eyebrow, title, subtitle, onBack, actions, children }: Props) {
  const headingRef = useRef<HTMLHeadingElement>(null)
  useEffect(() => { headingRef.current?.focus() }, [])
  return <div className="admin-page admin-record-detail-page" aria-label={eyebrow}>
    <div className="record-detail-page-heading">
      <div>
        <span>{eyebrow}</span>
        <h1 ref={headingRef} tabIndex={-1}>{title}</h1>
        {subtitle && <p>{subtitle}</p>}
      </div>
      <div className="record-detail-page-actions">
        {actions}
        <button type="button" className="button button-ghost" onClick={onBack}>Volver al listado</button>
      </div>
    </div>
    {children}
  </div>
}
