import { type FormEvent, useCallback, useEffect, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import { useAppDispatch, useAppSelector } from '../app/hooks'
import { restoreSession } from '../features/auth/authSlice'
import { apiClient, requestErrorDetail } from '../infrastructure/http/apiClient'

type ManagedAcademy = { id: string; code: string; name: string; description: string; isActive: boolean }
type Enrollment = { enrollmentId: string; academyName: string; courseName: string; offeringName: string; availableSessions: number }
type Country = { id: string; code: string; name: string }
type AcademyForm = {
  name: string
  description: string
  countryId: string
  websiteUrl: string
  mobilePhone: string
  contactEmail: string
  contactPhone: string
  contactFirstName: string
  contactLastName: string
  contactMobilePhone: string
  contactPersonEmail: string
  accountHolder: string
  accountNumber: string
  interbankCode: string
  binanceWallet: string
}

const emptyAcademyForm = (email = ''): AcademyForm => ({
  name: '',
  description: '',
  countryId: '',
  websiteUrl: '',
  mobilePhone: '',
  contactEmail: email,
  contactPhone: '',
  contactFirstName: '',
  contactLastName: '',
  contactMobilePhone: '',
  contactPersonEmail: email,
  accountHolder: '',
  accountNumber: '',
  interbankCode: '',
  binanceWallet: '',
})

const optional = (value: string) => value.trim() || null
const createAcademyRequest = (form: AcademyForm) => ({
  code: null,
  name: form.name.trim(),
  description: optional(form.description),
  countryId: optional(form.countryId),
  websiteUrl: optional(form.websiteUrl),
  mobilePhone: optional(form.mobilePhone),
  contactEmail: optional(form.contactEmail),
  contactPhone: optional(form.contactPhone),
  contactFirstName: optional(form.contactFirstName),
  contactLastName: optional(form.contactLastName),
  contactMobilePhone: optional(form.contactMobilePhone),
  contactPersonEmail: optional(form.contactPersonEmail),
  accountHolder: optional(form.accountHolder),
  accountNumber: optional(form.accountNumber),
  interbankCode: optional(form.interbankCode),
  binanceWallet: optional(form.binanceWallet),
})

export function AdminManagementHomePage() {
  const user = useAppSelector((state) => state.auth.user)
  const dispatch = useAppDispatch()
  const navigate = useNavigate()
  const [searchParams] = useSearchParams()
  const roles = user?.roles ?? []
  const isTeacher = roles.includes('Teacher')
  const [academies, setAcademies] = useState<ManagedAcademy[]>([])
  const [enrollments, setEnrollments] = useState<Enrollment[]>([])
  const [countries, setCountries] = useState<Country[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [isCreating, setIsCreating] = useState(false)
  const [showCreate, setShowCreate] = useState(() => searchParams.get('crear') === 'academia')
  const [form, setForm] = useState<AcademyForm>(() => emptyAcademyForm(user?.email))
  const [logo, setLogo] = useState<File | null>(null)
  const [banner, setBanner] = useState<File | null>(null)
  const [createError, setCreateError] = useState<string | null>(null)

  const load = useCallback(async () => {
    setIsLoading(true)
    setLoadError(null)
    try {
      const [academyResponse, learningResponse, countryResponse] = await Promise.all([
        apiClient.get<ManagedAcademy[]>('/management/academies'),
        apiClient.get<Enrollment[]>('/learning/mine'),
        apiClient.get<Country[]>('/management/countries'),
      ])
      setAcademies(academyResponse.data)
      setEnrollments(learningResponse.data)
      setCountries(countryResponse.data)
    } catch {
      setLoadError('No se pudo cargar tu espacio de gestión. Inténtalo nuevamente.')
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => { void load() }, [load])
  const set = <K extends keyof AcademyForm>(field: K, value: AcademyForm[K]) => setForm((current) => ({ ...current, [field]: value }))

  const createAcademy = async (event: FormEvent) => {
    event.preventDefault()
    setCreateError(null)
    setIsCreating(true)
    try {
      const created = (await apiClient.post<ManagedAcademy>('/management/academies', createAcademyRequest(form))).data
      await dispatch(restoreSession()).unwrap()
      if (logo || banner) {
        const media = new FormData()
        if (logo) media.append('logo', logo)
        if (banner) media.append('banner', banner)
        await apiClient.post(`/admin/academies/${created.id}/media`, media)
      }
      navigate('/admin/academias', { replace: true })
    } catch (error) {
      setCreateError(requestErrorDetail(error) ?? 'No se pudo crear la academia. Revisa los datos e inténtalo nuevamente.')
    } finally {
      setIsCreating(false)
    }
  }

  return (
    <section className="admin-page">
      <header className="admin-page-heading">
        <span>MI GESTIÓN</span>
        <h1>Hola, {user?.displayName ?? 'jugador'}</h1>
        <p>Administra tus espacios propios y consulta tus inscripciones. Las opciones se habilitan según tu rol y tus asignaciones.</p>
      </header>
      <section className="admin-panel">
        <h2>Tus academias</h2>
        {isLoading ? <p>Cargando tus academias…</p> : loadError ? <><p role="status">{loadError}</p><button className="button button-ghost" type="button" onClick={() => void load()}>Reintentar</button></> : academies.length === 0 ? <><p>Aún no administras una academia. Puedes crear la primera con tu cuenta; quedarás como propietario y podrás completar su configuración.</p><button className="button button-green" type="button" onClick={() => setShowCreate(true)}>Crear mi academia</button></> : <><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Academia</th><th>Código</th><th>Estado</th></tr></thead><tbody>{academies.map((academy) => <tr key={academy.id}><td><strong>{academy.name}</strong><small>{academy.description || 'Sin descripción'}</small></td><td><code>{academy.code}</code></td><td>{academy.isActive ? 'Publicada' : 'En configuración'}</td></tr>)}</tbody></table></div><div className="record-actions"><Link className="button button-green" to="/admin/academias">Administrar academias</Link><button className="button button-ghost" type="button" onClick={() => setShowCreate(true)}>Crear otra academia</button></div></>}
      </section>
      {showCreate && <section className="admin-panel record-editor">
        <div className="record-editor-heading"><div><span>Nueva academia</span><h2>Crea tu espacio de gestión</h2><p>Completa la información de la academia. El código y el propietario se asignan automáticamente al guardar.</p></div><button className="button button-small button-ghost" type="button" onClick={() => setShowCreate(false)}>Cancelar</button></div>
        <form className="academy-form" onSubmit={(event) => void createAcademy(event)}>
          <fieldset>
            <legend>Información general</legend>
            <label>Nombre de la academia<input required maxLength={200} value={form.name} onChange={(event) => set('name', event.target.value)} /></label>
            <label>País<select value={form.countryId} onChange={(event) => set('countryId', event.target.value)}><option value="">Sin país asignado</option>{countries.map((country) => <option key={country.id} value={country.id}>{country.name}</option>)}</select></label>
            <label className="academy-wide">Descripción<textarea maxLength={2000} value={form.description} onChange={(event) => set('description', event.target.value)} /></label>
            <label>Enlace web<input type="url" placeholder="https://..." value={form.websiteUrl} onChange={(event) => set('websiteUrl', event.target.value)} /></label>
            <label>Celular institucional<input inputMode="numeric" pattern="[0-9]*" value={form.mobilePhone} onChange={(event) => set('mobilePhone', event.target.value)} /></label>
          </fieldset>
          <fieldset>
            <legend>Imagen institucional</legend>
            <label>Logo (PNG, JPG o WebP; máx. 5 MB)<input accept="image/png,image/jpeg,image/webp" type="file" onChange={(event) => setLogo(event.target.files?.[0] ?? null)} /></label>
            <label>Foto de portada (PNG, JPG o WebP; máx. 5 MB)<input accept="image/png,image/jpeg,image/webp" type="file" onChange={(event) => setBanner(event.target.files?.[0] ?? null)} /></label>
          </fieldset>
          <fieldset>
            <legend>Persona de contacto</legend>
            <label>Nombres<input value={form.contactFirstName} onChange={(event) => set('contactFirstName', event.target.value)} /></label>
            <label>Apellidos<input value={form.contactLastName} onChange={(event) => set('contactLastName', event.target.value)} /></label>
            <label>Correo de contacto<input type="email" value={form.contactPersonEmail} onChange={(event) => set('contactPersonEmail', event.target.value)} /></label>
            <label>Celular de contacto<input inputMode="numeric" pattern="[0-9]*" value={form.contactMobilePhone} onChange={(event) => set('contactMobilePhone', event.target.value)} /></label>
          </fieldset>
          <fieldset>
            <legend>Datos visibles de contacto</legend>
            <label>Correo institucional<input type="email" value={form.contactEmail} onChange={(event) => set('contactEmail', event.target.value)} /></label>
            <label>Teléfono institucional<input value={form.contactPhone} onChange={(event) => set('contactPhone', event.target.value)} /></label>
          </fieldset>
          <fieldset>
            <legend>Información de cuenta</legend>
            <label>Titular de la cuenta<input value={form.accountHolder} onChange={(event) => set('accountHolder', event.target.value)} /></label>
            <label>Número de cuenta<input inputMode="numeric" pattern="[0-9]*" value={form.accountNumber} onChange={(event) => set('accountNumber', event.target.value)} /></label>
            <label>Código interbancario (CCI)<input inputMode="numeric" pattern="[0-9]*" value={form.interbankCode} onChange={(event) => set('interbankCode', event.target.value)} /></label>
            <label>Wallet Binance<input maxLength={50} value={form.binanceWallet} onChange={(event) => set('binanceWallet', event.target.value)} /></label>
          </fieldset>
          {createError && <p className="form-error" role="alert">{createError}</p>}
          <div className="record-editor-actions"><button className="button button-ghost" type="button" onClick={() => setShowCreate(false)}>Cancelar</button><button className="button button-green" disabled={isCreating}>{isCreating ? 'Creando…' : 'Crear academia'}</button></div>
        </form>
      </section>}
      <section className="admin-panel">
        <h2>Tus inscripciones</h2>
        {isLoading ? <p>Cargando tus inscripciones…</p> : loadError ? <p>La información de inscripciones estará disponible cuando se pueda restablecer la conexión.</p> : enrollments.length === 0 ? <><p>No tienes matrículas activas. Explora el catálogo público para encontrar una academia o un curso.</p><Link className="button button-ghost" to="/academias">Explorar academias</Link></> : <div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Academia</th><th>Curso</th><th>Oferta</th><th>Sesiones</th></tr></thead><tbody>{enrollments.map((enrollment) => <tr key={enrollment.enrollmentId}><td>{enrollment.academyName}</td><td>{enrollment.courseName}</td><td>{enrollment.offeringName}</td><td>{enrollment.availableSessions} disponible(s)</td></tr>)}</tbody></table></div>}
      </section>
      {isTeacher && <section className="admin-panel"><h2>Docencia</h2><p>Consulta tus sesiones, tareas y el progreso de tus estudiantes en el espacio de docencia.</p><Link className="button button-ghost" to="/docente">Ir a docencia</Link></section>}
    </section>
  )
}
