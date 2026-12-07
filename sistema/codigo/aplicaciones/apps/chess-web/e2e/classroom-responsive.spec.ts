import { expect, test, type Page, type Route, type TestInfo } from '@playwright/test'

type ClassroomRole = 'teacher' | 'student'
type ClassroomState = 'Scheduled' | 'Open' | 'Closed'

const sessionId = '00000000-0000-0000-0000-000000000707'
const enrollmentId = '00000000-0000-0000-0000-000000000708'
const initialFen = 'rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1'
const viewports = [
  { name: 'desktop', width: 1440, height: 900 },
  { name: 'tablet', width: 768, height: 1024 },
  { name: 'mobile', width: 390, height: 844 },
  { name: 'compact-landscape', width: 960, height: 500 },
] as const

function json(route: Route, body: unknown, status = 200) {
  return route.fulfill({ status, contentType: 'application/json', body: JSON.stringify(body) })
}

function session(state: ClassroomState) {
  return {
    id: sessionId,
    academyName: 'Academia CONS-07',
    courseName: 'Curso de validación visual',
    offeringName: 'Grupo responsive',
    startsAtUtc: '2026-12-07T15:00:00Z',
    endsAtUtc: '2026-12-07T16:00:00Z',
    status: state,
    meetingUrl: '',
    joinedAtUtc: state === 'Open' ? '2026-12-07T15:01:00Z' : null,
    leftAtUtc: state === 'Closed' ? '2026-12-07T16:00:00Z' : null,
    assignments: [],
  }
}

const content = [{
  id: 'module-cons07',
  name: 'Módulo CONS-07',
  sortOrder: 1,
  isVisible: true,
  categories: [{
    id: 'category-cons07',
    name: 'Categoría visual',
    description: '',
    sortOrder: 1,
    isVisible: true,
    activities: [{
      id: 'activity-cons07',
      name: 'Tablero responsive',
      description: '',
      activityType: 'board',
      estimatedMinutes: 10,
      maximumQuestions: null,
      sortOrder: 1,
      isVisible: true,
      sheets: [],
    }],
  }],
}]

async function mockClassroom(page: Page, role: ClassroomRole, state: ClassroomState) {
  await page.route('**/api/v1/**', async (route) => {
    const request = route.request()
    const url = new URL(request.url())
    const path = url.pathname.replace(/^\/api\/v1/, '')
    const currentSession = session(state)

    if (path === '/auth/refresh') return json(route, {
      accessToken: `cons07-${role}-token`,
      accessTokenExpiresAtUtc: '2099-01-01T00:00:00Z',
      user: {
        userId: role === 'teacher' ? 'teacher-cons07' : 'student-cons07',
        email: `${role}@cons07.local`,
        displayName: role === 'teacher' ? 'Docente CONS-07' : 'Alumno CONS-07',
        userName: role,
        roles: role === 'teacher' ? ['Teacher'] : ['Player'],
        avatarUrl: null,
      },
    })
    if (path === '/session/preferences') return json(route, {
      boardOrientation: 'White', reducedMotion: true, pieceSize: 1,
      boardCoordinates: 'Outer', showOpponentConfiguration: true,
    })
    if (path === '/appearance') return json(route, { boardThemes: [], pieceCollections: [], pieceVariants: [], pieceAssets: [], boardBorders: [] })
    if (path.startsWith('/notifications')) return json(route, [])
    if (path === '/public/academy-offerings' || path === '/learning/academy-memberships' || path === '/teaching/groups') return json(route, [])
    if (path.startsWith('/public/academy-directory')) return json(route, { items: [], page: 1, pageSize: 6, totalCount: 0, totalPages: 1 })

    if (path === '/teaching/mine') return json(route, [currentSession])
    if (path === '/training/battle-rush') return json(route, null)
    if (path === `/classrooms/${sessionId}/recordings`) return json(route, [])
    if (path === `/teaching/sessions/${sessionId}/content`) return json(route, content)
    if (path === `/teaching/sessions/${sessionId}/messages`) return json(route, [])
    if (path === `/teaching/sessions/${sessionId}/board`) return json(route, { classroomSessionId: sessionId, fen: initialFen, revision: 1 })
    if (path === `/teaching/sessions/${sessionId}/board/annotations`) return json(route, { classroomSessionId: sessionId, revision: 0, annotations: [] })
    if (path === `/teaching/sessions/${sessionId}/students` || path === `/teaching/sessions/${sessionId}/attendance` || path === `/teaching/sessions/${sessionId}/assignments` || path === `/teaching/sessions/${sessionId}/available-puzzles`) return json(route, [])
    if (path.endsWith('/exercise-results/latest')) return json(route, null)
    if (path.endsWith('/activity-rankings/latest')) return json(route, [])

    if (path === '/learning/mine') return json(route, [{
      enrollmentId,
      offeringId: 'offering-cons07',
      academyName: 'Academia CONS-07',
      courseName: 'Curso de validación visual',
      offeringName: 'Grupo responsive',
      availableSessions: 10,
      isFreeCourse: true,
      content,
      sessions: [currentSession],
    }])
    if (path === `/learning/classroom-sessions/${sessionId}/messages`) return json(route, [])
    if (path === `/learning/classroom-sessions/${sessionId}/board`) return json(route, { classroomSessionId: sessionId, fen: initialFen, revision: 1, whiteControllerUserId: 'teacher-cons07', blackControllerUserId: 'teacher-cons07' })
    if (path === `/learning/classroom-sessions/${sessionId}/board/annotations`) return json(route, { classroomSessionId: sessionId, revision: 0, annotations: [] })

    if (request.method() === 'POST') return json(route, { joinedAtUtc: currentSession.joinedAtUtc, arrivalMinutes: 0, arrivalStatus: 'OnTime', isNewRegistration: false })
    return json(route, {})
  })
}

