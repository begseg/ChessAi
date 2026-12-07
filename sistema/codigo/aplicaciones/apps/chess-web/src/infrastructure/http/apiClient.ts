import axios, { type InternalAxiosRequestConfig } from 'axios'

let accessToken: string | null = null
let unauthorizedHandler: (() => void) | null = null
let sessionRefreshHandler: (() => Promise<string | null>) | null = null
let sessionRefreshPromise: Promise<string | null> | null = null
export type AccessProblem = { title: string; message: string }
let accessProblemHandler: ((problem: AccessProblem) => void) | null = null

type RetriableRequestConfig = InternalAxiosRequestConfig & { chessSessionRetried?: boolean }

export const setAccessToken = (token: string | null) => {
  accessToken = token
}

export const setUnauthorizedHandler = (handler: (() => void) | null) => {
  unauthorizedHandler = handler
}

export const setSessionRefreshHandler = (handler: (() => Promise<string | null>) | null) => {
  sessionRefreshHandler = handler
  if (!handler) sessionRefreshPromise = null
}

export const refreshAuthenticatedSession = () => {
  if (!sessionRefreshHandler) return Promise.resolve(null)
  if (!sessionRefreshPromise) {
    sessionRefreshPromise = sessionRefreshHandler().finally(() => {
      sessionRefreshPromise = null
    })
  }
  return sessionRefreshPromise
}

export const setAccessProblemHandler = (handler: ((problem: AccessProblem) => void) | null) => {
  accessProblemHandler = handler
}

export const isRequestConflict = (error: unknown) => axios.isAxiosError(error) && error.response?.status === 409

const domainErrorMessages: Record<string, string> = {
  'academy.country_not_found': 'El país seleccionado ya no está activo. Elige otro país o deja el campo sin asignar.',
  'academy.invalid_website': 'El enlace web debe iniciar con http:// o https:// y no puede incluir usuario ni contraseña.',
  'academy.invalid_mobile': 'El celular institucional sólo admite números y los símbolos +, -, espacios o paréntesis.',
  'academy.invalid_contact_phone': 'El teléfono institucional sólo admite números y los símbolos +, -, espacios o paréntesis.',
  'academy.owner_required': 'No se pudo identificar al propietario de la academia. Cierra sesión e ingresa nuevamente.',
  'academy.code_exhausted': 'No hay códigos de academia disponibles. Comunícate con un administrador.',
  'academy_contact.academy_required': 'No se pudo asociar el contacto a la academia. Inténtalo nuevamente.',
  'identity.access_denied': 'Tu usuario puede consultar esta sección, pero no tiene permiso para crear academias. Solicita el rol de Propietario de academia o Administrador.',
  'identity.invalid_session': 'Tu sesión ya no es válida. Cierra sesión e ingresa nuevamente para crear la academia.',
  'battle_rush.insufficient_puzzles': 'No quedan ejercicios nuevos de esta dificultad que ambos jugadores puedan resolver. Selecciona otra dificultad.',
  'battle_rush.friend_required': 'Este reto sólo puede enviarse a un usuario que figure en tu lista de amigos.',
  'battle_rush.opponent_not_found': 'El jugador seleccionado ya no está disponible.',
  'battle_rush.invalid_configuration': 'Revisa el tiempo, la cantidad de ejercicios y el máximo de errores del reto.',
}

const textValue = (value: unknown) => typeof value === 'string' && value.trim().length > 0 ? value.trim() : undefined

