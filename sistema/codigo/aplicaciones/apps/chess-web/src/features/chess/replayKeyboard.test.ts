import { describe, expect, it } from 'vitest'
import { canFlipReplayBoard, replayKeyboardAction, replayPlyAfterKeyboardAction } from './replayKeyboard'

describe('replayKeyboardAction', () => {
  it('maps the four legacy replay arrows to their exact navigation actions', () => {
    expect(replayKeyboardAction({ key: 'ArrowLeft', target: document.body })).toBe('previous')
    expect(replayKeyboardAction({ key: 'ArrowRight', target: document.body })).toBe('next')
    expect(replayKeyboardAction({ key: 'ArrowUp', target: document.body })).toBe('first')
    expect(replayKeyboardAction({ key: 'ArrowDown', target: document.body })).toBe('last')
  })

  it('does not consume arrows or unrelated keys from editable legacy targets', () => {
    const input = document.createElement('input')
    const textarea = document.createElement('textarea')
    const select = document.createElement('select')
    const editor = document.createElement('div')
    editor.setAttribute('contenteditable', 'true')
    const editorChild = document.createElement('span')
    editor.append(editorChild)

    for (const target of [input, textarea, select, editor, editorChild])
      expect(replayKeyboardAction({ key: 'ArrowLeft', target })).toBeNull()
    expect(replayKeyboardAction({ key: 'Enter', target: document.body })).toBeNull()
  })

  it('keeps the legacy endpoint behavior while changing replay ply', () => {
    expect(replayPlyAfterKeyboardAction(0, 3, 'previous')).toBe(0)
    expect(replayPlyAfterKeyboardAction(2, 3, 'previous')).toBe(1)
    expect(replayPlyAfterKeyboardAction(3, 3, 'next')).toBe(3)
    expect(replayPlyAfterKeyboardAction(1, 3, 'next')).toBe(2)
    expect(replayPlyAfterKeyboardAction(2, 3, 'first')).toBe(0)
    expect(replayPlyAfterKeyboardAction(1, 3, 'last')).toBe(3)
  })

  it('allows F only for a normal game with no dialog, modifier or editable target', () => {
    const normal = { key: 'F', target: document.body, shiftKey: false, ctrlKey: false, altKey: false, metaKey: false }
    expect(canFlipReplayBoard(normal, 'standard', false)).toBe(true)
    expect(canFlipReplayBoard({ ...normal, key: 'f' }, 'Standard', false)).toBe(true)
    expect(canFlipReplayBoard({ ...normal, shiftKey: true }, 'standard', false)).toBe(false)
    expect(canFlipReplayBoard({ ...normal, ctrlKey: true }, 'standard', false)).toBe(false)
    expect(canFlipReplayBoard({ ...normal, altKey: true }, 'standard', false)).toBe(false)
    expect(canFlipReplayBoard({ ...normal, metaKey: true }, 'standard', false)).toBe(false)
    expect(canFlipReplayBoard(normal, 'chess960', false)).toBe(false)
    expect(canFlipReplayBoard(normal, 'standard', true)).toBe(false)
    expect(canFlipReplayBoard({ ...normal, target: document.createElement('input') }, 'standard', false)).toBe(false)
  })
})
