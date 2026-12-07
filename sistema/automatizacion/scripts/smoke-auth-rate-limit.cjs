const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) throw new Error('This smoke test only permits a local ChessFace API.');

async function main() {
  const email = `rate-limit-${randomUUID().replaceAll('-', '').slice(0, 12)}@local.test`;
  const statuses = [];
  for (let attempt = 0; attempt < 12; attempt++) {
    const response = await fetch(`${origin.origin}/api/v1/auth/login`, {
      method: 'POST',
      headers: { 'content-type': 'application/json' },
      body: JSON.stringify({ email, password: 'Aa123!!' }),
    });
    statuses.push(response.status);
  }
  const rejected = statuses.filter(status => status === 429).length;
  if (rejected === 0) throw new Error(`Expected at least one rate-limit rejection, got ${statuses.join(',')}.`);
  console.log(JSON.stringify({ attempts: statuses.length, rateLimited: rejected, finalStatus: statuses.at(-1) }));
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
