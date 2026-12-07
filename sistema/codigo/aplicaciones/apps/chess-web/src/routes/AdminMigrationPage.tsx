import { useEffect, useState, type FormEvent } from 'react'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faFileCode, faShieldHalved } from '@fortawesome/free-solid-svg-icons'
import { apiClient } from '../infrastructure/http/apiClient'
import { useFeedback } from '../components/FeedbackDialog'
import { BackofficePagination, useBackofficePagination } from '../components/Pagination'

type Inspection = { kind: string; identifier?: string; elementCount: number; cDataCount: number; sha256: string; isQuarantined: boolean; quarantineReasons: string[] }
type Staged = Inspection & { id: string; originLabel: string; contentSha256: string; createdAtUtc: string; stagingOrder: number }
type StagingSummary = { total: number; quarantined: number; tableCount: number; workflowCount: number; otherCount: number; tablesWithoutApprovedReview: number; workflowsWithoutDispositionReview: number }
type WorkflowReviewQueueItem = { stagingId: string; workflowId: string; name: string; originLabel: string; stagingOrder: number; isQuarantined: boolean; declaredActivityCount: number; reviewedActivityCount: number; hasWorkflowReview: boolean; state: 'AwaitingWorkflowReview' | 'AwaitingActivityReviews' | 'ReadyForExternalDecision' | 'InvalidStagedContract'; latestDispositionReview?: WorkflowDispositionReview }
type ReviewField = { sourceId: string; disposition: 'Mapped' | 'Ignored' | 'ManualReview'; targetField?: string }
type MappingReview = { id: string; stagingId: string; tableId: string; isApproved: boolean; notes: string; fields: ReviewField[]; createdAtUtc: string; reviewOrder: number }
type TableContract = {
  stagingId: string; tableId: string; singularName: string; pluralName: string; physicalName?: string; proposedTarget?: string; automaticImportAllowed: boolean
  columns: { sourceId: string; name: string; dataType: string; required: boolean; referencedTableId?: string; implementation: string; proposedTargetField?: string; requiresManualReview: boolean }[]
  latestReview?: MappingReview
}
type WorkflowContract = {
  stagingId: string; workflowId: string; name: string; allowedInvokers: string[]; outputNames: string[]; requiresManualReplacement: boolean
  activities: { id: string; name: string; type: string; mode?: string; storedProcedureName?: string; inputNames: string[]; requiresManualReplacement: boolean; latestDispositionReview?: WorkflowActivityDispositionReview }[]
  modernReplacement?: { modernOperation: string; modernRoute?: string; status: 'Implemented' | 'Deferred' | 'Partial'; note: string }
  latestDispositionReview?: WorkflowDispositionReview
}
type WorkflowDispositionReview = { id: string; stagingId: string; workflowId: string; suggestedDisposition: 'PendingDecision' | 'ReplaceWithTypedUseCase' | 'Retire' | 'Defer'; suggestedModernOperation?: string; suggestedModernRoute?: string; requiresManualReplacement: boolean; declaredActivityCount: number; decisionOwner: string; notes: string; createdAtUtc: string; reviewOrder: number }
type WorkflowActivityDispositionReview = { id: string; stagingId: string; workflowId: string; activityId: string; activityName: string; activityType: string; requiresManualReplacement: boolean; suggestedDisposition: 'PendingDecision'; decisionOwner: string; notes: string; createdAtUtc: string; reviewOrder: number }
type CountryImportRow = { code?: string; name?: string; flagImagePath?: string }
type CountryImportAuditRow = { sourceKey: string; disposition: 'Imported' | 'Skipped' | 'Quarantined'; targetCountryId?: string; reason: string; rowOrder: number }
type CountryImportBatch = { id: string; mappingReviewId: string; sourceLabel: string; contentSha256: string; totalRows: number; importedRows: number; skippedRows: number; quarantinedRows: number; createdAtUtc: string; batchOrder: number; completedAtUtc?: string; revertedByUserId?: string; revertedAtUtc?: string; restoredByUserId?: string; restoredAtUtc?: string; lifecycleState?: 'Active' | 'Reverted'; isReverted?: boolean; rows: CountryImportAuditRow[] }
type AcademyImportRow = { code?: string; name?: string; description?: string; ownerUserId?: string; countryId?: string; websiteUrl?: string; mobilePhone?: string; logoPath?: string; bannerPath?: string }
type AcademyImportAuditRow = { sourceKey: string; disposition: 'Imported' | 'Skipped' | 'Quarantined'; targetAcademyId?: string; reason: string; rowOrder: number }
type AcademyImportBatch = { id: string; mappingReviewId: string; sourceLabel: string; contentSha256: string; totalRows: number; importedRows: number; skippedRows: number; quarantinedRows: number; createdAtUtc: string; batchOrder: number; completedAtUtc?: string; revertedByUserId?: string; revertedAtUtc?: string; restoredByUserId?: string; restoredAtUtc?: string; lifecycleState?: 'Active' | 'Reverted'; isReverted?: boolean; rows: AcademyImportAuditRow[] }
type CourseImportRow = { code?: string; name?: string; description?: string; academyId?: string; imagePath?: string; bannerPath?: string }
type CourseImportAuditRow = { sourceKey: string; disposition: 'Imported' | 'Skipped' | 'Quarantined'; targetCourseId?: string; reason: string; rowOrder: number }
type CourseImportBatch = { id: string; mappingReviewId: string; sourceLabel: string; contentSha256: string; totalRows: number; importedRows: number; skippedRows: number; quarantinedRows: number; createdAtUtc: string; batchOrder: number; completedAtUtc?: string; revertedByUserId?: string; revertedAtUtc?: string; restoredByUserId?: string; restoredAtUtc?: string; lifecycleState?: 'Active' | 'Reverted'; isReverted?: boolean; rows: CourseImportAuditRow[] }
type ImportPreview = { resource: 'countries' | 'academies' | 'courses'; sourceLabel: string; contentSha256: string; totalRows: number; importedRows: number; skippedRows: number; quarantinedRows: number; rows: { sourceKey: string; disposition: 'Imported' | 'Skipped' | 'Quarantined'; reason: string }[] }
type ActivationPreview = { resource: 'countries' | 'academies' | 'courses'; batchId: string; requestedAction: 'revert' | 'restore'; isNoOp: boolean; canApply: boolean; importedDestinationCount: number; blockingReasons: string[] }

const isBatchReverted = (batch: { lifecycleState?: 'Active' | 'Reverted'; isReverted?: boolean; revertedAtUtc?: string; restoredAtUtc?: string }) => batch.lifecycleState === 'Reverted' || (batch.lifecycleState === undefined && (batch.isReverted ?? Boolean(batch.revertedAtUtc && (!batch.restoredAtUtc || new Date(batch.revertedAtUtc).getTime() > new Date(batch.restoredAtUtc).getTime()))))

