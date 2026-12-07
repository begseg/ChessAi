import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { RecordActionButton } from './RecordActionButton'

describe('RecordActionButton', () => {
  it.each([
    ['view', 'Ver', 'Ver detalle del registro'],
    ['edit', 'Editar', 'Editar registro'],
    ['archive', 'Archivar', 'Archivar (eliminación lógica)'],
    ['restore', 'Restaurar', 'Restaurar registro archivado'],
    ['delete', 'Eliminar definitivamente', 'Eliminar definitivamente'],
    ['manage', 'Gestionar hijos', 'Gestionar registros hijos'],
    ['classroom', 'Gestionar aula', 'Abrir gestión del aula'],
  ] as const)('expone icono, etiqueta y ayuda para %s', (action, label, tooltip) => {
    render(<RecordActionButton action={action} />)

    const button = screen.getByRole('button', { name: label })
    expect(button).toHaveAttribute('data-record-action', action)
    expect(button).toHaveAttribute('data-tooltip', tooltip)
    expect(button).toHaveAttribute('title', tooltip)
    expect(button.querySelector('svg')).toBeInTheDocument()
  })

  it('permite una etiqueta contextual sin perder el contrato accesible', () => {
    render(<RecordActionButton action="manage" title="Ver variantes de la colección" disabled />)

    const button = screen.getByRole('button', { name: 'Ver variantes de la colección' })
    expect(button).toHaveAttribute('data-tooltip', 'Ver variantes de la colección')
    expect(button).toBeDisabled()
  })
})
