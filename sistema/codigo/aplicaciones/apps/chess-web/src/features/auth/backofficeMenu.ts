import type { IconDefinition } from '@fortawesome/fontawesome-svg-core'
import {
  faChessBoard,
  faChessKnight,
  faChartLine,
  faCompass,
  faGraduationCap,
  faHandshake,
  faMoneyBill,
  faBookOpen,
  faBriefcase,
  faBullhorn,
  faFolderTree,
  faLock,
  faPuzzlePiece,
  faRobot,
  faSchool,
  faTrophy,
  faUsers,
  faVideo,
  faWrench,
} from '@fortawesome/free-solid-svg-icons'
import type { BackofficeCapability } from './backofficeAccess'

export type BackofficeMenuAccessMode = 'personal' | 'read' | 'operate' | 'manage' | 'technical-read'

type BackofficeMenuDefinition = {
  id: string
  parentId?: string
  title: string
  icon?: IconDefinition
  order: number
  route?: string
  accessMode?: BackofficeMenuAccessMode
  requiresAll?: readonly BackofficeCapability[]
}

export type BackofficeMenuGroup = {
  id: string
  type: 'group'
  title: string
  icon?: IconDefinition
  children: BackofficeMenuNode[]
}

export type BackofficeMenuItem = {
  id: string
  type: 'item'
  title: string
  icon?: IconDefinition
  route: string
  accessMode: BackofficeMenuAccessMode
}

export type BackofficeMenuNode = BackofficeMenuGroup | BackofficeMenuItem

/**
 * Registro único del menú administrativo. Los derechos granulares de crear,
 * editar, eliminar y publicar se resolverán sobre este árbol en MEN-16.
 */
