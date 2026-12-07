import { useEffect, useRef, useState, type ChangeEvent, type KeyboardEvent } from 'react'

type ImportTab = 'fen' | 'pgn'

type Props = {
  open: boolean
  onClose: () => void
  onImportFen: (fen: string) => Promise<boolean>
  onImportPgn: (pgn: string) => Promise<boolean>
}

export function AnalysisPositionImportDialog({ open, onClose, onImportFen, onImportPgn }: Props) {
  const [tab, setTab] = useState<ImportTab>('fen')
  const [fen, setFen] = useState('')
  const [pgn, setPgn] = useState('')
  const [filename, setFilename] = useState('Ningún archivo seleccionado')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const dialog = useRef<HTMLElement>(null)
  const fenTab = useRef<HTMLButtonElement>(null)
  const previousFocus = useRef<HTMLElement | null>(null)

  useEffect(() => {
    if (!open) return
    previousFocus.current = document.activeElement instanceof HTMLElement ? document.activeElement : null
    setTab('fen'); setFen(''); setPgn(''); setFilename('Ningún archivo seleccionado'); setError(''); setBusy(false)
    const timer = window.setTimeout(() => fenTab.current?.focus(), 0)
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => {
      window.clearTimeout(timer)
      document.body.style.overflow = overflow
      previousFocus.current?.focus()
      previousFocus.current = null
    }
  }, [open])

  if (!open) return null

  const changeTab = (next: ImportTab) => { setTab(next); setError('') }
  const readFile = async (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0]
    setFilename(file?.name ?? 'Ningún archivo seleccionado')
    setError('')
    if (!file) { setPgn(''); return }
    try { setPgn(await file.text()) }
    catch { setError('No se pudo leer el archivo PGN.') }
  }
  const apply = async () => {
    setBusy(true); setError('')
    try {
      const completed = tab === 'fen' ? await onImportFen(fen) : await onImportPgn(pgn)
      if (completed) onClose()
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'No se pudo importar la posición.')
    } finally { setBusy(false) }
  }
  const onDialogKeyDown = (event: KeyboardEvent<HTMLElement>) => {
    if (event.key === 'Escape' && !busy) { event.preventDefault(); onClose(); return }
    if (event.key !== 'Tab') return
    const focusable = [...(dialog.current?.querySelectorAll<HTMLElement>('button:not(:disabled), input:not(:disabled), textarea:not(:disabled)') ?? [])]
    if (!focusable.length) return
    const first = focusable[0]
    const last = focusable[focusable.length - 1]
    if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus() }
    else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus() }
  }

  return <div className="analysis-import-backdrop" role="presentation" onMouseDown={event => { if (event.target === event.currentTarget && !busy) onClose() }}>
    <section ref={dialog} className="analysis-import-dialog" role="dialog" aria-modal="true" aria-labelledby="analysis-import-title" aria-describedby="analysis-import-description" onKeyDown={onDialogKeyDown}>
      <header><div><h2 id="analysis-import-title">Importar posición</h2><p id="analysis-import-description">Carga una posición FEN o una partida PGN para analizarla.</p></div><button className="analysis-import-close" type="button" aria-label="Cerrar importación" disabled={busy} onClick={onClose}>×</button></header>
      <div className="analysis-import-tabs" role="tablist" aria-label="Formato de importación"><button ref={fenTab} id="analysis-import-tab-fen" type="button" role="tab" aria-selected={tab === 'fen'} aria-controls="analysis-import-panel-fen" className={tab === 'fen' ? 'is-active' : ''} onClick={() => changeTab('fen')}>FEN</button><button id="analysis-import-tab-pgn" type="button" role="tab" aria-selected={tab === 'pgn'} aria-controls="analysis-import-panel-pgn" className={tab === 'pgn' ? 'is-active' : ''} onClick={() => changeTab('pgn')}>PGN</button></div>
      <div className="analysis-import-content">
        {tab === 'fen' ? <div id="analysis-import-panel-fen" role="tabpanel" aria-labelledby="analysis-import-tab-fen"><label>Posición FEN<textarea autoFocus={false} rows={5} value={fen} onChange={event => setFen(event.target.value)} spellCheck={false} placeholder="rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1" /></label><p>Se conservan turno, enroques, captura al paso y contadores incluidos en el FEN.</p></div> : <div id="analysis-import-panel-pgn" role="tabpanel" aria-labelledby="analysis-import-tab-pgn"><label className="analysis-import-file"><span>Archivo PGN</span><input aria-label="Archivo PGN" type="file" accept=".pgn,text/plain,application/x-chess-pgn" onChange={event => void readFile(event)} /><span className="analysis-import-file-control"><strong>Seleccionar archivo</strong><span>{filename}</span></span></label><label>O pegar PGN<textarea rows={10} value={pgn} onChange={event => setPgn(event.target.value)} spellCheck={false} placeholder={'[Event "Análisis"]\n\n1. e4 e5 2. Nf3 Nc6'} /></label><p>Admite cabeceras SetUp, FEN y Variant; conserva comentarios y variantes del archivo.</p></div>}
        {error && <p className="analysis-import-error" role="alert">{error}</p>}
      </div>
      <footer><button className="button button-ghost" type="button" disabled={busy} onClick={onClose}>Cancelar</button><button className="button button-green" type="button" disabled={busy} onClick={() => void apply()}>{busy ? 'Importando…' : tab === 'pgn' ? 'Importar PGN' : 'Importar FEN'}</button></footer>
    </section>
  </div>
}
