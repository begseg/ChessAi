import { useEffect, useRef, useState, type FormEvent } from 'react'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient, requestErrorDetail } from '../infrastructure/http/apiClient'
import './AdminServiceConfigurationPage.css'

type Smtp = { enabled: boolean; host: string; port: number; enableSsl: boolean; userName: string; hasPassword: boolean; fromAddress: string; fromDisplayName: string; updatedAtUtc?: string | null }
const empty: Smtp = { enabled: false, host: '', port: 587, enableSsl: true, userName: '', hasPassword: false, fromAddress: '', fromDisplayName: 'ChessFace', updatedAtUtc: null }
const recipientIsValid = (value: string) => /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim())

export function AdminSmtpConfigurationPage() {
  const feedback = useFeedback()
  const [value, setValue] = useState<Smtp>(empty)
  const [savedValue, setSavedValue] = useState<Smtp>(empty)
  const [password, setPassword] = useState('')
  const [recipient, setRecipient] = useState('')
  const [loading, setLoading] = useState(true)
  const [action, setAction] = useState<'save' | 'test' | null>(null)
  const actionRef = useRef<'save' | 'test' | null>(null)
  const busy = action !== null

  useEffect(() => {
    let active = true
    apiClient.get<Smtp>('/admin/smtp')
      .then(response => { if (active) { const loaded = { ...empty, ...response.data }; setValue(loaded); setSavedValue(loaded) } })
      .catch(() => feedback.error('No se pudo cargar SMTP', 'Actualiza la página e inténtalo nuevamente.'))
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

  const save = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!begin('save')) return
    try {
      const { data } = await apiClient.put<Smtp>('/admin/smtp', { ...value, password: password || null })
      const saved = { ...empty, ...data }
      setValue(saved)
      setSavedValue(saved)
      setPassword('')
      feedback.success('Configuración guardada', data.enabled ? 'El correo transaccional local usará esta configuración. La contraseña no se devuelve al navegador.' : 'El envío SMTP local quedó deshabilitado. La contraseña no se devuelve al navegador.')
    } catch (error) {
      feedback.error('No se pudo guardar', requestErrorDetail(error) ?? 'Revisa host, remitente y contraseña cuando actives SMTP.')
    } finally { end() }
  }

  const test = async () => {
    if (!recipientIsValid(recipient) || !begin('test')) return
    try {
      await apiClient.post('/admin/smtp/test', { recipientEmail: recipient.trim() })
      feedback.success('Correo de prueba enviado', 'Revisa la bandeja del destinatario indicado. La contraseña no fue expuesta.')
    } catch (error) {
      feedback.error('No se pudo enviar la prueba', requestErrorDetail(error) ?? 'Confirma que SMTP está habilitado, guardado y que sus datos son correctos.')
    } finally { end() }
  }

  const change = (key: keyof Smtp, next: string | boolean | number) => setValue(current => ({ ...current, [key]: next }))
  const testAvailable = savedValue.enabled && savedValue.hasPassword && recipientIsValid(recipient) && !busy
  const savedAt = savedValue.updatedAtUtc ? new Date(savedValue.updatedAtUtc).toLocaleString() : 'Aún no configurado'

  return <div className="admin-page service-config-page"><div className="admin-page-heading"><span>Administración del sistema</span><h1>Correo SMTP</h1><p>Perfil SMTP único para el entorno local. La contraseña queda cifrada en la base local, nunca se muestra ni se incluye en auditoría.</p></div>
    <div className="service-config-layout"><div className="service-config-main">{loading ? <p role="status">Cargando configuración SMTP…</p> : <form className="admin-panel admin-form" onSubmit={save}>
      <div className="record-editor-heading"><div><span>CONFIGURACIÓN LOCAL</span><h2>Remitente y transporte</h2><p>Última actualización: {savedAt}. Los cambios se usan en los siguientes correos transaccionales locales.</p></div><span className={savedValue.enabled ? 'status-active' : 'status-inactive'}>{savedValue.enabled ? 'Habilitado' : 'Deshabilitado'}</span></div>
      <fieldset className="backoffice-form-section"><legend>Conexión SMTP</legend><div className="backoffice-form-section-fields">
        <label className="service-config-toggle"><input type="checkbox" checked={value.enabled} disabled={busy} onChange={event => change('enabled', event.target.checked)} /> Habilitar correo transaccional local</label>
        <label>Host<input required={value.enabled} maxLength={253} disabled={busy} value={value.host} onChange={event => change('host', event.target.value)} placeholder="smtp.ejemplo.com" /></label>
        <label>Puerto<input required type="number" min="1" max="65535" disabled={busy} value={value.port} onChange={event => change('port', Number(event.target.value))} /></label>
        <label className="service-config-toggle"><input type="checkbox" checked={value.enableSsl} disabled={busy} onChange={event => change('enableSsl', event.target.checked)} /> Usar SSL/TLS</label>
        <label>Usuario SMTP<input maxLength={320} autoComplete="username" disabled={busy} value={value.userName} onChange={event => change('userName', event.target.value)} /></label>
        <label>Contraseña {value.hasPassword ? '(configurada; déjala vacía para conservarla)' : '(obligatoria al habilitar)'}<input required={value.enabled && !value.hasPassword} type="password" autoComplete="new-password" disabled={busy} value={password} onChange={event => setPassword(event.target.value)} /></label>
      </div></fieldset>
      <fieldset className="backoffice-form-section"><legend>Remitente</legend><div className="backoffice-form-section-fields">
        <label>Correo remitente<input required={value.enabled} type="email" maxLength={320} autoComplete="email" disabled={busy} value={value.fromAddress} onChange={event => change('fromAddress', event.target.value)} placeholder="notificaciones@ejemplo.com" /></label>
        <label>Alias remitente<input required={value.enabled} maxLength={160} disabled={busy} value={value.fromDisplayName} onChange={event => change('fromDisplayName', event.target.value)} /></label>
      </div></fieldset>
      <div className="record-editor-actions"><button className="button button-green" disabled={busy} type="submit">{action === 'save' ? 'Guardando…' : 'Guardar configuración'}</button></div>
    </form>}</div><aside className="service-config-aside"><section className="admin-panel"><div className="record-editor-heading"><div><span>RESUMEN</span><h2>Estado del servicio</h2></div></div><dl className="service-config-summary"><div><dt>Servicio</dt><dd>{savedValue.enabled ? 'Habilitado' : 'Deshabilitado'}</dd></div><div><dt>Seguridad</dt><dd>{savedValue.enableSsl ? 'SSL/TLS activo' : 'Sin SSL/TLS'}</dd></div><div><dt>Credencial</dt><dd>{savedValue.hasPassword ? 'Contraseña protegida' : 'No configurada'}</dd></div><div><dt>Actualización</dt><dd>{savedAt}</dd></div></dl></section>
    <section className="admin-panel service-config-test" aria-labelledby="smtp-test-title"><div className="record-editor-heading"><div><span>PRUEBA CONTROLADA</span><h2 id="smtp-test-title">Enviar correo de prueba</h2><p>Usa únicamente la configuración guardada.</p></div></div><div className="record-toolbar-actions"><label className="record-search">Destinatario<input type="email" aria-label="Destinatario de prueba" placeholder="destinatario@ejemplo.com" disabled={loading || busy} value={recipient} onChange={event => setRecipient(event.target.value)} /></label><button type="button" className="button button-ghost" disabled={!testAvailable || loading} onClick={() => void test()}>{action === 'test' ? 'Enviando…' : 'Enviar prueba'}</button></div>{!savedValue.enabled && <p className="form-helper">Habilita y guarda SMTP antes de enviar una prueba.</p>}{savedValue.enabled && !savedValue.hasPassword && <p className="form-helper">Registra y guarda una contraseña antes de enviar una prueba.</p>}</section></aside></div>
  </div>
}
