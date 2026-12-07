export type ClassroomFenValidation = { ok: true; fen: string } | { ok: false; message: string }

export function validateClassroomFen(value: string): ClassroomFenValidation {
  const normalized = String(value ?? '').trim().replace(/\s+/g, ' ')
  if (!normalized) return { ok: false, message: 'Debe ingresar un FEN.' }

  const parts = normalized.split(' ')
  const rows = (parts[0] ?? '').split('/')
  if (rows.length !== 8) return { ok: false, message: 'El FEN debe tener 8 filas.' }
  let whiteKings = 0
  let blackKings = 0
  for (const row of rows) {
    let squares = 0
    for (let index = 0; index < row.length; index += 1) {
      const symbol = row[index]
      if (/[1-9]/.test(symbol)) {
        let digits = symbol
        while (index + 1 < row.length && /[0-9]/.test(row[index + 1])) digits += row[index += 1]
        squares += Number.parseInt(digits, 10)
        continue
      }
      if (!/[prnbqkPRNBQK]/.test(symbol)) return { ok: false, message: 'El FEN contiene una pieza inválida.' }
      if (symbol === 'K') whiteKings += 1
      if (symbol === 'k') blackKings += 1
      squares += 1
    }
    if (squares !== 8) return { ok: false, message: 'Cada fila del FEN debe sumar 8 casillas.' }
  }
  if (whiteKings !== 1 || blackKings !== 1) return { ok: false, message: 'El FEN debe tener exactamente un rey blanco y un rey negro.' }
  if (parts.length > 1 && !/^(w|b)$/.test(parts[1])) return { ok: false, message: 'El turno activo del FEN debe ser w o b.' }
  if (parts.length > 2 && !/^(-|[KQkq]+)$/.test(parts[2])) return { ok: false, message: 'Los derechos de enroque del FEN no son válidos.' }
  if (parts.length > 3 && !/^(-|[a-h][36])$/.test(parts[3])) return { ok: false, message: 'La casilla al paso del FEN no es válida.' }
  if (parts.length > 4 && !/^\d+$/.test(parts[4])) return { ok: false, message: 'El contador de medio movimiento del FEN debe ser numérico.' }
  if (parts.length > 5 && !/^\d+$/.test(parts[5])) return { ok: false, message: 'El número de movimiento del FEN debe ser numérico.' }
  while (parts.length < 6) parts.push(parts.length === 1 ? 'w' : parts.length === 4 ? '0' : parts.length === 5 ? '1' : '-')
  return { ok: true, fen: parts.slice(0, 6).join(' ') }
}
