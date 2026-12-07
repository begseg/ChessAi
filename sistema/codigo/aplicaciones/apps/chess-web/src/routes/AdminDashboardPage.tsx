import { useCallback, useEffect, useState } from 'react'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faChessKnight, faCircleCheck, faBolt, faUsers } from '@fortawesome/free-solid-svg-icons'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'

interface Summary { activeUsers: number; totalUsers: number; activeGames: number; openChallenges: number }

export function AdminDashboardPage() {
  const feedback = useFeedback()
  const [summary, setSummary] = useState<Summary | null>(null)
  const [summaryError, setSummaryError] = useState(false)
  const [loadingSummary, setLoadingSummary] = useState(true)
  const loadSummary = useCallback(() => {
    let active = true
    setLoadingSummary(true)
    setSummaryError(false)
    void apiClient.get<Summary>('/admin/summary')
      .then((summaryResponse) => {
        if (!active) return
        setSummary(summaryResponse.data)
      })
      .catch(() => {
        if (!active) return
        setSummaryError(true)
        feedback.error('No se pudo cargar el resumen operativo', 'Verifica la conexión o vuelve a ingresar al panel.')
      })
      .finally(() => { if (active) setLoadingSummary(false) })
    return () => { active = false }
  }, [feedback])
  useEffect(() => loadSummary(), [loadSummary])
  const cards = [
    { label: 'Usuarios activos', value: summary?.activeUsers ?? '—', icon: faUsers, tone: 'green' },
    { label: 'Usuarios totales', value: summary?.totalUsers ?? '—', icon: faCircleCheck, tone: 'gold' },
    { label: 'Partidas activas', value: summary?.activeGames ?? '—', icon: faChessKnight, tone: 'blue' },
    { label: 'Desafíos abiertos', value: summary?.openChallenges ?? '—', icon: faBolt, tone: 'red' },
  ]
  return <div className="admin-page"><div className="admin-page-heading"><span>Visión general</span><h1>Panel de control</h1><p>Resumen general de la plataforma.</p></div><div className="record-actions"><button type="button" className="button button-small button-ghost" disabled={loadingSummary} onClick={() => loadSummary()}>{loadingSummary ? 'Actualizando…' : 'Actualizar resumen'}</button></div>{summaryError && <div className="record-actions"><button type="button" className="button button-small button-ghost" onClick={() => loadSummary()}>Reintentar carga del resumen</button></div>}<div className="admin-stat-grid" aria-busy={loadingSummary}>{cards.map((card) => <article key={card.label}><span className={card.tone}><FontAwesomeIcon icon={card.icon} /></span><div><small>{card.label}</small><strong>{card.value}</strong></div></article>)}</div><section className="admin-panel"><h2>Implementación por dominios</h2><p>Resumen técnico del entorno local; no sustituye la validación de paridad ni las aprobaciones de operación.</p><div className="progress-list"><div><span>Identidad y sesión</span><b>Operativo con endurecimiento pendiente</b></div><div><span>Partidas y desafíos</span><b>Operativo; carga y paridad pendientes</b></div><div><span>Academias y aula</span><b>Operativo; integración y paridad pendientes</b></div></div></section></div>
}
