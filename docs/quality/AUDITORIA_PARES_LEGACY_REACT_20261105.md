# Auditoría de pares visuales: legacy → ChessAI

Fecha: 2026-11-05  
Estado: inventario de referencia completo; **no certifica paridad visual ni funcional**.

## Método y límites

- Se leyeron, sin modificarlos, los 23 templates `Chess*.xml`, sus hojas CSS/LESS y el constructor compartido `ChessGlobal.js` de `D:\EVOLVER\chess.desa.evolverapps.com`.
- Se observaron por GET anónimo `ChessLandingPlay` y la sala React. No se inició sesión, no se enviaron formularios, no se crearon registros y no se escribieron archivos ni datos de legacy.
- Se compararon la declaración de ruta, el modo de cabecera, las familias CSS y los puntos responsive declarados. La comparación pixel a pixel de contenido autenticado queda pendiente de fixture/captura autorizada por rol; no se infieren resultados desde código estático.

## Contrato común de cabecera confirmado en legacy

| Variante | Legacy | Opciones/acciones | React objetivo |
|---|---|---|---|
| Pública (`landing`) | fija; marca, menú centrado y acceso | `Juega`, `Aprende`, `Enseña`, `Torneos`; `Iniciar sesión`, `Registrarse` | `/` y cualquier ruta sin sesión |
| Identidad (`auth`) | fija; marca y control `Volver` | sin menú público ni selector de usuario | `/login`, `/registro`, recuperación |
| Aplicación (`app`) | sticky; marca, menú y selector a la derecha | `Jugar`, `Entrenar`, `Aprender`, `Academias`; `Mi Perfil`, `Pagos`, `Suscripciones`, `Mensajes`, salir | sólo rutas con sesión |

`ChessGlobal.less` declara 64rem (1024px) para el paso a menú hamburguesa y reglas adicionales entre 760–1007px y <=640px. La cabecera React usa la misma separación de variantes y el punto principal <=820px aún debe verificarse contra capturas aprobadas: no se marca equivalente.

## Matriz completa de templates legacy

