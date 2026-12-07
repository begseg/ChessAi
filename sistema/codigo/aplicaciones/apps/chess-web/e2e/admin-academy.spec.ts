import { expect, test } from '@playwright/test'

const adminEmail = process.env.CHESS_E2E_ADMIN_EMAIL
const adminPassword = process.env.CHESS_E2E_ADMIN_PASSWORD

async function selectNamedOption(select: import('@playwright/test').Locator, name: string) {
  const value = await select.locator('option', { hasText: name }).first().getAttribute('value')
  if (!value) throw new Error(`No se encontró la opción ${name}.`)
  await select.selectOption(value)
}

async function acknowledge(page: import('@playwright/test').Page, title: string) {
  const feedback = page.getByRole('alertdialog')
  await expect(feedback).toContainText(title)
  await feedback.getByRole('button', { name: 'Entendido' }).click()
}

async function dismissFeedbackIfPresent(page: import('@playwright/test').Page) {
  const feedback = page.getByRole('alertdialog')
  if (await feedback.isVisible().catch(() => false)) await feedback.getByRole('button', { name: 'Entendido' }).click()
}

test.describe('backoffice de academias', () => {
  test.skip(!adminEmail || !adminPassword, 'Requiere el administrador efímero del runner local.')

  test('un administrador configura academia, aula y matrícula visible para el alumno', async ({ page, browser }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const academyName = `Academia E2E ${suffix}`
    const institutionalEmail = `academia-${suffix}@local.test`
    const studentName = `Alumno E2E ${suffix}`
    const studentEmail = `alumno-${suffix}@local.test`
    const studentContext = await browser.newContext()
    const studentPage = await studentContext.newPage()

    try {
      await studentPage.goto('/registro', { waitUntil: 'networkidle' })
      await studentPage.getByLabel('Nombre visible').fill(studentName)
      await studentPage.getByLabel('Correo electrónico').fill(studentEmail)
      await studentPage.getByLabel('Contraseña').fill('E2e123!!')
      await studentPage.getByRole('button', { name: /crear cuenta/i }).click()
      await expect(studentPage).toHaveURL(/\/inicio$/)

      await page.goto('/login', { waitUntil: 'domcontentloaded' })
      await page.getByLabel('Correo electrónico').fill(adminEmail!)
      await page.getByLabel('Contraseña').fill(adminPassword!)
      await page.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(page).toHaveURL(/\/inicio$/)


      await page.goto('/admin/academias', { waitUntil: 'networkidle' })
      await expect(page.getByRole('heading', { name: 'Academias', exact: true })).toBeVisible()
      await page.getByRole('button', { name: 'Nueva academia' }).click()
      await page.getByRole('textbox', { name: 'Nombre', exact: true }).fill(academyName)
      await page.getByLabel('Descripción').fill('Perfil institucional creado y verificado desde el navegador local.')
      await page.getByLabel('Correo institucional').fill(institutionalEmail)
      await page.getByLabel('Nombres').fill('Administración')
      await page.getByLabel('Apellidos').fill('E2E')
      await page.getByRole('button', { name: 'Crear academia' }).click()

      await acknowledge(page, 'Academia creada')
      await expect(page.getByText(academyName, { exact: true })).toBeVisible()

      await page.getByPlaceholder('Código, nombre o descripción').fill(academyName)
      await page.getByRole('button', { name: 'Ver', exact: true }).click()
      const detail = page.getByLabel('Detalle de academia')
      await expect(detail).toContainText(academyName)
      await expect(detail).toContainText(institutionalEmail)
      await expect(detail).toContainText('Administración E2E')

      await page.goto('/admin/aula-virtual', { waitUntil: 'networkidle' })
      await expect(page.getByRole('heading', { name: 'Aula virtual', exact: true })).toBeVisible()
      const setup = page.locator('section').filter({ has: page.getByRole('heading', { name: '1. Academia y curso', exact: true }) })
      const academySelect = setup.getByRole('combobox', { name: 'Academia', exact: true })
      await selectNamedOption(academySelect, academyName)
      await setup.getByLabel('Código').fill(`E2E-${suffix.slice(0, 8)}`)
      await setup.getByLabel('Curso').first().fill(`Curso E2E ${suffix}`)
      await setup.getByLabel('Descripción').fill('Curso creado desde el flujo administrativo verificable.')
      await setup.getByRole('button', { name: 'Crear curso' }).click()
      await acknowledge(page, 'Curso creado')

      const courseName = `Curso E2E ${suffix}`
      const courseSelect = setup.getByRole('combobox', { name: 'Curso', exact: true })
      await selectNamedOption(courseSelect, courseName)
      const offeringSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '3. Oferta del curso', exact: true }) })
      await offeringSection.getByLabel('Nombre').fill(`Oferta E2E ${suffix}`)
      await offeringSection.getByLabel('Descripción').fill('Oferta gratuita para comprobar la cadena configurada.')
      await offeringSection.getByLabel('Precio').fill('0')
      await offeringSection.getByLabel('Sesiones').fill('1')
      await offeringSection.getByLabel('Capacidad').fill('1')
      await offeringSection.getByLabel('Horario visible').fill('Prueba local')
      await offeringSection.getByRole('button', { name: 'Crear oferta' }).click()
      await acknowledge(page, 'Oferta creada')

      const offeringName = `Oferta E2E ${suffix}`
      const offeringSelect = offeringSection.getByRole('combobox', { name: 'Oferta', exact: true })
      await selectNamedOption(offeringSelect, offeringName)
      const enrollmentSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '4. Matrículas de la oferta', exact: true }) })
      await selectNamedOption(enrollmentSection.getByRole('combobox', { name: 'Alumno', exact: true }), studentName)
      await enrollmentSection.getByRole('button', { name: 'Registrar matrícula' }).click()
      await acknowledge(page, 'Matrícula registrada')
      await expect(enrollmentSection).toContainText(studentName)
      await expect(enrollmentSection).toContainText('ACTIVE')

      const classroomSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '5. Sesión de aula y videoconferencia', exact: true }) })
      await classroomSection.getByRole('button', { name: 'Programar aula virtual' }).click()
      await acknowledge(page, 'Aula programada')
      await expect(classroomSection.getByRole('heading', { name: 'Calendario de sesiones', exact: true })).toBeVisible()
      await classroomSection.getByRole('button', { name: 'Gestionar sesión' }).click()
      await expect(classroomSection.getByRole('button', { name: 'Sesión seleccionada' })).toBeVisible()
      await expect(classroomSection.getByText('Jitsi estará disponible cuando el aula se abra.')).toBeVisible()

      const attendanceSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '5. Apertura y asistencia', exact: true }) })
      await attendanceSection.getByRole('combobox', { name: 'Sesión', exact: true }).selectOption({ index: 1 })
      await attendanceSection.getByRole('button', { name: 'Abrir aula' }).click()
      await acknowledge(page, 'Aula abierta')
      const jitsiLink = classroomSection.getByRole('link', { name: 'Abrir en Jitsi' })
      await expect(jitsiLink).toHaveAttribute('href', /^https:\/\/jitsi2\.lexonlms\.com\//)

      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText(academyName, { exact: true })).toBeVisible()
      await expect(studentPage.getByRole('heading', { name: courseName, exact: true }).last()).toBeVisible()
      await expect(studentPage.getByText(offeringName, { exact: false }).first()).toBeVisible()
      await expect(studentPage.getByText('Sesiones disponibles: 1', { exact: false })).toBeVisible()
      await expect(studentPage.getByRole('heading', { name: 'Calendario de sesiones', exact: true })).toBeVisible()
      await expect(studentPage.getByText('Estado: Open.', { exact: false })).toBeVisible()
      await dismissFeedbackIfPresent(studentPage)
      await studentPage.getByRole('button', { name: 'Registrar ingreso' }).click()
      await acknowledge(studentPage, 'Ingreso registrado')
      await expect(studentPage.getByRole('link', { name: 'Entrar al aula' })).toHaveAttribute('href', /^https:\/\/jitsi2\.lexonlms\.com\//)


    } finally {
      await studentContext.close()
    }
  })

  test('un alumno envía un pago manual y el administrador activa su matrícula', async ({ page, browser }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const academyName = `Academia Pago E2E ${suffix}`
    const courseName = `Curso Pago E2E ${suffix}`
    const offeringName = `Oferta Pago E2E ${suffix}`
    const studentName = `Alumno Pago E2E ${suffix}`
    const studentContext = await browser.newContext()
    const studentPage = await studentContext.newPage()

    try {
      await studentPage.goto('/registro', { waitUntil: 'networkidle' })
      await studentPage.getByLabel('Nombre visible').fill(studentName)
      await studentPage.getByLabel('Correo electrónico').fill(`alumno-pago-${suffix}@local.test`)
      await studentPage.getByLabel('Contraseña').fill('E2e123!!')
      await studentPage.getByRole('button', { name: /crear cuenta/i }).click()
      await expect(studentPage).toHaveURL(/\/inicio$/)

      await page.goto('/login', { waitUntil: 'networkidle' })
      await page.getByLabel('Correo electrónico').fill(adminEmail!)
      await page.getByLabel('Contraseña').fill(adminPassword!)
      await page.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(page).toHaveURL(/\/inicio$/)

      await page.goto('/admin/academias', { waitUntil: 'networkidle' })
      await page.getByRole('button', { name: 'Nueva academia' }).click()
      await page.getByRole('textbox', { name: 'Nombre', exact: true }).fill(academyName)
      await page.getByLabel('Descripción').fill('Academia temporal para validar cobro manual.')
      await page.getByLabel('Correo institucional').fill(`pago-${suffix}@local.test`)
      await page.getByLabel('Nombres').fill('Administración')
      await page.getByLabel('Apellidos').fill('Cobranza')
      await page.getByRole('button', { name: 'Crear academia' }).click()
      await acknowledge(page, 'Academia creada')

      await page.goto('/admin/aula-virtual', { waitUntil: 'networkidle' })
      const setup = page.locator('section').filter({ has: page.getByRole('heading', { name: '1. Academia y curso', exact: true }) })
      await selectNamedOption(setup.getByRole('combobox', { name: 'Academia', exact: true }), academyName)
      await setup.getByLabel('Código').fill(`PAY-${suffix.slice(0, 8)}`)
      await setup.getByLabel('Curso').first().fill(courseName)
      await setup.getByLabel('Descripción').fill('Curso con una oferta de pago para verificar la revisión manual.')
      await setup.getByRole('button', { name: 'Crear curso' }).click()
      await acknowledge(page, 'Curso creado')

      await selectNamedOption(setup.getByRole('combobox', { name: 'Curso', exact: true }), courseName)
      const offeringSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '3. Oferta del curso', exact: true }) })
      await offeringSection.getByLabel('Nombre').fill(offeringName)
      await offeringSection.getByLabel('Descripción').fill('Oferta pública de pago para la prueba de cobranzas.')
      await offeringSection.getByLabel('Precio').fill('25.50')
      await offeringSection.getByLabel('Sesiones').fill('1')
      await offeringSection.getByLabel('Capacidad').fill('1')
      await offeringSection.getByLabel('Horario visible').fill('Prueba de pago local')
      await offeringSection.getByRole('button', { name: 'Crear oferta' }).click()
      await acknowledge(page, 'Oferta creada')
      await selectNamedOption(offeringSection.getByRole('combobox', { name: 'Oferta', exact: true }), offeringName)
      await offeringSection.getByRole('button', { name: 'Publicar oferta' }).click()
      await acknowledge(page, 'Oferta publicada')

      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      const catalogCard = studentPage.locator('article').filter({ hasText: offeringName })
      await expect(catalogCard).toContainText('S/ 25.50')
      await catalogCard.getByRole('button', { name: 'Inscribirme' }).click()
      await acknowledge(studentPage, 'Matrícula registrada')

      await studentPage.goto('/pagos', { waitUntil: 'networkidle' })
      await expect(studentPage.getByRole('heading', { name: 'Pagos de academias', exact: true })).toBeVisible()
      await expect(studentPage.getByText(offeringName, { exact: true })).toBeVisible()
      await studentPage.getByLabel('Referencia de operación').fill(`REF-${suffix}`)
      await studentPage.getByRole('button', { name: 'Enviar referencia de pago' }).click()
      await acknowledge(studentPage, 'Referencia enviada')

      await page.goto('/admin/pagos', { waitUntil: 'networkidle' })
      await expect(page.getByText(studentName, { exact: true })).toBeVisible()
      await expect(page.getByText(offeringName, { exact: true })).toBeVisible()
      await page.getByRole('row', { name: new RegExp(studentName) }).getByRole('button', { name: 'Ver', exact: true }).click()
      const paymentDetail = page.locator('aside.record-drawer')
      await expect(paymentDetail).toContainText(`REF-${suffix}`)
      await paymentDetail.getByLabel('Nota de revisión').fill('Referencia pendiente de corrección para la prueba local.')
      await paymentDetail.getByRole('button', { name: 'Observar pago' }).click()
      await acknowledge(page, 'Pago observado')

      await studentPage.goto('/pagos', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText('Observación: Referencia pendiente de corrección para la prueba local.', { exact: false })).toBeVisible()
      const correctedReference = `REF-CORREGIDA-${suffix}`
      await studentPage.getByLabel('Referencia de operación').fill(correctedReference)
      await studentPage.getByRole('button', { name: 'Reenviar referencia' }).click()
      await acknowledge(studentPage, 'Referencia enviada')

      await page.goto('/admin/pagos', { waitUntil: 'networkidle' })
      await page.getByRole('row', { name: new RegExp(studentName) }).getByRole('button', { name: 'Ver', exact: true }).click()
      await expect(paymentDetail).toContainText(correctedReference)
      await paymentDetail.getByRole('button', { name: 'Aprobar y activar' }).click()
      await acknowledge(page, 'Pago aprobado')

      await studentPage.goto('/pagos', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText('Pago aprobado.', { exact: false })).toBeVisible()
      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      await expect(studentPage.getByRole('heading', { name: courseName, exact: true }).last()).toBeVisible()
      await expect(studentPage.getByText('Sesiones disponibles: 1', { exact: false })).toBeVisible()
    } finally {
      await studentContext.close()
    }
  })

  test('una suscripción queda pendiente de proveedor y es visible en cobranzas', async ({ page, browser }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const academyName = `Academia Suscripción E2E ${suffix}`
    const courseName = `Curso Suscripción E2E ${suffix}`
    const offeringName = `Oferta Suscripción E2E ${suffix}`
    const studentName = `Alumno Suscripción E2E ${suffix}`
    const studentContext = await browser.newContext()
    const studentPage = await studentContext.newPage()

    try {
      await studentPage.goto('/registro', { waitUntil: 'networkidle' })
      await studentPage.getByLabel('Nombre visible').fill(studentName)
      await studentPage.getByLabel('Correo electrónico').fill(`alumno-suscripcion-${suffix}@local.test`)
      await studentPage.getByLabel('Contraseña').fill('E2e123!!')
      await studentPage.getByRole('button', { name: /crear cuenta/i }).click()
      await expect(studentPage).toHaveURL(/\/inicio$/)

      await page.goto('/login', { waitUntil: 'networkidle' })
      await page.getByLabel('Correo electrónico').fill(adminEmail!)
      await page.getByLabel('Contraseña').fill(adminPassword!)
      await page.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(page).toHaveURL(/\/inicio$/)

      await page.goto('/admin/academias', { waitUntil: 'networkidle' })
      await page.getByRole('button', { name: 'Nueva academia' }).click()
      await page.getByRole('textbox', { name: 'Nombre', exact: true }).fill(academyName)
      await page.getByLabel('Descripción').fill('Academia temporal para validar suscripciones sin proveedor.')
      await page.getByLabel('Correo institucional').fill(`suscripcion-${suffix}@local.test`)
      await page.getByLabel('Nombres').fill('Administración')
      await page.getByLabel('Apellidos').fill('Suscripción')
      await page.getByRole('button', { name: 'Crear academia' }).click()
      await acknowledge(page, 'Academia creada')

      await page.goto('/admin/aula-virtual', { waitUntil: 'networkidle' })
      const setup = page.locator('section').filter({ has: page.getByRole('heading', { name: '1. Academia y curso', exact: true }) })
      await selectNamedOption(setup.getByRole('combobox', { name: 'Academia', exact: true }), academyName)
      await setup.getByLabel('Código').fill(`SUB-${suffix.slice(0, 8)}`)
      await setup.getByLabel('Curso').first().fill(courseName)
      await setup.getByLabel('Descripción').fill('Curso recurrente verificable desde el navegador local.')
      await setup.getByRole('button', { name: 'Crear curso' }).click()
      await acknowledge(page, 'Curso creado')

      await selectNamedOption(setup.getByRole('combobox', { name: 'Curso', exact: true }), courseName)
      const offeringSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '3. Oferta del curso', exact: true }) })
      await offeringSection.getByLabel('Nombre').fill(offeringName)
      await offeringSection.getByLabel('Descripción').fill('Oferta recurrente cuya autorización requiere proveedor aprobado.')
      await offeringSection.getByLabel('Precio').fill('39.90')
      await offeringSection.getByLabel('Sesiones').fill('1')
      await offeringSection.getByLabel('Capacidad').fill('1')
      await offeringSection.getByLabel('Horario visible').fill('Prueba de suscripción local')
      await offeringSection.getByLabel('Modalidad de pago').selectOption('Subscription')
      await offeringSection.getByLabel('Cada').fill('1')
      await offeringSection.getByRole('button', { name: 'Crear oferta' }).click()
      await acknowledge(page, 'Oferta creada')
      await selectNamedOption(offeringSection.getByRole('combobox', { name: 'Oferta', exact: true }), offeringName)
      await offeringSection.getByRole('button', { name: 'Publicar oferta' }).click()
      await acknowledge(page, 'Oferta publicada')

      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      const catalogCard = studentPage.locator('article').filter({ hasText: offeringName })
      await expect(catalogCard).toContainText('S/ 39.90')
      await catalogCard.getByRole('button', { name: 'Inscribirme' }).click()
      await acknowledge(studentPage, 'Matrícula registrada')

      await studentPage.goto('/pagos', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText('Suscripción cada 1 mes(es). Estado:')).toBeVisible()
      await expect(studentPage.getByText('El cobro no se iniciará hasta que el negocio apruebe y configure el proveedor de pagos.')).toBeVisible()
      await expect(studentPage.getByLabel('Referencia de operación')).toHaveCount(0)

      await page.goto('/admin/pagos', { waitUntil: 'networkidle' })
      await page.getByPlaceholder('Alumno, academia, oferta o referencia').fill(studentName)
      const subscriptionRow = page.getByRole('row', { name: new RegExp(studentName) })
      await expect(subscriptionRow).toContainText('PendingProvider')
      await subscriptionRow.getByRole('button', { name: 'Ver', exact: true }).click()
      const subscriptionDetail = page.locator('aside.record-drawer')
      await expect(subscriptionDetail).toContainText('Operación pendiente')
      await expect(subscriptionDetail).toContainText('webhooks firmados')
    } finally {
      await studentContext.close()
    }
  })

  test('un administrador asigna un ejercicio con rúbrica y devuelve la revisión al alumno', async ({ page, browser }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const topicName = `Tema Aula E2E ${suffix}`
    const puzzleName = `Ejercicio Aula E2E ${suffix}`
    const academyName = `Academia Tarea E2E ${suffix}`
    const courseName = `Curso Tarea E2E ${suffix}`
    const offeringName = `Oferta Tarea E2E ${suffix}`
    const studentName = `Alumno Tarea E2E ${suffix}`
    const rubricName = 'Argumentación de la respuesta'
    const teacherFeedback = 'Revisa la secuencia y vuelve a justificar tu respuesta.'
    const studentContext = await browser.newContext()
    const studentPage = await studentContext.newPage()

    try {
      await studentPage.goto('/registro', { waitUntil: 'networkidle' })
      await studentPage.getByLabel('Nombre visible').fill(studentName)
      await studentPage.getByLabel('Correo electrónico').fill(`alumno-tarea-${suffix}@local.test`)
      await studentPage.getByLabel('Contraseña').fill('E2e123!!')
      await studentPage.getByRole('button', { name: /crear cuenta/i }).click()
      await expect(studentPage).toHaveURL(/\/inicio$/)

      await page.goto('/login', { waitUntil: 'networkidle' })
      await page.getByLabel('Correo electrónico').fill(adminEmail!)
      await page.getByLabel('Contraseña').fill(adminPassword!)
      await page.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(page).toHaveURL(/\/inicio$/)

      await page.goto('/admin/entrenamiento', { waitUntil: 'networkidle' })
      await page.getByRole('button', { name: 'Nuevo Temas de ejercicios' }).click()
      await page.getByLabel('Código').fill(`TOP-${suffix.slice(0, 8)}`)
      await page.getByLabel('Nombre').fill(topicName)
      await page.getByLabel('Descripción').fill('Tema creado para validar tareas y rúbricas desde el Backoffice.')
      await page.getByRole('button', { name: 'Guardar Temas de ejercicios' }).click()
      await acknowledge(page, 'Registro guardado')

      await page.getByPlaceholder('Código, nombre o detalle').fill(topicName)
      const topicRow = page.getByRole('row', { name: new RegExp(topicName) })
      await topicRow.getByRole('button', { name: 'Gestionar hijos' }).click()
      await expect(page.getByRole('heading', { name: 'Registros: Ejercicios', exact: true })).toBeVisible()
      await page.getByLabel('Código').fill(`PUZ-${suffix.slice(0, 8)}`)
      await page.getByLabel('Nombre').fill(puzzleName)
      await page.getByLabel('Descripción').fill('Ejercicio reproducible para el flujo de aula.')
      await page.getByLabel('PGN').fill('1. e4')
      await page.getByLabel('Movimiento inicial').fill('e4')
      await page.getByLabel('Movimiento final').fill('e5')
      await page.getByLabel('Modo').fill('Normal')
      await page.getByRole('button', { name: 'Guardar Ejercicios' }).click()
      await acknowledge(page, 'Registro guardado')

      await page.goto('/admin/academias', { waitUntil: 'networkidle' })
      await page.getByRole('button', { name: 'Nueva academia' }).click()
      await page.getByRole('textbox', { name: 'Nombre', exact: true }).fill(academyName)
      await page.getByLabel('Descripción').fill('Academia temporal para validar tareas y revisión docente.')
      await page.getByLabel('Correo institucional').fill(`tarea-${suffix}@local.test`)
      await page.getByLabel('Nombres').fill('Administración')
      await page.getByLabel('Apellidos').fill('Aula')
      await page.getByRole('button', { name: 'Crear academia' }).click()
      await acknowledge(page, 'Academia creada')

      await page.goto('/admin/aula-virtual', { waitUntil: 'networkidle' })
      const setup = page.locator('section').filter({ has: page.getByRole('heading', { name: '1. Academia y curso', exact: true }) })
      await selectNamedOption(setup.getByRole('combobox', { name: 'Academia', exact: true }), academyName)
      await setup.getByLabel('Código').fill(`TASK-${suffix.slice(0, 8)}`)
      await setup.getByLabel('Curso').first().fill(courseName)
      await setup.getByLabel('Descripción').fill('Curso de validación de ejercicio asignado.')
      await setup.getByRole('button', { name: 'Crear curso' }).click()
      await acknowledge(page, 'Curso creado')

      await selectNamedOption(setup.getByRole('combobox', { name: 'Curso', exact: true }), courseName)
      const offeringSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '3. Oferta del curso', exact: true }) })
      await offeringSection.getByLabel('Nombre').fill(offeringName)
      await offeringSection.getByLabel('Descripción').fill('Oferta gratuita que activa la matrícula del alumno de prueba.')
      await offeringSection.getByLabel('Precio').fill('0')
      await offeringSection.getByLabel('Sesiones').fill('1')
      await offeringSection.getByLabel('Capacidad').fill('1')
      await offeringSection.getByLabel('Horario visible').fill('Prueba local de tareas')
      await offeringSection.getByRole('button', { name: 'Crear oferta' }).click()
      await acknowledge(page, 'Oferta creada')
      await selectNamedOption(offeringSection.getByRole('combobox', { name: 'Oferta', exact: true }), offeringName)

      const enrollmentSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '4. Matrículas de la oferta', exact: true }) })
      await selectNamedOption(enrollmentSection.getByRole('combobox', { name: 'Alumno', exact: true }), studentName)
      await enrollmentSection.getByRole('button', { name: 'Registrar matrícula' }).click()
      await acknowledge(page, 'Matrícula registrada')

      const classroomSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '5. Sesión de aula y videoconferencia', exact: true }) })
      await classroomSection.getByRole('button', { name: 'Programar aula virtual' }).click()
      await acknowledge(page, 'Aula programada')
      const attendanceSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '5. Apertura y asistencia', exact: true }) })
      await attendanceSection.getByRole('combobox', { name: 'Sesión', exact: true }).selectOption({ index: 1 })
      await attendanceSection.getByRole('button', { name: 'Abrir aula' }).click()
      await acknowledge(page, 'Aula abierta')

      const assignmentSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '6. Ejercicios asignados', exact: true }) })
      await selectNamedOption(assignmentSection.getByRole('combobox', { name: 'Ejercicio', exact: true }), puzzleName)
      await assignmentSection.getByLabel('Máx. intentos').fill('2')
      await assignmentSection.getByLabel('Puntaje correcto').fill('10')
      await assignmentSection.getByLabel('Puntaje incorrecto').fill('0')
      await assignmentSection.getByLabel('Instrucciones para el alumno').fill('Explica brevemente por qué elegiste la respuesta.')
      await assignmentSection.getByRole('button', { name: 'Agregar criterio' }).click()
      await assignmentSection.getByPlaceholder('Criterio').fill(rubricName)
      await assignmentSection.getByPlaceholder('Puntaje').fill('10')
      await assignmentSection.getByPlaceholder('Descripción pedagógica').fill('Valida la explicación del alumno.')
      await assignmentSection.getByRole('button', { name: 'Asignar ejercicio' }).click()
      await acknowledge(page, 'Ejercicio asignado')
      await expect(assignmentSection).toContainText(puzzleName)
      await expect(assignmentSection).toContainText(rubricName)

      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText(puzzleName, { exact: true })).toBeVisible()
      await expect(studentPage.getByText('Explica brevemente por qué elegiste la respuesta.', { exact: false })).toBeVisible()
      await studentPage.getByLabel(`Respuesta para ${puzzleName}`).fill('respuesta no correcta')
      await studentPage.getByRole('button', { name: 'Enviar intento' }).click()
      await acknowledge(studentPage, 'Intento registrado')

      await assignmentSection.getByRole('button', { name: 'Ver resultados' }).click()
      await expect(assignmentSection).toContainText(studentName)
      await assignmentSection.getByLabel('Comentario para el alumno').fill(teacherFeedback)
      await assignmentSection.getByRole('group', { name: new RegExp(rubricName) }).getByLabel('Puntaje').fill('10')
      await assignmentSection.getByRole('button', { name: 'Guardar revisión' }).click()
      await acknowledge(page, 'Revisión guardada')

      await studentPage.goto('/academias', { waitUntil: 'networkidle' })
      await expect(studentPage.getByText(`Comentario del docente: ${teacherFeedback}`, { exact: false })).toBeVisible()
      await expect(studentPage.getByText('Revisión docente por criterio', { exact: true })).toBeVisible()
      await expect(studentPage.getByText(`${rubricName}: 10/10`, { exact: false })).toBeVisible()
    } finally {
      await studentContext.close()
    }
  })

  test('un docente con rol explícito abre su aula, registra asistencia y envía un mensaje', async ({ page, browser }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const academyName = `Academia Docente E2E ${suffix}`
    const courseName = `Curso Docente E2E ${suffix}`
    const offeringName = `Oferta Docente E2E ${suffix}`
    const teacherName = `Docente E2E ${suffix}`
    const teacherEmail = `docente-${suffix}@local.test`
    const studentName = `Alumno Docente E2E ${suffix}`
    const classroomMessage = `Mensaje docente ${suffix}`
    const teacherContext = await browser.newContext()
    const teacherPage = await teacherContext.newPage()

    try {
      const teacherRegistration = await page.request.post('/api/v1/auth/register', { data: { displayName: teacherName, email: teacherEmail, password: 'E2e123!!' } })
      expect(teacherRegistration.ok()).toBe(true)
      const studentRegistration = await page.request.post('/api/v1/auth/register', { data: { displayName: studentName, email: `alumno-docente-${suffix}@local.test`, password: 'E2e123!!' } })
      expect(studentRegistration.ok()).toBe(true)

      await page.goto('/login', { waitUntil: 'networkidle' })
      await page.getByLabel('Correo electrónico').fill(adminEmail!)
      await page.getByLabel('Contraseña').fill(adminPassword!)
      await page.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(page).toHaveURL(/\/inicio$/)

      await page.goto('/admin/usuarios', { waitUntil: 'domcontentloaded' })
      await page.getByPlaceholder('Nombre, correo o rol').fill(teacherEmail)
      const teacherRow = page.locator('tr', { has: page.getByText(teacherEmail, { exact: true }) })
      await teacherRow.getByRole('button', { name: 'Ver detalle' }).click()
      await page.getByRole('checkbox', { name: 'Teacher' }).check()
      await page.getByRole('button', { name: 'Guardar roles' }).click()
      await acknowledge(page, 'Roles actualizados')

      await page.goto('/admin/academias', { waitUntil: 'domcontentloaded' })
      await page.getByRole('button', { name: 'Nueva academia' }).click()
      await page.getByRole('textbox', { name: 'Nombre', exact: true }).fill(academyName)
      await page.getByLabel('Descripción').fill('Academia temporal para validar operación docente independiente.')
      await page.getByLabel('Correo institucional').fill(`docencia-${suffix}@local.test`)
      await page.getByLabel('Nombres').fill('Administración')
      await page.getByLabel('Apellidos').fill('Docencia')
      await page.getByRole('button', { name: 'Crear academia' }).click()
      await acknowledge(page, 'Academia creada')

      await page.goto('/admin/aula-virtual', { waitUntil: 'domcontentloaded' })
      const setup = page.locator('section').filter({ has: page.getByRole('heading', { name: '1. Academia y curso', exact: true }) })
      await selectNamedOption(setup.getByRole('combobox', { name: 'Academia', exact: true }), academyName)
      await setup.getByLabel('Código').fill(`TEACH-${suffix.slice(0, 8)}`)
      await setup.getByLabel('Curso').first().fill(courseName)
      await setup.getByLabel('Descripción').fill('Curso de comprobación para docente asignado.')
      await setup.getByRole('button', { name: 'Crear curso' }).click()
      await acknowledge(page, 'Curso creado')

      await selectNamedOption(setup.getByRole('combobox', { name: 'Curso', exact: true }), courseName)
      const offeringSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '3. Oferta del curso', exact: true }) })
      await selectNamedOption(offeringSection.getByRole('combobox', { name: 'Docente', exact: true }), teacherName)
      await offeringSection.getByLabel('Nombre').fill(offeringName)
      await offeringSection.getByLabel('Descripción').fill('Oferta con docente configurado mediante rol explícito.')
      await offeringSection.getByLabel('Precio').fill('0')
      await offeringSection.getByLabel('Sesiones').fill('1')
      await offeringSection.getByLabel('Capacidad').fill('1')
      await offeringSection.getByLabel('Horario visible').fill('Prueba local de docente')
      await offeringSection.getByRole('button', { name: 'Crear oferta' }).click()
      await acknowledge(page, 'Oferta creada')
      await selectNamedOption(offeringSection.getByRole('combobox', { name: 'Oferta', exact: true }), offeringName)

      const enrollmentSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '4. Matrículas de la oferta', exact: true }) })
      await selectNamedOption(enrollmentSection.getByRole('combobox', { name: 'Alumno', exact: true }), studentName)
      await enrollmentSection.getByRole('button', { name: 'Registrar matrícula' }).click()
      await acknowledge(page, 'Matrícula registrada')

      const classroomSection = page.locator('section').filter({ has: page.getByRole('heading', { name: '5. Sesión de aula y videoconferencia', exact: true }) })
      await classroomSection.getByRole('button', { name: 'Programar aula virtual' }).click()
      await acknowledge(page, 'Aula programada')

      await teacherPage.goto('/login', { waitUntil: 'domcontentloaded' })
      await teacherPage.getByLabel('Correo electrónico').fill(teacherEmail)
      await teacherPage.getByLabel('Contraseña').fill('E2e123!!')
      await teacherPage.getByRole('button', { name: /iniciar sesión/i }).click()
      await expect(teacherPage).toHaveURL(/\/inicio$/)
      await teacherPage.goto('/docente', { waitUntil: 'domcontentloaded' })
      await expect(teacherPage.getByRole('heading', { name: 'Mis aulas asignadas', exact: true })).toBeVisible()
      const teacherClassroom = teacherPage.locator('article').filter({ hasText: offeringName })
      await expect(teacherClassroom).toContainText(academyName)
      await teacherClassroom.getByRole('button', { name: 'Abrir aula' }).click()
      await acknowledge(teacherPage, 'Aula abierta')
      await teacherClassroom.getByRole('button', { name: 'Asistencia' }).click()
      await expect(teacherClassroom).toContainText(studentName)
      await teacherClassroom.getByRole('button', { name: 'Marcar presente' }).click()
      await acknowledge(teacherPage, 'Asistencia registrada')
      await teacherClassroom.getByRole('button', { name: 'Chat' }).click()
      await teacherClassroom.getByPlaceholder('Escribe un mensaje para tus alumnos').fill(classroomMessage)
      await teacherClassroom.getByRole('button', { name: 'Enviar' }).click()
      await acknowledge(teacherPage, 'Mensaje enviado')
      await expect(teacherClassroom.getByText(classroomMessage, { exact: true })).toBeVisible()
    } finally {
      await teacherContext.close()
    }
  })
})
