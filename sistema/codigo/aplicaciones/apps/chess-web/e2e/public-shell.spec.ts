import { expect, test } from '@playwright/test'

test.describe('shell público servido por la API', () => {
  test('conserva la landing aprobada y navega al registro', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' })

    await expect(page.getByRole('heading', { level: 1, name: /juega, aprende y compite en ajedrez online/i })).toBeVisible()
    await expect(page.getByRole('link', { name: /jugar ahora/i })).toHaveAttribute('href', '/jugar')
    await expect(page.getByRole('link', { name: /regístrate gratis/i })).toBeVisible()

    await page.getByRole('link', { name: /regístrate gratis/i }).click()
    await expect(page).toHaveURL(/\/registro$/)
    await expect(page.getByRole('heading', { name: 'Crea tu cuenta' })).toBeVisible()
    await expect(page.getByLabel('Nombre visible')).toBeVisible()
    await expect(page.getByLabel('Correo electrónico')).toBeVisible()
    await expect(page.getByLabel('Contraseña')).toBeVisible()
  })

  test('resuelve el deep link de registro como SPA en una carga directa', async ({ page }) => {
    const response = await page.goto('/registro', { waitUntil: 'networkidle' })

    expect(response?.status()).toBe(200)
    await expect(page.getByRole('heading', { name: 'Crea tu cuenta' })).toBeVisible()
    await expect(page.getByRole('button', { name: /crear cuenta/i })).toBeVisible()
  })

  test('registra una cuenta local y restaura la sesión tras recargar', async ({ page }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const displayName = `E2E ${suffix}`

    await page.goto('/registro', { waitUntil: 'networkidle' })
    await page.getByLabel('Nombre visible').fill(displayName)
    await page.getByLabel('Nombre de usuario').fill(`e2e-${suffix}`)
    await page.getByLabel('Correo electrónico').fill(`e2e-${suffix}@local.test`)
    await page.getByLabel('Contraseña').fill('E2E123!!')
    await page.getByRole('checkbox').check()
    await page.getByRole('button', { name: /crear cuenta/i }).click()

    await expect(page).toHaveURL(/\/perfil$/)
    await expect(page.getByRole('heading', { name: `Bienvenido, ${displayName}` })).toBeVisible()

    await page.reload({ waitUntil: 'networkidle' })
    await expect(page.getByRole('heading', { name: `Bienvenido, ${displayName}` })).toBeVisible()
  })

  test('inicia sesión con credenciales válidas y rechaza una contraseña inválida sin revelar la cuenta', async ({ page }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const email = `login-${suffix}@local.test`
    const password = 'E2E123!!'
    await page.goto('/registro', { waitUntil: 'networkidle' })
    await page.getByLabel('Nombre visible').fill(`Login ${suffix}`)
    await page.getByLabel('Nombre de usuario').fill(`login-${suffix}`)
    await page.getByLabel('Correo electrónico').fill(email)
    await page.getByLabel('Contraseña').fill(password)
    await page.getByRole('checkbox').check()
    await page.getByRole('button', { name: /crear cuenta/i }).click()
    await expect(page).toHaveURL(/\/inicio$/)
    await page.goto('/login', { waitUntil: 'networkidle' })
    await page.getByLabel('Correo electrónico').fill(email)
    await page.getByLabel('Contraseña').fill('Incorrecta123!!')
    await page.getByRole('button', { name: /iniciar sesión/i }).click()
    await expect(page.getByRole('alertdialog')).toContainText(/no se pudo iniciar sesión/i)
    await page.getByRole('button', { name: 'Entendido' }).click()
    await page.getByLabel('Contraseña').fill(password)
    await page.getByRole('button', { name: /iniciar sesión/i }).click()
    await expect(page).toHaveURL(/\/inicio$/)
  })

  test('cierra sesión desde el menú global y no la restaura al recargar', async ({ page }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    await page.goto('/registro', { waitUntil: 'networkidle' })
    await page.getByLabel('Nombre visible').fill(`Salida ${suffix}`)
    await page.getByLabel('Nombre de usuario').fill(`salida-${suffix}`)
    await page.getByLabel('Correo electrónico').fill(`salida-${suffix}@local.test`)
    await page.getByLabel('Contraseña').fill('E2E123!!')
    await page.getByRole('checkbox').check()
    await page.getByRole('button', { name: /crear cuenta/i }).click()
    await expect(page).toHaveURL(/\/inicio$/)
    await page.getByRole('button', { name: new RegExp(`Salida ${suffix}`) }).click()
    await page.getByRole('menuitem', { name: 'Cerrar sesión' }).click()
    await expect(page).toHaveURL(/\/$/)
    await expect(page.getByRole('link', { name: 'Iniciar sesión' })).toBeVisible()
    await page.reload({ waitUntil: 'networkidle' })
    await expect(page.getByRole('link', { name: 'Iniciar sesión' })).toBeVisible()
  })

  test('solicita recuperación sin exponer la existencia de la cuenta', async ({ page }) => {
    await page.route('**/api/v1/auth/password-reset-requests', async (route) => {
      expect(route.request().method()).toBe('POST')
      await route.fulfill({ status: 202, contentType: 'application/json', body: '{}' })
    })
    await page.goto('/recuperar-cuenta', { waitUntil: 'networkidle' })
    await page.getByLabel('Correo electrónico').fill('prueba-recuperacion@local.test')
    await page.getByRole('button', { name: /solicitar enlace/i }).click()
    await expect(page.getByRole('alertdialog')).toContainText('Solicitud registrada')
    await expect(page.getByRole('alertdialog')).toContainText('Si la cuenta existe')
  })

  test('explica accesiblemente una contraseña que no cumple la política', async ({ page }) => {
    await page.goto('/registro', { waitUntil: 'networkidle' })
    await page.getByLabel('Nombre visible').fill('Política local')
    await page.getByLabel('Nombre de usuario').fill(`politica-${Date.now()}`)
    await page.getByLabel('Correo electrónico').fill(`politica-${Date.now()}@local.test`)
    await page.getByLabel('Contraseña').fill('Abc')
    await page.getByRole('checkbox').check(); await page.getByRole('button', { name: /crear cuenta/i }).click()
    await expect(page.getByRole('alertdialog')).toContainText('Contraseña no válida')
    await expect(page.getByRole('alertdialog')).toContainText('3 números y 2 símbolos')
  })

  test('cambia la contraseña, cierra la sesión y exige la nueva credencial', async ({ page }) => {
    const suffix = `${Date.now()}-${Math.random().toString(36).slice(2, 8)}`
    const email = `clave-${suffix}@local.test`
    await page.goto('/registro', { waitUntil: 'networkidle' })
    await page.getByLabel('Nombre visible').fill(`Clave ${suffix}`)
    await page.getByLabel('Nombre de usuario').fill(`clave-${suffix}`)
    await page.getByLabel('Correo electrónico').fill(email)
    await page.getByLabel('Contraseña').fill('E2E123!!')
    await page.getByRole('checkbox').check(); await page.getByRole('button', { name: /crear cuenta/i }).click()
    await expect(page).toHaveURL(/\/inicio$/)
    await page.goto('/perfil', { waitUntil: 'networkidle' })
    await expect(page).toHaveURL(/\/perfil$/)
    await page.getByLabel('Contraseña actual').fill('E2E123!!')
    await page.getByRole('textbox', { name: /^Nueva contraseña/ }).fill('NuevaE2E123!!')
    await page.getByLabel('Confirmar nueva contraseña').fill('NuevaE2E123!!')
    await page.getByRole('button', { name: 'Actualizar contraseña' }).click()
    await expect(page).toHaveURL(/\/login$/)
    await page.getByRole('alertdialog').getByRole('button', { name: 'Entendido' }).click()
    await page.getByLabel('Correo electrónico').fill(email); await page.getByRole('textbox', { name: /^Contraseña$/ }).fill('NuevaE2E123!!')
    await page.getByRole('button', { name: /iniciar sesión/i }).click()
    await expect(page).toHaveURL(/\/perfil$/)
  })
})
