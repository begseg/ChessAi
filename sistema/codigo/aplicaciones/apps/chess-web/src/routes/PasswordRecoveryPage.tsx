import { useId, useState, type FormEvent } from 'react'
import { faCheck, faEye, faEyeSlash } from '@fortawesome/free-solid-svg-icons'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { authApi } from '../features/auth/authApi'
import { useFeedback } from '../components/FeedbackDialog'
import { AuthFrame } from './LoginPage'
import { passwordPolicyDescription, satisfiesPasswordPolicy } from '../features/auth/passwordPolicy'

export function PasswordRecoveryRequestPage() {
  const [email, setEmail] = useState('')
  const [sending, setSending] = useState(false)
  const [sent, setSent] = useState(false)
  const [emailError, setEmailError] = useState<string | null>(null)
  const [requestError, setRequestError] = useState<string | null>(null)
  const emailErrorId = useId()
  const feedback = useFeedback()

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const normalizedEmail = email.trim()
    if (!/^\S+@\S+\.\S+$/.test(normalizedEmail)) {
      setEmailError(normalizedEmail ? 'El formato del correo electrónico no es válido.' : 'El correo electrónico es requerido.')
      return
    }
    setRequestError(null)
    setSending(true)
    try {
      await authApi.requestPasswordReset(normalizedEmail)
      setSent(true)
      feedback.success('Solicitud registrada', 'Si la cuenta existe, recibirás instrucciones para restablecer la contraseña.')
    } catch {
      const message = 'No se pudo enviar la solicitud. Inténtalo nuevamente más tarde.'
      setRequestError(message)
      feedback.error('No se pudo registrar la solicitud', message)
    } finally { setSending(false) }
  }

  return <AuthFrame title="Recuperar contraseña" subtitle="Ingresa tu correo electrónico para recibir un enlace de recuperación." variant="recovery">
    {sent ? <section className="auth-form" aria-live="polite"><p className="auth-form-status" role="status">Si existe una cuenta activa con ese correo, recibirás instrucciones para restablecer la contraseña. Revisa también correo no deseado.</p><Link className="button button-green auth-submit" to="/login">Volver a iniciar sesión</Link><p className="auth-switch"><button className="auth-inline-button" type="button" onClick={() => setSent(false)}>Enviar a otro correo</button></p></section> : <form className="auth-form" onSubmit={submit} aria-busy={sending}>
      <label htmlFor="password-recovery-email"><span className="auth-field-label">Correo electrónico</span><div className="xt-login-input"><input id="password-recovery-email" type="email" placeholder="Tu correo electrónico" autoComplete="email" value={email} onChange={(event) => { setEmail(event.target.value); setEmailError(null); setRequestError(null) }} aria-invalid={Boolean(emailError)} aria-describedby={emailError ? emailErrorId : undefined} required /></div>{emailError && <small id={emailErrorId} className="auth-field-error" role="alert">{emailError}</small>}</label>
      {requestError && <p className="auth-server-error" role="alert">{requestError}</p>}
      <div className="xt-btn-log"><button className="button button-green auth-submit" type="submit" disabled={sending}>{sending ? 'Procesando…' : 'Enviar'}</button></div>
      <p className="auth-switch"><Link to="/login">Cancelar y volver a iniciar sesión</Link></p>
    </form>}
  </AuthFrame>
}

export function PasswordRecoveryResetPage() {
  const [params] = useSearchParams()
  const [token, setToken] = useState(params.get('token') ?? '')
  const [newPassword, setNewPassword] = useState('')
  const [sending, setSending] = useState(false)
  const [passwordVisible, setPasswordVisible] = useState(false)
  const [formError, setFormError] = useState<string | null>(params.get('token') ? null : 'El enlace de restablecimiento no incluye un token válido.')
  const tokenErrorId = useId()
  const passwordErrorId = useId()
  const feedback = useFeedback()
  const navigate = useNavigate()

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    if (!token.trim()) { setFormError('El enlace de restablecimiento no incluye un token válido.'); return }
    if (!satisfiesPasswordPolicy(newPassword)) { setFormError(passwordPolicyDescription); return }
    setFormError(null)
    setSending(true)
    try {
      await authApi.resetPassword({ token: token.trim(), newPassword })
      feedback.success('Contraseña actualizada', 'Inicia sesión con tu nueva contraseña.')
      navigate('/login', { replace: true })
    } catch {
      const message = 'El enlace es inválido, expiró o ya fue utilizado. Solicita uno nuevo para continuar.'
      setFormError(message)
      feedback.error('No se pudo restablecer', message)
    } finally { setSending(false) }
  }

  const passwordRequirements = [
    ['Al menos 3 caracteres', newPassword.length >= 3],
    ['Al menos 1 mayúscula', /[A-Z]/.test(newPassword)],
    ['Al menos 3 números', (newPassword.match(/\d/g)?.length ?? 0) >= 3],
    ['Al menos 2 símbolos', (newPassword.match(/[^A-Za-z0-9]/g)?.length ?? 0) >= 2],
  ] as const

  return <AuthFrame title="Nueva contraseña" subtitle="Usa el enlace recibido y define una contraseña segura." variant="reset">
    <form className="auth-form" onSubmit={submit} aria-busy={sending}>
      <label htmlFor="password-reset-token"><span className="auth-field-label">Token de restablecimiento</span><div className="xt-login-input"><input id="password-reset-token" placeholder="Token de restablecimiento" value={token} onChange={(event) => { setToken(event.target.value); setFormError(null) }} aria-invalid={Boolean(formError && !token.trim())} aria-describedby={formError && !token.trim() ? tokenErrorId : undefined} required /></div>{formError && !token.trim() && <small id={tokenErrorId} className="auth-field-error" role="alert">{formError}</small>}</label>
      <label htmlFor="password-reset-new"><span className="auth-field-label">Nueva contraseña</span><div className="xt-password-container xt-login-input"><input id="password-reset-new" type={passwordVisible ? 'text' : 'password'} placeholder="Nueva contraseña" autoComplete="new-password" minLength={3} aria-describedby={formError && token.trim() ? passwordErrorId : newPassword.length ? 'reset-password-policy' : undefined} value={newPassword} onChange={(event) => { setNewPassword(event.target.value); setFormError(null) }} aria-invalid={Boolean(formError && token.trim())} required /><button className="auth-password-toggle" type="button" aria-label={passwordVisible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={passwordVisible} onClick={() => setPasswordVisible((visible) => !visible)}><FontAwesomeIcon icon={passwordVisible ? faEyeSlash : faEye} /></button></div>{newPassword.length > 0 && <ul id="reset-password-policy" className="auth-password-requirements" aria-label="Requisitos de contraseña">{passwordRequirements.map(([label, valid]) => <li key={label} className={valid ? 'is-valid' : ''}><FontAwesomeIcon icon={faCheck} aria-hidden="true" />{label}</li>)}</ul>}{formError && token.trim() && <small id={passwordErrorId} className="auth-field-error" role="alert">{formError}</small>}</label>
      <div className="xt-btn-log"><button className="button button-green auth-submit" type="submit" disabled={sending}>{sending ? 'Actualizando…' : 'Actualizar contraseña'}</button></div>
      <p className="auth-switch">¿El enlace venció? <Link to="/recuperar-cuenta">Solicita uno nuevo</Link></p>
    </form>
  </AuthFrame>
}
