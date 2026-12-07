export type TournamentExportRow = {
  code: string
  name: string
  status: string
  details?: Record<string, string>
}

export const tournamentExportHeaders = ['Código', 'Academia', 'Nombre', 'Fecha inicio', 'Fecha fin', 'Tipo', 'Modalidad', 'Ritmo', 'Estado'] as const

const csvCell = (value: unknown) => `"${String(value ?? '').replaceAll('"', '""')}"`

export function buildTournamentCsv(rows: readonly TournamentExportRow[]) {
  const lines = rows.map(item => [
    item.code,
    item.details?.Academia ?? 'Sin academia',
    item.name,
    item.details?.Inicio ?? '',
    item.details?.Fin ?? '',
    item.details?.Tipo ?? '',
    item.details?.Modalidad ?? '',
    `${Math.floor(Number(item.details?.['Ritmo inicial'] ?? 0) / 60)}+${item.details?.Incremento ?? 0}`,
    item.status,
  ].map(csvCell).join(','))
  return `\uFEFF${tournamentExportHeaders.map(csvCell).join(',')}\r\n${lines.join('\r\n')}`
}

export function downloadTournamentCsv(rows: readonly TournamentExportRow[]) {
  const url = URL.createObjectURL(new Blob([buildTournamentCsv(rows)], { type: 'text/csv;charset=utf-8' }))
  const anchor = document.createElement('a')
  anchor.href = url
  anchor.download = `torneos-${new Date().toISOString().slice(0, 10)}.csv`
  anchor.click()
  URL.revokeObjectURL(url)
}
