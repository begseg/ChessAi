import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AdminMigrationPage } from './AdminMigrationPage'

const { feedback, get, post } = vi.hoisted(() => ({
  feedback: { error: vi.fn(), success: vi.fn() },
  get: vi.fn(),
  post: vi.fn(),
}))

vi.mock('../components/FeedbackDialog', () => ({ useFeedback: () => feedback }))
vi.mock('../infrastructure/http/apiClient', () => ({ apiClient: { get, post } }))

const batch = {
  id: 'batch-1', mappingReviewId: 'review-1', sourceLabel: 'legacy-readonly/Pais-20261103.json', contentSha256: 'A'.repeat(64), totalRows: 3,
  importedRows: 1, skippedRows: 1, quarantinedRows: 1, createdAtUtc: '2026-11-03T15:00:00Z', batchOrder: 41, completedAtUtc: '2026-11-03T15:00:01Z',
  rows: [
    { sourceKey: 'PE', disposition: 'Imported', targetCountryId: 'country-1', reason: '', rowOrder: 101 },
    { sourceKey: 'AR', disposition: 'Quarantined', reason: 'country.flag_requires_managed_media_migration', rowOrder: 102 },
  ],
}
const academyBatch = {
  id: 'academy-batch-1', mappingReviewId: 'academy-review-1', sourceLabel: 'legacy-readonly/ACAAcademia.json', contentSha256: 'C'.repeat(64), totalRows: 2,
  importedRows: 1, skippedRows: 0, quarantinedRows: 1, createdAtUtc: '2026-11-04T15:00:00Z', batchOrder: 42, completedAtUtc: '2026-11-04T15:00:01Z',
  rows: [
    { sourceKey: 'ACA-001', disposition: 'Imported', targetAcademyId: 'academy-1', reason: '', rowOrder: 201 },
    { sourceKey: 'ACA-MEDIA', disposition: 'Quarantined', reason: 'academy.media_requires_managed_media_migration', rowOrder: 202 },
  ],
}
const courseBatch = {
  id: 'course-batch-1', mappingReviewId: 'course-review-1', sourceLabel: 'legacy-readonly/ACACurso.json', contentSha256: 'D'.repeat(64), totalRows: 2,
  importedRows: 1, skippedRows: 0, quarantinedRows: 1, createdAtUtc: '2026-11-04T16:00:00Z', batchOrder: 43, completedAtUtc: '2026-11-04T16:00:01Z',
  rows: [
    { sourceKey: 'CUR-001', disposition: 'Imported', targetCourseId: 'course-1', reason: '', rowOrder: 301 },
    { sourceKey: 'CUR-MEDIA', disposition: 'Quarantined', reason: 'course.media_requires_managed_media_migration', rowOrder: 302 },
  ],
}

afterEach(() => { get.mockReset(); post.mockReset(); feedback.error.mockReset(); feedback.success.mockReset() })

