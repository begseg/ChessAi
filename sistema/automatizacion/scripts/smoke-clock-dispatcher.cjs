const { HubConnectionBuilder, HttpTransportType, LogLevel } = require('../apps/chess-web/node_modules/@microsoft/signalr');
const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) throw new Error('This smoke test only permits a local ChessFace API.');
const baseUrl = origin.origin;
const password = 'Aa123!!';

async function post(path, body, token) {
  const response = await fetch(baseUrl + path, { method: 'POST', headers: { 'content-type': 'application/json', ...(token ? { authorization: `Bearer ${token}` } : {}) }, body: JSON.stringify(body) });
  if (!response.ok) throw new Error(`${path} returned ${response.status}.`);
  return response.json();
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const white = await post('/api/v1/auth/register', { email: `clock-white-${suffix}@local.test`, displayName: `Clock White ${suffix}`, password });
  const black = await post('/api/v1/auth/register', { email: `clock-black-${suffix}@local.test`, displayName: `Clock Black ${suffix}`, password });
  const game = await post('/api/v1/games', { opponentId: black.user.userId, timeControl: '1+0' }, white.accessToken);
  const connection = new HubConnectionBuilder().withUrl(`${baseUrl}/hubs/games`, { accessTokenFactory: () => white.accessToken, transport: HttpTransportType.LongPolling }).configureLogging(LogLevel.None).build();
  try {
    const expired = new Promise((resolve, reject) => {
      const timer = setTimeout(() => reject(new Error('The authoritative clock did not publish a timeout within 75 seconds.')), 75000);
      connection.on('game.updated', (event) => {
        const payload = event?.payload;
        if (event?.eventName === 'game.updated' && event?.version === 1 && payload?.id === game.id && payload?.status === 'Finished' && payload?.result === '0-1') {
          clearTimeout(timer);
          resolve(payload);
        }
      });
    });
    await connection.start();
    await connection.invoke('JoinGame', game.id);
    const result = await expired;
    console.log(JSON.stringify({ gameId: result.id, status: result.status, result: result.result, expectedPly: result.expectedPly, closedBy: 'authoritative-clock-worker' }));
  } finally {
    await connection.stop();
  }
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
