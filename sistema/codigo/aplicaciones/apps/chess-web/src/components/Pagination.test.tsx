import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { BackofficePagination, useBackofficePagination } from './Pagination'

function Harness() {
  const pagination = useBackofficePagination(Array.from({ length: 26 }, (_, index) => `Registro ${index + 1}`))
  return <><ul>{pagination.pageItems.map(item => <li key={item}>{item}</li>)}</ul><BackofficePagination {...pagination} label="prueba" /></>
}

describe('BackofficePagination', () => {
  it('muestra 25 registros por página y navega al siguiente grupo', () => {
    render(<Harness />)

    expect(screen.getByText('Registro 1')).toBeInTheDocument()
    expect(screen.getByText('Registro 25')).toBeInTheDocument()
    expect(screen.queryByText('Registro 26')).not.toBeInTheDocument()
    expect(screen.getByText('1–25 de 26')).toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Siguiente' }))

    expect(screen.queryByText('Registro 1')).not.toBeInTheDocument()
    expect(screen.getByText('Registro 26')).toBeInTheDocument()
    expect(screen.getByText('26–26 de 26')).toBeInTheDocument()
  })
})
