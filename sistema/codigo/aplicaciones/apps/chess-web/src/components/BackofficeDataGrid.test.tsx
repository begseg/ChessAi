import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { BackofficeDataGrid } from './BackofficeDataGrid'

describe('BackofficeDataGrid', () => {
  it('orders by a declared column and communicates an empty result', () => {
    const columns = [{ id: 'name', title: 'Registro', sortValue: (row: { id: string; name: string }) => row.name, render: (row: { name: string }) => row.name }]
    const { rerender } = render(<BackofficeDataGrid rows={[{ id: '2', name: 'Zulu' }, { id: '1', name: 'Alpha' }]} columns={columns} rowKey={row => row.id} label="catálogo" emptyMessage="Sin registros" />)
    fireEvent.click(screen.getByRole('button', { name: /Registro/ }))
    expect(screen.getAllByRole('cell')[0]).toHaveTextContent('Alpha')
    rerender(<BackofficeDataGrid rows={[]} columns={columns} rowKey={row => row.id} label="catálogo" emptyMessage="Sin registros" />)
    expect(screen.getByText('Sin registros')).toBeInTheDocument()
  })

  it('opens the detail from the row and keeps checkbox selection independent', () => {
    const rows = [{ id: '1', name: 'Alpha' }, { id: '2', name: 'Zulu' }]
    const columns = [{ id: 'name', title: 'Registro', render: (row: { name: string }) => row.name }]
    const activate = vi.fn()
    const select = vi.fn()
    render(<BackofficeDataGrid rows={rows} columns={columns} rowKey={row => row.id} rowLabel={row => row.name} label="catálogo" emptyMessage="Sin registros" onRowActivate={activate} selectedKeys={[]} onSelectedKeysChange={select} />)

    fireEvent.click(screen.getByText('Alpha'))
    expect(activate).toHaveBeenCalledWith(rows[0])
    fireEvent.click(screen.getByRole('checkbox', { name: 'Seleccionar Alpha' }))
    expect(select).toHaveBeenCalledWith(['1'])
    expect(activate).toHaveBeenCalledTimes(1)
    fireEvent.keyDown(screen.getByText('Zulu').closest('tr')!, { key: 'Enter' })
    expect(activate).toHaveBeenLastCalledWith(rows[1])
  })
})