async function validateClassroom(page: Page, role: ClassroomRole, state: ClassroomState, viewport: typeof viewports[number], testInfo: TestInfo) {
  const pageRoot = page.locator(role === 'teacher' ? '.teacher-classroom-page' : '.academy-classroom-page')
  const hasClassroomSurface = !(role === 'teacher' && state === 'Closed') && !(role === 'student' && state === 'Scheduled')
  if (role === 'teacher' && state === 'Closed') {
    await expect(page).toHaveURL(/\/docente(?:\?|$)/)
  } else if (role === 'student' && state === 'Scheduled') {
    await expect(page.getByRole('heading', { name: 'Esperando al docente' })).toBeVisible()
  } else {
    await expect(pageRoot).toBeVisible()
    await expect(page.locator(role === 'teacher' ? '.teacher-classroom-shell' : '.academy-classroom-shell')).toBeVisible()
  }

  const geometry = await page.evaluate(({ role, state }) => {
    const rootSelector = role === 'teacher' ? '.teacher-classroom-page' : '.academy-classroom-page'
    const shellSelector = role === 'teacher' ? '.teacher-classroom-shell' : '.academy-classroom-shell'
    const workspaceSelector = role === 'teacher' ? '.teacher-classroom-workspace' : '.academy-classroom-workspace'
    const toolbarSelector = role === 'teacher' ? '.teacher-classroom-toolbar' : '.academy-classroom-toolbar'
    const rect = (selector: string) => {
      const element = document.querySelector<HTMLElement>(selector)
      if (!element) return null
      const value = element.getBoundingClientRect()
      return { left: value.left, top: value.top, right: value.right, bottom: value.bottom, width: value.width, height: value.height }
    }
    return {
      role,
      state,
      viewport: { width: window.innerWidth, height: window.innerHeight },
      document: { width: document.documentElement.scrollWidth, height: document.documentElement.scrollHeight },
      root: rect(rootSelector),
      shell: rect(shellSelector),
      workspace: rect(workspaceSelector),
      toolbar: rect(toolbarSelector),
      board: rect('.shared-chess-board-frame'),
    }
  }, { role, state })

  expect(geometry.document.width).toBeLessThanOrEqual(geometry.viewport.width + 1)
  if (hasClassroomSurface) {
    expect(geometry.shell).not.toBeNull()
    expect(geometry.workspace).not.toBeNull()
    expect(geometry.toolbar).not.toBeNull()
    expect(geometry.workspace!.left).toBeGreaterThanOrEqual(-1)
    expect(geometry.workspace!.right).toBeLessThanOrEqual(geometry.viewport.width + 1)
    expect(geometry.toolbar!.bottom).toBeLessThanOrEqual(geometry.viewport.height + 1)
  }

  const evidenceName = `CONS-07-${role}-${state.toLowerCase()}-${viewport.name}`
  await testInfo.attach(`${evidenceName}-geometry`, {
    body: Buffer.from(JSON.stringify(geometry, null, 2)),
    contentType: 'application/json',
  })
  await page.screenshot({ path: testInfo.outputPath(`${evidenceName}.png`), fullPage: true })
}

test('CONS-07 valida aula docente/alumno en tres estados y cuatro viewports', async ({ page }, testInfo) => {
  test.setTimeout(180_000)
  for (const role of ['teacher', 'student'] as const) {
    for (const state of ['Scheduled', 'Open', 'Closed'] as const) {
      await page.unrouteAll({ behavior: 'wait' })
      await mockClassroom(page, role, state)
      for (const viewport of viewports) {
        await page.setViewportSize(viewport)
        const path = role === 'teacher' ? `/docente/aula/${sessionId}` : `/academias/aula/${enrollmentId}`
        await page.goto(`${path}?cons07=${state.toLowerCase()}-${viewport.name}`, { waitUntil: 'domcontentloaded' })
        await validateClassroom(page, role, state, viewport, testInfo)
      }
    }
  }
})
