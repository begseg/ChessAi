import { fireEvent, render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AnalysisMoveTreeList } from './AnalysisMoveTreeList'
import { parseAnalysisMoveTree } from './analysisMoveTree'

const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'

describe('AnalysisMoveTreeList position preview', () => {
  beforeEach(() => {
    vi.stubGlobal('matchMedia', vi.fn().mockReturnValue({ matches: false }))
  })

  it('shows the resulting board on pointer hover without selecting the move', () => {
    const tree = parseAnalysisMoveTree('1. e4 e5 2. Nf3', initialFen)
    const onSelect = vi.fn()
    render(<AnalysisMoveTreeList tree={tree} selectedId="root" onSelect={onSelect} />)

    const move = screen.getByRole('treeitem', { name: '1. e4' })
    fireEvent.mouseEnter(move)

    expect(screen.getByRole('tooltip', { name: 'Posición después de 1. e4' })).toBeInTheDocument()
    expect(screen.getByRole('img', { name: 'Posición después de 1. e4' }).children).toHaveLength(64)
    expect(screen.getByText('Juegan negras')).toBeInTheDocument()
    expect(onSelect).not.toHaveBeenCalled()

    fireEvent.mouseLeave(move)
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument()
  })

  it('supports keyboard focus and Escape', () => {
    const tree = parseAnalysisMoveTree('1. e4 e5', initialFen)
    render(<AnalysisMoveTreeList tree={tree} selectedId={tree.nodes[0].id} onSelect={vi.fn()} />)

    const move = screen.getByRole('treeitem', { name: '1. e4' })
    fireEvent.focus(move)
    expect(screen.getByRole('tooltip')).toBeInTheDocument()

    fireEvent.keyDown(screen.getByRole('tree', { name: 'Árbol de jugadas' }), { key: 'Escape' })
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument()
  })

  it('does not open the hover preview in the compact mobile layout', () => {
    vi.stubGlobal('matchMedia', vi.fn().mockReturnValue({ matches: true }))
    const tree = parseAnalysisMoveTree('1. e4', initialFen)
    render(<AnalysisMoveTreeList tree={tree} selectedId="root" onSelect={vi.fn()} />)

    fireEvent.mouseEnter(screen.getByRole('treeitem', { name: '1. e4' }))
    expect(screen.queryByRole('tooltip')).not.toBeInTheDocument()
  })
})
