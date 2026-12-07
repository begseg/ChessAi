export type BackofficeClientResource = 'Academy' | 'Course' | 'CourseContent' | 'Offering' | 'Enrollment' | 'Classroom' | 'Payment' | 'ClassroomRecording' | 'Teaching' | 'ContentCatalog' | 'UserAdministration' | 'Appearance' | 'Tournament' | 'GameOperations' | 'Audit' | 'LegacyMigration' | 'SystemOperations'
export type BackofficeClientAction = 'Read' | 'Create' | 'Edit' | 'Publish' | 'Withdraw' | 'Delete' | 'Operate' | 'Review'

const ownerManaged = new Set<BackofficeClientResource>(['Academy', 'Course', 'CourseContent', 'Offering', 'Tournament'])
const ownerOperated = new Set<BackofficeClientResource>(['Enrollment', 'Classroom', 'ClassroomRecording'])

/**
 * Advisory UI projection. API authorization and resource scope remain the
 * source of truth; this only prevents controls that cannot succeed.
 */
export function canPerformBackofficeAction(roles: readonly string[] | null | undefined, resource: BackofficeClientResource, action: BackofficeClientAction) {
  const assigned = new Set(roles ?? [])
  if (assigned.has('Administrator') || assigned.has('Architect')) return true
  if (assigned.has('AcademyOwner')) {
    if (ownerManaged.has(resource)) return ['Read', 'Create', 'Edit', 'Publish', 'Withdraw', 'Operate'].includes(action)
    if (ownerOperated.has(resource)) return ['Read', 'Create', 'Edit', 'Operate', 'Review'].includes(action)
    return resource === 'Payment' && ['Read', 'Review'].includes(action)
  }
  if (assigned.has('Teacher')) {
    if (resource === 'Teaching') return ['Read', 'Operate', 'Review'].includes(action)
    if (resource === 'Classroom') return ['Read', 'Operate'].includes(action)
    return ['Course', 'CourseContent', 'Offering', 'Enrollment'].includes(resource) && action === 'Read'
  }
  if (assigned.has('OperationsAssistant')) return resource === 'UserAdministration' && action === 'Read'
  return false
}
