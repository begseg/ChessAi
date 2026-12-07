import { describe, expect, it } from 'vitest'
import { getBackofficeAccess } from './backofficeAccess'
import { getBackofficeMenu } from './backofficeMenu'

const flatten = (nodes: ReturnType<typeof getBackofficeMenu>): string[] => nodes.flatMap(node => node.type === 'item' ? [node.id] : [node.id, ...flatten(node.children)])

describe('getBackofficeMenu', () => {
  it('preserva el árbol central y la jerarquía Tableros → hijos para administración global', () => {
    const menu = getBackofficeMenu(getBackofficeAccess(['Administrator']).capabilities)
    const catalogs = menu.find(node => node.id === 'catalogs')
    expect(catalogs).toMatchObject({ type: 'group', title: 'Catálogos' })
    if (!catalogs || catalogs.type !== 'group') return
    const game = catalogs.children.find(node => node.id === 'catalogs-game')
    expect(game).toMatchObject({ type: 'group', title: 'Configuración de juego' })
    if (!game || game.type !== 'group') return
    expect(game.children.map(node => node.id)).toEqual(['catalogs-game-positions', 'catalogs-game-modes', 'catalogs-game-variants'])
    const bots = catalogs.children.find(node => node.id === 'catalogs-bots')
    expect(bots).toMatchObject({ type: 'group', title: 'Bots' })
    if (!bots || bots.type !== 'group') return
    expect(bots.children.map(node => node.id)).toEqual(['catalogs-bots-categories'])
    const training = catalogs.children.find(node => node.id === 'catalogs-training')
    expect(training).toMatchObject({ type: 'group', title: 'Entrenar' })
    if (!training || training.type !== 'group') return
    expect(training.children.map(node => node.id)).toEqual(['catalogs-training-topics', 'catalogs-training-battle-rush'])
    const learning = catalogs.children.find(node => node.id === 'catalogs-learning')
    expect(learning).toMatchObject({ type: 'group', title: 'Aprender' })
    if (!learning || learning.type !== 'group') return
    expect(learning.children.map(node => node.id)).toEqual(['catalogs-learning-categories'])
    const boards = catalogs.children.find(node => node.id === 'catalogs-boards')
    expect(boards).toMatchObject({ type: 'group', title: 'Tableros' })
    if (!boards || boards.type !== 'group') return
    expect(boards.children.map(node => node.id)).toEqual([
      'catalogs-boards-board', 'catalogs-boards-collections', 'catalogs-boards-pieces', 'catalogs-boards-borders',
    ])
    const data = catalogs.children.find(node => node.id === 'catalogs-data')
    expect(data).toMatchObject({ type: 'group', title: 'Datos' })
    if (!data || data.type !== 'group') return
    expect(data.children.map(node => node.id)).toEqual(['catalogs-data-countries'])
    const messages = catalogs.children.find(node => node.id === 'catalogs-messages')
    expect(messages).toMatchObject({ type: 'group', title: 'Configuración de mensajes' })
    if (!messages || messages.type !== 'group') return
    expect(messages.children.map(node => node.id)).toEqual(['catalogs-messages-announcements', 'catalogs-messages-broadcasts'])
    const administration = catalogs.children.find(node => node.id === 'catalogs-administration')
    expect(administration).toMatchObject({ type: 'group', title: 'Administración' })
    if (!administration || administration.type !== 'group') return
    expect(administration.children.map(node => node.id)).toEqual(['catalogs-administration-contacts', 'catalogs-administration-smtp', 'catalogs-administration-mercadopago'])
  })

  it('conserva Mis cursos como operación personal y elimina las ramas privilegiadas', () => {
    const menu = getBackofficeMenu(getBackofficeAccess(['Player']).capabilities)
    expect(flatten(menu)).toEqual(['management', 'operations', 'operations-my-courses'])
  })

  it('ubica cobranzas como consulta y no como operación para AcademyOwner', () => {
    const menu = getBackofficeMenu(getBackofficeAccess(['AcademyOwner']).capabilities)
    expect(flatten(menu)).toContain('operations-academies')
    expect(flatten(menu)).toContain('queries-payments')
    expect(flatten(menu)).not.toContain('operations-payments')
    expect(flatten(menu)).not.toContain('catalogs')
  })

  it('muestra Usuarios como consulta aislada para el asistente operativo', () => {
    const menu = getBackofficeMenu(getBackofficeAccess(['OperationsAssistant']).capabilities)
    expect(flatten(menu)).toContain('security')
    expect(flatten(menu)).toContain('security-users')
    expect(flatten(menu)).not.toContain('queries-games')
  })

  it('agrupa Inscripciones con las consultas globales y no la muestra a un propietario', () => {
    const administrator = flatten(getBackofficeMenu(getBackofficeAccess(['Administrator']).capabilities))
    expect(administrator).toContain('queries-enrollments')
    expect(flatten(getBackofficeMenu(getBackofficeAccess(['AcademyOwner']).capabilities))).not.toContain('queries-enrollments')
  })

  it('mantiene el orden heredado de Operaciones y la iconografía de sus grupos', () => {
    const menu = getBackofficeMenu(getBackofficeAccess(['AcademyOwner']).capabilities)
    const operations = menu.find(node => node.id === 'operations')
    expect(operations).toMatchObject({ type: 'group', title: 'Operaciones', icon: expect.any(Object) })
    if (!operations || operations.type !== 'group') return
    expect(operations.children.map(node => node.id)).toEqual(['operations-my-courses', 'operations-academies', 'operations-classroom'])
  })

  it('oculta las herramientas técnicas al Administrador y las reserva para Arquitectura', () => {
    const administrator = flatten(getBackofficeMenu(getBackofficeAccess(['Administrator']).capabilities))
    const architect = flatten(getBackofficeMenu(getBackofficeAccess(['Architect']).capabilities))
    expect(administrator).toContain('catalogs-administration-mercadopago')
    expect(administrator).not.toEqual(expect.arrayContaining(['technical', 'technical-status', 'technical-configuration', 'technical-configuration-application', 'technical-configuration-entities', 'technical-migration']))
    expect(architect).toEqual(expect.arrayContaining(['catalogs-administration-mercadopago', 'technical', 'technical-status', 'technical-configuration', 'technical-configuration-application', 'technical-configuration-entities', 'technical-migration']))
  })
})
