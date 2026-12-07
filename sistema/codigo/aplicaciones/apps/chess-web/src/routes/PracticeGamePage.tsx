import { useEffect, useState } from 'react'
import { useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { PracticeChessBoard, type PracticeAnalysisSnapshot } from '../features/chess/PracticeChessBoard'
import { apiClient } from '../infrastructure/http/apiClient'
import { createChess960InitialFen } from '../features/chess/chessNotation'
import { buildAnalysisUrl } from '../features/chess/analysisNavigation'
import { createReplaySnapshots } from '../features/chess/studyReplay'

type Bot = { id: string; name: string; description?: string; categoryId: string; categoryName: string; categoryImageUrl?: string; difficulty: number; rating: number; imageUrl?: string; minThinkTimeSeconds?: number; maxThinkTimeSeconds?: number; engineConfiguration?: string }

export function PracticeGamePage() {
  const navigate = useNavigate()
  const location = useLocation()
  const [searchParams] = useSearchParams()
  const botId = searchParams.get('bot')
  const variant = (searchParams.get('variante') ?? 'standard').toLowerCase()
  const unsupportedVariant = variant === 'crazyhouse'
  const requestedFen = searchParams.get('fen') ?? undefined
  const chess960Index = Number(searchParams.get('960'))
  const analysisMode = searchParams.get('modo') === 'analizar'
  const startFresh = searchParams.get('nueva') === '1'
  const analysisSnapshot = analysisMode && typeof location.state === 'object' && location.state !== null && 'practiceAnalysis' in location.state
    ? (location.state as { practiceAnalysis?: PracticeAnalysisSnapshot }).practiceAnalysis
    : undefined
  const initialFen = analysisSnapshot?.initialFen ?? requestedFen ?? (variant === 'chess960' ? createChess960InitialFen(Number.isInteger(chess960Index) && chess960Index >= 0 && chess960Index < 960 ? chess960Index : 518) : undefined)
  const [bot, setBot] = useState<Bot | null>(null)
  const [botLoadState, setBotLoadState] = useState<'idle' | 'loading' | 'error'>(botId ? 'loading' : 'idle')

  useEffect(() => {
    if (!botId) { setBot(null); setBotLoadState('idle'); return }
    let current = true
    setBotLoadState('loading')
    apiClient.get<Bot>(`/bots/${encodeURIComponent(botId)}`).then(({ data }) => {
      if (current) { setBot(data); setBotLoadState('idle') }
    }).catch(() => {
      if (current) { setBot(null); setBotLoadState('error') }
    })
    return () => { current = false }
  }, [botId])

  useEffect(() => {
    if (!startFresh) return
    const next = new URLSearchParams(searchParams)
    next.delete('nueva')
    navigate({ pathname: location.pathname, search: next.size ? `?${next.toString()}` : '' }, { replace: true, state: location.state })
  }, [location.pathname, location.state, navigate, searchParams, startFresh])

  useEffect(() => {
    if (!analysisMode || !analysisSnapshot) return
    const ply = Math.max(0, createReplaySnapshots(analysisSnapshot.initialFen, analysisSnapshot.pgn).length - 1)
    navigate(buildAnalysisUrl({
      fen: analysisSnapshot.initialFen,
      pgn: analysisSnapshot.pgn,
      source: 'practice',
      returnTo: '/jugar/practica' + (botId ? `?bot=${encodeURIComponent(botId)}` : ''),
      ply,
      title: `${analysisSnapshot.whitePlayer.name} vs. ${analysisSnapshot.blackPlayer.name}`,
    }), { replace: true })
  }, [analysisMode, analysisSnapshot, botId, navigate])

  return (
    <div className="workspace-page practice-page battle-practice-page">
      <div className="page-container practice-arena">
        {unsupportedVariant ? <section className="practice-load-error" aria-live="polite"><h1>Variante no disponible</h1><p>Crazyhouse requiere reservas, drops y FEN con pockets.</p><button type="button" className="button button-green" onClick={() => navigate('/jugar/batalla')}>Elegir otra variante</button></section> : analysisMode && analysisSnapshot ? <p aria-live="polite">Abriendo el análisis completo…</p> : botLoadState === 'loading' ? <p>Cargando bot seleccionado…</p> : botLoadState === 'error' && !analysisMode ? <section className="practice-load-error" aria-live="polite"><h1>El bot ya no está disponible</h1><p>No se pudo iniciar esta práctica. Elige otro bot activo desde la sala de juego.</p><button type="button" className="button button-green" onClick={() => navigate('/jugar/batalla')}>Elegir otro bot</button></section> : analysisMode && !analysisSnapshot ? <p>No hay una partida local disponible para analizar. Regresa a la sala para iniciar otra.</p> : <PracticeChessBoard key={location.key} initialFen={initialFen} initialPgn={analysisSnapshot?.pgn} variant={variant} analysisPlayers={analysisSnapshot ? { white: analysisSnapshot.whitePlayer, black: analysisSnapshot.blackPlayer } : undefined} opponent={bot ? { name: bot.name, difficulty: bot.difficulty, rating: bot.rating, imageUrl: bot.imageUrl, minThinkTimeSeconds: bot.minThinkTimeSeconds, maxThinkTimeSeconds: bot.maxThinkTimeSeconds, engineConfiguration: bot.engineConfiguration } : undefined} opponentId={bot?.id} timeControl={searchParams.get('ritmo') ?? undefined} analysisMode={analysisMode} startFresh={startFresh} onAnalyze={(snapshot) => {
          const ply = Math.max(0, createReplaySnapshots(snapshot.initialFen, snapshot.pgn).length - 1)
          navigate(buildAnalysisUrl({
            fen: snapshot.initialFen,
            pgn: snapshot.pgn,
            source: 'practice',
            returnTo: `${location.pathname}${location.search}`,
            ply,
            title: `${snapshot.whitePlayer.name} vs. ${snapshot.blackPlayer.name}`,
          }))
        }} onPlay={() => navigate('/jugar/batalla')} onReturn={() => navigate('/jugar')} />}
      </div>
    </div>
  )
}
