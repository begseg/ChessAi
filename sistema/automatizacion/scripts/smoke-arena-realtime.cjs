const { HubConnectionBuilder, HttpTransportType, LogLevel } = require('../apps/chess-web/node_modules/@microsoft/signalr');
const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const baseUrl = origin.origin;
const password = 'Aa123!!';
const delay = (milliseconds) => new Promise(resolve => setTimeout(resolve, milliseconds));

async function request(method, path, body, token) {
  const response = await fetch(baseUrl + path, {
    method,
    headers: { ...(body === undefined ? {} : { 'content-type': 'application/json' }), ...(token ? { authorization: `Bearer ${token}` } : {}) },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  const text = await response.text();
  if (!response.ok) throw new Error(`${method} ${path} returned ${response.status}: ${text.slice(0, 500)}`);
  return text ? JSON.parse(text) : undefined;
}

function notificationConnection(token) {
  return new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/notifications`, { accessTokenFactory: () => token, transport: HttpTransportType.LongPolling })
    .configureLogging(LogLevel.None)
    .build();
}

function receiveArenaMatch(connection) {
  return new Promise((resolve, reject) => {
    const handler = (envelope) => {
      if (envelope.eventName !== 'notification.created' || envelope.version !== 1 || envelope.payload?.type !== 'tournament.arena_matched') return;
      clearTimeout(timer);
      connection.off('notification.created', handler);
      resolve(envelope);
    };
    const timer = setTimeout(() => {
      connection.off('notification.created', handler);
      reject(new Error('Timed out waiting for the private Arena match notification.'));
    }, 15000);
    connection.on('notification.created', handler);
  });
}

function assertArenaMatch(envelope, gameId) {
  if (envelope.payload?.targetPath !== `/jugar/partidas/${gameId}` || envelope.eventId !== `notification:${String(envelope.payload.id).replaceAll('-', '')}`) {
    throw new Error('The Arena notification did not identify the persisted game with a stable event identifier.');
  }
}

async function main() {
  if (!process.env.CHESS_SMOKE_ADMIN_EMAIL || !process.env.CHESS_SMOKE_ADMIN_PASSWORD) {
    throw new Error('Arena realtime smoke requires disposable local bootstrap administrator credentials.');
  }

  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const register = (name) => request('POST', '/api/v1/auth/register', {
    email: `arena-smoke-${name}-${suffix}@local.test`, displayName: `Arena smoke ${name} ${suffix}`, password,
  });
  const [first, second, third, fourth, outsider] = await Promise.all(['first', 'second', 'third', 'fourth', 'outsider'].map(register));
  const administrator = await request('POST', '/api/v1/auth/login', { email: process.env.CHESS_SMOKE_ADMIN_EMAIL, password: process.env.CHESS_SMOKE_ADMIN_PASSWORD });
  const startsAt = new Date(Date.now() + 60_000);
  const arena = await request('POST', '/api/v1/admin/modules', {
    module: 'Tournament', parentId: null, code: `SMOKE-ARENA-${suffix}`, name: 'Arena realtime smoke', description: null, sortOrder: 0,
    fen: null, pgn: null, initialMove: null, finalMove: null, solutionMoves: null, mode: null, hint: null, difficulty: null, rating: null,
    engineConfiguration: null, minThinkTimeSeconds: null, maxThinkTimeSeconds: null, maximumMoves: null,
    startsAtUtc: startsAt.toISOString(), endsAtUtc: new Date(startsAt.getTime() + 3_600_000).toISOString(), tournamentType: 'Arena', gameMode: 'Standard', variant: 'Standard',
    initialSeconds: 300, incrementSeconds: 0, rounds: 5, minimumRating: 0, maximumRating: 3500, minimumPlayers: 2, maximumPlayers: 10, visibility: 'Public', maximumAttempts: null,
  }, administrator.accessToken);
  const players = [first, second, third, fourth];
  const firstConnection = notificationConnection(first.accessToken);
  const outsiderConnection = notificationConnection(outsider.accessToken);
  let outsiderReceived = false;

  try {
    // Registration concurrency is exercised by its dedicated SQL test. This smoke keeps setup deterministic
    // so that any failure belongs to the Arena lobby, outbox, or SignalR recovery path being verified here.
    for (const player of players) {
      await request('POST', `/api/v1/tournaments/${arena.id}/registrations/me`, {}, player.accessToken);
    }
    await request('POST', `/api/v1/admin/tournaments/${arena.id}/arena/start`, {}, administrator.accessToken);

    outsiderConnection.on('notification.created', () => { outsiderReceived = true; });
    await Promise.all([firstConnection.start(), outsiderConnection.start()]);

    const firstDelivery = receiveArenaMatch(firstConnection);
    await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, first.accessToken);
    const firstGame = await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, second.accessToken);
    if (firstGame.status !== 'Matched' || !firstGame.gameId) throw new Error('The first Arena pairing was not created.');
    assertArenaMatch(await firstDelivery, firstGame.gameId);
    await delay(600);
    if (outsiderReceived) throw new Error('An unrelated user received a private Arena notification.');

    const delivered = await request('GET', '/api/v1/notifications', undefined, first.accessToken);
    if (!delivered.some(notification => notification.type === 'tournament.arena_matched' && notification.targetPath === `/jugar/partidas/${firstGame.gameId}`)) {
      throw new Error('The first Arena notification was not recoverable from durable storage.');
    }
    await request('POST', `/api/v1/games/${firstGame.gameId}/resign`, undefined, first.accessToken);

    await firstConnection.stop();
    await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, first.accessToken);
    const missedGame = await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, third.accessToken);
    if (missedGame.status !== 'Matched' || !missedGame.gameId) throw new Error('The disconnected Arena pairing was not created.');
    await delay(600);
    const recovered = await request('GET', '/api/v1/notifications', undefined, first.accessToken);
    if (!recovered.some(notification => notification.type === 'tournament.arena_matched' && notification.targetPath === `/jugar/partidas/${missedGame.gameId}`)) {
      throw new Error('The disconnected Arena recipient could not recover the missed durable notification.');
    }

    const reconnectDelivery = receiveArenaMatch(firstConnection);
    await firstConnection.start();
    await request('POST', `/api/v1/games/${missedGame.gameId}/resign`, undefined, first.accessToken);
    await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, first.accessToken);
    const reconnectGame = await request('POST', `/api/v1/tournaments/arena/${arena.id}/lobby/heartbeat`, {}, fourth.accessToken);
    if (reconnectGame.status !== 'Matched' || !reconnectGame.gameId) throw new Error('The post-reconnect Arena pairing was not created.');
    assertArenaMatch(await reconnectDelivery, reconnectGame.gameId);

    console.log(JSON.stringify({ privateDelivery: true, outsiderReceived, durableRecovery: true, postReconnectDelivery: true, eventName: 'notification.created', version: 1 }));
  } finally {
    await Promise.allSettled([firstConnection.stop(), outsiderConnection.stop()]);
  }
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
