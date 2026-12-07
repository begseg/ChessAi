const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const baseUrl = origin.origin;

async function login(email) {
  const response = await fetch(`${baseUrl}/api/v1/auth/login`, {
    method: 'POST',
    headers: { 'content-type': 'application/json' },
    body: JSON.stringify({ email, password: 'invalid-password' })
  });
  return response.status;
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const email = `rate-limit-${suffix}@local.test`;
  const statuses = [];
  for (let attempt = 0; attempt < 5; attempt++) statuses.push(await login(email.toUpperCase()));
  const blockedStatus = await login(email);
  const otherAccountStatus = await login(`other-${suffix}@local.test`);
  if (statuses.some((status) => status !== 401) || blockedStatus !== 429 || otherAccountStatus !== 401) {
    throw new Error('The local account rate-limit behavior did not match the expected 401/429 isolation.');
  }
  console.log(JSON.stringify({ firstAttempts: statuses.length, blockedStatus, otherAccountStatus, normalizedIdentity: true }));
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
