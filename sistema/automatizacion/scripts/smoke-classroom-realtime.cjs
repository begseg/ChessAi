const { HubConnectionBuilder, HttpTransportType, LogLevel } = require('../apps/chess-web/node_modules/@microsoft/signalr');
const { randomUUID } = require('node:crypto');

const origin = new URL(process.env.CHESS_SMOKE_BASE_URL ?? 'http://localhost:5080');
if (!['localhost', '127.0.0.1', '::1'].includes(origin.hostname)) {
  throw new Error('This smoke test only permits a local ChessFace API.');
}

const adminEmail = process.env.CHESS_SMOKE_ADMIN_EMAIL;
const adminPassword = process.env.CHESS_SMOKE_ADMIN_PASSWORD;
if (!adminEmail || !adminPassword) {
  throw new Error('CHESS_SMOKE_ADMIN_EMAIL and CHESS_SMOKE_ADMIN_PASSWORD are required.');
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
  if (!response.ok) throw new Error(`A smoke request returned ${response.status}: ${text.slice(0, 500)}`);
  return text ? JSON.parse(text) : undefined;
}

function classroomConnection(token) {
  return new HubConnectionBuilder()
    .withUrl(`${baseUrl}/hubs/classrooms`, { accessTokenFactory: () => token, transport: HttpTransportType.LongPolling })
    .configureLogging(LogLevel.None)
    .build();
}

function receiveOne(connection, eventName) {
  return new Promise((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error(`Timed out waiting for ${eventName}.`)), 10000);
    connection.on(eventName, (event) => { clearTimeout(timer); resolve(event); });
  });
}

