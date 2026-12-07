# Auditoría CSS legacy → React

**Corte:** 2026-11-05 · **Estado:** `in-progress` · **Legacy:** sólo lectura.

## Regla de evidencia

Esta auditoría no trata que una ruta devuelva `200`, una hoja CSS exista, o dos
pantallas tengan el mismo nombre como equivalencia visual. Una fila sólo puede
pasar a `verificada` después de comparar su render contra una captura legacy
autorizada por viewport, rol y estado. Los flujos autenticados, los formularios
que envían datos y cualquier acción de juego, pago, aula o administración no se
ejecutan durante esta revisión.

## Fuentes inspeccionadas en sólo lectura

- `XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.less`
  y `.css`: contrato común de cabecera.
- Las 23 familias CSS/LESS de `Chess/*` y las plantillas `Chess*.xml` asociadas.
- `ChessLandingPlay.xml` y `ChessLandingPlay.css`; además de los renders públicos
  de `/wpage/ChessLandingPlay/0`, `/wpage/ChessLogin/0` y
  `/wpage/ChessRegister/0`.
- Router y componentes de `apps/chess-web/src`.

## Contrato de cabecera comprobado

Legacy usa tres variantes de `.cf-unified-header`, que comparten fondo, borde,
z-index y ritmo de marca. El contrato base `app` es `sticky`; sus overrides
`landing` y `auth` son `fixed` con compensación superior del contenido.

| Variante legacy | Uso observable | Aplicación React | Estado de este corte |
| --- | --- | --- | --- |
| `.cf-header-landing` | Landing pública; marca, cuatro opciones y CTA de acceso | `/` | Cabecera fija y contenido compensado; se conservan las cuatro opciones para visitante. |
| `.cf-header-app` | Inicio y módulos autenticados: `Jugar`, `Entrenar`, `Aprender`, `Academias` | `/inicio` y módulos React con sesión | Se reemplazó el menú moderno de seis entradas por las cuatro entradas y destinos del constructor legacy; se aplicó centrado desktop y selector rectangular. |
| `.cf-header-auth` | Login/registro; marca + `Volver` | `/login`, `/registro`, recuperación/reset | Se etiqueta y elimina la navegación pública en favor de `Volver`, conforme al render y CSS legacy observados. La composición del formulario aún no es equivalente. |

## Matriz de superficies

`Estática` significa que se leyó plantilla/CSS; no significa que se haya aceptado
la apariencia. `Bloqueada` identifica el requisito exacto que evita comparación
runtime segura.

