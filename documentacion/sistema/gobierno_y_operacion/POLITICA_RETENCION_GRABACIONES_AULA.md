# Política de retención de grabaciones de aula

Estado: aceptada para los ambientes `local` y `dev`  
Vigencia técnica: 2026-11-20

## Alcance

Esta política se aplica a las capturas WebM creadas desde un aula virtual de ChessAI. Legacy conserva una copia local y sube fragmentos sin una política durable verificable; ChessAI reemplaza ese mecanismo por almacenamiento administrado, autorización por aula, vencimiento obligatorio y auditoría sin contenido multimedia.

## Retención aprobada

- Cada grabación vence 30 días después de su inicio.
- El vencimiento bloquea inmediatamente la reproducción y descarga, aunque el proceso de limpieza todavía no haya eliminado los bytes.
- El proceso de limpieza se ejecuta al iniciar la API y posteriormente cada 12 horas.
- La limpieza elimina en una sola transacción el registro y todos sus fragmentos.
- Se conserva únicamente una evidencia de auditoría: identificadores de grabación y aula, cantidad de fragmentos, total de bytes, fecha de vencimiento y fecha de eliminación. La auditoría nunca conserva el video.

Los valores se configuran en `ClassroomRecordingRetention:RetentionDays` y `ClassroomRecordingRetention:CleanupIntervalHours`. La API rechaza al iniciar retenciones fuera de 1–3650 días e intervalos fuera de 1–168 horas.

## Autorización aprobada

- Puede operar, listar, previsualizar o descargar la grabación el docente asignado que conserva el rol docente.
- También puede hacerlo un usuario autorizado para operar grabaciones dentro del alcance administrativo de esa academia.
- Alumnos, usuarios generales, docentes de otras aulas y propietarios de otras academias no reciben el recurso; la API responde como recurso inexistente para no revelar metadatos.
- Sólo una grabación `Completed`, con manifiesto íntegro y todavía vigente puede reproducirse o descargarse.
- La auditoría de eliminación está limitada a Arquitecto y Administrador mediante la política administrativa de auditoría.

## Criterio operativo

Cambiar estos valores exige revisar capacidad de almacenamiento, privacidad y necesidades contractuales del ambiente. La interfaz muestra la fecha de vencimiento y retira las acciones cuando la retención concluye; el servidor sigue siendo la autoridad final ante diferencias de reloj del navegador.