async function main() {
  const suffix = randomUUID().replaceAll('-', '').slice(0, 12);
  const admin = await request('POST', '/api/v1/auth/login', { email: adminEmail, password: adminPassword });
  const teacher = await request('POST', '/api/v1/auth/register', { email: `smoke-teacher-${suffix}@local.test`, displayName: `Smoke teacher ${suffix}`, password });
  const student = await request('POST', '/api/v1/auth/register', { email: `smoke-student-${suffix}@local.test`, displayName: `Smoke student ${suffix}`, password });
  const outsider = await request('POST', '/api/v1/auth/register', { email: `smoke-outsider-${suffix}@local.test`, displayName: `Smoke outsider ${suffix}`, password });
  const users = await request('GET', '/api/v1/admin/users?take=100', undefined, admin.accessToken);
  const teacherUser = users.find((item) => item.email === `smoke-teacher-${suffix}@local.test`);
  const studentUser = users.find((item) => item.email === `smoke-student-${suffix}@local.test`);
  if (!teacherUser || !studentUser) throw new Error('Disposable smoke users were not listed by Backoffice.');
  await request('PUT', `/api/v1/admin/users/${teacherUser.id}/roles`, { roles: ['Teacher'] }, admin.accessToken);
  const teacherSession = await request('POST', '/api/v1/auth/login', { email: `smoke-teacher-${suffix}@local.test`, password });

  const now = Date.now();
  const academy = await request('POST', '/api/v1/admin/academies', {
    code: `SMOKE-${suffix}`, name: `Smoke classroom ${suffix}`, description: null, countryId: null, websiteUrl: null,
    mobilePhone: null, contactEmail: null, contactPhone: null, contactFirstName: null, contactLastName: null,
    contactMobilePhone: null, contactPersonEmail: null, accountHolder: null, accountNumber: null, interbankCode: null, binanceWallet: null,
  }, admin.accessToken);
  const course = await request('POST', `/api/v1/admin/academies/${academy.id}/courses`, { code: `SMOKE-CHAT-${suffix}`, name: 'Realtime smoke', description: null }, admin.accessToken);
  const offering = await request('POST', `/api/v1/admin/academies/${academy.id}/courses/${course.id}/offerings`, {
    teacherUserId: teacherUser.id, name: 'Realtime smoke offering', description: null,
    startsAtUtc: new Date(now - 60_000).toISOString(), endsAtUtc: new Date(now + 86_400_000).toISOString(), amount: 0, sessionCount: 3, capacity: 3, schedule: null,
  }, admin.accessToken);
  await request('POST', `/api/v1/admin/academies/${academy.id}/offerings/${offering.id}/enrollments`, { studentUserId: studentUser.id }, admin.accessToken);
  const session = await request('POST', `/api/v1/admin/academies/${academy.id}/offerings/${offering.id}/classroom-sessions`, {
    startsAtUtc: new Date(now - 30_000).toISOString(), endsAtUtc: new Date(now + 3_600_000).toISOString(),
  }, admin.accessToken);
  await request('POST', `/api/v1/admin/academies/${academy.id}/offerings/${offering.id}/classroom-sessions/${session.id}/open`, undefined, admin.accessToken);

  const teacherConnection = classroomConnection(teacherSession.accessToken);
  const studentConnection = classroomConnection(student.accessToken);
  const outsiderConnection = classroomConnection(outsider.accessToken);
  try {
    const teacherEvent = receiveOne(teacherConnection, 'classroom.message');
    const studentEvent = receiveOne(studentConnection, 'classroom.message');
    await Promise.all([teacherConnection.start(), studentConnection.start(), outsiderConnection.start()]);
    try { await teacherConnection.invoke('JoinClassroom', session.id); } catch { throw new Error('The assigned teacher was rejected from the classroom.'); }
    try { await studentConnection.invoke('JoinClassroom', session.id); } catch { throw new Error('The enrolled student was rejected from the classroom.'); }
    let outsiderRejected = false;
    try { await outsiderConnection.invoke('JoinClassroom', session.id); } catch { outsiderRejected = true; }
    if (!outsiderRejected) throw new Error('A non-enrolled user joined the private classroom.');

    const message = await request('POST', `/api/v1/learning/classroom-sessions/${session.id}/messages`, { body: 'Mensaje smoke de aula.' }, student.accessToken);
    const [teacherEnvelope, studentEnvelope] = await Promise.all([teacherEvent, studentEvent]);
    const expectedEventId = `classroom:${session.id.replaceAll('-', '')}:message:${message.id.replaceAll('-', '')}`;
    for (const envelope of [teacherEnvelope, studentEnvelope]) {
      if (envelope.eventName !== 'classroom.message' || envelope.version !== 1 || envelope.eventId !== expectedEventId || envelope.payload?.id !== message.id) {
        throw new Error('The received classroom event did not match the persisted message.');
      }
    }

    const teacherAnnotation = receiveOne(teacherConnection, 'classroom.board.annotations.updated');
    const studentAnnotation = receiveOne(studentConnection, 'classroom.board.annotations.updated');
    const firstAnnotations = await request('POST', `/api/v1/teaching/sessions/${session.id}/board/annotations`, { kind: 'Arrow', fromSquare: 'e2', toSquare: 'e4', color: 'green', expectedRevision: 0 }, teacherSession.accessToken);
    const [teacherAnnotationEnvelope, studentAnnotationEnvelope] = await Promise.all([teacherAnnotation, studentAnnotation]);
    const expectedAnnotationEventId = `classroom:${session.id.replaceAll('-', '')}:annotations:1`;
    for (const envelope of [teacherAnnotationEnvelope, studentAnnotationEnvelope]) {
      if (envelope.eventName !== 'classroom.board.annotations.updated' || envelope.version !== 1 || envelope.eventId !== expectedAnnotationEventId || envelope.payload?.revision !== 1 || envelope.payload?.annotations?.length !== 1) {
        throw new Error('The received classroom annotation event did not match the persisted snapshot.');
      }
    }
    if (firstAnnotations.revision !== 1 || firstAnnotations.annotations?.[0]?.fromSquare !== 'e2') throw new Error('The classroom annotation was not persisted.');

    await studentConnection.stop();
    const missedEvent = receiveOne(teacherConnection, 'classroom.message');
    const missedMessage = await request('POST', `/api/v1/teaching/sessions/${session.id}/messages`, { body: 'Mensaje durante la desconexión.' }, teacherSession.accessToken);
    const missedEnvelope = await missedEvent;
    if (missedEnvelope.payload?.id !== missedMessage.id) throw new Error('The connected teacher did not receive the message sent during the student cut.');

    const history = await request('GET', `/api/v1/learning/classroom-sessions/${session.id}/messages`, undefined, student.accessToken);
    if (!history.some((item) => item.id === message.id) || !history.some((item) => item.id === missedMessage.id)) {
      throw new Error('The student could not recover authorized classroom history after reconnecting.');
    }
    const missedAnnotationEvent = receiveOne(teacherConnection, 'classroom.board.annotations.updated');
    const secondAnnotations = await request('POST', `/api/v1/teaching/sessions/${session.id}/board/annotations`, { kind: 'Square', fromSquare: 'd5', toSquare: null, color: 'yellow', expectedRevision: 1 }, teacherSession.accessToken);
    const missedAnnotationEnvelope = await missedAnnotationEvent;
    if (missedAnnotationEnvelope.payload?.revision !== 2 || secondAnnotations.annotations?.length !== 2) throw new Error('The connected teacher did not receive the annotation sent during the student cut.');
    const recoveredAnnotations = await request('GET', `/api/v1/learning/classroom-sessions/${session.id}/board/annotations`, undefined, student.accessToken);
    if (recoveredAnnotations.revision !== 2 || recoveredAnnotations.annotations?.length !== 2) throw new Error('The student could not recover authorized annotations after disconnecting.');

    const teacherRejoinEvent = receiveOne(teacherConnection, 'classroom.message');
    const studentRejoinEvent = receiveOne(studentConnection, 'classroom.message');
    await studentConnection.start();
    await studentConnection.invoke('JoinClassroom', session.id);
    const rejoinMessage = await request('POST', `/api/v1/teaching/sessions/${session.id}/messages`, { body: 'Mensaje posterior al reingreso.' }, teacherSession.accessToken);
    const [teacherRejoinEnvelope, studentRejoinEnvelope] = await Promise.all([teacherRejoinEvent, studentRejoinEvent]);
    if (teacherRejoinEnvelope.payload?.id !== rejoinMessage.id || studentRejoinEnvelope.payload?.id !== rejoinMessage.id) {
      throw new Error('The classroom did not resume private delivery after the student rejoined.');
    }
    const teacherRejoinAnnotation = receiveOne(teacherConnection, 'classroom.board.annotations.updated');
    const studentRejoinAnnotation = receiveOne(studentConnection, 'classroom.board.annotations.updated');
    const thirdAnnotations = await request('POST', `/api/v1/teaching/sessions/${session.id}/board/annotations`, { kind: 'Square', fromSquare: 'f7', toSquare: null, color: 'red', expectedRevision: 2 }, teacherSession.accessToken);
    const [teacherRejoinAnnotationEnvelope, studentRejoinAnnotationEnvelope] = await Promise.all([teacherRejoinAnnotation, studentRejoinAnnotation]);
    if (teacherRejoinAnnotationEnvelope.payload?.revision !== 3 || studentRejoinAnnotationEnvelope.payload?.revision !== 3 || thirdAnnotations.annotations?.length !== 3) {
      throw new Error('The classroom did not resume private annotation delivery after the student rejoined.');
    }
    console.log(JSON.stringify({ receivedBy: 2, outsiderRejected, historyRecovered: true, annotationsRecovered: true, postReconnectAnnotations: true, eventName: teacherEnvelope.eventName, version: teacherEnvelope.version }));
  } finally {
    await Promise.allSettled([teacherConnection.stop(), studentConnection.stop(), outsiderConnection.stop()]);
  }
}

main().catch((error) => { console.error(error.message); process.exitCode = 1; });
