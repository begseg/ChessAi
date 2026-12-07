import { createContext, useContext, useEffect, useState, type PropsWithChildren } from 'react'
import { apiClient } from '../../infrastructure/http/apiClient'
import { fallbackBoardAppearanceCatalog, type BoardAppearanceCatalog } from './boardAppearance'

const BoardAppearanceContext = createContext<BoardAppearanceCatalog>(fallbackBoardAppearanceCatalog)

function isCatalog(value: unknown): value is BoardAppearanceCatalog {
  if (!value || typeof value !== 'object') return false
  const item = value as Partial<BoardAppearanceCatalog>
  return Array.isArray(item.boardThemes) && Array.isArray(item.pieceCollections) && Array.isArray(item.pieceVariants) && Array.isArray(item.pieceAssets) && Array.isArray(item.boardBorders)
}

/** Loads the public, active catalogue once for all board consumers. */
export function BoardAppearanceProvider({ children }: PropsWithChildren) {
  const [catalog, setCatalog] = useState<BoardAppearanceCatalog>(fallbackBoardAppearanceCatalog)

  useEffect(() => {
    let active = true
    void apiClient.get<unknown>('/appearance')
      .then(({ data }) => { if (active && isCatalog(data)) setCatalog(data) })
      .catch(() => undefined)
    return () => { active = false }
  }, [])

  return <BoardAppearanceContext.Provider value={catalog}>{children}</BoardAppearanceContext.Provider>
}

export function useBoardAppearanceCatalog() {
  return useContext(BoardAppearanceContext)
}
