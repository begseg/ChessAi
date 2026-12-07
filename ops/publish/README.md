# Publicación DXT

Los secretos de despliegue se mantienen exclusivamente en `.local/`, que está ignorado.

## DEV

Crear `.local/ftp.dev.json` a partir de `DevXtrategy/tools/Ftp/ftp.dev.template.json` y proporcionar `Server`, `Username`, `Password`, `RemotePath` y `EnableSsl` reales. No versionar ese archivo.

El artefacto debe ser validado por `scripts/Test-LocalArtifact.ps1` antes de ejecutar el publicador DXT. El publicador escribe `.ftp-deployment-manifest.json` en el FTP de DEV, compara SHA-256 y activa `app_offline.htm` sólo si encuentra cambios.

Las variables de sesión requeridas son:

- `CHESSAI_DEPLOY_DB_CONNECTION`: conexión SQL del ambiente destino.
- `CHESSAI_DEV_FTP_CONFIG`: ruta absoluta a `.local/ftp.dev.json`.

Después de publicar se exige `GET /health/ready = 200 Healthy`; sólo entonces se registra la evidencia en `dbo.DatabaseDeploymentHistory`.
