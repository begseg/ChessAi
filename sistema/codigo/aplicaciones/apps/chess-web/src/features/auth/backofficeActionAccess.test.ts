import { describe, expect, it } from 'vitest'
import { canPerformBackofficeAction } from './backofficeActionAccess'

describe('canPerformBackofficeAction', () => {
  it('proyecta al propietario sólo las acciones de su alcance', () => {
    expect(canPerformBackofficeAction(['AcademyOwner'], 'Course', 'Create')).toBe(true)
    expect(canPerformBackofficeAction(['AcademyOwner'], 'Course', 'Delete')).toBe(false)
    expect(canPerformBackofficeAction(['AcademyOwner'], 'Payment', 'Review')).toBe(true)
  })

  it('mantiene al docente en lectura u operación docente', () => {
    expect(canPerformBackofficeAction(['Teacher'], 'Enrollment', 'Read')).toBe(true)
    expect(canPerformBackofficeAction(['Teacher'], 'Enrollment', 'Edit')).toBe(false)
    expect(canPerformBackofficeAction(['Teacher'], 'Teaching', 'Review')).toBe(true)
  })

  it('mantiene al asistente operativo en consulta de usuarios', () => {
    expect(canPerformBackofficeAction(['OperationsAssistant'], 'UserAdministration', 'Read')).toBe(true)
    expect(canPerformBackofficeAction(['OperationsAssistant'], 'UserAdministration', 'Edit')).toBe(false)
  })

  it('otorga al Arquitecto la misma administración global que al Administrador', () => {
    expect(canPerformBackofficeAction(['Architect'], 'Tournament', 'Operate')).toBe(true)
    expect(canPerformBackofficeAction(['Architect'], 'UserAdministration', 'Edit')).toBe(true)
    expect(canPerformBackofficeAction(['Architect'], 'LegacyMigration', 'Operate')).toBe(true)
  })
})