| Dominio | Legacy CSS / plantilla | React candidato | Evidencia actual | Resultado |
| --- | --- | --- | --- | --- |
| Landing | `ChessLandingPlay` | `/` | render público + CSS | Composición ya trabajada; pendiente comparación completa desktop/tablet/móvil y estados. |
| Acceso | `ChessLogin` | `/login` | render público + CSS | Cabecera y composición editorial/tarjeta corregidas; proveedor social y estados siguen con brecha observable. |
| Registro | `ChessRegister` | `/registro` | render público + CSS | Cabecera y composición editorial/tarjeta corregidas; consentimiento/proveedor requieren decisión y QA. |
| Recuperación | no se localizó plantilla pública equivalente segura | `/recuperar-cuenta`, `/restablecer-contrasena` | React estática | Sin referencia visual legacy comprobable; requiere ruta/captura autorizada. |
| Inicio | `ChessInicio` | `/inicio` | plantilla/CSS; legacy requiere sesión en observación previa | Bloqueada por fixture de usuario legacy. |
| Selección de juego | `ChessJugar` | `/jugar` | plantilla/CSS + observación previa | Brecha de mapa visual; requiere captura de estado equivalente. |
| Partida / tablero | `ChessBattle`, `ChessBoard`, `ChessBoardEloTest*` | `/jugar/practica`, `/jugar/partidas/:id`, espectador | plantilla/CSS | Bloqueada: fixture, rol, partida y guion no mutante autorizados. |
| Ranking | `ChessListTournament` y contratos de torneo | `/ranking` | CSS/plantilla estática | Sin grilla/datos legacy comparables; requiere fixture anonimizado y regla de orden. |
| Torneos | `ChessListTournament`, `ChessInfoTournament`, `ChessCreateTournament` | `/torneos/:id`, operaciones admin | plantilla/CSS | Bloqueada por torneo/rol/estado y aprobación QA. |
| Entrenamiento | `ChessLandingLearn`, `ChessBattle` | `/entrenar` | render público + CSS | Arquitectura de información divergente; `CON-014` requiere decisión Producto/UX/QA. |
| Estudios | ListStudy/Templex legacy; no PageTemplate equivalente confirmado | `/estudios`, variantes | evidencia previa de error legacy y React estática | No usar el error legacy como baseline; requiere fixture/captura saneada. |
| Academia catálogo | `ChessAcademia`, `ChessMisAcademias`, `ChessGrupo` | `/academias` | plantilla/CSS + observación pública | Catálogo y detalle no son misma superficie; requiere mapa Producto/UX y fixture. |
| Docencia / aula | `ChessLandingTrain`, `LMSCourse`, `LMSActivity`, `LMSPage` | `/docente`, aula administrativa | plantilla/CSS | Bloqueada por rol, curso, sesión y autorización QA/Seguridad. |
| Perfil | `ChessProfile` | `/perfil` | plantilla/CSS | Bloqueada por usuario dueño/lector/denegado anonimizado. |
| Pagos / suscripciones | `ChessPayments`, `ChessPaymentRef`, `ChessPaymentApprov`, `ChessSubscriptions` | `/pagos`, administración pagos | plantilla/CSS | Bloqueada por proveedor, comprobante y fixture desechable; no abrir ni enviar pago. |
| Backoffice | menú XML y hojas de dominio; no layout React equivalente identificado | `/admin/*` | inventario estático | Bloqueada por captura legacy por rol y matriz de permisos aprobada. |
| 404 | no candidato confirmado | `*` | React estática | No hay referencia legacy; validar UX propia, no inventar paridad. |

## Brechas priorizadas por este corte

1. **Cabecera landing con posición distinta:** corregida. React usa `fixed` para
   landing/identidad y `sticky` para aplicación, igual que los overrides de
   `ChessGlobal.less`; cada shell compensa la altura para no cubrir contenido.
2. **Cabeceras de identidad mezcladas con menú público:** corregida como
   estructura. Login, registro, recuperación y reset usan ahora marca + `Volver`.
   Las cuatro rutas de identidad también comparten la composición legacy de
   presentación editorial + tarjeta de formulario, sin incorporar proveedores ni
   consentimiento que aún requieren decisión formal.
3. **Cabecera de aplicación distinta al constructor legacy:** corregida. El
   constructor `ChessGlobal.js` expone cuatro entradas (`Jugar`, `Entrenar`,
   `Aprender`, `Academias`); React mostraba seis diferentes. También se corrigió
   el vínculo de la tarjeta `Estudiar` de Inicio, que iba erróneamente a
   `/entrenar` en vez de `/estudios`.
4. **CSS por superficie:** el React actual concentra casi todo en `index.css`,
   mientras legacy separa una hoja por dominio. Esto no permite afirmar que el
   CSS sea igual fuera del landing. La siguiente implementación debe extraer
   estilos por dominio y comparar contra la pareja legacy documentada.
5. **Paridad autenticada:** permanece bloqueada, no por falta de código sino por
   falta de fixture, rol, estado esperado y autorización de QA/Security. No se
   debe usar cuentas reales ni provocar escrituras para “verificar”.

## Orden de implementación seguro

1. Cerrar identidad visual: `ChessLogin` y `ChessRegister` (hero, formulario,
   responsive, estados de error/carga), sin activar proveedor social ni enviar
   formularios de legacy.
2. Cerrar hub y juego público: `ChessInicio`/`ChessJugar` con capturas y fixture
   autorizado para el estado autenticado cuando corresponda.
3. Cerrar academia, entrenamiento/estudios y torneos una vez aprobado el mapa de
   información de `CON-014` y se entreguen fixtures.
4. Cerrar perfil, aula, pagos y administración por rol, usando la matriz de
   permisos y un ambiente desechable.

No se modifica ningún porcentaje de migración ni se declara paridad, diferencia
aceptada o cierre de Fase 07 mediante este documento.
