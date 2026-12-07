export type BackofficeCapability = 'management' | 'teaching' | 'academyOperations' | 'globalAdministration' | 'technicalOperations' | 'userDirectoryRead'

export type BackofficeAccess = {
  capabilities: ReadonlySet<BackofficeCapability>
  roleLabel: string
}

/**
 * Presentation capabilities only. API controllers remain the authoritative
 * authorization boundary for every resource and action.
 */
export function getBackofficeAccess(roles: readonly string[] | null | undefined): BackofficeAccess {
  const assigned = new Set(roles ?? [])
  const isAdministrator = assigned.has('Administrator')
  const isAcademyOwner = assigned.has('AcademyOwner')
  const isTeacher = assigned.has('Teacher')
  const isArchitect = assigned.has('Architect')
  const isGlobalAdministrator = isAdministrator || isArchitect
  const isOperationsAssistant = assigned.has('OperationsAssistant')
  const capabilities = new Set<BackofficeCapability>(['management'])

  if (isTeacher) capabilities.add('teaching')
  if (isAcademyOwner || isGlobalAdministrator) capabilities.add('academyOperations')
  if (isGlobalAdministrator) capabilities.add('globalAdministration')
  if (isGlobalAdministrator || isOperationsAssistant) capabilities.add('userDirectoryRead')
  // Las herramientas de diagnóstico, configuración interna y migración son
  // superficies de desarrollo. El Administrador gestiona el negocio; sólo
  // Arquitectura debe ver estas opciones en el backoffice.
  if (isArchitect) capabilities.add('technicalOperations')

  const roleLabel = isAdministrator
    ? 'Administración global'
    : isArchitect
      ? 'Arquitecto'
        : isOperationsAssistant
          ? 'Asistente operativo'
    : isAcademyOwner && isTeacher
      ? 'Propietario y docente'
      : isAcademyOwner
        ? 'Propietario de academia'
        : isTeacher
          ? 'Docente'
          : assigned.has('Student')
            ? 'Alumno'
            : 'Gestión personal'

  return { capabilities, roleLabel }
}

export function canAccessBackoffice(roles: readonly string[] | null | undefined) {
  if (!roles) return false
  const capabilities = getBackofficeAccess(roles).capabilities
  return capabilities.has('teaching')
    || capabilities.has('academyOperations')
    || capabilities.has('globalAdministration')
    || capabilities.has('technicalOperations')
    || capabilities.has('userDirectoryRead')
}