export function AdminMigrationPage() {
  const feedback = useFeedback()
  const [originLabel, setOriginLabel] = useState('')
  const [xml, setXml] = useState('')
  const [inspection, setInspection] = useState<Inspection | null>(null)
  const [staged, setStaged] = useState<Staged[]>([])
  const [stagingSummary, setStagingSummary] = useState<StagingSummary | null>(null)
  const [workflowReviewQueue, setWorkflowReviewQueue] = useState<WorkflowReviewQueueItem[]>([])
  const [contract, setContract] = useState<TableContract | null>(null)
  const [workflowContract, setWorkflowContract] = useState<WorkflowContract | null>(null)
  const [workflowDecisionOwner, setWorkflowDecisionOwner] = useState('')
  const [workflowReviewNotes, setWorkflowReviewNotes] = useState('')
  const [workflowReviewBusy, setWorkflowReviewBusy] = useState(false)
  const [workflowActivityId, setWorkflowActivityId] = useState('')
  const [workflowActivityReviewBusy, setWorkflowActivityReviewBusy] = useState(false)
  const [reviewFields, setReviewFields] = useState<Record<string, ReviewField>>({})
  const [reviewNotes, setReviewNotes] = useState('')
  const [busy, setBusy] = useState(false)
  const [reviewBusy, setReviewBusy] = useState(false)
  const [countrySourceLabel, setCountrySourceLabel] = useState('')
  const [countryRowsJson, setCountryRowsJson] = useState('[\n  { "code": "PE", "name": "Perú" }\n]')
  const [countryImportBusy, setCountryImportBusy] = useState(false)
  const [countryImport, setCountryImport] = useState<CountryImportBatch | null>(null)
  const [countryPreview, setCountryPreview] = useState<ImportPreview | null>(null)
  const [countryImports, setCountryImports] = useState<CountryImportBatch[]>([])
  const [selectedCountryImport, setSelectedCountryImport] = useState<CountryImportBatch | null>(null)
  const [countryImportFilter, setCountryImportFilter] = useState('')
  const [countryRollbackBusy, setCountryRollbackBusy] = useState<string | null>(null)
  const [academySourceLabel, setAcademySourceLabel] = useState('')
  const [academyRowsJson, setAcademyRowsJson] = useState('[\n  { "code": "ACA-001", "name": "Academia", "ownerUserId": "UUID-LOCAL", "countryId": "UUID-LOCAL" }\n]')
  const [academyImportBusy, setAcademyImportBusy] = useState(false)
  const [academyImport, setAcademyImport] = useState<AcademyImportBatch | null>(null)
  const [academyPreview, setAcademyPreview] = useState<ImportPreview | null>(null)
  const [academyImports, setAcademyImports] = useState<AcademyImportBatch[]>([])
  const [selectedAcademyImport, setSelectedAcademyImport] = useState<AcademyImportBatch | null>(null)
  const [academyRollbackBusy, setAcademyRollbackBusy] = useState<string | null>(null)
  const [courseSourceLabel, setCourseSourceLabel] = useState('')
  const [courseRowsJson, setCourseRowsJson] = useState('[\n  { "code": "CUR-001", "name": "Curso", "academyId": "UUID-LOCAL" }\n]')
  const [courseImportBusy, setCourseImportBusy] = useState(false)
  const [courseImport, setCourseImport] = useState<CourseImportBatch | null>(null)
  const [coursePreview, setCoursePreview] = useState<ImportPreview | null>(null)
  const [courseImports, setCourseImports] = useState<CourseImportBatch[]>([])
  const [selectedCourseImport, setSelectedCourseImport] = useState<CourseImportBatch | null>(null)
  const [courseRollbackBusy, setCourseRollbackBusy] = useState<string | null>(null)
  const [activationPreview, setActivationPreview] = useState<ActivationPreview | null>(null)

  const load = async () => {
    try {
      const [stagingResult, summaryResult, workflowQueueResult, importsResult, academyImportsResult, courseImportsResult] = await Promise.all([
        apiClient.get<Staged[]>('/admin/migration/xml/staging'),
        apiClient.get<StagingSummary>('/admin/migration/xml/staging/summary'),
        apiClient.get<WorkflowReviewQueueItem[]>('/admin/migration/xml/staging/workflows/review-queue'),
        apiClient.get<CountryImportBatch[]>('/admin/migration/imports/countries'),
        apiClient.get<AcademyImportBatch[]>('/admin/migration/imports/academies'),
        apiClient.get<CourseImportBatch[]>('/admin/migration/imports/courses')
      ])
      setStaged(stagingResult.data)
      setStagingSummary(summaryResult.data)
      setWorkflowReviewQueue(Array.isArray(workflowQueueResult.data) ? workflowQueueResult.data : [])
      setCountryImports(importsResult.data)
      setAcademyImports(academyImportsResult.data)
      setCourseImports(courseImportsResult.data)
    } catch { feedback.error('No se pudo cargar el control de migración', 'Verifica tu sesión de Backoffice.') }
  }
  useEffect(() => { void load() }, [])

  const inspect = async () => {
    setBusy(true)
    try { setInspection((await apiClient.post<Inspection>('/admin/migration/xml/inspect', { xml })).data) }
    catch { feedback.error('XML no válido', 'Solo se admiten Table, Workflow, Environment o Template sin DTD ni entidades externas.') }
    finally { setBusy(false) }
  }
  const showContract = async (item: Staged) => {
    try {
      const result = (await apiClient.get<TableContract>(`/admin/migration/xml/staging/${item.id}/table-contract`)).data
      const previous = new Map(result.latestReview?.fields.map(field => [field.sourceId, field]) ?? [])
      setContract(result)
      setReviewNotes(result.latestReview?.notes ?? '')
      setReviewFields(Object.fromEntries(result.columns.map(column => {
        const saved = previous.get(column.sourceId)
        return [column.sourceId, saved ?? { sourceId: column.sourceId, disposition: column.requiresManualReview ? 'ManualReview' : column.proposedTargetField ? 'Mapped' : 'Ignored', targetField: column.proposedTargetField }]
      })))
    } catch { feedback.error('Contrato no disponible', 'Solo los registros Table pueden mostrar un contrato. La revisión no ejecuta ni importa XML.') }
  }
  const showWorkflowContract = async (item: Staged) => {
    try {
      const result = (await apiClient.get<WorkflowContract>(`/admin/migration/xml/staging/${item.id}/workflow-contract`)).data
      setWorkflowContract(result)
      setWorkflowDecisionOwner(result.latestDispositionReview?.decisionOwner ?? '')
      setWorkflowReviewNotes(result.latestDispositionReview?.notes ?? '')
      setWorkflowActivityId(result.activities[0]?.id ?? '')
      setContract(null)
    } catch { feedback.error('Workflow no disponible', 'Solo los registros Workflow pueden mostrar este contrato. La revisión no ejecuta actividades ni procedimientos.') }
  }
  const updateReviewField = (sourceId: string, change: Partial<ReviewField>) => setReviewFields(current => ({ ...current, [sourceId]: { ...current[sourceId], sourceId, ...change } }))
  const submitWorkflowReview = async (event: FormEvent) => {
    event.preventDefault()
    if (!workflowContract) return
    setWorkflowReviewBusy(true)
    try {
      const review = (await apiClient.post<WorkflowDispositionReview>(`/admin/migration/xml/staging/${workflowContract.stagingId}/workflow-contract/reviews`, { decisionOwner: workflowDecisionOwner, notes: workflowReviewNotes })).data
      setWorkflowContract({ ...workflowContract, latestDispositionReview: review })
      feedback.success('Revisión de workflow registrada', 'Se registró un destino sugerido y responsable de decisión. No se ejecutó ni aprobó el workflow legacy.')
    } catch { feedback.error('No se pudo registrar la revisión', 'Indica el dueño de la decisión y verifica que el workflow siga en staging.') }
    finally { setWorkflowReviewBusy(false) }
  }
  const submitWorkflowActivityReview = async (event: FormEvent) => {
    event.preventDefault()
    if (!workflowContract || !workflowActivityId) return
    setWorkflowActivityReviewBusy(true)
    try {
      const review = (await apiClient.post<WorkflowActivityDispositionReview>(`/admin/migration/xml/staging/${workflowContract.stagingId}/workflow-contract/activities/${encodeURIComponent(workflowActivityId)}/reviews`, { decisionOwner: workflowDecisionOwner, notes: workflowReviewNotes })).data
      setWorkflowContract({ ...workflowContract, activities: workflowContract.activities.map(activity => activity.id === review.activityId ? { ...activity, latestDispositionReview: review } : activity) })
      feedback.success('Revisión de actividad registrada', 'Se vinculó la actividad declarada a su huella y responsable. No se ejecutó ni aprobó el workflow legacy.')
    } catch { feedback.error('No se pudo registrar la actividad', 'Selecciona una actividad declarada e indica el dueño de la decisión.') }
    finally { setWorkflowActivityReviewBusy(false) }
  }
  const submitReview = async (approve: boolean) => {
    if (!contract) return
    setReviewBusy(true)
    try {
      const review = (await apiClient.post<MappingReview>(`/admin/migration/xml/staging/${contract.stagingId}/table-contract/reviews`, { approve, notes: reviewNotes, fields: contract.columns.map(column => reviewFields[column.sourceId]) })).data
      setContract({ ...contract, latestReview: review })
      feedback.success(approve ? 'Plan de mapeo aprobado' : 'Revisión registrada', 'Se guardó una versión auditable. Esta decisión no importa filas ni habilita la importación automática.')
    } catch { feedback.error('No se pudo guardar la revisión', 'Cada campo debe tener una decisión válida; los campos de referencia o expresión requieren revisión manual.') }
    finally { setReviewBusy(false) }
  }
  const stage = async (event: FormEvent) => {
    event.preventDefault()
    setBusy(true)
    try { await apiClient.post('/admin/migration/xml/stage', { originLabel, xml }); await load(); feedback.success('XML enviado a staging', 'El contenido se saneó y cualquier expresión quedó en cuarentena para revisión.') }
    catch { feedback.error('No se pudo enviar a staging', 'Primero corrige el XML, el origen y tus permisos.') }
    finally { setBusy(false) }
  }
  const importCountries = async (event: FormEvent) => {
    event.preventDefault()
    if (!contract?.latestReview?.isApproved) return
    setCountryImportBusy(true)
    try {
      const rows = JSON.parse(countryRowsJson) as CountryImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<CountryImportBatch>('/admin/migration/imports/countries', { mappingReviewId: contract.latestReview.id, sourceLabel: countrySourceLabel, rows })).data
      setCountryImport(result)
      setCountryImports(current => [result, ...current.filter(item => item.id !== result.id)])
      setSelectedCountryImport(result)
      feedback.success('Lote de países conciliado', `${result.importedRows} importados, ${result.skippedRows} ya existentes y ${result.quarantinedRows} en cuarentena. Repetir exactamente el lote es idempotente.`)
    } catch { feedback.error('No se pudo importar el lote', 'Debes usar un plan Pais aprobado y un arreglo JSON de filas con code y name. Las banderas legacy no se copian: se ponen en cuarentena hasta aprobar medios gestionados.') }
    finally { setCountryImportBusy(false) }
  }
  const previewCountries = async () => {
    if (!contract?.latestReview?.isApproved) return
    setCountryImportBusy(true)
    try {
      const rows = JSON.parse(countryRowsJson) as CountryImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<ImportPreview>('/admin/migration/imports/countries/preview', { mappingReviewId: contract.latestReview.id, sourceLabel: countrySourceLabel, rows })).data
      setCountryPreview(result)
      feedback.success('Simulación preparada', `${result.importedRows} filas crearían datos locales; no se escribió ningún lote.`)
    } catch { feedback.error('No se pudo simular el lote', 'Verifica la revisión aprobada, origen y estructura de las filas JSON.') }
    finally { setCountryImportBusy(false) }
  }
  const changeCountryBatchActivation = async (item: CountryImportBatch, action: 'revert' | 'restore') => {
    setCountryRollbackBusy(item.id)
    try {
      const result = (await apiClient.post<CountryImportBatch>(`/admin/migration/imports/countries/${item.id}/${action}`)).data
      setCountryImports(current => current.map(currentItem => currentItem.id === result.id ? result : currentItem))
      setSelectedCountryImport(current => current?.id === result.id ? result : current)
      feedback.success(action === 'revert' ? 'Lote revertido' : 'Lote restaurado', action === 'revert'
        ? 'Los países creados por este lote quedaron inactivos; se conserva la conciliación completa.'
        : 'Los países creados por este lote volvieron a estar disponibles.')
    } catch {
      feedback.error(action === 'revert' ? 'No se pudo revertir el lote' : 'No se pudo restaurar el lote', action === 'revert'
        ? 'No se puede revertir si una academia ya referencia uno de sus países importados.'
        : 'Verifica los permisos y la integridad del lote.')
    } finally { setCountryRollbackBusy(null) }
  }
  const importAcademies = async (event: FormEvent) => {
    event.preventDefault()
    if (!contract?.latestReview?.isApproved) return
    setAcademyImportBusy(true)
    try {
      const rows = JSON.parse(academyRowsJson) as AcademyImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<AcademyImportBatch>('/admin/migration/imports/academies', { mappingReviewId: contract.latestReview.id, sourceLabel: academySourceLabel, rows })).data
      setAcademyImport(result)
      setAcademyImports(current => [result, ...current.filter(item => item.id !== result.id)])
      setSelectedAcademyImport(result)
      feedback.success('Lote de academias conciliado', `${result.importedRows} importadas, ${result.skippedRows} ya existentes y ${result.quarantinedRows} en cuarentena. La repetición exacta es idempotente.`)
    } catch { feedback.error('No se pudo importar el lote', 'Debes usar una revisión ACAAcademia aprobada y resolver propietario y país contra IDs activos de chess_local. Los medios, contactos y cuentas no se importan.') }
    finally { setAcademyImportBusy(false) }
  }
  const previewAcademies = async () => {
    if (!contract?.latestReview?.isApproved) return
    setAcademyImportBusy(true)
    try {
      const rows = JSON.parse(academyRowsJson) as AcademyImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<ImportPreview>('/admin/migration/imports/academies/preview', { mappingReviewId: contract.latestReview.id, sourceLabel: academySourceLabel, rows })).data
      setAcademyPreview(result)
      feedback.success('Simulación preparada', `${result.importedRows} filas crearían academias locales; no se escribió ningún lote.`)
    } catch { feedback.error('No se pudo simular el lote', 'Verifica propietario, país, origen y estructura de las filas JSON.') }
    finally { setAcademyImportBusy(false) }
  }
  const changeAcademyBatchActivation = async (item: AcademyImportBatch, action: 'revert' | 'restore') => {
    setAcademyRollbackBusy(item.id)
    try {
      const result = (await apiClient.post<AcademyImportBatch>(`/admin/migration/imports/academies/${item.id}/${action}`)).data
      setAcademyImports(current => current.map(currentItem => currentItem.id === result.id ? result : currentItem))
      setSelectedAcademyImport(current => current?.id === result.id ? result : current)
      feedback.success(action === 'revert' ? 'Lote revertido' : 'Lote restaurado', action === 'revert'
        ? 'Las academias creadas por este lote quedaron inactivas; la reversa se bloquea si ya tienen cursos.'
        : 'Las academias creadas por este lote volvieron a estar disponibles.')
    } catch { feedback.error(action === 'revert' ? 'No se pudo revertir el lote' : 'No se pudo restaurar el lote', action === 'revert' ? 'No se puede revertir una academia que ya tenga cursos dependientes.' : 'Verifica permisos e integridad del lote.') }
    finally { setAcademyRollbackBusy(null) }
  }
  const importCourses = async (event: FormEvent) => {
    event.preventDefault()
    if (!contract?.latestReview?.isApproved) return
    setCourseImportBusy(true)
    try {
      const rows = JSON.parse(courseRowsJson) as CourseImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<CourseImportBatch>('/admin/migration/imports/courses', { mappingReviewId: contract.latestReview.id, sourceLabel: courseSourceLabel, rows })).data
      setCourseImport(result); setCourseImports(current => [result, ...current.filter(item => item.id !== result.id)]); setSelectedCourseImport(result)
      feedback.success('Lote de cursos conciliado', `${result.importedRows} importados, ${result.skippedRows} ya existentes y ${result.quarantinedRows} en cuarentena. La repetición exacta es idempotente.`)
    } catch { feedback.error('No se pudo importar el lote', 'Debes usar una revisión ACACurso aprobada y resolver academyId contra una Academia activa de chess_local. Los medios no se importan.') }
    finally { setCourseImportBusy(false) }
  }
  const previewCourses = async () => {
    if (!contract?.latestReview?.isApproved) return
    setCourseImportBusy(true)
    try {
      const rows = JSON.parse(courseRowsJson) as CourseImportRow[]
      if (!Array.isArray(rows)) throw new Error('rows')
      const result = (await apiClient.post<ImportPreview>('/admin/migration/imports/courses/preview', { mappingReviewId: contract.latestReview.id, sourceLabel: courseSourceLabel, rows })).data
      setCoursePreview(result)
      feedback.success('Simulación preparada', `${result.importedRows} filas crearían cursos locales; no se escribió ningún lote.`)
    } catch { feedback.error('No se pudo simular el lote', 'Verifica academia, origen y estructura de las filas JSON.') }
    finally { setCourseImportBusy(false) }
  }
  const changeCourseBatchActivation = async (item: CourseImportBatch, action: 'revert' | 'restore') => {
    setCourseRollbackBusy(item.id)
    try {
      const result = (await apiClient.post<CourseImportBatch>(`/admin/migration/imports/courses/${item.id}/${action}`)).data
      setCourseImports(current => current.map(currentItem => currentItem.id === result.id ? result : currentItem)); setSelectedCourseImport(current => current?.id === result.id ? result : current)
      feedback.success(action === 'revert' ? 'Lote revertido' : 'Lote restaurado', action === 'revert' ? 'Los cursos creados por este lote quedaron inactivos; la reversa se bloquea si ya tienen ofertas.' : 'Los cursos creados por este lote volvieron a estar disponibles.')
    } catch { feedback.error(action === 'revert' ? 'No se pudo revertir el lote' : 'No se pudo restaurar el lote', action === 'revert' ? 'No se puede revertir un curso que ya tenga ofertas dependientes.' : 'Verifica permisos e integridad del lote.') }
    finally { setCourseRollbackBusy(null) }
  }
  const previewBatchActivation = async (resource: ActivationPreview['resource'], batchId: string, action: ActivationPreview['requestedAction']) => {
    try {
      const result = (await apiClient.get<ActivationPreview>(`/admin/migration/imports/${resource}/${batchId}/activation-preview?action=${action}`)).data
      setActivationPreview(result)
      feedback.success('Validación de lote completada', result.canApply ? 'La operación local puede continuar; se verificará otra vez al confirmar.' : 'La operación está bloqueada por dependencias locales; revisa el detalle.')
    } catch { feedback.error('No se pudo validar el lote', 'El lote puede no existir o tu sesión no tiene permisos de migración.') }
  }

  const filteredCountryImports = countryImports.filter(item => `${item.sourceLabel} ${item.contentSha256}`.toLocaleLowerCase('es-PE').includes(countryImportFilter.trim().toLocaleLowerCase('es-PE')))
  const stagingPagination = useBackofficePagination(staged)
  const countryPagination = useBackofficePagination(filteredCountryImports)
  const academyPagination = useBackofficePagination(academyImports)
  const coursePagination = useBackofficePagination(courseImports)
  const countryRowsPagination = useBackofficePagination(selectedCountryImport?.rows ?? [])
  const academyRowsPagination = useBackofficePagination(selectedAcademyImport?.rows ?? [])
  const courseRowsPagination = useBackofficePagination(selectedCourseImport?.rows ?? [])
  const contractColumnPagination = useBackofficePagination(contract?.columns ?? [])
  const workflowActivityPagination = useBackofficePagination(workflowContract?.activities ?? [])
  const workflowQueuePagination = useBackofficePagination(workflowReviewQueue)
  return <div className="admin-page">
    <div className="admin-page-heading"><span>MIGRACIÓN</span><h1>Staging seguro de XML</h1><p>Inspecciona una copia; el sistema nunca lee rutas ni ejecuta XML del legacy.</p></div>
    {stagingSummary && <section className="admin-panel record-toolbar"><div><h2>Control de evidencia local</h2><p>{stagingSummary.total} copias · {stagingSummary.quarantined} en cuarentena · {stagingSummary.tableCount} tablas · {stagingSummary.workflowCount} workflows</p></div><div className="admin-muted">Pendientes: {stagingSummary.tablesWithoutApprovedReview} tabla(s) sin mapeo aprobado y {stagingSummary.workflowsWithoutDispositionReview} workflow(s) sin disposición registrada. No se ejecuta XML, SQL ni rutas legacy.</div></section>}
    {activationPreview && <section className={`admin-panel record-toolbar ${activationPreview.canApply ? '' : 'migration-result warning'}`}><div><h2>Preflight de {activationPreview.requestedAction === 'revert' ? 'reversa' : 'restauración'}</h2><p>{activationPreview.resource} · {activationPreview.importedDestinationCount} destino(s) locales afectados · {activationPreview.isNoOp ? 'sin cambio de estado' : activationPreview.canApply ? 'operación permitida' : 'operación bloqueada'}</p></div><div className="admin-muted">{activationPreview.blockingReasons.length === 0 ? 'No se detectaron dependencias bloqueantes en chess_local. La acción se revalida al ejecutarse.' : activationPreview.blockingReasons.join(' · ')}</div></section>}
    <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>REVISIÓN TÉCNICA</span><h2>Cola de workflows</h2><p>Un workflow queda listo para decisión externa sólo después de registrar la revisión del contrato y de cada actividad declarada. Ningún estado equivale a aprobar o ejecutar legacy.</p></div></div>
      {workflowReviewQueue.length === 0 ? <p className="admin-muted">Aún no hay workflows en staging.</p> : <><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Workflow</th><th>Contrato</th><th>Actividades</th><th>Estado técnico</th><th>Acción</th></tr></thead><tbody>{workflowQueuePagination.pageItems.map(item => <tr key={item.stagingId}><td><strong>{item.name || item.workflowId}</strong><small>{item.originLabel} · #{item.stagingOrder}{item.isQuarantined ? ' · cuarentena' : ''}</small></td><td>{item.hasWorkflowReview ? `Revisado · ${item.latestDispositionReview?.decisionOwner ?? 'sin responsable'}` : 'Pendiente'}</td><td>{item.reviewedActivityCount}/{item.declaredActivityCount} revisadas</td><td>{item.state === 'ReadyForExternalDecision' ? 'Listo para decisión externa' : item.state === 'AwaitingActivityReviews' ? 'Faltan actividades' : item.state === 'InvalidStagedContract' ? 'Contrato staged no compatible' : 'Falta contrato'}</td><td><button type="button" className="button button-small button-outline" disabled={item.state === 'InvalidStagedContract'} onClick={() => { const stagedItem = staged.find(candidate => candidate.id === item.stagingId); if (stagedItem) void showWorkflowContract(stagedItem) }}>{item.state === 'InvalidStagedContract' ? 'Re-etapear XML' : 'Revisar workflow'}</button></td></tr>)}</tbody></table></div><BackofficePagination {...workflowQueuePagination} label="workflows por revisar" /></>}
    </section>
    <div className="admin-two-columns">
      <section className="admin-card">
        <form className="admin-form" onSubmit={stage}>
          <label>Origen documentado<input value={originLabel} maxLength={300} placeholder="Ej.: Tables/ACAAcademia.xml" onChange={(event) => setOriginLabel(event.target.value)} required /></label>
          <label>XML<textarea value={xml} placeholder="Pega una copia del XML a evaluar" onChange={(event) => setXml(event.target.value)} required /></label>
          <div className="admin-form-actions"><button className="button button-ghost" type="button" disabled={busy || !xml} onClick={() => { void inspect() }}><FontAwesomeIcon icon={faFileCode} /> Inspeccionar</button><button className="button button-green" type="submit" disabled={busy}>{busy ? 'Procesando…' : 'Enviar a staging'}</button></div>
        </form>
        {inspection && <div className={`migration-result ${inspection.isQuarantined ? 'warning' : ''}`}><b><FontAwesomeIcon icon={faShieldHalved} /> {inspection.isQuarantined ? 'En cuarentena' : 'Sin expresión ejecutable detectada'}</b><p>{inspection.kind} · {inspection.identifier ?? 'sin Id'} · {inspection.elementCount} elementos · {inspection.cDataCount} CDATA</p>{inspection.quarantineReasons.map(reason => <small key={reason}>{reason}</small>)}</div>}
      </section>
      <section className="admin-card"><h2>Staging local</h2>{staged.length === 0 ? <p className="admin-muted">Aún no hay copias en staging.</p> : <><div className="admin-record-list">{stagingPagination.pageItems.map(item => <article key={item.id}><b>{item.originLabel}</b><span>{item.kind} · {item.identifier ?? 'sin Id'}</span><small>#{item.stagingOrder} · {item.isQuarantined ? 'Cuarentena' : 'Revisión pendiente'} · {new Date(item.createdAtUtc).toLocaleString('es-PE')}</small>{item.kind === 'Table' && <button type="button" className="button button-small button-outline" onClick={() => void showContract(item)}>Ver contrato</button>}{item.kind === 'Workflow' && <button type="button" className="button button-small button-outline" onClick={() => void showWorkflowContract(item)}>Ver workflow</button>}</article>)}</div><BackofficePagination {...stagingPagination} label="staging" /></>}</section>
    </div>
    <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>TRAZABILIDAD</span><h2>Lotes de países</h2><p>Consulta la conciliación persistida por lote; no muestra ni recupera datos desde legacy.</p></div></div>
      <label className="record-grid-filter">Filtrar por origen o huella<input value={countryImportFilter} placeholder="Buscar lote" onChange={(event) => setCountryImportFilter(event.target.value)} /></label>
      {filteredCountryImports.length === 0 ? <p className="admin-muted">Aún no hay lotes de Países que coincidan.</p> : <><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Origen</th><th>Orden</th><th>Fecha</th><th>Conciliación</th><th>Huella</th><th>Acción</th></tr></thead><tbody>{countryPagination.pageItems.map(item => <tr key={item.id}><td><strong>{item.sourceLabel}</strong><small>{item.id}</small></td><td>#{item.batchOrder}</td><td>{new Date(item.createdAtUtc).toLocaleString('es-PE')}</td><td>{item.importedRows} importados · {item.skippedRows} existentes · {item.quarantinedRows} cuarentena{isBatchReverted(item) ? ' · revertido' : item.restoredAtUtc ? ' · restaurado' : ''}</td><td><code>{item.contentSha256.slice(0, 16)}…</code></td><td><div className="record-actions"><button type="button" className="button button-small button-outline" onClick={() => setSelectedCountryImport(item)}>Ver filas</button><button type="button" className="button button-small button-outline" onClick={() => void previewBatchActivation('countries', item.id, isBatchReverted(item) ? 'restore' : 'revert')}>Validar</button><button type="button" className="button button-small button-ghost" disabled={countryRollbackBusy === item.id} onClick={() => void changeCountryBatchActivation(item, isBatchReverted(item) ? 'restore' : 'revert')}>{countryRollbackBusy === item.id ? 'Procesando…' : isBatchReverted(item) ? 'Restaurar' : 'Revertir'}</button></div></td></tr>)}</tbody></table></div><BackofficePagination {...countryPagination} label="lotes de países" /></>}
      {selectedCountryImport && <div className="record-detail"><div className="record-drawer-heading"><div><span>DETALLE DE LOTE</span><h3>{selectedCountryImport.sourceLabel}</h3><p>{selectedCountryImport.totalRows} filas conciliadas · revisión {selectedCountryImport.mappingReviewId}{selectedCountryImport.revertedAtUtc ? ` · última reversa ${new Date(selectedCountryImport.revertedAtUtc).toLocaleString('es-PE')}` : ''}{selectedCountryImport.restoredAtUtc ? ` · última restauración ${new Date(selectedCountryImport.restoredAtUtc).toLocaleString('es-PE')}` : ''}</p></div><button type="button" className="button button-small button-ghost" onClick={() => setSelectedCountryImport(null)}>Cerrar detalle</button></div><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Orden</th><th>Clave fuente</th><th>Resultado</th><th>Destino local</th><th>Razón</th></tr></thead><tbody>{countryRowsPagination.pageItems.map(row => <tr key={row.sourceKey}><td>#{row.rowOrder}</td><td>{row.sourceKey}</td><td>{row.disposition}</td><td>{row.targetCountryId ?? '—'}</td><td>{row.reason || '—'}</td></tr>)}</tbody></table></div><BackofficePagination {...countryRowsPagination} label="filas del lote" /></div>}
    </section>
    <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>TRAZABILIDAD</span><h2>Lotes de academias</h2><p>Solo conserva filas revisadas y referencias ya resueltas en el sistema nuevo; no consulta ni modifica legacy.</p></div></div>
      {academyImports.length === 0 ? <p className="admin-muted">Aún no hay lotes de Academias.</p> : <><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Origen</th><th>Orden</th><th>Fecha</th><th>Conciliación</th><th>Huella</th><th>Acción</th></tr></thead><tbody>{academyPagination.pageItems.map(item => <tr key={item.id}><td><strong>{item.sourceLabel}</strong><small>{item.id}</small></td><td>#{item.batchOrder}</td><td>{new Date(item.createdAtUtc).toLocaleString('es-PE')}</td><td>{item.importedRows} importadas · {item.skippedRows} existentes · {item.quarantinedRows} cuarentena{isBatchReverted(item) ? ' · revertido' : item.restoredAtUtc ? ' · restaurado' : ''}</td><td><code>{item.contentSha256.slice(0, 16)}…</code></td><td><div className="record-actions"><button type="button" className="button button-small button-outline" onClick={() => setSelectedAcademyImport(item)}>Ver filas</button><button type="button" className="button button-small button-outline" onClick={() => void previewBatchActivation('academies', item.id, isBatchReverted(item) ? 'restore' : 'revert')}>Validar</button><button type="button" className="button button-small button-ghost" disabled={academyRollbackBusy === item.id} onClick={() => void changeAcademyBatchActivation(item, isBatchReverted(item) ? 'restore' : 'revert')}>{academyRollbackBusy === item.id ? 'Procesando…' : isBatchReverted(item) ? 'Restaurar' : 'Revertir'}</button></div></td></tr>)}</tbody></table></div><BackofficePagination {...academyPagination} label="lotes de academias" /></>}
      {selectedAcademyImport && <div className="record-detail"><div className="record-drawer-heading"><div><span>DETALLE DE LOTE</span><h3>{selectedAcademyImport.sourceLabel}</h3><p>{selectedAcademyImport.totalRows} filas conciliadas · revisión {selectedAcademyImport.mappingReviewId}{selectedAcademyImport.revertedAtUtc ? ` · última reversa ${new Date(selectedAcademyImport.revertedAtUtc).toLocaleString('es-PE')}` : ''}{selectedAcademyImport.restoredAtUtc ? ` · última restauración ${new Date(selectedAcademyImport.restoredAtUtc).toLocaleString('es-PE')}` : ''}</p></div><button type="button" className="button button-small button-ghost" onClick={() => setSelectedAcademyImport(null)}>Cerrar detalle</button></div><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Orden</th><th>Clave fuente</th><th>Resultado</th><th>Destino local</th><th>Razón</th></tr></thead><tbody>{academyRowsPagination.pageItems.map(row => <tr key={row.sourceKey}><td>#{row.rowOrder}</td><td>{row.sourceKey}</td><td>{row.disposition}</td><td>{row.targetAcademyId ?? '—'}</td><td>{row.reason || '—'}</td></tr>)}</tbody></table></div><BackofficePagination {...academyRowsPagination} label="filas del lote" /></div>}
    </section>
    <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>TRAZABILIDAD</span><h2>Lotes de cursos</h2><p>Cada curso requiere una Academia activa ya resuelta en el sistema nuevo; no se consulta ni modifica legacy.</p></div></div>
      {courseImports.length === 0 ? <p className="admin-muted">Aún no hay lotes de Cursos.</p> : <><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Origen</th><th>Orden</th><th>Fecha</th><th>Conciliación</th><th>Huella</th><th>Acción</th></tr></thead><tbody>{coursePagination.pageItems.map(item => <tr key={item.id}><td><strong>{item.sourceLabel}</strong><small>{item.id}</small></td><td>#{item.batchOrder}</td><td>{new Date(item.createdAtUtc).toLocaleString('es-PE')}</td><td>{item.importedRows} importados · {item.skippedRows} existentes · {item.quarantinedRows} cuarentena{isBatchReverted(item) ? ' · revertido' : item.restoredAtUtc ? ' · restaurado' : ''}</td><td><code>{item.contentSha256.slice(0, 16)}…</code></td><td><div className="record-actions"><button type="button" className="button button-small button-outline" onClick={() => setSelectedCourseImport(item)}>Ver filas</button><button type="button" className="button button-small button-outline" onClick={() => void previewBatchActivation('courses', item.id, isBatchReverted(item) ? 'restore' : 'revert')}>Validar</button><button type="button" className="button button-small button-ghost" disabled={courseRollbackBusy === item.id} onClick={() => void changeCourseBatchActivation(item, isBatchReverted(item) ? 'restore' : 'revert')}>{courseRollbackBusy === item.id ? 'Procesando…' : isBatchReverted(item) ? 'Restaurar' : 'Revertir'}</button></div></td></tr>)}</tbody></table></div><BackofficePagination {...coursePagination} label="lotes de cursos" /></>}
      {selectedCourseImport && <div className="record-detail"><div className="record-drawer-heading"><div><span>DETALLE DE LOTE</span><h3>{selectedCourseImport.sourceLabel}</h3><p>{selectedCourseImport.totalRows} filas conciliadas · revisión {selectedCourseImport.mappingReviewId}{selectedCourseImport.revertedAtUtc ? ` · última reversa ${new Date(selectedCourseImport.revertedAtUtc).toLocaleString('es-PE')}` : ''}{selectedCourseImport.restoredAtUtc ? ` · última restauración ${new Date(selectedCourseImport.restoredAtUtc).toLocaleString('es-PE')}` : ''}</p></div><button type="button" className="button button-small button-ghost" onClick={() => setSelectedCourseImport(null)}>Cerrar detalle</button></div><div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Orden</th><th>Clave fuente</th><th>Resultado</th><th>Destino local</th><th>Razón</th></tr></thead><tbody>{courseRowsPagination.pageItems.map(row => <tr key={row.sourceKey}><td>#{row.rowOrder}</td><td>{row.sourceKey}</td><td>{row.disposition}</td><td>{row.targetCourseId ?? '—'}</td><td>{row.reason || '—'}</td></tr>)}</tbody></table></div><BackofficePagination {...courseRowsPagination} label="filas del lote" /></div>}
    </section>
    {contract && <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>Contrato de mapeo - solo revisión</span><h2>{contract.tableId}</h2><p>Destino propuesto: <strong>{contract.proposedTarget ?? 'Sin mapeador aprobado'}</strong>. No se importan filas ni se ejecutan expresiones.</p></div><button type="button" className="button button-small button-ghost" onClick={() => setContract(null)}>Cerrar</button></div>
      <div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Campo legacy</th><th>Tipo</th><th>Referencia</th><th>Destino propuesto</th><th>Revisión</th></tr></thead><tbody>{contractColumnPagination.pageItems.map(column => <tr key={column.sourceId}><td><strong>{column.name || column.sourceId}</strong><small>{column.sourceId}</small></td><td>{column.dataType || 'No declarado'}<small>{column.implementation || 'No declarado'}</small></td><td>{column.referencedTableId ?? '—'}</td><td>{column.proposedTargetField ?? 'Sin mapeo automático'}</td><td>{column.requiresManualReview ? 'Manual obligatoria' : 'Revisar antes de importar'}</td></tr>)}</tbody></table></div><BackofficePagination {...contractColumnPagination} label="campos del contrato" />
      <form className="admin-form migration-review-form" onSubmit={(event) => { event.preventDefault(); void submitReview(true) }}>
        <h3>Revisión de mapeo auditable</h3><p className="admin-muted">Cada campo debe quedar mapeado, ignorado o en revisión manual. Aprobar esta versión no importa filas ni habilita ningún proceso automático.</p>
        {contract.columns.map(column => {
          const field = reviewFields[column.sourceId] ?? { sourceId: column.sourceId, disposition: 'ManualReview' as const }
          return <div className="migration-review-field" key={column.sourceId}><strong>{column.name || column.sourceId}</strong><select value={field.disposition} onChange={(event) => { const disposition = event.target.value as ReviewField['disposition']; updateReviewField(column.sourceId, { disposition, targetField: disposition === 'Mapped' ? field.targetField : undefined }) }}><option value="Mapped" disabled={column.requiresManualReview}>Mapear a destino nuevo</option><option value="Ignored">No migrar este campo</option><option value="ManualReview">Revisión manual requerida</option></select>{field.disposition === 'Mapped' && <input value={field.targetField ?? ''} maxLength={200} placeholder="Campo de destino nuevo" onChange={(event) => updateReviewField(column.sourceId, { targetField: event.target.value })} />}</div>
        })}
        <label>Notas de revisión<textarea value={reviewNotes} maxLength={2000} onChange={(event) => setReviewNotes(event.target.value)} placeholder="Decisiones, dependencias o evidencia de la revisión" /></label>
        {contract.latestReview && <p className="admin-muted">Última revisión #{contract.latestReview.reviewOrder}: {contract.latestReview.isApproved ? 'aprobada' : 'con observaciones'} el {new Date(contract.latestReview.createdAtUtc).toLocaleString('es-PE')}.</p>}
        <div className="admin-form-actions"><button type="button" className="button button-ghost" disabled={reviewBusy} onClick={() => void submitReview(false)}>Guardar con observaciones</button><button type="submit" className="button button-green" disabled={reviewBusy}>{reviewBusy ? 'Guardando…' : 'Aprobar plan de mapeo'}</button></div>
      </form>
      {contract.tableId === 'Pais' && <form className="admin-form migration-review-form" onSubmit={(event) => { void importCountries(event) }}>
        <h3>Importación controlada de países</h3><p className="admin-muted">Solo disponible con una revisión aprobada de <strong>Pais</strong>. Pega el resultado de una extracción legacy autorizada y de solo lectura; se guarda la huella del lote, cada fila se concilia y una repetición exacta no duplica datos.</p>
        <label>Origen del lote<input value={countrySourceLabel} maxLength={300} placeholder="Ej.: legacy-readonly/Pais-20261103.json" onChange={(event) => setCountrySourceLabel(event.target.value)} required /></label>
        <label>Filas JSON<textarea value={countryRowsJson} onChange={(event) => setCountryRowsJson(event.target.value)} required /></label>
        <p className="admin-muted">Formato: <code>[&#123; "code": "PE", "name": "Perú" &#125;]</code>. Si una fila contiene <code>flagImagePath</code>, queda en cuarentena: no se enlazan medios heredados sin migración gestionada.</p>
        <div className="admin-form-actions"><button type="button" className="button button-outline" disabled={countryImportBusy || !contract.latestReview?.isApproved} onClick={() => void previewCountries()}>{countryImportBusy ? 'Evaluando…' : 'Simular lote'}</button><button className="button button-green" disabled={countryImportBusy || !contract.latestReview?.isApproved}>{countryImportBusy ? 'Conciliando…' : 'Importar lote de países'}</button></div>
        {!contract.latestReview?.isApproved && <p className="admin-muted">Primero aprueba el plan de mapeo de esta misma tabla.</p>}
        {countryPreview && <p className="migration-result"><strong>Simulación sin escritura</strong><br />{countryPreview.importedRows} crearían datos · {countryPreview.skippedRows} existentes · {countryPreview.quarantinedRows} cuarentena. La importación vuelve a validar todo antes de persistir.</p>}
        {countryImport && <p className="migration-result"><strong>Lote {countryImport.id}</strong><br />{countryImport.importedRows} importados · {countryImport.skippedRows} ya existentes · {countryImport.quarantinedRows} en cuarentena · {countryImport.totalRows} filas conciliadas.</p>}
      </form>}
      {contract.tableId === 'ACAAcademia' && <form className="admin-form migration-review-form" onSubmit={(event) => { void importAcademies(event) }}>
        <h3>Importación controlada de academias</h3><p className="admin-muted">Solo disponible con una revisión aprobada de <strong>ACAAcademia</strong>. Cada fila debe indicar los UUID locales y activos del propietario y país, ya conciliados por el responsable de datos. El sistema no resuelve identificadores legacy.</p>
        <label>Origen del lote<input value={academySourceLabel} maxLength={300} placeholder="Ej.: legacy-readonly/ACAAcademia-20261104.json" onChange={(event) => setAcademySourceLabel(event.target.value)} required /></label>
        <label>Filas JSON<textarea value={academyRowsJson} onChange={(event) => setAcademyRowsJson(event.target.value)} required /></label>
        <p className="admin-muted">Campos permitidos: <code>code</code>, <code>name</code>, <code>description</code>, <code>ownerUserId</code>, <code>countryId</code>, <code>websiteUrl</code> y <code>mobilePhone</code>. <code>logoPath</code> o <code>bannerPath</code> dejan la fila en cuarentena; contacto y cuentas no se importan.</p>
        <div className="admin-form-actions"><button type="button" className="button button-outline" disabled={academyImportBusy || !contract.latestReview?.isApproved} onClick={() => void previewAcademies()}>{academyImportBusy ? 'Evaluando…' : 'Simular lote'}</button><button className="button button-green" disabled={academyImportBusy || !contract.latestReview?.isApproved}>{academyImportBusy ? 'Conciliando…' : 'Importar lote de academias'}</button></div>
        {!contract.latestReview?.isApproved && <p className="admin-muted">Primero aprueba el plan de mapeo de esta misma tabla.</p>}
        {academyPreview && <p className="migration-result"><strong>Simulación sin escritura</strong><br />{academyPreview.importedRows} crearían academias · {academyPreview.skippedRows} existentes · {academyPreview.quarantinedRows} cuarentena. La importación vuelve a validar todo antes de persistir.</p>}
        {academyImport && <p className="migration-result"><strong>Lote {academyImport.id}</strong><br />{academyImport.importedRows} importadas · {academyImport.skippedRows} ya existentes · {academyImport.quarantinedRows} en cuarentena · {academyImport.totalRows} filas conciliadas.</p>}
      </form>}
      {contract.tableId === 'ACACurso' && <form className="admin-form migration-review-form" onSubmit={(event) => { void importCourses(event) }}>
        <h3>Importación controlada de cursos</h3><p className="admin-muted">Solo disponible con una revisión aprobada de <strong>ACACurso</strong>. Cada fila debe indicar un <code>academyId</code> UUID local y activo, previamente conciliado por el responsable de datos.</p>
        <label>Origen del lote<input value={courseSourceLabel} maxLength={300} placeholder="Ej.: legacy-readonly/ACACurso-20261104.json" onChange={(event) => setCourseSourceLabel(event.target.value)} required /></label>
        <label>Filas JSON<textarea value={courseRowsJson} onChange={(event) => setCourseRowsJson(event.target.value)} required /></label>
        <p className="admin-muted">Campos permitidos: <code>code</code>, <code>name</code>, <code>description</code> y <code>academyId</code>. <code>imagePath</code> o <code>bannerPath</code> dejan la fila en cuarentena; no se trasladan medios heredados.</p>
        <div className="admin-form-actions"><button type="button" className="button button-outline" disabled={courseImportBusy || !contract.latestReview?.isApproved} onClick={() => void previewCourses()}>{courseImportBusy ? 'Evaluando…' : 'Simular lote'}</button><button className="button button-green" disabled={courseImportBusy || !contract.latestReview?.isApproved}>{courseImportBusy ? 'Conciliando…' : 'Importar lote de cursos'}</button></div>
        {!contract.latestReview?.isApproved && <p className="admin-muted">Primero aprueba el plan de mapeo de esta misma tabla.</p>}
        {coursePreview && <p className="migration-result"><strong>Simulación sin escritura</strong><br />{coursePreview.importedRows} crearían cursos · {coursePreview.skippedRows} existentes · {coursePreview.quarantinedRows} cuarentena. La importación vuelve a validar todo antes de persistir.</p>}
        {courseImport && <p className="migration-result"><strong>Lote {courseImport.id}</strong><br />{courseImport.importedRows} importados · {courseImport.skippedRows} ya existentes · {courseImport.quarantinedRows} en cuarentena · {courseImport.totalRows} filas conciliadas.</p>}
      </form>}
    </section>}
    {workflowContract && <section className="admin-panel record-grid-panel">
      <div className="record-drawer-heading"><div><span>Contrato de workflow - solo revisión</span><h2>{workflowContract.name || workflowContract.workflowId}</h2><p>Invocadores declarados: <strong>{workflowContract.allowedInvokers.join(', ') || 'No declarados'}</strong>. Toda actividad requiere un caso de uso moderno; esta vista no ejecuta ni reproduce el workflow.</p></div><button type="button" className="button button-small button-ghost" onClick={() => setWorkflowContract(null)}>Cerrar</button></div>
      <div className="migration-result warning"><b><FontAwesomeIcon icon={faShieldHalved} /> Reemplazo manual obligatorio</b><p>Se muestran únicamente metadatos técnicos. Scripts, expresiones, SQL y parámetros de valores no se transfieren al sistema nuevo.</p></div>
      {workflowContract.modernReplacement && <div className={`migration-result ${workflowContract.modernReplacement.status === 'Implemented' ? '' : 'warning'}`}><b>Reemplazo moderno: {workflowContract.modernReplacement.modernOperation}</b><p>Estado: {workflowContract.modernReplacement.status === 'Implemented' ? 'implementado' : workflowContract.modernReplacement.status === 'Deferred' ? 'diferido' : 'parcial'}{workflowContract.modernReplacement.modernRoute ? ` · ${workflowContract.modernReplacement.modernRoute}` : ''}</p><small>{workflowContract.modernReplacement.note}</small></div>}
      <div className="record-grid-scroll"><table className="record-grid"><thead><tr><th>Actividad</th><th>Tipo</th><th>Procedimiento declarado</th><th>Entradas declaradas</th><th>Acción</th></tr></thead><tbody>{workflowActivityPagination.pageItems.map(activity => <tr key={activity.id}><td><strong>{activity.name || activity.id}</strong><small>{activity.id}</small></td><td>{activity.type || 'No declarado'}<small>{activity.mode ?? 'Sin modo'}</small></td><td>{activity.storedProcedureName ?? '—'}</td><td>{activity.inputNames.length > 0 ? activity.inputNames.join(', ') : '—'}</td><td>{activity.latestDispositionReview ? `Revisión pendiente · ${activity.latestDispositionReview.decisionOwner}` : activity.requiresManualReplacement ? 'Crear caso de uso moderno' : 'Revisar'}</td></tr>)}</tbody></table></div><BackofficePagination {...workflowActivityPagination} label="actividades del workflow" />
      <p className="admin-muted">Salidas declaradas: {workflowContract.outputNames.length > 0 ? workflowContract.outputNames.join(', ') : 'ninguna'}.</p>
      <form className="admin-form migration-review-form" onSubmit={submitWorkflowReview}>
        <h3>Registro de disposición</h3><p className="admin-muted">La disposición es una sugerencia técnica basada en el contrato estático. No reemplaza la decisión de Producto, QA, Seguridad, Arquitectura o DBA.</p>
        <label>Dueño de la decisión<input value={workflowDecisionOwner} maxLength={160} required placeholder="Ej.: Producto y QA" onChange={(event) => setWorkflowDecisionOwner(event.target.value)} /></label>
        <label>Notas de revisión<textarea value={workflowReviewNotes} maxLength={2000} placeholder="Riesgo, dependencia, evidencia o condición para decidir" onChange={(event) => setWorkflowReviewNotes(event.target.value)} /></label>
        {workflowContract.latestDispositionReview && <p className="admin-muted">Último registro #{workflowContract.latestDispositionReview.reviewOrder}: {workflowContract.latestDispositionReview.suggestedDisposition} · dueño {workflowContract.latestDispositionReview.decisionOwner} · {new Date(workflowContract.latestDispositionReview.createdAtUtc).toLocaleString('es-PE')}.</p>}
        <div className="admin-form-actions"><button className="button button-green" disabled={workflowReviewBusy}>{workflowReviewBusy ? 'Guardando…' : 'Registrar revisión pendiente'}</button></div>
      </form>
      {workflowContract.activities.length > 0 && <form className="admin-form migration-review-form" onSubmit={submitWorkflowActivityReview}>
        <h3>Revisión por actividad declarada</h3><p className="admin-muted">Cada actividad se revisa por separado y queda ligada a la huella de esta copia staged. La sugerencia es siempre pendiente hasta decisión formal.</p>
        <label>Actividad declarada<select value={workflowActivityId} onChange={(event) => setWorkflowActivityId(event.target.value)}>{workflowContract.activities.map(activity => <option key={activity.id} value={activity.id}>{activity.name || activity.id} · {activity.id}</option>)}</select></label>
        <label>Dueño de la decisión<input value={workflowDecisionOwner} maxLength={160} required placeholder="Ej.: Producto y QA" onChange={(event) => setWorkflowDecisionOwner(event.target.value)} /></label>
        <label>Notas de revisión<textarea value={workflowReviewNotes} maxLength={2000} placeholder="Riesgo, dependencia, evidencia o condición para decidir" onChange={(event) => setWorkflowReviewNotes(event.target.value)} /></label>
        {workflowContract.activities.find(activity => activity.id === workflowActivityId)?.latestDispositionReview && <p className="admin-muted">Última actividad #{workflowContract.activities.find(activity => activity.id === workflowActivityId)?.latestDispositionReview?.reviewOrder}: revisión pendiente · dueño {workflowContract.activities.find(activity => activity.id === workflowActivityId)?.latestDispositionReview?.decisionOwner}.</p>}
        <div className="admin-form-actions"><button className="button button-green" disabled={workflowActivityReviewBusy}>{workflowActivityReviewBusy ? 'Guardando…' : 'Registrar actividad pendiente'}</button></div>
      </form>}
    </section>}
  </div>
}
