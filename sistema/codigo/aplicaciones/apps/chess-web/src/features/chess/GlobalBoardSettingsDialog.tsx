import { useEffect, useMemo, useRef, useState, type CSSProperties } from 'react'
import { useAppDispatch, useAppSelector } from '../../app/hooks'
import { authApi } from '../auth/authApi'
import { sessionPreferencesUpdated, type UserPreferences } from '../auth/authSlice'
import { createChessPosition } from './chessNotation'
import { useBoardAppearanceCatalog } from './BoardAppearanceProvider'
import { managedBoardAssetPath, resolveBoardAppearance } from './boardAppearance'
import { SharedChessBoard } from './SharedChessBoard'
import { isChessBoardKeyboardEditableTarget } from './replayKeyboard'

type Props = { open: boolean; onClose: () => void }

export function GlobalBoardSettingsDialog({ open, onClose }: Props) {
  const dispatch = useAppDispatch()
  const saved = useAppSelector((state) => state.auth.preferences)
  const catalog = useBoardAppearanceCatalog()
  const [draft, setDraft] = useState<UserPreferences>(saved)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const closeButton = useRef<HTMLButtonElement>(null)
  const onCloseRef = useRef(onClose)
  const savingRef = useRef(saving)

  // Live games refresh their clocks several times per second and commonly
  // provide an inline onClose callback. Keep the latest values available to
  // the document listener without re-running the focus effect on every parent
  // render; otherwise the close button steals focus from an open native select.
  onCloseRef.current = onClose
  savingRef.current = saving

  useEffect(() => {
    if (!open) return
    setDraft(saved)
    setError(null)
  }, [open, saved])

  useEffect(() => {
    if (!open) return
    const previousOverflow = document.body.style.overflow
    const onKeyDown = (event: KeyboardEvent) => {
      if (isChessBoardKeyboardEditableTarget(event.target)) return
      if (event.key === 'Escape' && !savingRef.current) onCloseRef.current()
    }
    document.body.style.overflow = 'hidden'
    document.addEventListener('keydown', onKeyDown)
    closeButton.current?.focus()
    return () => {
      document.body.style.overflow = previousOverflow
      document.removeEventListener('keydown', onKeyDown)
    }
  }, [open])

  const appearance = useMemo(() => resolveBoardAppearance(draft, catalog), [catalog, draft])
  const variants = useMemo(
    () => catalog.pieceVariants
      .filter((item) => item.pieceCollectionId === appearance.pieceCollection.id)
      .sort((left, right) => left.sortOrder - right.sortOrder),
    [appearance.pieceCollection.id, catalog.pieceVariants],
  )
  const visibleBorders = useMemo(
    () => catalog.boardBorders.filter((item) => managedBoardAssetPath(item.imagePath)),
    [catalog.boardBorders],
  )
  const previewBorderImage = managedBoardAssetPath(appearance.boardBorder?.imagePath)
  const previewStyle = previewBorderImage
    ? ({ '--preview-board-border-image': `url("${previewBorderImage}")` } as CSSProperties)
    : undefined
  if (!open) return null

  const update = <K extends keyof UserPreferences>(key: K, value: UserPreferences[K]) => setDraft((current) => ({ ...current, [key]: value }))
  const save = async (event: React.FormEvent) => {
    event.preventDefault()
    setSaving(true)
    setError(null)
    try {
      const updated = await authApi.updatePreferences(draft)
      dispatch(sessionPreferencesUpdated(updated))
      onClose()
    } catch {
      setError('No se pudo guardar la configuración del tablero. Inténtalo nuevamente.')
    } finally {
      setSaving(false)
    }
  }

  return <div className="global-board-settings-backdrop" role="presentation">
    <section className="global-board-settings-dialog" role="dialog" aria-modal="true" aria-labelledby="global-board-settings-title">
      <header className="global-board-settings-header"><div><span className="global-board-settings-icon" aria-hidden="true">♞</span><h2 id="global-board-settings-title">Tablero</h2></div><button ref={closeButton} className="global-board-settings-close" type="button" aria-label="Cerrar configuración del tablero" disabled={saving} onClick={onClose}>×</button></header>
      <form className="global-board-settings-form" onSubmit={(event) => { void save(event) }}>
        <div className="global-board-settings-body">
          <section className="global-board-preview" aria-label="Vista previa del tablero"><span className="global-board-section-title">Vista previa</span><div className={`global-board-preview-stage${previewBorderImage ? ' has-preview-border' : ''}`} style={previewStyle}><SharedChessBoard mode="analysis" game={createChessPosition()} orientation={draft.boardOrientation === 'Black' ? 'b' : 'w'} title="Vista previa del tablero" disabled preferences={draft} /></div></section>
          <section className="global-board-fields" aria-label="Configuración del tablero">
            <label className="global-board-field">Piezas<select aria-label="Piezas" value={appearance.pieceCollection.id} onChange={(event) => { const pieceCollectionId = event.target.value; const firstVariant = catalog.pieceVariants.filter((item) => item.pieceCollectionId === pieceCollectionId).sort((left, right) => left.sortOrder - right.sortOrder)[0]; setDraft((current) => ({ ...current, pieceCollectionId, pieceVariantId: firstVariant?.id ?? null })) }}>{catalog.pieceCollections.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="global-board-field global-board-variant-field">Color<select aria-label="Color de piezas" value={appearance.pieceVariant.id} disabled={variants.length === 0} onChange={(event) => update('pieceVariantId', event.target.value || null)}>{variants.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="global-board-field">Tablero<select aria-label="Tema de tablero" value={appearance.boardTheme.id} onChange={(event) => update('boardThemeId', event.target.value || null)}>{catalog.boardThemes.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="global-board-field">Borde<select aria-label="Borde de tablero" value={draft.boardBorderThemeId ?? ''} onChange={(event) => update('boardBorderThemeId', event.target.value || null)}><option value="">Sin borde</option>{visibleBorders.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}</select></label>
            <label className="global-board-field global-board-field-wide">Tamaño de piezas<div className="global-board-size-row"><input aria-label="Tamaño de piezas" type="range" min="0.6" max="1.5" step="0.1" value={draft.pieceSize ?? 1} onChange={(event) => update('pieceSize', Number(event.target.value))} /><output>{(draft.pieceSize ?? 1).toFixed(1)}</output></div></label>
            <label className="global-board-field">Coordenadas<select aria-label="Coordenadas" value={draft.boardCoordinates ?? 'Outer'} onChange={(event) => update('boardCoordinates', event.target.value as UserPreferences['boardCoordinates'])}><option value="Outer">Externo</option><option value="Inner">Interno</option><option value="Full">Completo</option><option value="None">Oculto</option></select></label>
            <label className="global-board-field global-board-toggle-field">Promocionar autodama<input className="global-board-toggle" aria-label="Promocionar autodama" type="checkbox" checked={draft.autoQueenPromotion === true} onChange={(event) => update('autoQueenPromotion', event.target.checked)} /></label>
            <label className="global-board-field global-board-field-wide global-board-toggle-field">Ver tablero del otro jugador<input className="global-board-toggle" aria-label="Ver tablero del otro jugador" type="checkbox" checked={draft.showOpponentConfiguration !== false} onChange={(event) => update('showOpponentConfiguration', event.target.checked)} /></label>
            {error && <p className="global-board-error" role="alert">{error}</p>}
          </section>
        </div>
        <footer className="global-board-settings-footer"><button type="button" className="button button-ghost" disabled={saving} onClick={onClose}>Cancelar</button><button type="submit" className="button button-green" disabled={saving}>{saving ? 'Guardando…' : 'Guardar'}</button></footer>
      </form>
    </section>
  </div>
}
