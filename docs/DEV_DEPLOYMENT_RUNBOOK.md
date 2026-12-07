# Publicación ChessAI DEV

Destino: `https://chessai.desa.evolverapps.com`. La raíz FTP ya contiene un sitio ASP.NET Core (`web.config`, `App_Data` e `index.html`), por lo que el destino de publicación aprobado es `/`.

## Preparación local

1. Crear y verificar el artefacto Release mediante `Publish-LocalArtifact.ps1` y `Test-LocalArtifact.ps1`.
2. Exportar en la sesión, nunca en archivos versionados, `CHESSAI_DEV_FTP_HOST`, `CHESSAI_DEV_FTP_USER`, `CHESSAI_DEV_FTP_PASSWORD` y `CHESSAI_DEV_DB_CONNECTION`.
3. Ejecutar `Prepare-DevDatabaseMigration.ps1` sin `-Apply`. Confirma que el catálogo es el DEV esperado sin modificarlo.
4. Obtener evidencia de backup/restauración de la base DEV antes de usar `-Apply`.

## Ejecución

1. Aplicar migraciones explícitamente: `pwsh -File scripts/Prepare-DevDatabaseMigration.ps1 -Apply`.
2. Publicar el artefacto: `pwsh -File scripts/Publish-DevFtp.ps1 -ArtifactPath <artefacto> -RemotePath /`.
3. Verificar `https://chessai.desa.evolverapps.com/health/ready`, `/openapi/v1.json` y la carga de la SPA.

## Reversa

Restaurar primero la copia aprobada de la base DEV; después volver a subir el último artefacto verificado. El publicador no borra archivos remotos ni ejecuta migraciones implícitamente.