export const requestErrorDetail = (error: unknown) => {
  if (!axios.isAxiosError(error)) return undefined
  const status = error.response?.status
  const payload = error.response?.data
  if (!payload || typeof payload !== 'object') {
    if (status === 401) return 'Tu sesión venció. Inicia sesión nuevamente antes de crear la academia.'
    if (status === 403) return 'Tu usuario puede consultar esta sección, pero no tiene permiso para crear academias. Solicita el rol de Propietario de academia o Administrador.'
    return undefined
  }

  const problem = payload as { detail?: unknown; code?: unknown; errors?: unknown }
  const code = textValue(problem.code)
  if (code && domainErrorMessages[code]) return domainErrorMessages[code]

  const detail = textValue(problem.detail)
  if (detail) return detail

  // ASP.NET Core sends model-binding failures as an RFC 7807 `errors` object,
  // not as `detail`. Surface only the first validation message: it is user
  // supplied validation text and avoids leaking server internals.
  if (problem.errors && typeof problem.errors === 'object') {
    const first = Object.values(problem.errors as Record<string, unknown>)
      .flatMap(value => Array.isArray(value) ? value : [value])
      .map(textValue)
      .find((value): value is string => value !== undefined)
    if (first) return first
  }

  if (status === 401) return 'Tu sesión venció. Inicia sesión nuevamente antes de crear la academia.'
  if (status === 403) return 'Tu usuario puede consultar esta sección, pero no tiene permiso para crear academias. Solicita el rol de Propietario de academia o Administrador.'
  return undefined
}

export const accessProblemFrom = (error: unknown): AccessProblem | undefined => {
  if (!axios.isAxiosError(error)) return undefined
  const status = error.response?.status
  const payload = error.response?.data
  const code = payload && typeof payload === 'object' && 'code' in payload ? (payload as { code?: unknown }).code : undefined
  if (code === 'teaching.session_not_found') return { title: 'Sesión docente no disponible', message: 'Esta sesión no está asignada a tu perfil docente. Revisa tus sesiones desde Docencia.' }
  if (typeof code === 'string' && /^(academy|course|offering|enrollment|classroom|payment|classroom_recording)\./.test(code) && code.endsWith('not_found')) {
    return { title: 'Recurso no disponible', message: 'El recurso no existe o pertenece a otra academia. Regresa a Mi gestión para continuar con los recursos que tienes asignados.' }
  }
  if (status === 403 || code === 'identity.access_denied') return { title: 'Permiso insuficiente', message: 'Tu perfil no tiene permiso para realizar esta acción. Si necesitas acceso operativo, solicita la asignación correspondiente.' }
  return undefined
}

/** Safe, shared recovery copy for transport faults. Authentication form
 * failures remain local to their form so a bad password is not announced as a
 * global infrastructure problem. */
export const requestProblemFrom = (error: unknown): AccessProblem | undefined => {
  const accessProblem = accessProblemFrom(error)
  if (accessProblem) return accessProblem
  if (!axios.isAxiosError(error)) return undefined
  const requestUrl = error.config?.url ?? ''
  if (requestUrl.startsWith('/auth/')) return undefined
  if (!error.response) return { title: 'No se pudo conectar', message: 'No pudimos comunicarnos con ChessFace. Revisa tu conexión e inténtalo nuevamente.' }
  if (error.response.status >= 500) return { title: 'Servicio no disponible', message: 'ChessFace no pudo completar la solicitud. Espera un momento e inténtalo nuevamente.' }
  return undefined
}

export const apiClient = axios.create({
  baseURL: '/api/v1',
  withCredentials: true,
  timeout: 15_000,
  headers: { 'Content-Type': 'application/json' },
})

apiClient.interceptors.request.use((config) => {
  if (accessToken) {
    config.headers.Authorization = `Bearer ${accessToken}`
  }
  return config
})

apiClient.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    const requestUrl = axios.isAxiosError(error) ? error.config?.url ?? '' : ''
    if (accessToken && axios.isAxiosError(error) && error.response?.status === 401 && !requestUrl.startsWith('/auth/') && error.config) {
      const request = error.config as RetriableRequestConfig
      if (!request.chessSessionRetried) {
        request.chessSessionRetried = true
        try {
          const renewedToken = await refreshAuthenticatedSession()
          if (renewedToken) {
            request.headers.Authorization = `Bearer ${renewedToken}`
            return apiClient.request(request)
          }
        } catch {
          // The mounted auth boundary owns the user-facing expiration flow.
        }
      }
      unauthorizedHandler?.()
    }
    const requestProblem = requestProblemFrom(error)
    if (requestProblem) accessProblemHandler?.(requestProblem)
    return Promise.reject(error)
  },
)
