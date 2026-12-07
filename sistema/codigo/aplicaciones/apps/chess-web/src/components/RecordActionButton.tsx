import type { ButtonHTMLAttributes } from 'react'
import { FontAwesomeIcon } from '@fortawesome/react-fontawesome'
import { faArchive, faArrowRotateLeft, faChalkboardUser, faEye, faPenToSquare, faSitemap, faTrashCan } from '@fortawesome/free-solid-svg-icons'

export type RecordAction = 'view' | 'edit' | 'archive' | 'restore' | 'delete' | 'manage' | 'classroom'
const icons = { view: faEye, edit: faPenToSquare, archive: faArchive, restore: faArrowRotateLeft, delete: faTrashCan, manage: faSitemap, classroom: faChalkboardUser }
const labels = { view: 'Ver', edit: 'Editar', archive: 'Archivar', restore: 'Restaurar', delete: 'Eliminar definitivamente', manage: 'Gestionar hijos', classroom: 'Gestionar aula' }
const tooltips = { view: 'Ver detalle del registro', edit: 'Editar registro', archive: 'Archivar (eliminación lógica)', restore: 'Restaurar registro archivado', delete: 'Eliminar definitivamente', manage: 'Gestionar registros hijos', classroom: 'Abrir gestión del aula' }

export function RecordActionButton({ action, className = '', title, ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { action: RecordAction }) {
  const label = title ?? labels[action]
  const tooltip = title ?? tooltips[action]

  return <button
    type="button"
    data-record-action={action}
    data-tooltip={tooltip}
    className={`button button-small record-icon-action ${className}`.trim()}
    aria-label={label}
    title={tooltip}
    {...props}
  ><FontAwesomeIcon icon={icons[action]} aria-hidden="true" focusable="false" /></button>
}
