import { describe, expect, it } from 'vitest'
import { buildTournamentCsv, tournamentExportHeaders } from './tournamentAdminExport'

describe('tournamentAdminExport', () => {
  it('exports exactly the filtered legacy browse columns and escapes values', () => {
    const csv = buildTournamentCsv([{ code: 'CUP-01', name: 'Copa, "Lima"', status: 'Scheduled', details: { Academia: 'Central', Inicio: '2026-11-24T10:00:00Z', Fin: '2026-11-24T12:00:00Z', Tipo: 'Swiss', Modalidad: 'Standard', 'Ritmo inicial': '600', Incremento: '5' } }])
    expect(csv).toContain(tournamentExportHeaders.map(value => `"${value}"`).join(','))
    expect(csv).toContain('"Copa, ""Lima"""')
    expect(csv).toContain('"10+5"')
    expect(csv.split('\r\n')).toHaveLength(2)
  })
})
