import { useMemo, useState } from 'react'

export const BACKOFFICE_PAGE_SIZE = 25

export function useBackofficePagination<T>(items: readonly T[], pageSize = BACKOFFICE_PAGE_SIZE) {
  const [page, setPage] = useState(1)
  const pageCount = Math.max(1, Math.ceil(items.length / pageSize))
  const currentPage = Math.min(Math.max(1, page), pageCount)
  const pageItems = useMemo(() => items.slice((currentPage - 1) * pageSize, currentPage * pageSize), [items, currentPage, pageSize])
  const changePage = (nextPage: number) => setPage(Math.min(Math.max(1, nextPage), pageCount))
  return { page: currentPage, pageCount, pageItems, setPage: changePage, total: items.length, pageSize }
}

export function BackofficePagination({ page, pageCount, total, pageSize = BACKOFFICE_PAGE_SIZE, setPage, label = 'Registros' }: { page: number; pageCount: number; total: number; pageSize?: number; setPage: (page: number) => void; label?: string }) {
  if (total <= pageSize) return null
  const from = (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, total)
  return <nav className="backoffice-pagination" aria-label={`Paginación de ${label}`}><span>{from}–{to} de {total}</span><div><button className="button button-small button-ghost" type="button" disabled={page === 1} onClick={() => setPage(1)}>Primera</button><button className="button button-small button-ghost" type="button" disabled={page === 1} onClick={() => setPage(page - 1)}>Anterior</button><strong>Página {page} de {pageCount}</strong><button className="button button-small button-ghost" type="button" disabled={page === pageCount} onClick={() => setPage(page + 1)}>Siguiente</button><button className="button button-small button-ghost" type="button" disabled={page === pageCount} onClick={() => setPage(pageCount)}>Última</button></div></nav>
}
