import { useEffect, useId, useRef, useState, type FormEvent } from 'react'
import { createPortal } from 'react-dom'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faEye, faEyeSlash } from '@fortawesome/free-solid-svg-icons'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { clearAuthError, login } from '../features/auth/authSlice'
import { authApi } from '../features/auth/authApi'
import { authReturnPath, googleAuthorizationUrl } from '../features/auth/authNavigation'
import { BrandLogo } from '../components/BrandLogo'
import { useFeedback } from '../components/FeedbackDialog'
import './LegacyIdentityPages.css'

export function LoginPage() {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [passwordVisible, setPasswordVisible] = useState(false)
  const [recoveryOpen, setRecoveryOpen] = useState(false)
  const [recoveryEmail, setRecoveryEmail] = useState('')
  const [recoveryStatus, setRecoveryStatus] = useState<string | null>(null)
  const [recoveryError, setRecoveryError] = useState<string | null>(null)
  const [recoverySending, setRecoverySending] = useState(false)
  const [fieldErrors, setFieldErrors] = useState<{ email?: string; password?: string }>({})
  const [submitError, setSubmitError] = useState<string | null>(null)
  const emailErrorId = useId()
  const passwordErrorId = useId()
  const recoveryTriggerRef = useRef<HTMLButtonElement>(null)
  const recoverySendingRef = useRef(false)
  const auth = useAppSelector((state) => state.auth)
  const dispatch = useAppDispatch()
  const navigate = useNavigate()
  const location = useLocation()
  const feedback = useFeedback()
  const returnPath = authReturnPath(location.state, location.search)

  useEffect(() => () => { dispatch(clearAuthError()) }, [dispatch])
  useEffect(() => {
    if (!auth.error) return
    setSubmitError(auth.error)
    feedback.error('No se pudo iniciar sesión', auth.error)
    dispatch(clearAuthError())
  }, [auth.error, dispatch, feedback])
  useEffect(() => {
    if (new URLSearchParams(location.search).get('oauth') !== 'failed') return
    feedback.error('No se pudo continuar con Google', 'Google no devolvió una cuenta verificada. Intenta de nuevo o inicia sesión con tu correo.')
    navigate(`/login?returnUrl=${encodeURIComponent(returnPath)}`, { replace: true })
  }, [feedback, location.search, navigate, returnPath])
  useEffect(() => {
    if (new URLSearchParams(location.search).get('session') !== 'expired') return
    feedback.info('Sesión finalizada', 'Tu sesión venció o fue revocada. Ingresa nuevamente para continuar.')
    navigate(`/login?returnUrl=${encodeURIComponent(returnPath)}`, { replace: true })
  }, [feedback, location.search, navigate, returnPath])
  useEffect(() => {
    if (!auth.user) return
    navigate(returnPath, { replace: true })
  }, [auth.user, navigate, returnPath])
  useEffect(() => { recoverySendingRef.current = recoverySending }, [recoverySending])
  useEffect(() => {
    if (!recoveryOpen) return
    const previousOverflow = document.body.style.overflow
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape' && !recoverySendingRef.current) setRecoveryOpen(false)
    }
    document.body.style.overflow = 'hidden'
    document.addEventListener('keydown', closeOnEscape)
    return () => {
      document.body.style.overflow = previousOverflow
      document.removeEventListener('keydown', closeOnEscape)
      recoveryTriggerRef.current?.focus()
    }
  }, [recoveryOpen])

  const updateEmail = (value: string) => {
    setEmail(value)
    setSubmitError(null)
    setFieldErrors((current) => ({ ...current, email: undefined }))
  }
  const updatePassword = (value: string) => {
    setPassword(value)
    setSubmitError(null)
    setFieldErrors((current) => ({ ...current, password: undefined }))
  }

  const openRecovery = () => {
    setRecoveryEmail(email.trim())
    setRecoveryError(null)
    setRecoveryStatus(null)
    setRecoveryOpen(true)
  }

  const closeRecovery = () => {
    if (recoverySending) return
    setRecoveryOpen(false)
  }

  const submitRecovery = async (event: FormEvent) => {
    event.preventDefault()
    const normalizedEmail = recoveryEmail.trim()
    if (!/^\S+@\S+\.\S+$/.test(normalizedEmail)) {
      setRecoveryError(normalizedEmail ? 'El formato del correo electrónico no es válido.' : 'El correo electrónico es requerido.')
      return
    }
    setRecoveryError(null)
    setRecoveryStatus('Enviando solicitud de recuperación...')
    setRecoverySending(true)
    try {
      await authApi.requestPasswordReset(normalizedEmail)
      setRecoveryStatus('Si existe una cuenta activa con ese correo, recibirás instrucciones para restablecer la contraseña.')
    } catch {
      setRecoveryStatus(null)
      setRecoveryError('No se pudo enviar la solicitud. Inténtalo nuevamente más tarde.')
    } finally {
      setRecoverySending(false)
    }
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const normalizedEmail = email.trim()
    const errors = {
      email: !normalizedEmail ? 'El correo electrónico es requerido.' : !/^\S+@\S+\.\S+$/.test(normalizedEmail) ? 'El formato del correo electrónico no es válido.' : undefined,
      password: !password ? 'La contraseña es requerida.' : password.length < 3 ? 'La contraseña debe tener al menos 3 caracteres.' : undefined,
    }
    if (errors.email || errors.password) {
      setFieldErrors(errors)
      return
    }
    const result = await dispatch(login({ email: normalizedEmail, password }))
    if (login.fulfilled.match(result)) {
      navigate(returnPath, { replace: true })
    }
  }

  return (
    <AuthFrame variant="login" title="Ingresa" subtitle="Usa tus redes o ingresa con tu correo para continuar.">
      <form className="auth-form" onSubmit={submit} aria-busy={auth.status === 'loading'}>
        <div className="cf-google-button-wrap"><a className="cf-social-button cf-google-button" href={googleAuthorizationUrl(returnPath)}><span className="cf-google-icon" aria-hidden="true">G</span><span>Continuar con Google</span></a></div>
        <div className="auth-separator" aria-hidden="true"><span></span><b>O</b><span></span></div>
        <label><span className="auth-field-label">Correo electrónico</span><div className="xt-login-input"><input type="email" placeholder="Correo electrónico" autoComplete="email" value={email} onChange={(event) => updateEmail(event.target.value)} aria-invalid={Boolean(fieldErrors.email)} aria-describedby={fieldErrors.email ? emailErrorId : undefined} required /></div>{fieldErrors.email && <small id={emailErrorId} className="auth-field-error" role="alert">{fieldErrors.email}</small>}</label>
        <label><span className="auth-field-label">Contraseña</span><div className="xt-password-container xt-login-input"><input type={passwordVisible ? 'text' : 'password'} placeholder="Contraseña" autoComplete="current-password" minLength={3} value={password} onChange={(event) => updatePassword(event.target.value)} aria-invalid={Boolean(fieldErrors.password)} aria-describedby={fieldErrors.password ? passwordErrorId : undefined} required /><button className="auth-password-toggle" type="button" aria-label={passwordVisible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={passwordVisible} onClick={() => setPasswordVisible((visible) => !visible)}><FontAwesomeIcon icon={passwordVisible ? faEyeSlash : faEye} /></button></div>{fieldErrors.password && <small id={passwordErrorId} className="auth-field-error" role="alert">{fieldErrors.password}</small>}</label>
        {submitError && <p className="auth-server-error" role="alert">{submitError}</p>}
        <div className="xt-btn-log"><button className="button button-green auth-submit" type="submit" disabled={auth.status === 'loading'}>{auth.status === 'loading' ? 'Ingresando…' : 'Ingresar'}</button></div>
        <p className="auth-switch"><button ref={recoveryTriggerRef} className="auth-inline-button" type="button" onClick={openRecovery}>¿Olvidaste tu contraseña?</button></p>
        <p className="auth-switch">¿Aún no tienes cuenta? <Link to="/registro">Regístrate gratis</Link></p>
      </form>
      {recoveryOpen && typeof document !== 'undefined' && createPortal(<div className="auth-recovery-dialog-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) closeRecovery() }}>
        <section className="auth-recovery-dialog" role="dialog" aria-modal="true" aria-labelledby="login-recovery-title">
          <button className="auth-recovery-dialog-close" type="button" aria-label="Cerrar recuperación de contraseña" onClick={closeRecovery} disabled={recoverySending}>×</button>
          <h3 id="login-recovery-title">Recuperar contraseña</h3>
          <p>Ingresa tu correo electrónico para recibir un enlace de recuperación.</p>
          <form onSubmit={submitRecovery} aria-busy={recoverySending}>
            <label htmlFor="login-recovery-email"><span className="sr-only">Correo electrónico</span><input id="login-recovery-email" type="email" placeholder="Tu correo electrónico" autoComplete="email" autoFocus value={recoveryEmail} onChange={(event) => { setRecoveryEmail(event.target.value); setRecoveryError(null); setRecoveryStatus(null) }} aria-invalid={Boolean(recoveryError)} /></label>
            {recoveryStatus && <p className="auth-form-status" role="status">{recoveryStatus}</p>}
            {recoveryError && <p className="auth-server-error" role="alert">{recoveryError}</p>}
            <footer><button className="button button-secondary" type="button" onClick={closeRecovery} disabled={recoverySending}>Cancelar</button><button className="button button-green" type="submit" disabled={recoverySending}>{recoverySending ? 'Procesando…' : 'Enviar'}</button></footer>
          </form>
        </section>
      </div>, document.body)}
    </AuthFrame>
  )
}

