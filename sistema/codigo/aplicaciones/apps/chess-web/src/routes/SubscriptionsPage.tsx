import { useEffect, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faCheck, faClock, faCrown } from '@fortawesome/free-solid-svg-icons'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'
import './SubscriptionsPage.css'

type Subscription = {
  enrollmentId: string; academyName: string; offeringName: string; amount: number; enrollmentStatus: string
  subscriptionStatus?: string; subscriptionFrequency?: number; subscriptionFrequencyUnit?: string
  subscriptionSessionCount?: number; subscriptionCreatedAtUtc?: string; subscriptionUpdatedAtUtc?: string
  subscriptionCancellationNote?: string; offeringId?: string; canCancelSubscription?: boolean
}

const labelFor = (value?: string) => ({ PendingProvider: 'Pendiente', PendingAuthorization: 'Pendiente', Active: 'Suscrito', Paused: 'No aplica', Expired: 'Vencida', Cancelled: 'No aplica' }[value ?? ''] ?? 'Pendiente')
const frequencyFor = (item: Subscription) => `Cada ${item.subscriptionFrequency ?? 1} ${item.subscriptionFrequencyUnit === 'Months' ? 'mes(es)' : 'día(s)'}`
const dateFor = (value?: string) => value ? new Intl.DateTimeFormat('es-PE', { dateStyle: 'medium' }).format(new Date(value)) : null
const isPaused = (item: Subscription) => ['Cancelled', 'Paused', 'Expired'].includes(item.subscriptionStatus ?? '') || item.enrollmentStatus === 'Cancelled'

export function SubscriptionsPage() {
  const feedback = useFeedback()
  const [items, setItems] = useState<Subscription[]>([])
  const [loading, setLoading] = useState(true)
  const [failed, setFailed] = useState(false)
  const [cancellingOfferingId, setCancellingOfferingId] = useState<string | null>(null)
  const load = async () => { setLoading(true); setFailed(false); try { const response = await apiClient.get<Subscription[]>('/learning/payments'); setItems(response.data.filter(item => Boolean(item.subscriptionStatus))) } catch { setFailed(true) } finally { setLoading(false) } }
  useEffect(() => { void load() }, [])
  const active = useMemo(() => items.filter(item => item.subscriptionStatus === 'Active'), [items])
  const available = useMemo(() => items.filter(item => ['PendingProvider', 'PendingAuthorization'].includes(item.subscriptionStatus ?? '')), [items])
  const featured = useMemo(() => [...items].sort((left, right) => right.amount - left.amount)[0], [items])
  const cancel = async (item: Subscription) => {
    if (!item.offeringId || !item.canCancelSubscription || cancellingOfferingId) return
    const confirmed = await feedback.confirm('¿Cancelar suscripción?', 'Se cancelará la matrícula pendiente y la intención local antes de registrar un proveedor. No se ejecutará ningún cobro externo.', { confirmLabel: 'Cancelar suscripción', cancelLabel: 'Volver' })
    if (!confirmed) return
    setCancellingOfferingId(item.offeringId)
    try { await apiClient.post(`/learning/academy-offerings/${item.offeringId}/cancel-enrollment`); await load(); feedback.success('Suscripción cancelada', 'La matrícula quedó cancelada y el historial permanece disponible.') } catch { feedback.error('No se pudo cancelar la suscripción', 'Solo se puede cancelar antes del inicio del curso y antes de que exista un pago o proveedor registrado.') } finally { setCancellingOfferingId(null) }
  }
  if (loading) return <main className="subscriptions-page"><section className="subscriptions-empty" role="status">Cargando tus suscripciones…</section></main>
  if (failed) return <main className="subscriptions-page"><section className="subscriptions-empty" role="status"><h1>No se pudieron cargar tus suscripciones</h1><p>Verifica tu conexión e inténtalo nuevamente.</p><button className="button button-green" type="button" onClick={() => void load()}>Reintentar</button></section></main>
  return <main className="subscriptions-page"><div className="subscriptions-body">
    <section className="subscriptions-hero"><div><span className="subscriptions-eyebrow">Suscripciones ChessFace</span><h1>Gestiona tus planes</h1><p>Activa, revisa o cancela tus suscripciones de academia.</p></div><aside><small>Plan destacado</small><strong>{featured ? `S/ ${featured.amount.toFixed(2)}` : 'S/ 0.00'}</strong><small>Mayor monto activo o disponible</small></aside></section>
    <section className="subscriptions-summary" aria-label="Resumen de suscripciones"><article><FontAwesomeIcon icon={faCrown} /><div><small>Activas</small><strong>{active.length}</strong></div></article><article><FontAwesomeIcon icon={faClock} /><div><small>Costo mensual</small><strong>S/ {active.reduce((total, item) => total + item.amount, 0).toFixed(2)}</strong></div></article><article><FontAwesomeIcon icon={faCheck} /><div><small>Disponibles</small><strong>{available.length}</strong></div></article></section>
    {items.length === 0 ? <section className="subscriptions-empty"><p>No hay suscripciones disponibles.</p><Link className="button button-green" to="/academias">Ver academias</Link></section> : <section className="subscription-grid" aria-label="Planes suscritos">{items.map(item => { const paused = isPaused(item); const registered = dateFor(item.subscriptionCreatedAtUtc); const updated = dateFor(item.subscriptionUpdatedAtUtc); return <article className="subscription-card" key={item.enrollmentId}><header><span className={`subscription-status ${item.subscriptionStatus === 'Active' ? 'is-active' : paused ? 'is-paused' : 'is-pending'}`}>{labelFor(item.subscriptionStatus)}</span><strong>S/ {item.amount.toFixed(2)}</strong></header><span className="subscriptions-eyebrow">{item.academyName}</span><h2>{item.offeringName}</h2><ul><li>Acceso a la academia</li><li>Seguimiento del grupo inscrito</li><li>{frequencyFor(item)}</li>{item.subscriptionSessionCount ? <li>{item.subscriptionSessionCount} sesiones incluidas</li> : null}<li>Gestión recurrente desde ChessFace</li></ul>{registered || updated ? <dl>{registered ? <div><dt>Registrada</dt><dd>{registered}</dd></div> : null}{updated ? <div><dt>Última actualización</dt><dd>{updated}</dd></div> : null}</dl> : null}<footer><span>Estado actual</span>{item.canCancelSubscription ? <button type="button" className="subscription-action is-danger" disabled={cancellingOfferingId === item.offeringId} onClick={() => void cancel(item)}>{cancellingOfferingId === item.offeringId ? 'Cancelando…' : 'Cancelar suscripción'}</button> : paused ? <Link className="subscription-action" to="/academias">Ver historial</Link> : <Link className="subscription-action" to="/academias">Gestionar matrícula</Link>}</footer>{paused && item.subscriptionCancellationNote ? <p className="subscription-note">Motivo: {item.subscriptionCancellationNote}</p> : null}</article> })}</section>}
  </div></main>
}
