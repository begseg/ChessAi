import { useEffect, useMemo, useState } from 'react'
import type { ReactElement } from 'react'
import { Link } from 'react-router-dom'
import { useFeedback } from '../components/FeedbackDialog'
import { ClassroomChessBoard } from '../features/chess/ClassroomChessBoard'
import { applyChessMove, isValidFen } from '../features/chess/chessNotation'
import { apiClient } from '../infrastructure/http/apiClient'
import './StudyVariationsPage.css'

type Variation = {
  id: string
  parentVariationId?: string | null
  name: string
  fen: string
  pgn: string
  orientation: string
  sortOrder: number
}

type Chapter = {
  id: string
  name: string
  fen: string
  pgn: string
  orientation: string
  sortOrder: number
  variations: Variation[]
}

type Study = { id: string; title: string; status: string; chapters: Chapter[] }
type Form = { parentVariationId: string; name: string; fen: string; pgn: string; orientation: string; sortOrder: number }

const blank: Form = { parentVariationId: '', name: '', fen: '', pgn: '*', orientation: 'white', sortOrder: 0 }

function toTree(variations: Variation[]) {
  const ids = new Set(variations.map(variation => variation.id))
  const children = new Map<string | null, Variation[]>()

  for (const variation of variations) {
    const parentId = variation.parentVariationId && ids.has(variation.parentVariationId)
      ? variation.parentVariationId
      : null
    const siblings = children.get(parentId) ?? []
    siblings.push(variation)
    children.set(parentId, siblings)
  }

  for (const siblings of children.values()) {
    siblings.sort((left, right) => left.sortOrder - right.sortOrder || left.name.localeCompare(right.name))
  }

  return children
}

function descendantIds(rootId: string, tree: Map<string | null, Variation[]>) {
  const ids = new Set<string>([rootId])
  const visit = (parentId: string) => {
    for (const child of tree.get(parentId) ?? []) {
      if (!ids.has(child.id)) {
        ids.add(child.id)
        visit(child.id)
      }
    }
  }
  visit(rootId)
  return ids
}

function VariationLineEditor({ initialFen, onApply, flipped = false }: { initialFen: string; onApply: (pgn: string) => void; flipped?: boolean }) {
  const [currentFen, setCurrentFen] = useState(initialFen)
  const [revision, setRevision] = useState(0)
  const [line, setLine] = useState<string[]>([])
  const validInitialFen = useMemo(() => {
    try {
      return isValidFen(initialFen)
    } catch { return false }
  }, [initialFen])

  useEffect(() => {
    setCurrentFen(initialFen)
    setRevision(0)
    setLine([])
  }, [initialFen])

  if (!validInitialFen) {
    return <p className="practice-error" role="alert">Ingresa un FEN inicial válido para habilitar el editor visual.</p>
  }

  const move = async (from: string, to: string, promotion: string | undefined, currentRevision: number, sourceFen: string) => {
    const applied = applyChessMove(sourceFen, { from, to, promotion })
    const nextFen = applied.fen
    const nextRevision = currentRevision + 1
    setCurrentFen(nextFen)
    setRevision(nextRevision)
    setLine(current => [...current, applied.san])
    return { fen: nextFen, revision: nextRevision }
  }

  const reset = () => {
    setCurrentFen(initialFen)
    setRevision(0)
    setLine([])
  }

  return <section className="record-detail variation-line-editor">
    <h3>Editor visual de línea</h3>
    <p>El tablero parte del FEN inicial. Usa la línea generada para reemplazar el PGN con notación SAN; el FEN inicial no se sustituye por la posición final.</p>
    <ClassroomChessBoard
      mode="analysis"
      fen={currentFen}
      revision={revision}
      title="Editor visual de variante"
      displayOrientation={flipped ? 'b' : 'w'}
      showSidePanel={false}
      onClientMove={move}
    />
    <p aria-live="polite"><strong>Línea propuesta:</strong> {line.length ? line.join(' ') : 'aún no hay jugadas'}</p>
    <div className="record-actions">
      <button className="button button-green button-small" type="button" disabled={line.length === 0} onClick={() => onApply(line.join(' '))}>Usar línea del tablero</button>
      <button className="button button-ghost button-small" type="button" disabled={line.length === 0} onClick={reset}>Reiniciar línea</button>
    </div>
  </section>
}

