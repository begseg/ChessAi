import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient, requestErrorDetail } from '../infrastructure/http/apiClient'
import './AdminServiceConfigurationPage.css'

type MercadoPagoConfiguration = {
  enabled: boolean
  isProduction: boolean
  hasAccessToken: boolean
  hasWebhookSecret: boolean
  publicWebBaseUrl: string
  updatedAtUtc?: string | null
}

const empty: MercadoPagoConfiguration = {
  enabled: false,
  isProduction: false,
  hasAccessToken: false,
  hasWebhookSecret: false,
  publicWebBaseUrl: '',
  updatedAtUtc: null,
}

export function AdminMercadoPagoConfigurationPage() {
  const feedback = useFeedback()
  const [value, setValue] = useState(empty)
  const [accessToken, setAccessToken] = useState('')
  const [webhookSecret, setWebhookSecret] = useState('')
  const [loading, setLoading] = useState(true)
  const [action, setAction] = useState<'save' | 'test' | null>(null)
  const actionRef = useRef<'save' | 'test' | null>(null)
  const busy = action !== null

  useEffect(() => {
    let active = true
    apiClient.get<MercadoPagoConfiguration>('/admin/mercadopago')
      .then(response => { if (active) setValue({ ...empty, ...response.data }) })
      .catch(() => feedback.error('No se pudo cargar Mercado Pago', 'Actualiza la página e inténtalo nuevamente.'))
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [feedback])

  const begin = (next: 'save' | 'test') => {
    if (actionRef.current) return false
    actionRef.current = next
    setAction(next)
    return true
  }
  const end = () => { actionRef.current = null; setAction(null) }
  const change = <K extends keyof MercadoPagoConfiguration>(key: K, next: MercadoPagoConfiguration[K]) => setValue(current => ({ ...current, [key]: next }))

  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!begin('save')) return
    try {
      const { data } = await apiClient.put<MercadoPagoConfiguration>('/admin/mercadopago', {
        enabled: value.enabled,
        isProduction: value.isProduction,
        publicWebBaseUrl: value.publicWebBaseUrl,
        accessToken: accessToken || null,
        webhookSecret: webhookSecret || null,
      })
      setValue({ ...empty, ...data })
      setAccessToken('')
      setWebhookSecret('')
      feedback.success('Configuración guardada', data.enabled ? 'Los siguientes pagos y webhooks usarán estas credenciales cifradas.' : 'Mercado Pago quedó deshabilitado.')
    } catch (error) {
      feedback.error('No se pudo guardar', requestErrorDetail(error) ?? 'Revisa la URL pública y registra las dos credenciales al habilitar Mercado Pago.')
    } finally { end() }
  }

  const test = async () => {
    if (!begin('test')) return
    try {
      const { data } = await apiClient.post<{ connected: boolean; accountId: string; environment: string }>('/admin/mercadopago/test')
      feedback.success('Conexión validada', `Cuenta ${data.accountId}. Ambiente configurado: ${data.environment}.`)
    } catch (error) {
      feedback.error('No se pudo validar la conexión', requestErrorDetail(error) ?? 'Confirma que la configuración guardada y el Access Token sean correctos.')
    } finally { end() }
  }

  const savedAt = value.updatedAtUtc ? new Date(value.updatedAtUtc).toLocaleString() : 'Aún no configurado'
  const baseUrl = value.publicWebBaseUrl.trim().replace(/\/$/, '')
  const testAvailable = value.enabled && value.hasAccessToken && value.hasWebhookSecret && !busy

  return <div className="admin-page service-config-page"><div className="admin-page-heading"><span>Catálogos · Administración</span><h1>Mercado Pago</h1><p>Credenciales globales de la cuenta ChessAI. Los secretos se cifran en la base de datos y nunca regresan al navegador.</p></div>
    <div className="service-config-layout"><div className="service-config-main">{loading ? <p role="status">Cargando configuración de Mercado Pago…</p> : <form className="admin-panel admin-form" onSubmit={save}>
      <div className="record-editor-heading"><div><span>CUENTA DE LA PLATAFORMA</span><h2>Checkout Pro y webhooks</h2><p>Última actualización: {savedAt}. Los cambios se aplican sin recompilar la aplicación.</p></div><span className={value.enabled ? 'status-active' : 'status-inactive'}>{value.enabled ? 'Habilitado' : 'Deshabilitado'}</span></div>
      <fieldset className="backoffice-form-section"><legend>Ambiente</legend><div className="backoffice-form-section-fields">
        <label className="service-config-toggle"><input type="checkbox" checked={value.enabled} disabled={busy} onChange={event => change('enabled', event.target.checked)} /> Habilitar Mercado Pago</label>
        <label className="service-config-toggle"><input type="checkbox" checked={value.isProduction} disabled={busy} onChange={event => change('isProduction', event.target.checked)} /> Usar credenciales productivas</label>
        <label>URL pública de ChessAI<input required={value.enabled} type="url" maxLength={2048} disabled={busy} value={value.publicWebBaseUrl} onChange={event => change('publicWebBaseUrl', event.target.value)} placeholder="https://chessai.desa.evolverapps.com" /></label>
        {baseUrl && <p className="form-helper">Webhook: <code>{baseUrl}/api/v1/payments/mercadopago/webhook</code></p>}
      </div></fieldset>
      <fieldset className="backoffice-form-section"><legend>Credenciales protegidas</legend><div className="backoffice-form-section-fields">
        <label>Access Token {value.hasAccessToken ? '(configurado; déjalo vacío para conservarlo)' : '(obligatorio al habilitar)'}<input required={value.enabled && !value.hasAccessToken} type="password" autoComplete="new-password" disabled={busy} value={accessToken} onChange={event => setAccessToken(event.target.value)} /></label>
        <label>Clave secreta del webhook {value.hasWebhookSecret ? '(configurada; déjala vacía para conservarla)' : '(obligatoria al habilitar)'}<input required={value.enabled && !value.hasWebhookSecret} type="password" autoComplete="new-password" disabled={busy} value={webhookSecret} onChange={event => setWebhookSecret(event.target.value)} /></label>
        <p className="form-helper">Las credenciales guardadas no se muestran, no se incluyen en respuestas API y no se reemplazan si dejas estos campos vacíos.</p>
      </div></fieldset>
      {value.isProduction && <p className="form-helper">Advertencia: el modo productivo puede generar cobros reales. Verifica la cuenta y la URL antes de habilitarlo.</p>}
      <div className="record-editor-actions"><button className="button button-green" disabled={busy} type="submit">{action === 'save' ? 'Guardando…' : 'Guardar configuración'}</button></div>
    </form>}</div><aside className="service-config-aside"><section className="admin-panel"><div className="record-editor-heading"><div><span>RESUMEN</span><h2>Estado de la integración</h2></div></div><dl className="service-config-summary"><div><dt>Servicio</dt><dd>{value.enabled ? 'Habilitado' : 'Deshabilitado'}</dd></div><div><dt>Ambiente</dt><dd>{value.isProduction ? 'Producción' : 'Prueba'}</dd></div><div><dt>Access Token</dt><dd>{value.hasAccessToken ? 'Protegido' : 'No configurado'}</dd></div><div><dt>Firma webhook</dt><dd>{value.hasWebhookSecret ? 'Protegida' : 'No configurada'}</dd></div><div><dt>Actualización</dt><dd>{savedAt}</dd></div></dl></section>
    <section className="admin-panel service-config-test" aria-labelledby="mercadopago-test-title"><div className="record-editor-heading"><div><span>PRUEBA CONTROLADA</span><h2 id="mercadopago-test-title">Validar credenciales</h2><p>Consulta la cuenta guardada sin crear cobros.</p></div></div><button type="button" className="button button-ghost" disabled={!testAvailable || loading} onClick={() => void test()}>{action === 'test' ? 'Validando…' : 'Probar conexión'}</button>{!value.enabled && <p className="form-helper">Habilita y guarda Mercado Pago antes de probar la conexión.</p>}{value.enabled && (!value.hasAccessToken || !value.hasWebhookSecret) && <p className="form-helper">Registra y guarda ambas credenciales antes de probar.</p>}</section></aside></div>
  </div>
}
