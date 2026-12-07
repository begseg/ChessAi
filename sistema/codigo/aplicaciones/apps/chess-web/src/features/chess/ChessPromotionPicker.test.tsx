import { fireEvent, render, screen } from '@testing-library/react'
import type { ComponentProps } from 'react'
import { Provider } from 'react-redux'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { store } from '../../app/store'
import { sessionPreferencesUpdated } from '../auth/authSlice'
import { defaultUserPreferences } from '../auth/preferences'
import { ChessPromotionPicker } from './ChessPromotionPicker'

const renderPicker = (props?: Partial<ComponentProps<typeof ChessPromotionPicker>>) => {
  const onSelect = props?.onSelect ?? vi.fn()
  const onCancel = props?.onCancel ?? vi.fn()
  const view = render(<Provider store={store}><ChessPromotionPicker color="w" onSelect={onSelect} onCancel={onCancel} {...props} /></Provider>)
  return { onSelect, onCancel, ...view }
}

describe('ChessPromotionPicker', () => {
  afterEach(() => store.dispatch(sessionPreferencesUpdated(defaultUserPreferences())))

  it('keeps the ChessBattle order and queen default while preserving accessible choices', () => {
    renderPicker()

    const choices = screen.getAllByRole('button', { name: /Promocionar a/ })
    expect(screen.getByRole('dialog', { name: 'Seleccionar pieza' })).toBeInTheDocument()
    expect(choices.map((choice) => choice.getAttribute('aria-label'))).toEqual([
      'Promocionar a Torre',
      'Promocionar a Alfil',
      'Promocionar a Caballo',
      'Promocionar a Dama',
    ])
    expect(choices[3]).toHaveClass('is-default')
    expect(document.activeElement).toBe(choices[3])
  })

  it('renders over the viewport from document.body and locks background scrolling', () => {
    const previousOverflow = document.body.style.overflow
    const { unmount } = renderPicker()
    const backdrop = screen.getByTestId('chess-promotion-backdrop')

    expect(backdrop.parentElement).toBe(document.body)
    expect(screen.getByRole('dialog', { name: 'Seleccionar pieza' }).parentElement).toBe(backdrop)
    expect(document.body.style.overflow).toBe('hidden')

    unmount()
    expect(document.body.style.overflow).toBe(previousOverflow)
  })

  it('confirms exactly one promotion by keyboard and cancels with Escape', () => {
    const { onSelect, onCancel } = renderPicker()

    fireEvent.keyDown(window, { key: 'N' })
    fireEvent.keyDown(window, { key: 'n' })
    expect(onSelect).toHaveBeenCalledTimes(1)
    expect(onSelect).toHaveBeenCalledWith('n')
    expect(onCancel).not.toHaveBeenCalled()
  })

  it('does not promote while composing and lets Escape cancel before a choice', () => {
    const { onSelect, onCancel } = renderPicker()
    fireEvent.keyDown(window, { key: 'q', isComposing: true })
    expect(onSelect).not.toHaveBeenCalled()
    fireEvent.keyDown(window, { key: 'Escape' })
    expect(onCancel).toHaveBeenCalledTimes(1)
  })

  it('does not emit a choice while the promotion is submitting', () => {
    const { onSelect } = renderPicker({ disabled: true })

    fireEvent.keyDown(window, { key: 'q' })
    fireEvent.click(screen.getByRole('button', { name: 'Promocionar a Dama' }))
    expect(onSelect).not.toHaveBeenCalled()
  })

  it('does not run promotion shortcuts from an editable control', () => {
    const { onSelect, onCancel } = renderPicker()
    const input = document.createElement('input')
    document.body.append(input)

    fireEvent.keyDown(input, { key: 'q' })
    fireEvent.keyDown(input, { key: 'Escape' })

    expect(onSelect).not.toHaveBeenCalled()
    expect(onCancel).not.toHaveBeenCalled()
    input.remove()
  })
})