export const backofficeMenuDefinitions: readonly BackofficeMenuDefinition[] = [
  { id: 'management', title: 'Mi gestión', icon: faCompass, route: '/admin/mi-gestion', order: 10, accessMode: 'personal' },
  { id: 'teaching', title: 'Docencia', icon: faGraduationCap, route: '/docente', order: 20, accessMode: 'operate', requiresAll: ['teaching'] },
  { id: 'home', title: 'Inicio', icon: faChartLine, route: '/admin/resumen', order: 30, accessMode: 'read', requiresAll: ['globalAdministration'] },

  { id: 'operations', title: 'Operaciones', icon: faBriefcase, order: 40 },
  { id: 'operations-my-courses', parentId: 'operations', title: 'Mis cursos', icon: faGraduationCap, route: '/admin/mis-cursos', order: 10, accessMode: 'personal' },
  { id: 'operations-tournaments', parentId: 'operations', title: 'Torneos', icon: faTrophy, route: '/admin/torneos', order: 20, accessMode: 'operate', requiresAll: ['globalAdministration'] },
  { id: 'operations-academies', parentId: 'operations', title: 'Academias', icon: faSchool, route: '/admin/academias', order: 30, accessMode: 'manage', requiresAll: ['academyOperations'] },
  { id: 'operations-classroom', parentId: 'operations', title: 'Aula virtual', icon: faVideo, route: '/admin/aula-virtual', order: 40, accessMode: 'operate', requiresAll: ['academyOperations'] },

  { id: 'catalogs', title: 'Catálogos', icon: faFolderTree, order: 50, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-game', parentId: 'catalogs', title: 'Configuración de juego', icon: faChessKnight, order: 5, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-game-positions', parentId: 'catalogs-game', title: 'Posiciones', icon: faChessBoard, route: '/admin/juego/posiciones', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-game-modes', parentId: 'catalogs-game', title: 'Modalidades', icon: faChessKnight, route: '/admin/juego/modalidades', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-game-variants', parentId: 'catalogs-game', title: 'Variantes', icon: faChessKnight, route: '/admin/juego/variantes', order: 30, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-bots', parentId: 'catalogs', title: 'Bots', icon: faRobot, order: 10, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-bots-categories', parentId: 'catalogs-bots', title: 'Categorías', icon: faRobot, route: '/admin/bots/categorias', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-training', parentId: 'catalogs', title: 'Entrenar', icon: faPuzzlePiece, order: 20, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-training-topics', parentId: 'catalogs-training', title: 'Temas', icon: faPuzzlePiece, route: '/admin/entrenamiento/temas', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-training-battle-rush', parentId: 'catalogs-training', title: 'Configuración de batallas', icon: faChessKnight, route: '/admin/battle-rush', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-learning', parentId: 'catalogs', title: 'Aprender', icon: faBookOpen, order: 40, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-learning-categories', parentId: 'catalogs-learning', title: 'Categorías', icon: faBookOpen, route: '/admin/aprendizaje/categorias', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-boards', parentId: 'catalogs', title: 'Tableros', order: 50, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-boards-board', parentId: 'catalogs-boards', title: 'Tableros', icon: faChessBoard, route: '/admin/tableros', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-boards-collections', parentId: 'catalogs-boards', title: 'Colecciones', icon: faChessBoard, route: '/admin/colecciones', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-boards-pieces', parentId: 'catalogs-boards', title: 'Piezas', icon: faChessBoard, route: '/admin/piezas', order: 30, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-boards-borders', parentId: 'catalogs-boards', title: 'Bordes', icon: faChessBoard, route: '/admin/bordes', order: 40, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-data', parentId: 'catalogs', title: 'Datos', order: 60, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-data-countries', parentId: 'catalogs-data', title: 'Países', icon: faCompass, route: '/admin/paises', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-messages', parentId: 'catalogs', title: 'Configuración de mensajes', order: 70, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-messages-announcements', parentId: 'catalogs-messages', title: 'Anuncios', icon: faBullhorn, route: '/admin/mensajes/anuncios', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-messages-broadcasts', parentId: 'catalogs-messages', title: 'Transmisiones', icon: faVideo, route: '/admin/mensajes/transmisiones', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-administration', parentId: 'catalogs', title: 'Administración', order: 80, requiresAll: ['globalAdministration'] },
  { id: 'catalogs-administration-contacts', parentId: 'catalogs-administration', title: 'Contactos', icon: faUsers, route: '/admin/contactos', order: 10, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-administration-smtp', parentId: 'catalogs-administration', title: 'Correo SMTP', icon: faMoneyBill, route: '/admin/correo-smtp', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },
  { id: 'catalogs-administration-mercadopago', parentId: 'catalogs-administration', title: 'Mercado Pago', icon: faMoneyBill, route: '/admin/configuracion-tecnica/mercadopago', order: 30, accessMode: 'manage', requiresAll: ['globalAdministration'] },

  { id: 'queries', title: 'Consultas', icon: faBookOpen, order: 60 },
  { id: 'queries-enrollments', parentId: 'queries', title: 'Inscripciones', icon: faSchool, route: '/admin/inscripciones', order: 10, accessMode: 'read', requiresAll: ['globalAdministration'] },
  { id: 'queries-payments', parentId: 'queries', title: 'Cobranzas', icon: faMoneyBill, route: '/admin/consultas/cobranzas', order: 20, accessMode: 'read', requiresAll: ['academyOperations'] },
  { id: 'queries-games', parentId: 'queries', title: 'Partidas', icon: faChessKnight, route: '/admin/partidas', order: 30, accessMode: 'read', requiresAll: ['globalAdministration'] },
  { id: 'queries-studies', parentId: 'queries', title: 'Estudios', icon: faGraduationCap, route: '/admin/estudios', order: 40, accessMode: 'read', requiresAll: ['globalAdministration'] },
  { id: 'queries-challenges', parentId: 'queries', title: 'Desafíos', icon: faHandshake, route: '/admin/desafios', order: 50, accessMode: 'read', requiresAll: ['globalAdministration'] },

  { id: 'security', title: 'Seguridad', icon: faLock, order: 65 },
  { id: 'security-users', parentId: 'security', title: 'Usuarios', icon: faUsers, route: '/admin/usuarios', order: 10, accessMode: 'read', requiresAll: ['userDirectoryRead'] },
  { id: 'security-roles', parentId: 'security', title: 'Roles', icon: faUsers, route: '/admin/roles', order: 20, accessMode: 'manage', requiresAll: ['globalAdministration'] },

  // Estas superficies no pertenecen al árbol funcional heredado. Se aíslan para
  // que Arquitectura pueda inspeccionar el entorno local sin adquirir permisos
  // sobre usuarios, academias, pagos ni catálogos de negocio.
  { id: 'technical', title: 'Herramientas técnicas', icon: faWrench, order: 90, requiresAll: ['technicalOperations'] },
  { id: 'technical-status', parentId: 'technical', title: 'Operación técnica', icon: faWrench, route: '/admin/operacion-tecnica', order: 10, accessMode: 'technical-read', requiresAll: ['technicalOperations'] },
  { id: 'technical-configuration', parentId: 'technical', title: 'Configuración técnica', icon: faWrench, order: 20, requiresAll: ['technicalOperations'] },
  { id: 'technical-configuration-application', parentId: 'technical-configuration', title: 'Aplicación', icon: faWrench, route: '/admin/configuracion-tecnica/aplicacion', order: 10, accessMode: 'technical-read', requiresAll: ['technicalOperations'] },
  { id: 'technical-configuration-entities', parentId: 'technical-configuration', title: 'Entidades', icon: faWrench, route: '/admin/configuracion-tecnica/entidades', order: 20, accessMode: 'technical-read', requiresAll: ['technicalOperations'] },
  { id: 'technical-migration', parentId: 'technical', title: 'Migración local', icon: faWrench, route: '/admin/migracion-local', order: 30, accessMode: 'technical-read', requiresAll: ['technicalOperations', 'globalAdministration'] },

]

function isVisible(definition: BackofficeMenuDefinition, capabilities: ReadonlySet<BackofficeCapability>) {
  return definition.requiresAll?.every(capability => capabilities.has(capability)) ?? true
}

export function getBackofficeMenu(capabilities: ReadonlySet<BackofficeCapability>): BackofficeMenuNode[] {
  const visible = backofficeMenuDefinitions.filter(definition => isVisible(definition, capabilities))
  const byParent = new Map<string | undefined, BackofficeMenuDefinition[]>()
  for (const definition of visible) {
    const siblings = byParent.get(definition.parentId) ?? []
    siblings.push(definition)
    byParent.set(definition.parentId, siblings)
  }

  const build = (parentId?: string): BackofficeMenuNode[] => (byParent.get(parentId) ?? [])
    .sort((left, right) => left.order - right.order || left.title.localeCompare(right.title, 'es'))
    .flatMap((definition): BackofficeMenuNode[] => {
      if (definition.route) return [{ id: definition.id, type: 'item', title: definition.title, icon: definition.icon, route: definition.route, accessMode: definition.accessMode ?? 'read' }]
      const children = build(definition.id)
      return children.length > 0 ? [{ id: definition.id, type: 'group', title: definition.title, icon: definition.icon, children }] : []
    })

  return build()
}
