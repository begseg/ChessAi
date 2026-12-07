import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { useFeedback } from '../components/FeedbackDialog'
import { apiClient } from '../infrastructure/http/apiClient'

type Application = { environment: string; applicationVersion: string; runtime: string; isDevelopment: boolean }
type Entity = { code: string; name: string; description: string; access: string; route: string }

export function AdminTechnicalConfigurationPage({ section }: { section: 'entities' | 'application' }) {
  const feedback = useFeedback()
  const [application, setApplication] = useState<Application | null>(null)
  const [entities, setEntities] = useState<Entity[]>([])
  const [loading, setLoading] = useState(true)
  const load = async () => {
    setLoading(true)
    try {
      if (section === 'entities') setEntities((await apiClient.get<Entity[]>('/admin/system/entities')).data)
      else setApplication((await apiClient.get<Application>('/admin/system/application')).data)
    } catch { feedback.error('No se pudo cargar la configuración técnica', 'Verifica tu rol técnico e inténtalo nuevamente.') }
    finally { setLoading(false) }
  }
  useEffect(() => { void load() }, [section])
  if (section === 'entities') return <section className="admin-page"><div className="admin-page-heading"><span>CONFIGURACIÓN TÉCNICA</span><h1>Entidades</h1><p>Catálogo seguro de módulos y recorridos administrados. No expone tablas, XML, SQL ni edición genérica.</p></div><button className="button button-ghost" type="button" onClick={() => void load()} disabled={loading}>{loading ? 'Actualizando…' : 'Actualizar catálogo'}</button><section className="admin-panel record-grid-panel"><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Módulo</th><th>Descripción</th><th>Acceso</th><th>Recorrido</th></tr></thead><tbody>{entities.map(item => <tr key={item.code}><td><strong>{item.name}</strong><small>{item.code}</small></td><td>{item.description}</td><td>{item.access}</td><td><Link className="button button-small button-outline" to={item.route}>Abrir</Link></td></tr>)}</tbody></table></div>{!loading && entities.length === 0 && <p className="table-empty">No hay módulos técnicos disponibles.</p>}</section></section>
  return <section className="admin-page"><div className="admin-page-heading"><span>CONFIGURACIÓN TÉCNICA</span><h1>Aplicación</h1><p>Información de ejecución segura del sistema local. Los secretos y valores de configuración no se muestran.</p></div><button className="button button-ghost" type="button" onClick={() => void load()} disabled={loading}>{loading ? 'Actualizando…' : 'Actualizar estado'}</button><section className="admin-panel"><dl className="record-detail-grid"><div><dt>Entorno</dt><dd>{application?.environment ?? 'Sin datos'}</dd></div><div><dt>Modo</dt><dd>{application ? application.isDevelopment ? 'Desarrollo' : 'No desarrollo' : 'Sin datos'}</dd></div><div><dt>Versión</dt><dd>{application?.applicationVersion ?? 'Sin datos'}</dd></div><div><dt>Runtime</dt><dd>{application?.runtime ?? 'Sin datos'}</dd></div><div className="record-detail-wide"><dt>Protección</dt><dd>Esta pantalla no expone cadenas de conexión, claves, proveedores OAuth, rutas físicas, XML de legacy ni operaciones arbitrarias sobre el esquema.</dd></div></dl></section></section>
}
