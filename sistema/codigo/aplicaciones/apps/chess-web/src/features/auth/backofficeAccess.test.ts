import { describe, expect, it } from 'vitest'
import { canAccessBackoffice, getBackofficeAccess } from './backofficeAccess'

describe('getBackofficeAccess', () => {
  it('mantiene al jugador en gestión personal', () => {
    const access = getBackofficeAccess(['Player'])
    expect([...access.capabilities]).toEqual(['management'])
    expect(access.roleLabel).toBe('Gestión personal')
  })

  it('no presenta Backoffice cuando no existe una sesión', () => {
    expect(canAccessBackoffice(undefined)).toBe(false)
    expect(canAccessBackoffice(['Player'])).toBe(false)
    expect(canAccessBackoffice(['Player', 'Teacher'])).toBe(true)
    expect(canAccessBackoffice(['Player', 'AcademyOwner'])).toBe(true)
  })

  it('habilita docencia sin convertir al docente en propietario', () => {
    const access = getBackofficeAccess(['Player', 'Teacher'])
    expect(access.capabilities.has('teaching')).toBe(true)
    expect(access.capabilities.has('academyOperations')).toBe(false)
  })

  it('habilita operaciones propias al propietario sin catálogos globales', () => {
    const access = getBackofficeAccess(['Player', 'AcademyOwner'])
    expect(access.capabilities.has('academyOperations')).toBe(true)
    expect(access.capabilities.has('globalAdministration')).toBe(false)
  })

  it('otorga al asistente operativo únicamente la consulta de usuarios', () => {
    const access = getBackofficeAccess(['OperationsAssistant'])
    expect(access.capabilities.has('userDirectoryRead')).toBe(true)
    expect(access.capabilities.has('globalAdministration')).toBe(false)
  })

  it('habilita la administración global sin exponer herramientas de desarrollo', () => {
    const access = getBackofficeAccess(['Player', 'Administrator'])
    expect(access.capabilities.has('management')).toBe(true)
    expect(access.capabilities.has('academyOperations')).toBe(true)
    expect(access.capabilities.has('globalAdministration')).toBe(true)
    expect(access.capabilities.has('technicalOperations')).toBe(false)
  })

  it('habilita administración global y operación técnica para Arquitecto', () => {
    const role = 'Architect'
    const access = getBackofficeAccess(['Player', role])
    expect(access.capabilities.has('technicalOperations')).toBe(true)
    expect(access.capabilities.has('globalAdministration')).toBe(true)
    expect(access.capabilities.has('academyOperations')).toBe(true)
  })

  it.each([
    ['Player', false, false, false],
    ['Student', false, false, false],
    ['Teacher', true, false, false],
    ['AcademyOwner', false, true, false],
    ['Administrator', false, true, true],
    ['Architect', false, true, true],
  ])('mantiene la matriz visual de %s sin escalar permisos', (role, teaching, academyOperations, globalAdministration) => {
    const access = getBackofficeAccess(['Player', role])
    expect(access.capabilities.has('teaching')).toBe(teaching)
    expect(access.capabilities.has('academyOperations')).toBe(academyOperations)
    expect(access.capabilities.has('globalAdministration')).toBe(globalAdministration)
  })

  it.each([
    ['General', 'Gestión personal'],
    ['OperationsAssistant', 'Asistente operativo'],
  ])('reconoce el rol formal %s sin otorgar administración global', (role, label) => {
    const access = getBackofficeAccess(['Player', role])
    expect(access.roleLabel).toBe(label)
    expect(access.capabilities.has('management')).toBe(true)
    expect(access.capabilities.has('globalAdministration')).toBe(false)
  })
})