export function AuthFrame({ title, subtitle, children, variant }: { title: string; subtitle: string; children: React.ReactNode; variant?: 'login' | 'register' | 'recovery' | 'reset' }) {
  const mode = variant ?? (title === 'Crea tu cuenta' ? 'register' : title === 'Recupera tu cuenta' || title === 'Recuperar contraseña' ? 'recovery' : title === 'Nueva contraseña' ? 'reset' : 'login')
  const isRegistration = mode === 'register'
  // Recovery is a modal in ChessLogin, but its direct, linkable local routes
  // use the same authenticated-shell language when a mail client opens them.
  const usesLegacyAuthShell = true
  const isRecovery = mode === 'recovery'
  const isReset = mode === 'reset'
  const eyebrow = isRegistration ? 'CREA TU CUENTA' : isRecovery ? 'RECUPERA TU ACCESO' : isReset ? 'RESTABLECE TU CONTRASEÑA' : 'BIENVENIDO DE VUELTA'
  const showcaseTitle = isRegistration
    ? 'Empieza tu ruta de ajedrez online'
    : isRecovery
      ? 'Recupera el control de tu cuenta'
      : isReset
        ? 'Define una nueva contraseña segura'
        : 'Entra a tu tablero ChessFace'
  const showcaseCopy = isRegistration
    ? 'Arma tu perfil, entra a academias, resuelve tácticas y compite en torneos desde ChessFace.'
    : isRecovery || isReset
      ? 'Mantén tu cuenta protegida y continúa tus partidas, lecciones, academias y torneos con seguridad.'
      : 'Continúa tus partidas, lecciones, academias y torneos desde una experiencia más clara y elegante.'
  const highlights = isRegistration ? ['Gratis para empezar', '+100 academias', 'ELO y progreso'] : isRecovery || isReset ? ['Enlace seguro', 'Un solo uso', 'Cuenta protegida'] : ['125K+ jugadores', '48 lecciones', '24/7 entrenamiento']
  const formTitle = isRegistration ? 'Regístrate' : title

  const legacyTemplate = mode === 'login' ? 'ChessLogin' : mode === 'register' ? 'ChessRegister' : undefined

  return <div className={`auth-page auth-page--${mode} ${usesLegacyAuthShell ? 'xt-bodyx legacy-auth-template' : ''}`} data-template={legacyTemplate}>
    <div className={`auth-shell ${usesLegacyAuthShell ? 'xt-auth-shell' : ''}`}>
      <section className={`auth-showcase ${usesLegacyAuthShell ? 'xt-auth-copy' : ''}`} aria-labelledby="auth-showcase-title">
        <span className={usesLegacyAuthShell ? 'xt-auth-eyebrow' : 'auth-eyebrow'}>{eyebrow}</span>
        <h1 id="auth-showcase-title">{showcaseTitle}</h1>
        <p>{showcaseCopy}</p>
        <div className="auth-highlights" aria-label="Beneficios ChessFace">
          {highlights.map((highlight) => <span key={highlight}><strong>{highlight}</strong></span>)}
        </div>
      </section>
      <section className={`auth-card ${usesLegacyAuthShell ? 'xt-cont-body' : ''}`} aria-labelledby="auth-form-title">
        <div className="auth-brand"><BrandLogo /></div>
        <h2 id="auth-form-title" className={usesLegacyAuthShell ? 'xt-title' : undefined}>{formTitle}</h2>
        <p className={usesLegacyAuthShell ? 'xt-auth-subtitle' : undefined}>{subtitle}</p>
        {children}
      </section>
    </div>
  </div>
}
