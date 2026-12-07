import { useEffect, useState } from 'react'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'

type Health = { status: string; checks: { name: string; status: string; description?: string | null }[] }
type Schema = { canConnect: boolean; isRelational: boolean; appliedMigrationCount: number; pendingMigrationCount: number }
type Outbox = { pendingCount: number; deferredRetryCount: number; leasedCount: number; deliveredCount: number; failedAttemptCount: number; oldestPendingAtUtc?: string | null }
type Metrics = { totalRequests: number; serverErrors: number }
type Recovery = { recoveryDrillReady: boolean; blockingReasons: string[] }
type TechnicalState = { health: Health | null; schema: Schema | null; outbox: Outbox | null; metrics: Metrics | null; recovery: Recovery | null }

const emptyState: TechnicalState = { health: null, schema: null, outbox: null, metrics: null, recovery: null }

function safeDate(value?: string | null) {
  if (!value) return 'Sin pendientes'
  const parsed = new Date(value)
  return Number.isNaN(parsed.getTime()) ? 'Fecha no disponible' : parsed.toLocaleString('es-PE')
}

export function AdminTechnicalOperationsPage() {
  const feedback = useFeedback()
  const [state, setState] = useState<TechnicalState>(emptyState)
  const [loading, setLoading] = useState(true)
  const load = async () => {
    setLoading(true)
    const requests = await Promise.allSettled([
      apiClient.get<Health>('/admin/operations/health'), apiClient.get<Schema>('/admin/system/database-schema'),
      apiClient.get<Outbox>('/admin/system/notification-outbox'), apiClient.get<Metrics>('/admin/operations/metrics'),
      apiClient.get<Recovery>('/admin/operations/recovery-readiness'),
    ])
    const [health, schema, outbox, metrics, recovery] = requests
    setState({
      health: health.status === 'fulfilled' ? health.value.data : null,
      schema: schema.status === 'fulfilled' ? schema.value.data : null,
      outbox: outbox.status === 'fulfilled' ? outbox.value.data : null,
      metrics: metrics.status === 'fulfilled' ? metrics.value.data : null,
      recovery: recovery.status === 'fulfilled' ? recovery.value.data : null,
    })
    if (requests.some(result => result.status === 'rejected')) feedback.error('Parte del estado técnico no está disponible', 'Los datos que sí se pudieron consultar se mantienen visibles. Verifica el servicio local o tus permisos técnicos.')
    setLoading(false)
  }
  useEffect(() => { void load() }, [])
  return <section className="admin-page" aria-labelledby="technical-operations-title">
    <span className="eyebrow">HERRAMIENTAS TÉCNICAS</span><h1 id="technical-operations-title">Operación técnica local</h1>
    <p className="admin-page-description">Consulta segura de solo lectura para Administrador y Arquitecto. No modifica datos de negocio, no ejecuta migraciones ni expone secretos, SQL o cadenas de conexión.</p>
    <button className="button button-ghost" type="button" onClick={() => void load()} disabled={loading}>{loading ? 'Actualizando…' : 'Actualizar estado'}</button>
    <div className="admin-summary-grid" aria-live="polite">
      <article className="admin-summary-card"><h2>Salud</h2><strong>{state.health?.status ?? 'Sin datos'}</strong><p>{state.health?.checks.length ?? 0} comprobaciones disponibles.</p></article>
      <article className="admin-summary-card"><h2>Base de datos local</h2><strong>{state.schema ? (state.schema.canConnect ? 'Conectada' : 'Sin conexión') : 'Sin datos'}</strong><p>{state.schema?.pendingMigrationCount ?? 0} migraciones pendientes.</p></article>
      <article className="admin-summary-card"><h2>Notificaciones</h2><strong>{state.outbox?.pendingCount ?? 0} pendientes</strong><p>{state.outbox?.deliveredCount ?? 0} entregadas.</p></article>
      <article className="admin-summary-card"><h2>API</h2><strong>{state.metrics?.totalRequests ?? 0} solicitudes</strong><p>{state.metrics?.serverErrors ?? 0} errores de servidor.</p></article>
      <article className="admin-summary-card"><h2>Recuperación</h2><strong>{state.recovery ? (state.recovery.recoveryDrillReady ? 'Lista para revisión' : 'Revisar') : 'Sin datos'}</strong><p>{state.recovery?.blockingReasons.length ?? 0} bloqueos reportados.</p></article>
    </div>
    <div className="admin-detail-grid">
      <article className="admin-detail-card"><h2>Comprobaciones de salud</h2>{state.health ? <ul>{state.health.checks.map(check => <li key={check.name}><strong>{check.name}</strong>: {check.status}{check.description ? ` — ${check.description}` : ''}</li>)}</ul> : <p>Sin información de salud disponible.</p>}</article>
      <article className="admin-detail-card"><h2>Persistencia</h2>{state.schema ? <dl><dt>Proveedor relacional</dt><dd>{state.schema.isRelational ? 'Disponible' : 'No confirmado'}</dd><dt>Migraciones aplicadas</dt><dd>{state.schema.appliedMigrationCount}</dd><dt>Migraciones pendientes</dt><dd>{state.schema.pendingMigrationCount}</dd></dl> : <p>Sin información de persistencia disponible.</p>}</article>
      <article className="admin-detail-card"><h2>Cola transaccional</h2>{state.outbox ? <dl><dt>Reintentos diferidos</dt><dd>{state.outbox.deferredRetryCount}</dd><dt>Mensajes en proceso</dt><dd>{state.outbox.leasedCount}</dd><dt>Intentos fallidos</dt><dd>{state.outbox.failedAttemptCount}</dd><dt>Más antiguo pendiente</dt><dd>{safeDate(state.outbox.oldestPendingAtUtc)}</dd></dl> : <p>Sin información de cola disponible.</p>}</article>
      <article className="admin-detail-card"><h2>Preparación de recuperación</h2>{state.recovery ? state.recovery.recoveryDrillReady ? <p>La comprobación local no reporta bloqueos. Esta pantalla no inicia simulaciones ni restaura datos.</p> : <ul>{state.recovery.blockingReasons.map(reason => <li key={reason}>{reason}</li>)}</ul> : <p>Sin información de recuperación disponible.</p>}</article>
    </div>
  </section>
}
