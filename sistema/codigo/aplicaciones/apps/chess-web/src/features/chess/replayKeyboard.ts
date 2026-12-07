export type ReplayKeyboardAction = 'previous' | 'next' | 'first' | 'last'

/**
 * ChessBattle and LMSCourse leave form controls entirely to the browser. Keep
 * this check in one place because game replay, promotion and board settings
 * all listen above their individual controls.
 */
export function isChessBoardKeyboardEditableTarget(target: EventTarget | null) {
  if (typeof HTMLElement === 'undefined' || !(target instanceof HTMLElement)) return false
  return target.matches('input, textarea, select, [contenteditable="true"]') ||
    Boolean(target.closest('[contenteditable="true"]'))
}

/** Mirrors ChessBattle's document-level replay shortcuts without stealing
 * arrows typed into a form control. The caller owns state and preventDefault. */
export function replayKeyboardAction(event: Pick<KeyboardEvent, 'key' | 'target'>): ReplayKeyboardAction | null {
  if (isChessBoardKeyboardEditableTarget(event.target)) return null
  switch (event.key) {
    case 'ArrowLeft': return 'previous'
    case 'ArrowRight': return 'next'
    case 'ArrowUp': return 'first'
    case 'ArrowDown': return 'last'
    default: return null
  }
}

export function replayPlyAfterKeyboardAction(currentPly: number, lastPly: number, action: ReplayKeyboardAction) {
  switch (action) {
    case 'previous': return Math.max(0, currentPly - 1)
    case 'next': return Math.min(lastPly, currentPly + 1)
    case 'first': return 0
    case 'last': return lastPly
  }
}

function isNormalGameVariant(variant: string) {
  const normalizedVariant = variant.trim().toLowerCase().replace(/[ _-]+/g, '')
  return ['standard', 'normal', 'default', 'def'].includes(normalizedVariant)
}

/** Exact F gate from ChessBattle: a normal two-player game only, without a
 * modifier, editable focus or an open dialog. Classroom callers never opt in. */
export function canFlipReplayBoard(
  event: Pick<KeyboardEvent, 'key' | 'target' | 'shiftKey' | 'ctrlKey' | 'altKey' | 'metaKey'>,
  variant: string,
  hasOpenDialog: boolean,
) {
  return !isChessBoardKeyboardEditableTarget(event.target) &&
    !event.shiftKey && !event.ctrlKey && !event.altKey && !event.metaKey &&
    event.key.toLowerCase() === 'f' &&
    isNormalGameVariant(variant) &&
    !hasOpenDialog
}
