const { HubConnectionBuilder, HttpTransportType, LogLevel } = require('../apps/chess-web/node_modules/@microsoft/signalr');
const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const baseUrl = origin.origin;
const password = 'Aa123!!';

async function post(path, body, token) {
  const response = await fetch(baseUrl + path, {
    method: 'POST',
    headers: { 'content-type': 'application/json', ...(token ? { authorization: `Bearer ${token}` } : {}) },
    body: JSON.stringify(body),
  });
  if (!response.ok) throw new Error(`${path} returned ${response.status}.`);
  return response.json();
}

function spectatorConnection() {
  return new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/tournament-spectators`, { transport: HttpTransportType.LongPolling })
    .configureLogging(LogLevel.None)
    .build();
}

function receiveOne(connection) {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Timed out waiting for game.updated.')), 10000);
    connection.on('game.updated', (event) => { clearTimeout(timer); resolve(event); });
  });
}

function connection(token) {
  return new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/games`, { accessTokenFactory: () => token, transport: HttpTransportType.LongPolling })
    .configureLogging(LogLevel.None)
    .build();
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const white = await post('/api/v1/auth/register', { email: `signalr-white-${suffix}@local.test`, displayName: `SignalR White ${suffix}`, password });
  const black = await post('/api/v1/auth/register', { email: `signalr-black-${suffix}@local.test`, displayName: `SignalR Black ${suffix}`, password });
  const outsider = await post('/api/v1/auth/register', { email: `signalr-outsider-${suffix}@local.test`, displayName: `SignalR Outsider ${suffix}`, password });
  const game = await post('/api/v1/games', { opponentId: black.user.userId, timeControl: '10+0' }, white.accessToken);
  const whiteConnection = connection(white.accessToken);
  const blackConnection = connection(black.accessToken);
  const outsiderConnection = connection(outsider.accessToken);
  try {
    const whiteEvent = receiveOne(whiteConnection);
    const blackEvent = receiveOne(blackConnection);
    await Promise.all([whiteConnection.start(), blackConnection.start(), outsiderConnection.start()]);
    await Promise.all([whiteConnection.invoke('JoinGame', game.id), blackConnection.invoke('JoinGame', game.id)]);
    let outsiderRejected = false;
    try { await outsiderConnection.invoke('JoinGame', game.id); } catch { outsiderRejected = true; }
    if (!outsiderRejected) throw new Error('A non-participant joined the private game room.');
    await post(`/api/v1/games/${game.id}/moves`, { commandId: randomUUID(), expectedPly: 0, from: 'e2', to: 'e4' }, white.accessToken);
    const [whiteEnvelope, blackEnvelope] = await Promise.all([whiteEvent, blackEvent]);
    const eventId = `game:${game.id.replaceAll('-', '')}:2`;
    for (const envelope of [whiteEnvelope, blackEnvelope]) {
      if (envelope.eventName !== 'game.updated' || envelope.version !== 1 || envelope.eventId !== eventId || envelope.payload?.expectedPly !== 1) {
        throw new Error('The received realtime event did not match the persisted move.');
      }
    }
    let spectatorReceivedBy = 0;
    if (process.env.CHESS_SMOKE_ADMIN_EMAIL && process.env.CHESS_SMOKE_ADMIN_PASSWORD) {
      const admin = await post('/api/v1/auth/login', { email: process.env.CHESS_SMOKE_ADMIN_EMAIL, password: process.env.CHESS_SMOKE_ADMIN_PASSWORD });
      const beginsAt = new Date(Date.now() + 86_400_000);
      const tournament = await post('/api/v1/admin/modules', {
        module: 'Tournament', parentId: null, code: `SMOKE-LIVE-${suffix}`, name: 'Realtime spectator smoke', description: null, sortOrder: 0,
        fen: null, pgn: null, initialMove: null, finalMove: null, solutionMoves: null, mode: null, hint: null, difficulty: null, rating: null,
        engineConfiguration: null, minThinkTimeSeconds: null, maxThinkTimeSeconds: null, maximumMoves: null,
        startsAtUtc: beginsAt.toISOString(), endsAtUtc: new Date(beginsAt.getTime() + 86_400_000).toISOString(), tournamentType: 'Swiss', gameMode: 'Classical', variant: 'Standard',
        initialSeconds: 300, incrementSeconds: 0, rounds: 1, minimumRating: 0, maximumRating: 3500, minimumPlayers: 2, maximumPlayers: 2, visibility: 'Public', maximumAttempts: null,
      }, admin.accessToken);
      await post(`/api/v1/tournaments/${tournament.id}/registrations/me`, {}, white.accessToken);
      await post(`/api/v1/tournaments/${tournament.id}/registrations/me`, {}, black.accessToken);
      const round = await post(`/api/v1/admin/tournaments/${tournament.id}/start`, {}, admin.accessToken);
      const pairing = round.pairings?.find((item) => item.gameId);
      if (!pairing?.gameId) throw new Error('The local spectator smoke did not receive a tournament game pairing.');
      const tournamentGameId = pairing.gameId;
      const tournamentWhite = pairing.whiteUserId === white.user.userId ? white : black;
      const spectatorOne = spectatorConnection();
      const spectatorTwo = spectatorConnection();
      try {
        const spectatorOneEvent = receiveOne(spectatorOne);
        const spectatorTwoEvent = receiveOne(spectatorTwo);
        await Promise.all([spectatorOne.start(), spectatorTwo.start()]);
        await Promise.all([spectatorOne.invoke('JoinSpectatorGame', tournament.id, tournamentGameId), spectatorTwo.invoke('JoinSpectatorGame', tournament.id, tournamentGameId)]);
        await post(`/api/v1/games/${tournamentGameId}/moves`, { commandId: randomUUID(), expectedPly: 0, from: 'e2', to: 'e4' }, tournamentWhite.accessToken);
        const spectatorEvents = await Promise.all([spectatorOneEvent, spectatorTwoEvent]);
        for (const envelope of spectatorEvents) {
          if (envelope.eventName !== 'game.updated' || envelope.version !== 1 || envelope.payload?.id !== tournamentGameId || envelope.payload?.expectedPly !== 1) {
            throw new Error('The public spectator did not receive the persisted tournament move.');
          }
        }
        spectatorReceivedBy = spectatorEvents.length;
      } finally {
        await Promise.allSettled([spectatorOne.stop(), spectatorTwo.stop()]);
      }
    }
    console.log(JSON.stringify({ receivedBy: 2, outsiderRejected, spectatorReceivedBy, eventName: whiteEnvelope.eventName, version: whiteEnvelope.version, expectedPly: whiteEnvelope.payload.expectedPly }));
  } finally {
    await Promise.allSettled([whiteConnection.stop(), blackConnection.stop(), outsiderConnection.stop()]);
  }
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