export function StudyVariationsPage() {
  const feedback = useFeedback()
  const [studies, setStudies] = useState<Study[]>([])
  const [studyId, setStudyId] = useState('')
  const [chapterId, setChapterId] = useState('')
  const [editingId, setEditingId] = useState<string | null>(null)
  const [form, setForm] = useState<Form>(blank)
  const [editorOpen, setEditorOpen] = useState(false)
  const [flipped, setFlipped] = useState(false)
  const [pendingDelete, setPendingDelete] = useState<Variation | null>(null)

  const study = studies.find(item => item.id === studyId)
  const chapter = study?.chapters.find(item => item.id === chapterId)
  const variants = useMemo(() => chapter?.variations ?? [], [chapter])
  const variantTree = useMemo(() => toTree(variants), [variants])
  const forbiddenParents = useMemo(
    () => editingId ? descendantIds(editingId, variantTree) : new Set<string>(),
    [editingId, variantTree],
  )

  const load = async () => {
    try {
      setStudies((await apiClient.get<Study[]>('/studies/mine')).data)
    } catch {
      feedback.error('No se pudieron cargar las variantes', 'Verifica tu sesión e inténtalo nuevamente.')
    }
  }

  useEffect(() => { void load() }, [])

  const reset = () => {
    setEditingId(null)
    setForm(blank)
    setEditorOpen(false)
  }

  const edit = (variation: Variation) => {
    setEditingId(variation.id)
    setForm({
      parentVariationId: variation.parentVariationId ?? '',
      name: variation.name,
      fen: variation.fen,
      pgn: variation.pgn,
      orientation: variation.orientation,
      sortOrder: variation.sortOrder,
    })
    setEditorOpen(true)
  }

  const create = () => {
    if (!chapter) return
    setEditingId(null)
    setForm({ ...blank, fen: chapter.fen, orientation: chapter.orientation, sortOrder: variants.length })
    setEditorOpen(true)
  }

  const save = async () => {
    if (!study || !chapter) return
    const root = `/studies/${study.id}/chapters/${chapter.id}/variations`
    const payload = { ...form, parentVariationId: form.parentVariationId || null }

    try {
      if (editingId) await apiClient.put(`${root}/${editingId}`, payload)
      else await apiClient.post(root, payload)
      const wasEditing = Boolean(editingId)
      reset()
      await load()
      feedback.success(
        wasEditing ? 'Variante actualizada' : 'Variante guardada',
        wasEditing ? 'La línea alternativa fue actualizada.' : 'La línea alternativa quedó vinculada al capítulo.',
      )
    } catch {
      feedback.error('No se pudo guardar la variante', 'Revisa FEN, PGN, orden, jerarquía y permisos del estudio.')
    }
  }

  const remove = async (variation: Variation) => {
    if (!study || !chapter) return
    try {
      await apiClient.delete(`/studies/${study.id}/chapters/${chapter.id}/variations/${variation.id}`)
      if (editingId === variation.id) reset()
      await load()
      feedback.success('Variante eliminada', 'La línea hoja fue eliminada del capítulo.')
    } catch {
      feedback.error('No se pudo eliminar la variante', 'Primero elimina o reubica sus subvariantes.')
    }
  }

  const exportPgn = () => {
    if (!chapter) return
    const lines = [chapter.pgn, ...variants.map(variation => `\n\n[Variation \"${variation.name}\"]\n${variation.pgn}`)].filter(Boolean).join('\n')
    const blob = new Blob([lines], { type: 'application/x-chess-pgn;charset=utf-8' })
    const url = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = `${study?.title ?? 'estudio'}-${chapter.name}.pgn`.replace(/[^a-z0-9áéíóúñ._-]+/gi, '-')
    anchor.click()
    URL.revokeObjectURL(url)
    feedback.success('PGN exportado', 'Se descargó el capítulo y sus variantes disponibles.')
  }

  const renderTree = (parentId: string | null, ancestry = new Set<string>()): ReactElement | null => {
    const siblings = variantTree.get(parentId) ?? []
    if (siblings.length === 0) return null

    return <ol className={parentId ? 'variation-tree variation-tree-nested' : 'variation-tree'}>
      {siblings.map(variation => {
        const cyclic = ancestry.has(variation.id)
        const nextAncestry = new Set(ancestry)
        nextAncestry.add(variation.id)
        return <li key={variation.id}>
          <div className="variation-tree-item">
            <strong>{variation.name}</strong>
            <span>Orden {variation.sortOrder} · {variation.orientation === 'black' ? 'Negras' : 'Blancas'} · {variation.pgn || 'Sin jugadas'}</span>
            <div className="record-actions">
              <button className="button button-ghost button-small" type="button" onClick={() => edit(variation)}>Editar</button>
              <button className="button button-danger button-small" type="button" onClick={() => setPendingDelete(variation)}>Eliminar</button>
            </div>
          </div>
          {!cyclic && renderTree(variation.id, nextAncestry)}
        </li>
      })}
    </ol>
  }

  return <div className="workspace-page study-variations-page">
    <div className="page-container study-variations-shell">
      <header className="study-variations-heading">
        <Link className="button button-ghost button-small" to="/estudios">← Volver a Estudios</Link>
        <div><span className="eyebrow">Estudios</span><h1>Variantes del capítulo</h1><p>Construye, revisa y ordena las líneas alternativas de tus estudios.</p></div>
      </header>

      <section className="study-selection record-detail" aria-label="Selector de estudio y capítulo">
        <div className="catalog-form">
          <label>Estudio
            <select value={studyId} onChange={event => { setStudyId(event.target.value); setChapterId(''); reset() }}>
              <option value="">Selecciona un estudio</option>
              {studies.filter(item => item.status === 'Active').map(item => <option key={item.id} value={item.id}>{item.title}</option>)}
            </select>
          </label>
          <label>Capítulo
            <select value={chapterId} onChange={event => {
              const nextChapter = study?.chapters.find(item => item.id === event.target.value)
              setChapterId(event.target.value)
              setEditingId(null)
              setForm(nextChapter ? { ...blank, fen: nextChapter.fen, orientation: nextChapter.orientation, sortOrder: nextChapter.variations.length } : blank)
              setEditorOpen(Boolean(nextChapter))
            }} disabled={!study}>
              <option value="">Selecciona un capítulo</option>
              {study?.chapters.map(item => <option key={item.id} value={item.id}>{item.sortOrder}. {item.name}</option>)}
            </select>
          </label>
        </div>
      </section>

      {!chapter && <section className="study-empty-state record-detail"><h2>Selecciona un capítulo</h2><p>El árbol de capítulos, el tablero y las herramientas aparecerán aquí.</p></section>}

      {chapter && <section className="study-detail-layout">
        <aside className="study-chapter-panel record-detail">
          <div className="study-panel-title"><div><span className="eyebrow">Capítulos</span><h2>{study?.title}</h2></div><button className="button button-green button-small" type="button" onClick={create} title="Agregar variante">＋</button></div>
          <div className="study-current-chapter"><strong>{chapter.sortOrder}. {chapter.name}</strong><span>{variants.length} variante{variants.length === 1 ? '' : 's'}</span></div>
          <h3>Árbol de líneas</h3>
          {variants.length === 0 ? <p className="study-tree-empty">Aún no hay variantes. Agrega la primera línea alternativa.</p> : <div aria-label="Árbol de variantes">{renderTree(null)}</div>}
        </aside>

        <main className="study-board-panel record-detail">
          <div className="study-board-title"><div><span className="eyebrow">Tablero del capítulo</span><h2>{editingId ? form.name : chapter.name}</h2></div><span className="study-result">{form.orientation === 'black' ? '● Negras' : '○ Blancas'}</span></div>
          {editorOpen ? <VariationLineEditor key={`${form.fen}-${flipped}`} initialFen={form.fen} flipped={flipped} onApply={pgn => setForm(value => ({ ...value, pgn }))} /> : <VariationLineEditor key={`${chapter.id}-${flipped}`} initialFen={chapter.fen} flipped={flipped} onApply={() => undefined} />}
          <div className="study-board-tools">
            <button className="button button-ghost button-small" type="button" onClick={() => setFlipped(value => !value)}>↻ Girar tablero</button>
            <button className="button button-ghost button-small" type="button" onClick={exportPgn}>⇩ Exportar PGN</button>
          </div>
        </main>

        <aside className="study-moves-panel record-detail">
          <div className="study-panel-title"><div><span className="eyebrow">Jugadas</span><h2>{editorOpen ? 'Edición de línea' : 'Capítulo principal'}</h2></div><button className="button button-green button-small" type="button" onClick={create}>Nueva</button></div>
          <div className="study-pgn"><span>PGN</span><p>{editorOpen ? form.pgn || 'Sin jugadas' : chapter.pgn || 'Sin jugadas'}</p></div>
          <div className="study-move-actions"><button className="button button-ghost button-small" type="button" disabled>⏮</button><button className="button button-ghost button-small" type="button" disabled>◀</button><button className="button button-ghost button-small" type="button" disabled>▶</button><button className="button button-ghost button-small" type="button" disabled>⏭</button></div>
          <section className="study-engine-summary"><span className="eyebrow">Análisis</span><p>Usa el tablero para preparar una línea antes de guardarla. El estudio conserva el FEN inicial y el PGN por variante.</p></section>
        </aside>
      </section>}

      {chapter && editorOpen && <section className="study-editor record-detail" aria-label={editingId ? 'Editar variante' : 'Nueva variante'}>
        <div className="study-panel-title"><div><span className="eyebrow">{editingId ? 'Editar línea' : 'Nueva línea'}</span><h2>{editingId ? 'Editar variante' : 'Nueva variante'}</h2></div><button className="button button-ghost button-small" type="button" onClick={reset}>Cerrar</button></div>
        <div className="catalog-form">
          <label>Línea padre
            <select value={form.parentVariationId} onChange={event => setForm(value => ({ ...value, parentVariationId: event.target.value }))}>
              <option value="">Capítulo (variante raíz)</option>
              {variants.filter(variation => !forbiddenParents.has(variation.id)).map(variation => <option key={variation.id} value={variation.id}>{variation.name}</option>)}
            </select>
          </label>
          <label>Nombre<input value={form.name} onChange={event => setForm(value => ({ ...value, name: event.target.value }))} /></label>
          <label>FEN<textarea value={form.fen} onChange={event => setForm(value => ({ ...value, fen: event.target.value }))} /></label>
          <label>PGN<textarea value={form.pgn} onChange={event => setForm(value => ({ ...value, pgn: event.target.value }))} /></label>
          <label>Orientación
            <select value={form.orientation} onChange={event => setForm(value => ({ ...value, orientation: event.target.value }))}><option value="white">Blancas</option><option value="black">Negras</option></select>
          </label>
          <label>Orden<input type="number" min="0" value={form.sortOrder} onChange={event => setForm(value => ({ ...value, sortOrder: Number(event.target.value) }))} /></label>
        </div>
        <div className="study-editor-actions"><button className="button button-green" type="button" disabled={!form.name.trim() || !form.fen.trim()} onClick={() => void save()}>{editingId ? 'Actualizar variante' : 'Guardar variante'}</button><button className="button button-ghost" type="button" onClick={reset}>Cancelar</button></div>
      </section>}

      {pendingDelete && <div className="study-confirm-backdrop" role="presentation"><section className="study-confirm-dialog" role="dialog" aria-modal="true" aria-labelledby="delete-variation-title"><span className="eyebrow">Confirmar eliminación</span><h2 id="delete-variation-title">¿Eliminar “{pendingDelete.name}”?</h2><p>La eliminación sólo se permite cuando la variante no tiene subvariantes.</p><div className="study-editor-actions"><button className="button button-danger" type="button" onClick={() => { void remove(pendingDelete); setPendingDelete(null) }}>Eliminar variante</button><button className="button button-ghost" type="button" onClick={() => setPendingDelete(null)}>Cancelar</button></div></section></div>}
    </div>
  </div>
}
