const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const baseUrl = origin.origin;
const password = 'Aa123!!';

async function request(path, options = {}, token) {
  const response = await fetch(baseUrl + path, {
    ...options,
    headers: { 'content-type': 'application/json', ...(token ? { authorization: `Bearer ${token}` } : {}), ...(options.headers ?? {}) },
  });
  if (!response.ok) throw new Error(`${path} returned ${response.status}.`);
  return response.status === 204 ? null : response.json();
}

async function register(label, suffix) {
  return request('/api/v1/auth/register', {
    method: 'POST',
    body: JSON.stringify({ email: `matchmaking-${label}-${suffix}@local.test`, displayName: `Matchmaking ${label} ${suffix}`, password }),
  });
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const first = await register('first', suffix);
  const second = await register('second', suffix);
  const firstQueued = await request('/api/v1/game-matchmaking', { method: 'POST', body: JSON.stringify({ timeControl: '5+3' }) }, first.accessToken);
  if (firstQueued.status !== 'Queued' || firstQueued.gameId) throw new Error('First player was not queued.');

  const secondMatched = await request('/api/v1/game-matchmaking', { method: 'POST', body: JSON.stringify({ timeControl: '5+3' }) }, second.accessToken);
  if (secondMatched.status !== 'Matched' || !secondMatched.gameId) throw new Error('Second player did not receive a matched game.');

  const firstMatched = await request('/api/v1/game-matchmaking/mine', { method: 'GET' }, first.accessToken);
  if (firstMatched?.status !== 'Matched' || firstMatched.gameId !== secondMatched.gameId) throw new Error('First player did not observe the same matched game.');

  const retriedJoin = await request('/api/v1/game-matchmaking', { method: 'POST', body: JSON.stringify({ timeControl: '5+3' }) }, first.accessToken);
  if (retriedJoin.status !== 'Matched' || retriedJoin.gameId !== secondMatched.gameId) throw new Error('A retry created a second queue or game.');

  console.log(JSON.stringify({ firstStatus: firstMatched.status, secondStatus: secondMatched.status, sameGame: true, retryIdempotent: true, timeControl: secondMatched.timeControl }));
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
