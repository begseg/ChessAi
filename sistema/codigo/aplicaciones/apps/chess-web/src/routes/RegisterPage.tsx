import { useEffect, useId, useState, type FormEvent } from 'react'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faCheck, faEye, faEyeSlash } from '@fortawesome/free-solid-svg-icons'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { clearAuthError, register } from '../features/auth/authSlice'
import { AuthFrame } from './LoginPage'
import { useFeedback } from '../components/FeedbackDialog'
import { passwordPolicyDescription, satisfiesPasswordPolicy } from '../features/auth/passwordPolicy'
import { authReturnPath, googleAuthorizationUrl } from '../features/auth/authNavigation'

export function RegisterPage() {
  const [displayName, setDisplayName] = useState('')
  const [userName, setUserName] = useState('')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [termsAccepted, setTermsAccepted] = useState(false)
  const [passwordVisible, setPasswordVisible] = useState(false)
  const [fieldErrors, setFieldErrors] = useState<{ displayName?: string; userName?: string; email?: string; password?: string; terms?: string }>({})
  const [submitError, setSubmitError] = useState<string | null>(null)
  const displayNameErrorId = useId()
  const userNameErrorId = useId()
  const emailErrorId = useId()
  const passwordErrorId = useId()
  const termsErrorId = useId()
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
    feedback.error('No se pudo crear la cuenta', auth.error)
    dispatch(clearAuthError())
  }, [auth.error, dispatch, feedback])
  useEffect(() => {
    if (auth.user) navigate(returnPath, { replace: true })
  }, [auth.user, navigate, returnPath])

  const clearFieldError = (field: keyof typeof fieldErrors) => {
    setSubmitError(null)
    setFieldErrors((current) => ({ ...current, [field]: undefined }))
  }

  const submit = async (event: FormEvent) => {
    event.preventDefault()
    const normalizedDisplayName = displayName.trim()
    const normalizedUserName = userName.trim()
    const normalizedEmail = email.trim()
    const errors = {
      displayName: normalizedDisplayName.length < 2 ? 'El nombre visible debe tener al menos 2 caracteres.' : undefined,
      userName: !/^[A-Za-z0-9._-]{3,32}$/.test(normalizedUserName) ? 'Usa de 3 a 32 letras, números, punto, guion o guion bajo.' : undefined,
      email: !normalizedEmail ? 'El correo electrónico es requerido.' : !/^\S+@\S+\.\S+$/.test(normalizedEmail) ? 'El formato del correo electrónico no es válido.' : undefined,
      password: !satisfiesPasswordPolicy(password) ? passwordPolicyDescription : undefined,
      terms: !termsAccepted ? 'Debes aceptar los términos de servicio y la política de privacidad.' : undefined,
    }
    if (Object.values(errors).some(Boolean)) {
      setFieldErrors(errors)
      return
    }
    const result = await dispatch(register({ displayName: normalizedDisplayName, userName: normalizedUserName, email: normalizedEmail, password, termsAccepted }))
    if (register.fulfilled.match(result)) navigate(returnPath, { replace: true })
  }

  const passwordRequirements = [
    ['Al menos 3 caracteres', password.length >= 3],
    ['Al menos 1 mayúscula', /[A-Z]/.test(password)],
    ['Al menos 3 números', (password.match(/\d/g)?.length ?? 0) >= 3],
    ['Al menos 2 símbolos', (password.match(/[^A-Za-z0-9]/g)?.length ?? 0) >= 2],
  ] as const

  return (
    <AuthFrame title="Regístrate" subtitle="Completa tus datos y prepara tu próxima partida." variant="register">
      <form className="auth-form" onSubmit={submit} aria-busy={auth.status === 'loading'}>
        <div className="cf-google-button-wrap"><a className="cf-social-button cf-google-button" href={googleAuthorizationUrl(returnPath)}><span className="cf-google-icon" aria-hidden="true">G</span><span>Continuar con Google</span></a></div>
        <div className="auth-separator" aria-hidden="true"><span></span><b>O</b><span></span></div>
        <div className="auth-fields-row xt-row">
          <label htmlFor="register-display-name"><span className="auth-field-label">Nombre visible</span><div className="xt-login-input"><input id="register-display-name" placeholder="Nombre" value={displayName} minLength={2} maxLength={80} autoComplete="name" onChange={(event) => { setDisplayName(event.target.value); clearFieldError('displayName') }} aria-invalid={Boolean(fieldErrors.displayName)} aria-describedby={fieldErrors.displayName ? displayNameErrorId : undefined} required /></div>{fieldErrors.displayName && <small id={displayNameErrorId} className="auth-field-error" role="alert">{fieldErrors.displayName}</small>}</label>
          <label htmlFor="register-user-name"><span className="auth-field-label">Nombre de usuario</span><div className="xt-login-input"><input id="register-user-name" placeholder="Nombre de usuario" value={userName} minLength={3} maxLength={32} pattern="[A-Za-z0-9._-]+" autoComplete="username" onChange={(event) => { setUserName(event.target.value); clearFieldError('userName') }} aria-invalid={Boolean(fieldErrors.userName)} aria-describedby={fieldErrors.userName ? userNameErrorId : 'register-username-help'} required /></div><small id="register-username-help">De 3 a 32 caracteres: letras, números, punto, guion o guion bajo.</small>{fieldErrors.userName && <small id={userNameErrorId} className="auth-field-error" role="alert">{fieldErrors.userName}</small>}</label>
        </div>
        <label htmlFor="register-email"><span className="auth-field-label">Correo electrónico</span><div className="xt-login-input"><input id="register-email" type="email" placeholder="Correo electrónico" autoComplete="email" value={email} onChange={(event) => { setEmail(event.target.value); clearFieldError('email') }} aria-invalid={Boolean(fieldErrors.email)} aria-describedby={fieldErrors.email ? emailErrorId : undefined} required /></div>{fieldErrors.email && <small id={emailErrorId} className="auth-field-error" role="alert">{fieldErrors.email}</small>}</label>
        <label htmlFor="register-password"><span className="auth-field-label">Contraseña</span><div className="xt-password-container xt-login-input"><input id="register-password" type={passwordVisible ? 'text' : 'password'} placeholder="Contraseña" autoComplete="new-password" minLength={3} aria-describedby={fieldErrors.password ? passwordErrorId : password.length ? 'register-password-policy' : undefined} value={password} onChange={(event) => { setPassword(event.target.value); clearFieldError('password') }} aria-invalid={Boolean(fieldErrors.password)} required /><button className="auth-password-toggle" type="button" aria-label={passwordVisible ? 'Ocultar contraseña' : 'Mostrar contraseña'} aria-pressed={passwordVisible} onClick={() => setPasswordVisible((visible) => !visible)}><FontAwesomeIcon icon={passwordVisible ? faEyeSlash : faEye} /></button></div>{password.length > 0 && <ul id="register-password-policy" className="auth-password-requirements" aria-label="Requisitos de contraseña">{passwordRequirements.map(([label, valid]) => <li key={label} className={valid ? 'is-valid' : ''}><FontAwesomeIcon icon={faCheck} aria-hidden="true" />{label}</li>)}</ul>}{fieldErrors.password && <small id={passwordErrorId} className="auth-field-error" role="alert">{fieldErrors.password}</small>}</label>
        <label className="preference-check xt-checkbox-label" htmlFor="register-terms"><input id="register-terms" type="checkbox" checked={termsAccepted} onChange={(event) => { setTermsAccepted(event.target.checked); clearFieldError('terms') }} aria-invalid={Boolean(fieldErrors.terms)} aria-describedby={fieldErrors.terms ? termsErrorId : undefined} required /><span>Al crear tu cuenta aceptas los términos de servicio y la política de privacidad de ChessFace.</span>{fieldErrors.terms && <small id={termsErrorId} className="auth-field-error" role="alert">{fieldErrors.terms}</small>}</label>
        {submitError && <p className="auth-server-error" role="alert">{submitError}</p>}
        <div className="xt-btn-log"><button className="button button-green auth-submit" type="submit" disabled={auth.status === 'loading'}>{auth.status === 'loading' ? 'Registrando…' : 'Registrarse'}</button></div>
        <p className="auth-switch">¿Ya tienes una cuenta? <Link to="/login">Ingresa aquí</Link></p>
      </form>
    </AuthFrame>
  )
}