| Template legacy | Par/alcance React | Estado de contenido y CSS | Próxima evidencia necesaria |
|---|---|---|---|
| `ChessLandingPlay` | `/` · `LandingPage` | Par directo; estructura editorial y CSS dedicado `LegacyLandingPlay.css`. Encabezado público corregido. | Capturas 320, 768, 1024 y escritorio; QA visual de CTAs/anclas. |
| `ChessLogin` | `/login` · `LoginPage` | Par directo de identidad; cabecera `auth` corregida. Formularios y composición no equivalentes aún. | Captura anónima por breakpoint y decisión de social/consentimiento. |
| `ChessRegister` | `/registro` · `RegisterPage` | Par directo de identidad; cabecera `auth` corregida. | Captura anónima, política legal y QA de errores. |
| `ChessInicio` | `/inicio` · `HomePage` | Jerarquía inicial reconstruida desde XML/CSS legacy: título, tres accesos, academia, destacados y transmisión segura vacía. Pendiente comparación visual autenticada y datos por rol. | Cuenta de prueba/captura saneada de inicio por rol y catálogo de academias, destacados y transmisiones. |
| `Training` | `/entrenar` · `TrainingPage` | Hub inicial reconstruido: cabecera, herramientas, tres modos y activación previa. Pendiente comparación visual autenticada, modales de configuración y evidencia de records. | Cuenta de prueba/captura saneada por rol con récords y configuraciones activas. |
| `ChessJugar` | `/jugar` · `GamePage` | Portada inicial reconstruida desde template/CSS: título, subtítulos, dos tarjetas, insignias, iconos, paleta y respuesta una/dos columnas. Las operaciones modernas quedan tras las dos acciones. | Fixture de jugador para contraste pixel a pixel de cabecera/selectores y estados de acción. |
| `ChessBattle` | `/jugar/batalla` · `BattlePage` | La primera carga ya tiene par directo: modal Crear juego sobre tablero atenuado, con pestañas, variante, ritmos y acciones. Creación/juego efectivo aún no es paridad aceptada. | Fixture de Battle, reglas aprobadas y capturas de estados. |
| `ChessBoardTest` | `/jugar/practica` · `PracticeGamePage` | Par parcial: tablero local moderno, no la prueba legacy. | Posición/FEN aprobada y comparación visual/teclado. |
| `ChessBoardEloTest` | Sin par directo | No se debe redirigir ni retirar por inferencia. | Decisión Producto/QA sobre conservar, reemplazar o retirar. |
| `ChessBoardEloTestExterno` | Sin par directo | Sin par implementado. | Decisión Producto/QA y evidencia de uso. |
| `ChessCreateTournament` | `/admin/torneos` + catálogo | Correspondencia administrativa parcial, no visual. | Rol administrador y fixture de creación no mutable para comparación. |
| `ChessInfoTournament` | `/torneos/:tournamentId` · `TournamentDetailsPage` | Par de detalle candidato. | Fixture de torneo público, rondas y clasificación. |
| `ChessListTournament` | `/jugar` y `/ranking` | El legacy concentra descubrimiento; React lo divide. Diferencia abierta. | Decisión Producto/UX y capturas de filtro/lista. |
| `ChessAcademia` | `/academias` · `AcademyPage` | Par público parcial; la ficha, curso, grupo y aula no están validados visualmente. | Academia/cursos de fixture por visitante/alumno/docente. |
| `ChessMisAcademias` | `/academias` · `AcademyPage` | React concentra catálogo y mis academias; diferencia de arquitectura abierta. | Fixture con membresías y decisión Producto/UX. |
| `ChessGrupo` | `/academias`, `/docente` | Parcial: grupo/aula se distribuye entre dos rutas. | Fixture de grupo, docente/alumno y captura de aula. |
| `ChessPayments` | `/pagos` · `PaymentsPage` | Par parcial; proveedor no se implementa sin decisión aprobada. | Política de pagos, sandbox posterior y fixture de cobro. |
| `ChessPaymentRef` | `/pagos` · `PaymentsPage` | Par parcial de referencia de pago. | Fixture de referencia y estados aprobados. |
| `ChessPaymentApprov` | `/admin/pagos` · `AdminPaymentsPage` | Par administrativo parcial. | Rol operador y casos aprobado/rechazado. |
| `ChessPaymentTest` | Sin par directo | No se replica una pantalla de prueba legacy sin decisión. | Disposición formal de Producto/Seguridad. |
| `ChessSubscriptions` | `/pagos` · `PaymentsPage` | Parcial; cobro recurrente queda fuera hasta proveedor aprobado. | Proveedor, webhook firmado y fixture seguro. |
| `ChessProfile` | `/perfil` · `ProfilePage` | Par directo de dominio, no validado visualmente. | Fixture de perfil y capturas de edición/errores. |
| `ChessLandingTrain` | `/entrenar`, `/academias` | Legacy es landing de enseñanza y React divide intención. | Decisión `CON-014` Producto/QA/UX. |
| `ChessLandingLearn` | `/entrenar`, `/estudios` | Legacy concentra aprendizaje y React lo divide. | Decisión `CON-014` Producto/QA/UX. |

## Diferencias reales encontradas y tratadas en este corte

1. **Cabecera de visitante fuera del landing:** ChessAI aplicaba apariencia `app`; legacy define una sola apariencia pública `landing`. Corregido en `PublicLayout`: toda ruta sin sesión y no identidad usa `cf-header-landing` con las cuatro opciones públicas y acciones de acceso.
2. **Volver de identidad:** ChessAI añadía un icono inexistente en el control legacy. Corregido a texto `Volver`.
3. **Pie sintético de aplicación:** ChessAI agregaba un pie común en todas las rutas no landing; los templates de aplicación auditados no lo declaran. Retirado.
4. **Responsive por página:** legacy no tiene un único responsive genérico: landing, inicio, juego, academia, mis academias e identidad declaran breakpoints propios. ChessAI aún no tiene evidencia de equivalencia por cada par y viewport; sigue pendiente, no corregido por una regla global.

## Orden de implementación visual verificable

1. Shell y landing pública: 320, 768, 1024, 1440.
2. Identidad: login, registro y recuperación, sin ejecutar envíos.
3. Inicio y juego autenticados con fixture no productivo.
4. Academia/grupo/aula por visitante, alumno y docente.
5. Entrenamiento, estudios, torneos, ranking, perfil y pagos.

Cada corte debe adjuntar capturas de ambos lados, lista de diferencias, cambio React, prueba automatizada cuando aplique y validación responsive. No se asumirá que una coincidencia nominal de ruta demuestra paridad.
