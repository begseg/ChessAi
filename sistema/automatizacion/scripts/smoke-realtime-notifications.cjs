const { HubConnectionBuilder, HttpTransportType, LogLevel } = require('../apps/chess-web/node_modules/@microsoft/signalr');
const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const baseUrl = origin.origin;
const password = 'Aa123!!';

async function request(method, path, body, token) {
  const response = await fetch(baseUrl + path, {
    method,
    headers: { ...(body ? { 'content-type': 'application/json' } : {}), ...(token ? { authorization: `Bearer ${token}` } : {}) },
    body: body ? JSON.stringify(body) : undefined,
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

function receiveOne(connection) {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('Timed out waiting for notification.created.')), 12000);
    connection.on('notification.created', (event) => { clearTimeout(timer); resolve(event); });
  });
}

const delay = (milliseconds) => new Promise(resolve => setTimeout(resolve, milliseconds));

async function waitFor(check, failureMessage) {
  const deadline = Date.now() + 12000;
  while (Date.now() < deadline) {
    const result = await check();
    if (result) return result;
    await delay(300);
  }
  throw new Error(failureMessage);
}

function assertChallengeNotification(envelope) {
  if (envelope.eventName !== 'notification.created' || envelope.version !== 1 || envelope.payload?.type !== 'game.challenge_requested' || envelope.payload?.targetPath !== '/jugar') {
    throw new Error('The received notification did not match the persisted game challenge.');
  }
  if (envelope.eventId !== `notification:${String(envelope.payload.id).replaceAll('-', '')}`) {
    throw new Error('The notification event did not expose a stable identifier.');
  }
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const challenger = await request('POST', '/api/v1/auth/register', { email: `notification-challenger-${suffix}@local.test`, displayName: `Notification challenger ${suffix}`, password });
  const opponent = await request('POST', '/api/v1/auth/register', { email: `notification-opponent-${suffix}@local.test`, displayName: `Notification opponent ${suffix}`, password });
  const outsider = await request('POST', '/api/v1/auth/register', { email: `notification-outsider-${suffix}@local.test`, displayName: `Notification outsider ${suffix}`, password });
  const opponentConnection = notificationConnection(opponent.accessToken);
  const outsiderConnection = notificationConnection(outsider.accessToken);
  let outsiderReceived = false;

  try {
    const opponentEvent = receiveOne(opponentConnection);
    outsiderConnection.on('notification.created', () => { outsiderReceived = true; });
    await Promise.all([opponentConnection.start(), outsiderConnection.start()]);

    await request('POST', '/api/v1/game-challenges', { opponentUserId: opponent.user.userId, timeControl: '10+0' }, challenger.accessToken);
    const envelope = await opponentEvent;
    assertChallengeNotification(envelope);
    await delay(600);
    if (outsiderReceived) throw new Error('An unrelated user received a private notification.');

    const durableNotifications = await request('GET', '/api/v1/notifications', undefined, opponent.accessToken);
    if (!durableNotifications.some(notification => notification.id === envelope.payload.id && notification.type === 'game.challenge_requested')) {
      throw new Error('The recipient could not recover the durable notification after realtime delivery.');
    }
    const outsiderNotifications = await request('GET', '/api/v1/notifications', undefined, outsider.accessToken);
    if (outsiderNotifications.some(notification => notification.id === envelope.payload.id)) {
      throw new Error('The unrelated user discovered a private notification through the API.');
    }

    await opponentConnection.stop();
    const missedChallenger = await request('POST', '/api/v1/auth/register', { email: `notification-missed-${suffix}@local.test`, displayName: `Notification missed ${suffix}`, password });
    await request('POST', '/api/v1/game-challenges', { opponentUserId: opponent.user.userId, timeControl: '5+3' }, missedChallenger.accessToken);
    const missedNotification = await waitFor(async () => {
      const recoveredNotifications = await request('GET', '/api/v1/notifications', undefined, opponent.accessToken);
      return recoveredNotifications.find(notification => notification.type === 'game.challenge_requested' && notification.id !== envelope.payload.id);
    }, 'The disconnected recipient could not recover the missed durable notification.');

    const rejoinEvent = receiveOne(opponentConnection);
    await opponentConnection.start();
    const rejoinChallenger = await request('POST', '/api/v1/auth/register', { email: `notification-rejoin-${suffix}@local.test`, displayName: `Notification rejoin ${suffix}`, password });
    await request('POST', '/api/v1/game-challenges', { opponentUserId: opponent.user.userId, timeControl: '15+10' }, rejoinChallenger.accessToken);
    const rejoinedEnvelope = await rejoinEvent;
    assertChallengeNotification(rejoinedEnvelope);

    console.log(JSON.stringify({ deliveredToOpponent: true, outsiderReceived, durableRecovery: true, reconnectRecovery: true, postReconnectDelivery: true, eventName: envelope.eventName, version: envelope.version }));
  } finally {
    await Promise.allSettled([opponentConnection.stop(), outsiderConnection.stop()]);
  }
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