describe('AdminMigrationPage', () => {
  it('lists persisted country batches and exposes the row-by-row reconciliation detail', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/countries' ? [batch] : [] }))

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(batch.sourceLabel)).toBeTruthy())
    expect(screen.getByText('#41')).toBeTruthy()
    expect(screen.getByText('1 importados · 1 existentes · 1 cuarentena')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Ver filas' }))
    expect(screen.getByText('country.flag_requires_managed_media_migration')).toBeTruthy()
    expect(screen.getByText('country-1')).toBeTruthy()
    expect(screen.getByText('#101')).toBeTruthy()

    fireEvent.change(screen.getByPlaceholderText('Buscar lote'), { target: { value: 'sin-coincidencia' } })
    expect(screen.getByText('Aún no hay lotes de Países que coincidan.')).toBeTruthy()
  })

  it('reverts an imported batch from the reconciliation grid and refreshes its status', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/countries' ? [batch] : [] }))
    const reverted = { ...batch, revertedByUserId: 'admin-1', revertedAtUtc: '2026-11-03T16:00:00Z', lifecycleState: 'Reverted' as const }
    post.mockResolvedValue({ data: reverted })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(batch.sourceLabel)).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Revertir' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/imports/countries/${batch.id}/revert`))
    expect(feedback.success).toHaveBeenCalledWith('Lote revertido', expect.stringContaining('inactivos'))
    expect(screen.getByRole('button', { name: 'Restaurar' })).toBeTruthy()
  })

  it('preflights a local reversal and shows dependency blockers before changing a batch', async () => {
    const activation = { resource: 'countries', batchId: batch.id, requestedAction: 'revert', isNoOp: false, canApply: false, importedDestinationCount: 1, blockingReasons: ['country.academy_dependencies:1'] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/countries' ? [batch] : path.includes('/activation-preview') ? activation : [] }))

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(batch.sourceLabel)).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Validar' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/admin/migration/imports/countries/${batch.id}/activation-preview?action=revert`))
    expect(screen.getByRole('heading', { name: 'Preflight de reversa' })).toBeTruthy()
    expect(screen.getByText('country.academy_dependencies:1')).toBeTruthy()
    expect(feedback.success).toHaveBeenCalledWith('Validación de lote completada', expect.stringContaining('bloqueada'))
  })

  it('retains restoration evidence without treating the batch as currently reverted', async () => {
    const restored = { ...batch, revertedByUserId: 'admin-revert', revertedAtUtc: '2026-11-03T16:00:00Z', restoredByUserId: 'admin-restore', restoredAtUtc: '2026-11-03T16:00:00Z', lifecycleState: 'Active' as const }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/countries' ? [restored] : [] }))
    post.mockResolvedValue({ data: { ...restored, revertedAtUtc: '2026-11-03T16:10:00Z', isReverted: true } })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(/1 importados · 1 existentes · 1 cuarentena · restaurado/)).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Revertir' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/imports/countries/${batch.id}/revert`))
  })

  it('lists and reverts a reviewed academy batch without mixing it with country reconciliation', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/academies' ? [academyBatch] : [] }))
    post.mockResolvedValue({ data: { ...academyBatch, revertedByUserId: 'admin-1', revertedAtUtc: '2026-11-04T16:00:00Z' } })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(academyBatch.sourceLabel)).toBeTruthy())
    expect(screen.getByRole('heading', { name: 'Lotes de academias' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Ver filas' }))
    expect(screen.getByText('academy.media_requires_managed_media_migration')).toBeTruthy()
    expect(screen.getByText('academy-1')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Revertir' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/imports/academies/${academyBatch.id}/revert`))
    expect(feedback.success).toHaveBeenCalledWith('Lote revertido', expect.stringContaining('academias'))
  })

  it('lists and reverts a reviewed course batch without mixing it with parent batches', async () => {
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/imports/courses' ? [courseBatch] : [] }))
    post.mockResolvedValue({ data: { ...courseBatch, revertedByUserId: 'admin-1', revertedAtUtc: '2026-11-04T16:10:00Z' } })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByText(courseBatch.sourceLabel)).toBeTruthy())
    expect(screen.getByRole('heading', { name: 'Lotes de cursos' })).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Ver filas' }))
    expect(screen.getByText('course.media_requires_managed_media_migration')).toBeTruthy()
    expect(screen.getByText('course-1')).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Revertir' }))
    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/imports/courses/${courseBatch.id}/revert`))
    expect(feedback.success).toHaveBeenCalledWith('Lote revertido', expect.stringContaining('cursos'))
  })

  it('renders a quarantined workflow contract without exposing executable XML content', async () => {
    const workflow = { id: 'workflow-stage-1', originLabel: 'Workflows/CrearDesafio.xml', kind: 'Workflow', identifier: 'CrearDesafio', contentSha256: 'B'.repeat(64), isQuarantined: true, quarantineReasons: ['Activity requires manual review.'], createdAtUtc: '2026-11-04T14:00:00Z', stagingOrder: 31 }
    const contract = { stagingId: workflow.id, workflowId: 'CrearDesafio', name: 'Crear desafío', allowedInvokers: ['WebApi', 'Server'], outputNames: ['Default'], requiresManualReplacement: true, modernReplacement: { modernOperation: 'Desafío directo', modernRoute: 'POST /api/v1/game-challenges', status: 'Implemented', note: 'No interpreta filtros Evolver.' }, activities: [{ id: 'EjecutarSP', name: 'Ejecutar SP', type: 'StoredProcedure', mode: 'DataTable', storedProcedureName: 'CrearDesafio', inputNames: ['JugadorId', 'Ritmo'], requiresManualReplacement: true }] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [workflow] : path === '/admin/migration/imports/countries' || path === '/admin/migration/imports/academies' || path === '/admin/migration/imports/courses' ? [] : contract }))

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver workflow' })).toBeTruthy())
    expect(screen.getByText(/#31 · Cuarentena/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Ver workflow' }))
    await waitFor(() => expect(get).toHaveBeenCalledWith(`/admin/migration/xml/staging/${workflow.id}/workflow-contract`))
    expect(screen.getByText('Reemplazo manual obligatorio')).toBeTruthy()
    expect(screen.getByText('Reemplazo moderno: Desafío directo')).toBeTruthy()
    expect(screen.getByText('Estado: implementado · POST /api/v1/game-challenges')).toBeTruthy()
    expect(screen.getByText('Crear caso de uso moderno')).toBeTruthy()
    expect(screen.getByText('JugadorId, Ritmo')).toBeTruthy()
    expect(screen.queryByText('dangerous()')).toBeNull()
  })

  it('records a pending workflow disposition without presenting it as an approval', async () => {
    const workflow = { id: 'workflow-stage-2', originLabel: 'Workflows/CrearDesafio.xml', kind: 'Workflow', identifier: 'CrearDesafio', contentSha256: 'E'.repeat(64), isQuarantined: true, quarantineReasons: [], createdAtUtc: '2026-11-04T14:00:00Z' }
    const contract = { stagingId: workflow.id, workflowId: 'CrearDesafio', name: 'Crear desafío', allowedInvokers: [], outputNames: [], requiresManualReplacement: true, modernReplacement: { modernOperation: 'Desafío directo', modernRoute: 'POST /api/v1/game-challenges', status: 'Implemented', note: 'Tipado.' }, activities: [] }
    const review = { id: 'workflow-review-1', stagingId: workflow.id, workflowId: 'CrearDesafio', suggestedDisposition: 'ReplaceWithTypedUseCase', suggestedModernOperation: 'Desafío directo', suggestedModernRoute: 'POST /api/v1/game-challenges', requiresManualReplacement: true, declaredActivityCount: 0, decisionOwner: 'Producto y QA', notes: 'Validar paridad.', createdAtUtc: '2026-11-05T12:00:00Z', reviewOrder: 17 }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [workflow] : path.startsWith('/admin/migration/imports/') ? [] : contract }))
    post.mockResolvedValue({ data: review })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver workflow' })).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Ver workflow' }))
    await screen.findByRole('heading', { name: 'Registro de disposición' })
    fireEvent.change(screen.getByPlaceholderText('Ej.: Producto y QA'), { target: { value: 'Producto y QA' } })
    fireEvent.change(screen.getByPlaceholderText('Riesgo, dependencia, evidencia o condición para decidir'), { target: { value: 'Validar paridad.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Registrar revisión pendiente' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/xml/staging/${workflow.id}/workflow-contract/reviews`, { decisionOwner: 'Producto y QA', notes: 'Validar paridad.' }))
    expect(feedback.success).toHaveBeenCalledWith('Revisión de workflow registrada', expect.stringContaining('No se ejecutó ni aprobó'))
    expect(screen.getByText(/Último registro #17: ReplaceWithTypedUseCase/)).toBeTruthy()
  })

  it('records a declared workflow activity separately without presenting an inferred replacement', async () => {
    const workflow = { id: 'workflow-stage-activity', originLabel: 'Workflows/CrearDesafio.xml', kind: 'Workflow', identifier: 'CrearDesafio', contentSha256: 'F'.repeat(64), isQuarantined: true, quarantineReasons: [], createdAtUtc: '2026-11-05T12:00:00Z' }
    const contract = { stagingId: workflow.id, workflowId: 'CrearDesafio', name: 'Crear desafío', allowedInvokers: [], outputNames: [], requiresManualReplacement: true, activities: [{ id: 'EjecutarSP', name: 'Ejecutar SP', type: 'StoredProcedure', inputNames: [], requiresManualReplacement: true }] }
    const review = { id: 'workflow-activity-review-1', stagingId: workflow.id, workflowId: 'CrearDesafio', activityId: 'EjecutarSP', activityName: 'Ejecutar SP', activityType: 'StoredProcedure', requiresManualReplacement: true, suggestedDisposition: 'PendingDecision', decisionOwner: 'Producto y QA', notes: 'Revisión independiente.', createdAtUtc: '2026-11-05T12:01:00Z', reviewOrder: 18 }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [workflow] : path.startsWith('/admin/migration/imports/') ? [] : contract }))
    post.mockResolvedValue({ data: review })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver workflow' })).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Ver workflow' }))
    await screen.findByRole('heading', { name: 'Revisión por actividad declarada' })
    const owners = screen.getAllByPlaceholderText('Ej.: Producto y QA')
    const notes = screen.getAllByPlaceholderText('Riesgo, dependencia, evidencia o condición para decidir')
    fireEvent.change(owners[1], { target: { value: 'Producto y QA' } })
    fireEvent.change(notes[1], { target: { value: 'Revisión independiente.' } })
    fireEvent.click(screen.getByRole('button', { name: 'Registrar actividad pendiente' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith(`/admin/migration/xml/staging/${workflow.id}/workflow-contract/activities/EjecutarSP/reviews`, { decisionOwner: 'Producto y QA', notes: 'Revisión independiente.' }))
    expect(feedback.success).toHaveBeenCalledWith('Revisión de actividad registrada', expect.stringContaining('No se ejecutó ni aprobó'))
    expect(screen.getByText(/Última actividad #18: revisión pendiente · dueño Producto y QA/)).toBeTruthy()
  })

  it('shows workflow review completion without treating it as legacy approval', async () => {
    const workflow = { id: 'workflow-queue-1', originLabel: 'Workflows/Completo.xml', kind: 'Workflow', identifier: 'Completo', contentSha256: 'H'.repeat(64), isQuarantined: true, quarantineReasons: [], createdAtUtc: '2026-11-05T12:00:00Z', stagingOrder: 40 }
    const queue = [{ stagingId: workflow.id, workflowId: 'Completo', name: 'Workflow completo', originLabel: workflow.originLabel, stagingOrder: 40, isQuarantined: true, declaredActivityCount: 2, reviewedActivityCount: 2, hasWorkflowReview: true, state: 'ReadyForExternalDecision', latestDispositionReview: { decisionOwner: 'Arquitectura y QA' } }]
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [workflow] : path === '/admin/migration/xml/staging/workflows/review-queue' ? queue : path.startsWith('/admin/migration/imports/') ? [] : [] }))

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('heading', { name: 'Cola de workflows' })).toBeTruthy())
    expect(screen.getByText('Workflow completo')).toBeTruthy()
    expect(screen.getByText('2/2 revisadas')).toBeTruthy()
    expect(screen.getByText('Listo para decisión externa')).toBeTruthy()
    expect(screen.queryByText(/aprobado legacy/i)).toBeNull()
  })

  it('simulates a country batch before any local import is requested', async () => {
    const table = { id: 'country-table-stage', originLabel: 'Tables/Pais.xml', kind: 'Table', identifier: 'Pais', contentSha256: 'I'.repeat(64), isQuarantined: false, quarantineReasons: [], createdAtUtc: '2026-11-05T12:00:00Z', stagingOrder: 41 }
    const contract = {
      stagingId: table.id, tableId: 'Pais', singularName: 'País', pluralName: 'Países', automaticImportAllowed: false,
      columns: [{ sourceId: 'Codigo', name: 'Código', dataType: 'Text', required: true, implementation: 'Physical', proposedTargetField: 'Code', requiresManualReview: false }, { sourceId: 'Nombre', name: 'Nombre', dataType: 'Text', required: true, implementation: 'Physical', proposedTargetField: 'Name', requiresManualReview: false }],
      latestReview: { id: 'country-review', stagingId: table.id, tableId: 'Pais', isApproved: true, notes: 'Aprobado localmente.', fields: [{ sourceId: 'Codigo', disposition: 'Mapped', targetField: 'Code' }, { sourceId: 'Nombre', disposition: 'Mapped', targetField: 'Name' }], createdAtUtc: '2026-11-05T12:00:00Z', reviewOrder: 30 }
    }
    const preview = { resource: 'countries', sourceLabel: 'fixture/Pais.json', contentSha256: 'P'.repeat(64), totalRows: 1, importedRows: 1, skippedRows: 0, quarantinedRows: 0, rows: [{ sourceKey: 'PE', disposition: 'Imported', reason: '' }] }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [table] : path.startsWith('/admin/migration/imports/') || path === '/admin/migration/xml/staging/workflows/review-queue' ? [] : contract }))
    post.mockResolvedValue({ data: preview })

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver contrato' })).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Ver contrato' }))
    await screen.findByRole('heading', { name: 'Importación controlada de países' })
    fireEvent.change(screen.getByPlaceholderText('Ej.: legacy-readonly/Pais-20261103.json'), { target: { value: preview.sourceLabel } })
    fireEvent.click(screen.getByRole('button', { name: 'Simular lote' }))

    await waitFor(() => expect(post).toHaveBeenCalledWith('/admin/migration/imports/countries/preview', expect.objectContaining({ mappingReviewId: 'country-review', sourceLabel: preview.sourceLabel })))
    expect(screen.getByText('Simulación sin escritura')).toBeTruthy()
    expect(feedback.success).toHaveBeenCalledWith('Simulación preparada', expect.stringContaining('no se escribió'))
  })

  it('shows the persisted table-mapping review order rather than treating its timestamp as the identity', async () => {
    const table = { id: 'table-stage-1', originLabel: 'Tables/Pais.xml', kind: 'Table', identifier: 'Pais', contentSha256: 'G'.repeat(64), isQuarantined: false, quarantineReasons: [], createdAtUtc: '2026-11-05T12:00:00Z' }
    const contract = {
      stagingId: table.id, tableId: 'Pais', singularName: 'País', pluralName: 'Países', automaticImportAllowed: false,
      columns: [{ sourceId: 'Codigo', name: 'Código', dataType: 'Text', required: true, implementation: 'Physical', proposedTargetField: 'Code', requiresManualReview: false }],
      latestReview: { id: 'table-review-1', stagingId: table.id, tableId: 'Pais', isApproved: true, notes: 'Revisión más reciente.', fields: [{ sourceId: 'Codigo', disposition: 'Mapped', targetField: 'Code' }], createdAtUtc: '2026-11-05T12:00:00Z', reviewOrder: 29 }
    }
    get.mockImplementation((path: string) => Promise.resolve({ data: path === '/admin/migration/xml/staging' ? [table] : path.startsWith('/admin/migration/imports/') ? [] : contract }))

    render(<AdminMigrationPage />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Ver contrato' })).toBeTruthy())
    fireEvent.click(screen.getByRole('button', { name: 'Ver contrato' }))
    await waitFor(() => expect(screen.getByText(/Última revisión #29: aprobada/)).toBeTruthy())
  })
})
