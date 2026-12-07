import { describe, expect, it } from 'vitest'
import { validateClassroomFen } from './classroomFen'

describe('validateClassroomFen', () => {
  it('normalizes whitespace and fills the same optional defaults as legacy', () => {
    expect(validateClassroomFen(' 4k3/8/8/8/8/8/8/4K3   b ')).toEqual({
      ok: true,
      fen: '4k3/8/8/8/8/8/8/4K3 b - - 0 1',
    })
  })

  it.each([
    ['', 'Debe ingresar un FEN.'],
    ['8/8/8/8/8/8/8', 'El FEN debe tener 8 filas.'],
    ['4k3/8/8/8/8/8/8/8', 'El FEN debe tener exactamente un rey blanco y un rey negro.'],
    ['4k3/8/8/8/8/8/8/4K3 x', 'El turno activo del FEN debe ser w o b.'],
  ])('rejects %s without producing a position', (fen, message) => {
    expect(validateClassroomFen(fen)).toEqual({ ok: false, message })
  })
})
