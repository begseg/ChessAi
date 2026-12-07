import { useCallback, useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { apiClient } from '../infrastructure/http/apiClient'
import { useFeedback } from '../components/FeedbackDialog'
import { useDocumentTitle } from '../features/navigation/useDocumentTitle'
import './RankingsPage.css'

type LeaderboardEntry = { rank: number; userId: string; displayName: string; rating: number; gamesPlayed: number; updatedAtUtc: string }
type LeaderboardPage = { items: LeaderboardEntry[]; page: number; pageSize: number; totalCount: number; totalPages: number }
const rhythms = [{ code: '3', label: 'Bala' }, { code: '1', label: 'Blitz' }, { code: '2', label: 'Rápidas' }, { code: '4', label: 'Clásica' }] as const

export function RankingsPage() {
  useDocumentTitle('Ranking ChessFace')
  const { error: reportError } = useFeedback()
  const [searchParams, setSearchParams] = useSearchParams()
  const [ranking, setRanking] = useState<LeaderboardPage>({ items: [], page: 1, pageSize: 25, totalCount: 0, totalPages: 1 })
  const [loading, setLoading] = useState(true)
  const [failed, setFailed] = useState(false)
  const [selectedPlayerId, setSelectedPlayerId] = useState<string | null>(null)
  const requestedPage = Math.max(1, Number.parseInt(searchParams.get('pagina') ?? '1', 10) || 1)
  const requestedType = rhythms.some(item => item.code === searchParams.get('ritmo')) ? searchParams.get('ritmo')! : '1'
  const requestedSearch = searchParams.get('buscar') ?? ''
  const activeRhythm = rhythms.find(item => item.code === requestedType) ?? rhythms[1]
  const selectedPlayer = useMemo(() => ranking.items.find(entry => entry.userId === selectedPlayerId) ?? null, [ranking.items, selectedPlayerId])

  const load = useCallback((page: number, typeCode = requestedType, search = requestedSearch) => {
    setLoading(true)
    setFailed(false)
    const query = new URLSearchParams({ page: String(page), pageSize: '25' })
    if (typeCode !== '1') query.set('typeCode', typeCode)
    if (search.trim()) query.set('search', search.trim())
    return apiClient.get<LeaderboardPage>('/public/rankings/standard-page?' + query)
      .then(({ data }) => {
        setRanking(data)
        const resolvedPage = Math.max(1, data.page || 1)
        if (resolvedPage !== page) {
          setSearchParams((current) => {
            const next = new URLSearchParams(current)
            if (resolvedPage === 1) next.delete('pagina')
            else next.set('pagina', String(resolvedPage))
            return next
          }, { replace: true })
        }
      })
      .catch(() => { setFailed(true); reportError('No se pudo cargar el ranking', 'Actualiza la página en unos momentos.') })
      .finally(() => setLoading(false))
  }, [reportError, requestedSearch, requestedType, setSearchParams])
  useEffect(() => {
    void load(requestedPage)
  }, [load, requestedPage, requestedSearch, requestedType])
  const goToPage = (page: number) => {
    setSearchParams((current) => {
      const next = new URLSearchParams(current)
      if (page <= 1) next.delete('pagina')
      else next.set('pagina', String(page))
      return next
    })
  }
  const setRhythm = (typeCode: string) => setSearchParams(current => {
    const next = new URLSearchParams(current)
    next.delete('pagina')
    if (typeCode === '1') next.delete('ritmo'); else next.set('ritmo', typeCode)
    return next
  })
  const setSearch = (value: string) => setSearchParams(current => {
    const next = new URLSearchParams(current)
    next.delete('pagina')
    if (value.trim()) next.set('buscar', value); else next.delete('buscar')
    return next
  })

  return <main className="ranking-page"><section className="ranking-hero"><span className="ranking-eyebrow">Torneo y ranking</span><h1>Ranking global</h1><p>Compite, mejora tu ELO y alcanza la cima de ChessFace.</p><div className="ranking-hero-metrics"><span><b>{ranking.totalCount}</b> jugadores clasificados</span><span><b>{activeRhythm.label}</b> ritmo activo</span></div></section>
    <section className="ranking-panel" aria-label={'Ranking ' + activeRhythm.label} aria-live="polite" aria-busy={loading}>
      <header className="ranking-panel-head"><div><span>Clasificación</span><h2>Ranking {activeRhythm.label}</h2></div><label>Buscar jugador<input aria-label="Buscar jugador en ranking" value={requestedSearch} onChange={event => setSearch(event.target.value)} placeholder="Nombre visible" /></label></header>
      <div className="ranking-controls" role="tablist" aria-label="Ritmo de ranking">{rhythms.map(item => <button key={item.code} role="tab" type="button" aria-selected={item.code === requestedType} className={item.code === requestedType ? 'active' : ''} onClick={() => setRhythm(item.code)}>{item.label}</button>)}</div>
      {loading ? <p className="ranking-state">Cargando ranking…</p> : failed ? <p className="ranking-state">No se pudo cargar el ranking.</p> : ranking.items.length === 0 ? <p className="ranking-state">Aún no hay partidas puntuadas.</p> : <ol className="cf-ranking ranking-list">{ranking.items.map(entry => <li key={entry.userId} className={entry.userId === selectedPlayerId ? 'selected' : ''}><button type="button" aria-pressed={entry.userId === selectedPlayerId} onClick={() => setSelectedPlayerId(entry.userId)}><b>{entry.rank}</b><span><strong>{entry.displayName}</strong><small>{entry.gamesPlayed === 1 ? '1 partida' : `${entry.gamesPlayed} partidas`} · actualizado {new Date(entry.updatedAtUtc).toLocaleDateString('es-PE')}</small></span><em>{entry.rating}</em></button></li>)}</ol>}
      {selectedPlayer && <aside className="ranking-player-profile" role="region" aria-label={`Perfil de ${selectedPlayer.displayName}`}><span>Perfil de jugador</span><strong>{selectedPlayer.displayName}</strong><dl><div><dt>Posición</dt><dd>#{selectedPlayer.rank}</dd></div><div><dt>ELO {activeRhythm.label}</dt><dd>{selectedPlayer.rating}</dd></div><div><dt>Partidas</dt><dd>{selectedPlayer.gamesPlayed}</dd></div></dl><button className="button button-small button-ghost" type="button" onClick={() => setSelectedPlayerId(null)}>Cerrar perfil</button></aside>}
      {failed && <div className="table-recovery" role="status"><span>No se pudo actualizar el ranking.</span><button className="button button-small button-ghost" type="button" onClick={() => void load(requestedPage)}>Reintentar</button></div>}
      {!failed && ranking.totalPages > 1 && <nav className="backoffice-pagination" aria-label="Paginación del ranking"><span>{ranking.totalCount} jugadores</span><div><button className="button button-small button-ghost" type="button" disabled={ranking.page === 1} onClick={() => goToPage(ranking.page - 1)}>Anterior</button><strong>Página {ranking.page} de {ranking.totalPages}</strong><button className="button button-small button-ghost" type="button" disabled={ranking.page === ranking.totalPages} onClick={() => goToPage(ranking.page + 1)}>Siguiente</button></div></nav>}
    </section>
  </main>
}
