# M. Migración segura, XML y datos locales - guía de desarrollo y QA

**Fuente funcional:** `INVENTARIO_FUNCIONAL_IMPLEMENTACION.md`  
**Corte:** 2026-11-09  
**Estado del grupo:** 100% de implementación local en sus cuatro capacidades.  
**Ámbito:** backoffice React, API ASP.NET Core, EF Core y `chess_local`. El árbol legacy, sus bases y `http://localhost:8085` son estrictamente de sólo lectura.

## Preparación común de QA

1. Usar únicamente XML y extractos sintéticos anonimizados autorizados. Nunca cargar secretos, datos personales, XML real de producción ni conectar el módulo directamente a legacy.
2. Iniciar sesión como `Administrator`; mantener una cuenta no administradora para comprobar denegaciones de ruta y API.
3. Preparar datos locales de prueba para País, Academia y Curso, además de dependencias controladas (academia→país, curso→academia, oferta→curso) para probar bloqueos de reversa.
4. Registrar hashes, estados, decisiones, actor y correlación en evidencia saneada. Antes y después de cada caso, confirmar que legacy no recibió escritura ni ejecución.

## Casos por funcionalidad

### BO-DAT-01 - Inspeccionar/stagear XML (100%)

**Implementado:** `/admin/migracion-xml` inspecciona y prepara XML de forma local y segura: conserva hash original/saneado, redacta secretos, pone en cuarentena XML sensible o ejecutable, aplica límites estructurales, usa cola estable y ofrece resumen administrativo de metadatos. No ejecuta XML, SQL, scripts ni fuentes legacy.

**QA:** cargar XML sintético válido y revisar estado, hash original/saneado, resumen de metadatos y posición estable en cola. Cargar XML que incluya un secreto de prueba y comprobar redacción en toda proyección administrativa. Intentar XML con DTD/entidad externa, contenido ejecutable, estructura excesiva o tamaño/límite inválido: debe quedar rechazado o en cuarentena sin ejecución. Reintentar carga equivalente y verificar comportamiento idempotente/huella. Como no administrador, intentar listar, staging o detalle por API: debe denegarse. Revisar logs/evidencia para confirmar ausencia de SQL/script ejecutado.

**Para cerrar 100%:** no requiere desarrollo local. Aprobaciones de mapeo/importación pertenecen a BO-DAT-02/03 y a responsables externos.

### BO-DAT-02 - Revisar workflows XML (100%)

**Implementado:** el módulo presenta cola de revisión técnica por workflow y actividad, estados explícitos de completitud, responsable de decisión, usuario/orden durable, contrato seguro y bloqueo visible cuando staging es incompatible. No ejecuta XML, SQL, scripts ni workflows legacy.

**QA:** generar staging con varias actividades/workflows sintéticos, abrir la cola y validar orden, estado y detalle de cada uno. Asignar responsable y decisión permitida, confirmar usuario/fecha/orden durable y que una nueva sesión muestra el mismo estado. Marcar un staging incompatible y comprobar bloqueo visible de revisión/avance. Intentar cambiar una decisión mediante cuenta no administradora o con datos incompletos: debe denegarse. Probar texto con apariencia de SQL/script/XML ejecutable: debe tratarse como contenido seguro, sin ejecución. Validar que las decisiones no disparan llamadas a legacy.

**Para cerrar 100%:** no requiere desarrollo local. Aprobaciones de Negocio, QA, Seguridad y Arquitectura son gates externos de paridad, no acciones automáticas del sistema.

### BO-DAT-03 - Importar países, academias y cursos a local (100%)

**Implementado:** la importación trabaja con simulación sin escritura y conciliación persistida para País, Academia y Curso. Exige revisión Table aprobada, referencias locales activas e idempotencia por huella; pone en cuarentena filas/medios inválidos y usa transacción local con reversa/restauración trazable. No consulta ni importa directamente desde legacy.

**QA:** preparar un extracto sintético aprobado de País/Academia/Curso y ejecutar simulación: validar conteos, mapeos, advertencias y que no se escriben entidades. Aprobar la revisión Table necesaria, importar y comprobar creación local consistente de la jerarquía. Repetir el mismo lote/huella y confirmar idempotencia sin duplicados. Incluir referencia local inactiva, fila inválida y medio no permitido; verificar cuarentena y que las filas válidas no queden en estado parcial. Revisar conciliación persistida, actor, hash y destinos. Ejecutar como no administrador: debe denegarse. Confirmar que la única escritura ocurre en `chess_local`.

**Para cerrar 100%:** no requiere desarrollo local. Extractos anonimizados autorizados y aceptación de paridad son gates externos; no se habilita acceso directo a legacy.

### BO-DAT-04 - Revertir/restaurar lotes locales (100%)

**Implementado:** cada lote País/Academia/Curso dispone de preflight sin escritura y de reversa/restauración transaccional. Muestra acción solicitada, idempotencia, destinos afectados y bloqueos por destino ausente o dependencias; conserva actor/fechas y vuelve a validar dentro de la transacción para evitar carreras.

**QA:** sobre lote local de prueba, abrir `Validar` y comprobar que el preflight no altera estado ni entidades, pero informa acción, destinos y bloqueos. Revertir lote sin dependencias y verificar destinos, actor/fecha, conciliación e idempotencia al reintentar. Restaurar y comprobar el ciclo inverso sin duplicados. Crear dependencias academia→país, curso→academia y oferta→curso; solicitar reversa del padre y validar bloqueo explícito sin escritura. Simular destino ausente y confirmar fallo seguro. Con dos sesiones iniciar reversa/restauración equivalente y verificar un único resultado transaccional. Cuenta no administradora debe quedar denegada.

**Para cerrar 100%:** no requiere desarrollo local. El drill formal de recuperación exige copia aislada y responsables autorizados; nunca se simula sobre legacy.

## Cierre del punto M

QA registra cada ID como **Aprobado**, **Fallido** o **Bloqueado** con evidencia saneada. El punto M queda cerrado localmente al aprobar límites y cuarentena de staging, revisiones sin ejecución, simulación/importación transaccional/idempotente a `chess_local` y preflight/reversa/restauración con bloqueos de dependencia. Ninguna prueba debe escribir, migrar, ejecutar XML/SQL ni importar directamente desde legacy.
