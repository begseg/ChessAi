# 06 · APIs, contratos e integraciones detectadas

Fecha: 2026-10-31. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Análisis estático de consumidores, configuración y métodos descompilados de la distribución local. **No se ejecutó ninguna llamada API, consulta SQL, envío, upload o despliegue.** Implementación observada no equivale a endpoint accesible, autorizado o usado en producción.

## Método y procedencia

Se documentan **28 fichas de contrato/familia**, **38 operaciones con RouteAttribute** de controllers inspeccionados y **5 endpoints SOAP configurados**. Son universos distintos y parcialmente relacionados; no se suman como endpoints únicos. Rutas dinámicas de formularios/workflows/widgets y herramientas MCP impiden certificar un universo completo desde las declaraciones.

Cada ficha distingue productor, consumidor, payload, autenticación, riesgo y propuesta. La falta de consumidor se declara; no se rellena con una llamada supuesta. Los nombres de propiedades provenientes de tipos anónimos VB requieren captura de contrato cuando no fueron recuperados con certeza. El catálogo estructurado está en [REQUERIMIENTOS_MIGRACION.json](REQUERIMIENTOS_MIGRACION.json), sección `api_contracts`.

| Binario original | SHA-256 |
| --- | --- |
| [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) | b51a41be306d53ccd4df12d2cfb4fe7d0bfe2ab9c61f74e287d244769d74081a |
| [bin/Evolver.Model.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Model.dll>) | e5183cff648db98b56fd0a68d0e4a3cc39532c0dc1a5904fa8e9d4e50470de99 |
| [bin/Evolver.Workflows.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Workflows.dll>) | c1ca8050693a75bea58430747504ace2380fb06ea267ecbf32347ac83d8a68d8 |
| [bin/Evolver.Tools.ExternalAuth.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Tools.ExternalAuth.dll>) | 535ff0b0ce2b0cab81412ccf78ddacb3ea4c1a021c5b72fe1ce80e205f41ce2d |
| [bin/Evolver.Messaging.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Messaging.dll>) | 76ca9c2eafed04377785f2b4344ed359b87f8aae12f257d553d50684906159f6 |

Las etiquetas **IL Lx** son coordenadas del texto descompilado, no líneas del fuente original. La identidad persistente de evidencia es DLL+hash+clase+método; los contratos descritos son autocontenidos y no requieren conservar archivos temporales. El texto reconstruido puede perder nombres de tipos anónimos, comentarios o sintaxis del original.

## Convenciones compartidas y diferencias que deben preservarse

1. **REST:** WebApiConfig.Register habilita attribute routes y ruta convencional api/{controller}/{id}; serialización JSON con enums string. ApiResponse<T> expone Success, Result, Messages, ReturnValue y tiempos. Los controladores suelen capturar excepción y devolver Failure: no deducir éxito del HTTP 200 ni exigir HTTP error donde el legado no lo hace. Evidencia: [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.WebApiConfig.Register · IL L10; [bin/Evolver.Model.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Model.dll>) · Evolver.Model.ApiResponse<T>.SetFailure · IL L39.
2. **Token:** ControllerBase.ValidateSessionToken busca APISessions y HasExpired; el header env se resuelve aparte. El token no es un JWT. Esta comprobación no demuestra permisos por curso, entidad o fila. Evidencia: [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.ControllerBase.ValidateSessionToken · IL L66.
3. **AJAX WebForms:** ObjectResponse y los PageMethods usan sesión/cookies y envoltura ASP.NET; no se intercambian con ApiResponse sin adaptador. Auth.js implementa manejo de ambas superficies. Evidencia: [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:84](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:84>).
4. **Workflow:** /exec recibe Values y exige token; /execj recibe JsonBody y aplica RequireAuthentication. Entradas inferidas Root! no son una especificación de validación requerida. Véase [05](05_ANALISIS_XMLMODELPROVIDER.md).
5. **RTC y persistencia:** un aviso de SignalR no sustituye el estado persistido ni es prueba de autorización. El chat reconsulta el servidor; el cliente evita duplicados mediante su lógica de cursor/reconciliación. Evidencia: [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1>).

## Contratos por familia

### API-01 · Login API

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/auth/login |
| Request | Header env; JSON {Username:string,Password:string}. Campos no vacíos. |
| Response | ApiResponse<ApiLoginResult>: Success/Result/Messages/ReturnValue; ReturnValue contiene UserInfo, Token, Result. |
| Autenticación/autorización | AuthenticateUser; PasswordEncryption puede aplicar SHA256 antes de autenticar. IssueForUser genera GUID en caché APISessions con expiración. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.Login · IL L25<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ApiSessionTokenService.IssueForUser · IL L26 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:651](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:651>) |
| Riesgo | Alto: token opaco no JWT; identidad/roles y cookies de BackOffice son estados relacionados pero distintos. |
| Estrategia propuesta | Servicio de identidad con política de contraseñas versionada y adaptador de sesión; no migrar hash a ciegas. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-02 · Login personalizado

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/auth/customlogin |
| Request | env + {Username,Password}. |
| Response | ApiResponse<ApiLoginResult>; token de SessionId cuando AccessGranted. |
| Autenticación/autorización | LoginHandler.Login(...keepOpen:true,custom:true). |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.CustomLogin · IL L79 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Alto: no asumir equivalencia con /login; cambia mecanismo de sesión. |
| Estrategia propuesta | Caracterizar consumidores y mantener adaptador antes de consolidar. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Consumidor específico Chess no confirmado; endpoint implementado no prueba utilización. |

### API-03 · Login externo Google

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/auth/externallogin/{provider} |
| Request | env + {Token}; provider soportado google. |
| Response | ApiResponse<ApiLoginResult>; fallos explícitos: proveedor/credencial no válidos, usuario externo no registrado/no disponible/inactivo. |
| Autenticación/autorización | Valida credencial con ExternalAuthProviderBase; busca XTUsuarioExterno por subject/proveedor y resuelve XTUsuarios antes de LoginHandler.ExternalLogin. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.ExternalLogin · IL L118<br>[bin/Evolver.Tools.ExternalAuth.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Tools.ExternalAuth.dll>) · Evolver.Tools.ExternalAuth.GoogleExternalAuthProvider.ValidateTokenCore · IL L13 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js:2620](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessStyles/ChessGlobal.js:2620>) |
| Riesgo | Alto: registro de vínculo y login son operaciones distintas; no confiar en correo entregado por cliente. |
| Estrategia propuesta | Adaptador OIDC externo; persistir proveedor+subject y autorización local; separar alta de cuenta. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Revisar también variantes de registro y vínculo de cuenta en 04/05. |

### API-04 · Keepalive

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — GET /api/auth/keepalive |
| Request | Sin body declarado. |
| Response | ApiResponse<string> con hora local formateada yyyy/MM/dd HH:mm:ss. |
| Autenticación/autorización | El cuerpo inspeccionado no llama ValidateSession. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.KeepAlive · IL L64 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Medio: recibir fecha no confirma sesión autenticada ni renovación. |
| Estrategia propuesta | Separar health check y endpoint autenticado de sesión. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-05 · Formularios genéricos

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — /api/forms/{formid}/...; operaciones individualizadas en catálogo inferior |
| Request | Ins/Upd: {Row:{InternalId?,Values:{...}}}; SelByFilters: {Values:{...}}; SelByExpressions: {params:{Values:{...}},sxpFilters:string[]}; Action: {Values}. Ver firmas por operación. |
| Response | ApiResponse<ApiRow/ApiTableData/Action.Results/ApiTemplate>; Ins devuelve InternalId; Upd sin fila de retorno equivalente. Los helpers convierten DataTable a objetos. |
| Autenticación/autorización | ValidateSession verifica token en APISessions y expiración; env selecciona modelo. Las políticas de cada operación y DataProvider necesitan revisión independiente. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.Ins · IL L222<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelByExpressions · IL L557<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.ControllerBase.ValidateSessionToken · IL L66 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:27>)<br>[XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:62](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:62>)<br>[XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:96](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:96>) |
| Riesgo | Crítico: una sesión válida no demuestra permiso por entidad, campo o fila; SXP requiere confinamiento. |
| Estrategia propuesta | Controllers/DTO de negocio, políticas por recurso, paginación explícita y repositorios por agregado; mantener adaptador legacy para compatibilidad. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-06 · SP por REST

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/forms/ExecuteSP/{spname} |
| Request | Header token/env; {Values:{...}}. spname debe comenzar apisafe_. |
| Response | ApiResponse<ApiTableData>. |
| Autenticación/autorización | ValidateSession + prefijo apisafe_. No equivalencia con safe_LMS_* de WidgetPage. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.ExecuteSP · IL L592 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Alto: prefijo no prueba autorización de negocio ni invariantes transaccionales. |
| Estrategia propuesta | Operaciones explícitas en servicios y allowlist de SP durante transición. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; No se invocaron SP. Contrato operativo distinto del AJAX de widgets. |

### API-07 · Workflow parametrizado

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/wf/{wfid}/exec |
| Request | token/env + {Values:{nombre:valor}}. |
| Response | ApiResponse<Action.Results>; ReturnValue.Output proviene MainActivity.OutputValue. |
| Autenticación/autorización | ValidateSession; carga categoría Reusable; inyecta Authentication derivado de sesión después de Values; invoca como WebApi. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WorkflowController.Execute · IL L26 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:155](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/svc/ServiceBase.js:155>) |
| Riesgo | Alto: autorización de invocador/actividad/entidad no se demuestra solo con token. |
| Estrategia propuesta | Mapear workflow a servicio/handler explícito con autorización e idempotencia; conservar contratos 05. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-08 · Workflow JSON crudo

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/wf/{wfid}/execj |
| Request | JToken arbitrario convertido a JsonBody; query strings se agregan como parámetros. token/env opcionales en cabecera. |
| Response | ApiResponse<Action.Results> con Output. |
| Autenticación/autorización | Si llega token se valida; si no, RequireAuthentication del workflow decide. Carga categoría Unknown, sustituye puntos y guiones; fallback DefaultEnvironmentId y evolver:EnvironmentId. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WorkflowController.ExecuteRaw · IL L67 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Crítico: distinto contrato de /exec; un atributo XML DefaultEnvironment no equivale a DefaultEnvironmentId leído por DLL. |
| Estrategia propuesta | Endpoint por caso de uso y validación tipada; callbacks públicos con firma/replay/allowlist explícitos. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Consultar 05 para categorías/AllowedInvokers y copias; no asumir invocabilidad de todos los XML. |

### API-09 · Consultar sesión BackOffice

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | WebForms PageMethod — POST /Core/Main.aspx/GetSessionInfo |
| Request | JSON {Source:...}; mismo origen/cookies; consumidor agrega X-Requested-With. |
| Response | ObjectResponse: Result/ResultDetails/Object/Source. Object contiene etiqueta contexto, roles, UserCode, UserFullName, iniciales; si expirada, SessionExpired y URL. |
| Autenticación/autorización | LoginHandler.CheckSession(false,false); no usa login default para recuperar. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Main.GetSessionInfo · IL L1365 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:84](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:84>)<br>[Scripts/Pages/Main.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/Scripts/Pages/Main.js:1>) |
| Riesgo | Alto: este método inspeccionado no devuelve SessionVersion; no confundirlo con GetFrontSession. |
| Estrategia propuesta | Endpoint de sesión autoritativa versionada y coordinación de cambios sin bucle de recargas. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-10 · Restaurar sesión FrontOffice

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | WebForms PageMethod — POST /Core/Main.aspx/GetFrontSession |
| Request | {Source}; sesión WebForms vigente; respuesta no-cache/no-store. |
| Response | ObjectResponse.Object: SessionExpired=false, SessionVersion, UserCode, identificador USUUsuario, nombre/iniciales/roles, usuario, Token y ExpiresAtUtc. Fallos UserNotFound/UserInactive/RolesUnavailable/TokenGenerationFailed. |
| Autenticación/autorización | Comprueba sesión, XTUsuarios habilitado, USUUsuario relacionado y roles; IssueForUser genera un token API nuevo. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Main.GetFrontSession · IL L1397 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:155](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:155>)<br>[XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:219](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:219>) |
| Riesgo | Alto: varias restauraciones pueden emitir tokens nuevos con la misma versión BackOffice; aviso no equivale a cambio de usuario. |
| Estrategia propuesta | Snapshot autoritativo sin efectos repetidos innecesarios; token issuance/refresh separado; suscripción de menú ligada a identidad+versión. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-11 · Acciones y SP del aula

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | WebForms AJAX — WidgetPage.aspx → ExecuteSP (helper AjaxCall) |
| Request | AjaxCall("WidgetPage.aspx","ExecuteSP","Widget",{SPName,SPParams}); safe_LMS_StartSession, safe_LMS_EndSession, safe_LMS_AddChatMessage y safe_LMS_ChatMessages, entre otros. |
| Response | Envelope AjaxResponse consumido por HandleAjaxResponse; StartSession lee primer registro sesid; chat usa mensajes y cursor. Firma wire completa de AjaxCall e implementación heredada requieren captura de contrato. |
| Autenticación/autorización | Sesión de widget/BackOffice; no se atribuye a FormController.ExecuteSP ni su prefijo apisafe_. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.WidgetPage |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:32](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:32>)<br>[XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9128](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9128>)<br>[XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9179](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:9179>)<br>[XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8788](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8788>) |
| Riesgo | Crítico: cuerpos SQL efectivos y método heredado no se certifican con consumidores; doble asistencia/cierre/reenvío exige idempotencia. |
| Estrategia propuesta | ClassroomSessionService/ChatService con comandos explícitos, snapshot, curso autorizado y deduplicación. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Productor parcial: se inspeccionó clase WidgetPage, no el método heredado completo ni SP desplegados. |

### API-12 · Fragmentos WebM

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | HTTP multipart — POST /Handlers/FUHandler.ashx |
| Request | Primer archivo multipart + target; Recorder.Upload envía destino ses_{sessionId}.webm. |
| Response | text/json; nombre final y URL relativa. Error envuelto Could not process uploaded file se relanza. Nombres wire de propiedades requieren prueba del serializador VB. |
| Autenticación/autorización | En FUHandler.ProcessRequest no se observa validación explícita de sesión, propietario, extensión o confinamiento de target; controles globales no certificados. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.FUHandler.ProcessRequest · IL L19 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:1072](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:1072>) |
| Riesgo | Crítico: append con FileStream sin coordinación visible entre requests; concurrencia puede producir bloqueo. Cola JS ayuda por recorder, no prueba seguridad/concurrencia servidor. |
| Estrategia propuesta | Servicio de upload autenticado por sesión; secuencia/offset/idempotencia, límites y finalizar de forma atómica; comprobar propietario y normalizar ruta. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; No se simularon errores ni subieron archivos durante esta fase. |

### API-13 · Mensajería tiempo real

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | ASP.NET SignalR 2 — /signalr + proxy /signalr/js; GlobalHub |
| Request | SendTextMessage(type,message), ToOthers, To(cnIds,...), ToUsers(users,...); cliente serializa envelope con sender/receivers/gameId/revisión. |
| Response | textMessageReceived(type,message,user,connectionId). Chat avisa y reconsulta snapshot persistido. |
| Autenticación/autorización | GlobalHub.OnConnected/OnReconnected lee query user. SendTextMessage usa Clients.All; no se observa comprobación de pertenencia a sala en esos métodos. Políticas externas pendientes. |
| Productor / implementación | [bin/Evolver.Messaging.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Messaging.dll>) · Evolver.Messaging.GlobalHub.SendTextMessage · IL L46<br>[bin/Evolver.Messaging.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Messaging.dll>) · Evolver.Messaging.GlobalHub.OnConnected · IL L67<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.OwinStartup.Configuration · IL L11 |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:12](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/RTCService.js:12>)<br>[XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:1>) |
| Riesgo | Crítico: filtrado de cliente no es frontera de autorización; no dar identidad query como confiable. |
| Estrategia propuesta | GameHub/ClassroomHub autenticados y grupos por sala; ambos extremos deben migrarse a Core SignalR; resync y dedupe. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-14 · Proveedor externo Google

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | OIDC/HTTPS mediante SDK — GoogleJsonWebSignature.ValidateAsync; endpoints de certificados resueltos por SDK |
| Request | ID token y ValidationSettings con opciones de audiencia, dominio y refresco; no copia client_id ni secretos. |
| Response | ExternalAuthResult con identidad del proveedor y claims normalizados; no es todavía usuario local autorizado. |
| Autenticación/autorización | SDK Google.Apis.Auth valida credencial según opciones; enlazar subject con usuario local. |
| Productor / implementación | [bin/Evolver.Tools.ExternalAuth.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Tools.ExternalAuth.dll>) · Evolver.Tools.ExternalAuth.GoogleExternalAuthProvider |
| Consumidores | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.ExternalLogin · IL L118 |
| Riesgo | Alto: audiencia y estado de usuario deben estar alineados; cliente no asigna roles. |
| Estrategia propuesta | Adaptador de autenticación externo y validación de audience/issuer/lifetime; pruebas con configuración por ambiente. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-15 · Checkout MercadoPago

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST servidor → proveedor — POST https://api.mercadopago.com/checkout/preferences |
| Request | items[{title,quantity:1,unit_price,currency_id:PEN}], external_reference=cob_{id}, auto_return=approved y back_urls. |
| Response | Proveedor devuelve JSON; workflow extrae id. |
| Autenticación/autorización | Authorization Bearer obtenido de PARParametro activo; nunca valor en React. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [Environments/Chess/Workflows/Reusable/generarPago.xml:25](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/generarPago.xml:25>) |
| Riesgo | Alto: validar monto/cobranza y retorno; URL de retorno no prueba pago. |
| Estrategia propuesta | PaymentGateway con idempotencia, confirmación servidor y referencia interna. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-16 · Confirmar pago MercadoPago

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST + SQL — GET https://api.mercadopago.com/v1/payments/{paymentId}; workflow actualizarPago |
| Request | ID de pago y datos de cobranza/usuario del flujo; workflow inspecciona respuesta antes de acreditar. |
| Response | Respuesta del proveedor y resultado SP de acreditación. Reglas exactas RN-PAG en 08; no se atribuye contrato de webhook probado. |
| Autenticación/autorización | Bearer en servidor; identidad/propiedad y validaciones documentadas en 08. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [Environments/Chess/Workflows/Reusable/actualizarPago.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/actualizarPago.xml:1>)<br>[XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Version/SPs/SP_ConfirmarPagoYAsignarSesiones.sql:1>) |
| Riesgo | Crítico: duplicados, discrepancia de importe/estado o callbacks no verificados pueden acreditar indebidamente. |
| Estrategia propuesta | Inbox/idempotencia, consulta autoritativa al proveedor y transacción de acreditación. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-17 · Suscripción MercadoPago

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /preapproval; GET /preapproval/{id}; actualización/cancelación según workflow sobre https://api.mercadopago.com |
| Request | reason, external_reference=ins_{id}, payer_email, back_url, auto_recurring{frequency,frequency_type,transaction_amount,currency_id:PEN}, status=pending. |
| Response | id, init_point, sandbox_init_point al crear; otros contratos por consultar/cancelar en 05. |
| Autenticación/autorización | Bearer servidor desde parámetro; no credenciales copiadas. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [Environments/Chess/Workflows/Reusable/GenerarSuscripcion.xml:26](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/GenerarSuscripcion.xml:26>)<br>[Environments/Chess/Workflows/Reusable/ConsultarSuscripcion.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/ConsultarSuscripcion.xml:1>)<br>[Environments/Chess/Workflows/Reusable/CancelarSuscripcion.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Workflows/Reusable/CancelarSuscripcion.xml:1>) |
| Riesgo | Alto: ciclo de cobros/reintentos/cancelaciones y webhooks no certificado. |
| Estrategia propuesta | Billing/subscriptions con estados explícitos y pruebas sandbox; no confundir alta con cobro aprobado. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-18 · Videoconferencia Jitsi

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | API JS externa / WebRTC — jitsi2.lexonlms.com / external_api.js |
| Request | JitsiMeetExternalAPI con sala derivada de curso/sesión; opciones audio/video dependen del rol. |
| Response | Eventos de conferencia y API cliente; no contrato HTTP propietario inspeccionado. |
| Autenticación/autorización | Configuración cliente visible; políticas del servidor Jitsi/JWT/sala no inspeccionadas. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:29](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse.xml:29>)<br>[XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:2331](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:2331>) |
| Riesgo | Alto: disponibilidad, permisos de media y control de acceso independientes del chat y WebM. |
| Estrategia propuesta | Adaptador de conferencia, lifecycle/dispose y reconexión; no acoplar inicio de aula al permiso de captura. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-19 · Mensajería ASMX

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | SOAP / ASMX — /WS/MessageService.asmx |
| Request | UpdateMessagesStatus(envKey,messages,status), PullMessages(envKey), PeekMessages(envKey). |
| Response | bool o Message[]; cola SMS del componente, no chat LMS. |
| Autenticación/autorización | No verificación propia de usuario observada en métodos leídos; protección global/perímetro pendiente. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.MessageService |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Alto si expuesto sin política; consumidor operacional no confirmado en Chess. |
| Estrategia propuesta | Separar entrega de mensajes del chat; API interna autenticada y worker idempotente. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Ruta exacta debe cotejarse con directivas ASMX del inventario inferior; no se ejecutó servicio. |

### API-20 · Clientes SOAP configurados

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | WCF basicHttpBinding — Endpoints client de Web.config; direcciones técnicas saneadas en configured_soap_clients |
| Request | Contratos ReniecWS.IWCFSistemasService, WSSunat.IWCFSistemasService y otros configurados. Operaciones/firma inferibles en proxy; no se inventan campos internos de tipos no inspeccionados. |
| Response | Tipos SOAP declarados; no respuesta remota capturada. |
| Autenticación/autorización | Binding/configuración local; credenciales omitidas. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [Web.config:149](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:149>)<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.ReniecWS.IWCFSistemasService<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.WSSunat.IWCFSistemasService |
| Riesgo | Medio/alto: presencia de proxy no demuestra uso de negocio ni proveedor vigente. |
| Estrategia propuesta | Solo migrar contratos con consumidores confirmados; adaptadores typed HttpClient/cliente SOAP aislados. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-21 · NetSuite configurado

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | SOAP / integración declarada — nsUrl: /services/NetSuitePort_2019_2; tenant omitido |
| Request | nsAccount/nsConsumerKey/nsConsumerSecret/nsTokenId/nsTokenSecret declarados; contrato funcional Chess no localizado. |
| Response | No reconstruible desde claves de configuración únicamente. |
| Autenticación/autorización | Credenciales configuradas, valores redactados. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [Web.config:129](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:129>) |
| Riesgo | Medio: migrar una configuración sin consumidor puede perpetuar dependencia innecesaria. |
| Estrategia propuesta | Confirmar dueño/tráfico antes de implementar adaptador; secretos fuera del frontend. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado;  |

### API-22 · Correo y mensajería de notificación

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | SMTP / proveedores configurados — EvolverConfig MessageConfiguration y parámetros de proveedor; endpoints/credenciales en 04 |
| Request | Destinatarios, plantilla/contenido y adjuntos dependen del mecanismo; no se infiere payload de envío de la sola configuración. |
| Response | Resultado del proveedor/cola no observado. |
| Autenticación/autorización | Configuración SMTP/Telegram redactada; no envío ejecutado. |
| Productor / implementación | Proveedor externo o implementación no inspeccionada; no inferir a partir del consumidor. |
| Consumidores | [XMLModelProvider/EvolverConfig.xml:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/EvolverConfig.xml:1>) |
| Riesgo | Alto para recuperación/registro: evitar duplicados, secretos y pérdida de mensajes. |
| Estrategia propuesta | NotificationService/outbox y adaptadores; caracterizar plantillas, expiración y entrega. |
| Confianza y límites | media en consumidor/configuración; productor externo no inspeccionado; SMS/Telegram configurados no prueban uso ni estado de entrega. |

### API-23 · Publicación y sincronización de repositorio

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST de administración — /api/sync/publishpaths/recursive/{recursive}; /api/sync/repository/{status,branches,versions,packages,push} |
| Request | Rutas, recursividad, branchId/afterVersion y RepositoryPushPackage según firma. |
| Response | ApiResponse con estado/ramas/versiones/paquetes/resultados. |
| Autenticación/autorización | Guardas encontradas en métodos de sincronización; validar política de entidades/administración y configuración remota antes de usar. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.SyncController<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Crítico: cambia despliegue/archivos; la inspección no autoriza publicación. |
| Estrategia propuesta | Pipeline reproducible con artefactos, manifest, aislamiento de secretos y rollback; migrar capacidad administrativa por separado. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; No se usaron FTP/SFTP ni endpoints de publicación durante el análisis. |

### API-24 · Superficie administrativa avanzada

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST / JSON-RPC — /api/admin/files, /api/admin/sql/execute, /api/cli, /api/datatransfer/upsert y /mcp |
| Request | Firmas por operación en catálogo; MCP recibe JSON-RPC, no es una API de partida. |
| Response | ApiResponse/HttpResponseMessage o envelope JSON-RPC según controller. |
| Autenticación/autorización | ControllerBase.ValidateEntitiesAccess comprueba sesión y entities_select; no se generaliza a todos los métodos sin revisar sus guardas. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.DatabaseSqlController<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.McpController<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.DataTransferController<br>[bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.CLIController |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Crítico: archivos/SQL/CLI/modelos son capacidades de administración; no exponer como endpoints de negocio. |
| Estrategia propuesta | Conservar límites administrativos, mínimo privilegio, validación rutas/consultas y auditoría; excluir del SPA público. |
| Confianza y límites | alta en contrato observado; ejecución no verificada; Catálogo estructural de estas rutas; no revisión semántica completa de cada herramienta MCP ni prueba de vulnerabilidad. |

### API-25 · Laboratorio Python de ajedrez

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | HTTP JSON — localhost:8765 /api/move, /api/analyze, /api/load-fen |
| Request | JSON recibido por do_POST; FEN/movimiento/análisis según handler; analyze usa timeMs por defecto 500 y depth 16. |
| Response | Payload de tablero/resultado de motor; errores de entrada 400 y otros 500, ruta desconocida 404. |
| Autenticación/autorización | Servidor de laboratorio separado; no se identificó consumo desde el portal como contrato desplegado. |
| Productor / implementación | [XMLModelProvider/PythonChessAnalysisTest/app.py:250](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/app.py:250>) |
| Consumidores | [XMLModelProvider/PythonChessAnalysisTest/static/index.html:1](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/PythonChessAnalysisTest/static/index.html:1>) |
| Riesgo | Medio: no convertir laboratorio en dependencia productiva sin contrato/aislamiento. |
| Estrategia propuesta | Mantener como oráculo de pruebas o servicio de análisis explícito con límites/cancelación. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-26 · Servicio ASMX heredado CustomWS

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | SOAP / ASMX — /WS/CustomWS.asmx |
| Request | ConsultaXFechas(fecha1,fecha2,user,pass); fechas interpretadas por segmentos año/mes/día. Test() devuelve saludo. |
| Response | DataTable de SPITVAutrisa_Inspeccion_ConsultaXFechas; excepción envuelta si falla. |
| Autenticación/autorización | User/pass se pasan al SP; el método no demuestra autenticación propia. No se inspeccionó ese SP instalado. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.CustomWS.ConsultaXFechas · IL L24 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Alto si se publica una capacidad heredada sin dueño; no hay consumidor Chess confirmado. |
| Estrategia propuesta | Confirmar uso y dueño antes de migrar; no trasladar automáticamente SP ajeno al dominio Chess. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-27 · Puente WMC heredado

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST — POST /api/ext/wmc/dataUp |
| Request | Body object convertido a KeyDictionary; parámetro Values del workflow WMCDataUp. |
| Response | ApiResponse.ReturnValue con OutputValue del workflow. |
| Autenticación/autorización | Carga StartupEnvironment y ejecuta como WebApi; no se ve ValidateSession en DataUp. Políticas externas y disponibilidad de workflow pendientes. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WMCController.DataUp · IL L17 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Alto: un endpoint distribuido no demuestra integración activa ni acceso autorizado. |
| Estrategia propuesta | Confirmar consumidor/workflow antes de conservar; adaptador separado con autorización y DTO. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |

### API-28 · Documento OpenAPI del motor

| Campo | Contrato observado / decisión |
| --- | --- |
| Tipo y endpoint | REST / metadatos — GET /api/swagger/v1 |
| Request | Request HTTP; GetV1 delega a OpenApiDocumentBuilder.Build(Request). |
| Response | HTTP 200 application/json serializado desde JObject. |
| Autenticación/autorización | No guarda explícita observada en este método; filtros/hosting no verificados. |
| Productor / implementación | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.SwaggerController.GetV1 · IL L15 |
| Consumidores | No confirmado para Chess en el corpus analizado. |
| Riesgo | Medio: documento generado no certifica contrato ni accesibilidad de todas las APIs. |
| Estrategia propuesta | Swagger/OpenAPI versionado del nuevo backend, contrastado con pruebas de contrato. |
| Confianza y límites | alta en contrato observado; ejecución no verificada;  |


## Operaciones REST declaradas en los controllers inspeccionados

La firma conserva tipos y bindings FromUri/FromBody. Es extracción estructural: los DTO internos no inspeccionados y consumidores faltantes continúan pendientes. Un nombre como Execute no demuestra que el endpoint se use. Las rutas /test heredadas y convencionales requieren comprobación del enrutador; no se inventan duplicados por herencia.

| ID | Método y ruta | Firma de implementación | Fuente binaria y método |
| --- | --- | --- | --- |
| OP-001 | POST /api/auth/login | `public ApiResponse<ApiLoginResult> Login([FromBody] ApiLoginData loginData)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.Login · IL L25 |
| OP-002 | GET /api/auth/keepalive | `public ApiResponse<string> KeepAlive()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.KeepAlive · IL L64 |
| OP-003 | POST /api/auth/customlogin | `public ApiResponse<ApiLoginResult> CustomLogin([FromBody] ApiLoginData loginData)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.CustomLogin · IL L79 |
| OP-004 | POST /api/auth/externallogin/{provider} | `public ApiResponse<ApiLoginResult> ExternalLogin([FromUri] string provider, [FromBody] ApiCredential loginData)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.AuthController.ExternalLogin · IL L118 |
| OP-005 | POST /api/cli/start | `public ApiResponse<ApiCLIStartResult> StartSession()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.CLIController.StartSession · IL L28 |
| OP-006 | POST /api/cli/exec | `public ApiResponse<List<CmdResult>> ExecuteCommands([FromBody] ApiExecCmd execCmd)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.CLIController.ExecuteCommands · IL L55 |
| OP-007 | POST /api/admin/sql/execute | `public ApiResponse<DataTable> Execute([FromBody] DatabaseSqlRequest request)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.DatabaseSqlController.Execute · IL L20 |
| OP-008 | POST /api/forms/{formid}/action/{actionid}/{rowId} | `public ApiResponse<Evolver.Model.Action.Results> Action([FromUri] string formid, [FromUri] string actionid, [FromUri] string rowId, [FromBody] ApiActionValues actionValues)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.Action · IL L28 |
| OP-009 | GET /api/forms/{formid}/action/{actionid}/template | `public ApiResponse<ApiTemplate> ActionTemplate([FromUri] string formid, [FromUri] string actionid)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.ActionTemplate · IL L104 |
| OP-010 | GET /api/forms/{formid}/link/{linkid}/template | `public ApiResponse<ApiTemplate<ApiActionValues, ApiTableData>> SelLinkTemplate([FromUri] string formid, [FromUri] string linkid)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelLinkTemplate · IL L138 |
| OP-011 | POST /api/forms/{formid}/link/{linkid}/{parentid} | `public ApiResponse<ApiTableData> SelLink([FromUri] string formid, [FromUri] string linkid, [FromUri] int parentid, [FromBody] ApiActionValues filterValues)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelLink · IL L178 |
| OP-012 | POST /api/forms/{formid}/ins | `public ApiResponse<ApiRow> Ins([FromUri] string formid, [FromBody] ApiRowData data)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.Ins · IL L222 |
| OP-013 | GET /api/forms/{formid}/ins/template | `public ApiResponse<ApiTemplate<ApiRowData, ApiRow>> InsTemplate([FromUri] string formid)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.InsTemplate · IL L274 |
| OP-014 | POST /api/forms/{formid}/upd | `public ApiResponse Upd([FromUri] string formid, [FromBody] ApiRowData data)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.Upd · IL L337 |
| OP-015 | POST /api/forms/{formid}/SelByFilters | `public ApiResponse<ApiTableData> SelByFilters([FromUri] string formid, [FromBody] ApiActionValues filterValues)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelByFilters · IL L395 |
| OP-016 | POST /api/forms/{formid}/Sel/{id} | `public ApiResponse<ApiTableData> Sel([FromUri] string formid, [FromUri] int id)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.Sel · IL L443 |
| OP-017 | GET /api/forms/{formid}/file/{attr}/{id} | `public ApiResponse<string> GetFile([FromUri] string formid, [FromUri] string attr, [FromUri] int id)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.GetFile · IL L483 |
| OP-018 | POST /api/forms/SelValueList/{id} | `public ApiResponse<ApiTableData> SelValueList([FromUri] int id, [FromBody] ApiActionValues filterValues)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelValueList · IL L517 |
| OP-019 | POST /api/forms/{formid}/SelByExpressions | `public ApiResponse<ApiTableData> SelByExpressions([FromUri] string formid, [FromBody] newModel @params)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.SelByExpressions · IL L557 |
| OP-020 | POST /api/forms/ExecuteSP/{spname} | `public ApiResponse<ApiTableData> ExecuteSP([FromUri] string spname, [FromBody] ApiActionValues @params)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.FormController.ExecuteSP · IL L592 |
| OP-021 | POST /mcp | `public async Task<HttpResponseMessage> Post()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.McpController.Post · IL L169 |
| OP-022 | GET /api/admin/files | `public ApiResponse<List<ServerFileEntry>> List([FromUri] string path = "")` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.List · IL L26 |
| OP-023 | GET /api/admin/files/properties | `public ApiResponse<ServerFileEntry> Properties([FromUri] string path)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.Properties · IL L59 |
| OP-024 | POST /api/admin/files/folders | `public ApiResponse<ServerFileEntry> CreateFolder([FromBody] ServerFilePathRequest request)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.CreateFolder · IL L84 |
| OP-025 | PUT /api/admin/files/upload | `public ApiResponse<ServerFileEntry> Upload([FromUri] string path, [FromUri] bool overwrite = false)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.Upload · IL L118 |
| OP-026 | DELETE /api/admin/files | `public ApiResponse Delete([FromUri] string path, [FromUri] bool recursive = false)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.Delete · IL L161 |
| OP-027 | GET /api/admin/files/download | `public HttpResponseMessage Download([FromUri] string path)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.ServerFilesController.Download · IL L205 |
| OP-028 | GET /api/swagger/v1 | `public HttpResponseMessage GetV1()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.SwaggerController.GetV1 · IL L15 |
| OP-029 | POST /api/ext/wmc/dataUp | `public ApiResponse DataUp([FromBody] object body)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WMCController.DataUp · IL L17 |
| OP-030 | POST /api/wf/{wfid}/exec | `public ApiResponse<Evolver.Model.Action.Results> Execute([FromUri] string wfid, [FromBody] ApiActionValues data)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WorkflowController.Execute · IL L26 |
| OP-031 | POST /api/wf/{wfid}/execj | `public ApiResponse<Evolver.Model.Action.Results> ExecuteRaw([FromUri] string wfid, [FromBody] JToken data)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.Classes.WebApi.WorkflowController.ExecuteRaw · IL L67 |
| OP-032 | POST /api/datatransfer/upsert | `public ApiResponse<ApiOperationResult> Upsert([FromUri] string entityid, [FromBody] ApiRowData data)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.DataTransferController.Upsert · IL L14 |
| OP-033 | GET /api/sync/repository/status | `public ApiResponse<RepositoryStatusInfo> Status()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController.Status · IL L24 |
| OP-034 | GET /api/sync/repository/branches | `public ApiResponse<List<RepositoryBranchInfo>> Branches()` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController.Branches · IL L50 |
| OP-035 | GET /api/sync/repository/versions/{branchId} | `public ApiResponse<List<RepositoryVersionInfo>> Versions([FromUri] string branchId)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController.Versions · IL L76 |
| OP-036 | GET /api/sync/repository/packages/{branchId} | `public ApiResponse<List<RepositoryPushPackage>> Packages([FromUri] string branchId, [FromUri] string afterVersion = null)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController.Packages · IL L102 |
| OP-037 | POST /api/sync/repository/push | `public ApiResponse<RepositoryPushResult> Push([FromBody] RepositoryPushPackage package)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.RepositorySyncController.Push · IL L128 |
| OP-038 | POST /api/sync/publishpaths/recursive/{recursive} | `public ApiResponse PublishPaths([FromBody] string[] paths, [FromUri] bool recursive)` | [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.SyncController.PublishPaths · IL L17 |

## SOAP y ASMX: configuración frente a uso

| Endpoint configurado | Contrato / binding | Evidencia | Estado |
| --- | --- | --- | --- |
| http://accesoreniecp.produce.gob.pe/WCFSistemasService.svc | ReniecWS.IWCFSistemasService / basicHttpBinding | [Web.config:160](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:160>) | Cliente declarado; uso/servidor no verificados |
| http://pisunat.produce.gob.pe/WCFSistemasService.svc | WSSunat.IWCFSistemasService / basicHttpBinding | [Web.config:161](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:161>) | Cliente declarado; uso/servidor no verificados |
| http://pireniec.produce.gob.pe/WCFSistemasService.svc | WSReniec.IWCFSistemasService / basicHttpBinding | [Web.config:162](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:162>) | Cliente declarado; uso/servidor no verificados |
| http://localhost:6039/Validator.asmx | ValidatorService.ValidatorSoap / basicHttpBinding | [Web.config:163](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:163>) | Cliente declarado; uso/servidor no verificados |
| http://www.x-tendperu.com/evolver.central/MessageService.asmx | MessageServiceReference.MessageServiceSoap / basicHttpBinding | [Web.config:164](<D:/EVOLVER/chess.desa.evolverapps.com/Web.config:164>) | Cliente declarado; uso/servidor no verificados |

Los proxies RENIEC incluyen BuscarPersonaEnReniec, BuscarPersonaEnReniecParametro, BuscarReniecProduccion y BuscarReniecProduccionParametro; SUNAT incluye BuscarSunatProduccionParametro, Validacion_SUNAT y Validacion_OGACI, con variantes async. Fuente: [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.ReniecWS.IWCFSistemasService; [bin/Evolver.Application.dll](<D:/EVOLVER/chess.desa.evolverapps.com/bin/Evolver.Application.dll>) · Evolver.Application.WSSunat.IWCFSistemasService. Los nombres de operación son evidencia de contrato proxy, no confirmación de servicio oficial vigente ni de invocación en Chess. DTO complejos/errores/versiones remotas requieren WSDL y prueba autorizada.

Directivas físicas ASMX encontradas: [WS/CustomWS.asmx](<D:/EVOLVER/chess.desa.evolverapps.com/WS/CustomWS.asmx:1>), [WS/MessageService.asmx](<D:/EVOLVER/chess.desa.evolverapps.com/WS/MessageService.asmx:1>). No se asume autenticación común entre MessageService y CustomWS.

## Protocolos solicitados: positivos y límites

| Protocolo | Evidencia / resultado |
| --- | --- |
| REST, XML/SXP/workflows, SQL Server | Controllers, consumidores y XML; modelos lógicos y SQL versionado en 05/07/08 |
| SOAP/WCF/ASMX | Contratos y endpoints anteriores; no certificar uso solo por configuración |
| SMTP / Telegram / SMS | Configuración de mensajería y servicio de cola; no envío remoto verificado |
| SignalR / WebRTC | GlobalHub, RTCService y Jitsi; autorización efectiva externa pendiente |
| FTP / SFTP | Se mencionan en operación/publicación histórica; no se demostró transporte FTP/SFTP activo desde un cliente de negocio inspeccionado. No se realizaron transferencias |
| GraphQL / gRPC | Sin contrato de producto confirmado en los manifiestos, configuraciones y superficies inspeccionadas; no afirmación de inexistencia global |
| Kafka / RabbitMQ / Azure Service Bus / MQ | No contrato ni consumidor de negocio confirmado; no convertir cola SMS o SignalR en broker supuesto |
| NetSuite | Configuración y biblioteca declaradas; consumidor funcional Chess no confirmado |

## Pruebas de contrato propuestas (no ejecutadas)

- Login normal/externo, usuario inactivo/sin roles, token vencido, cambio de usuario y restauración repetida sin recrear menú indebidamente.
- Contrastar envelope real y nulabilidad para cada forma de CRUD/Action/Workflow; probar autorización de fila/campo y límites de SXP.
- Aula con docente y dos alumnos: nuevo ingreso, snapshot/tablero, chat sin duplicados, inicio/fin y recuperación de upload; no usar pruebas históricas como resultados actuales.
- Upload multipart con errores de permisos, tamaños, destino inválido, chunks repetidos/fuera de orden y acceso cruzado; solo en entorno aislado de prueba.
- Pagos sandbox con callback duplicado, monto/moneda/referencia discordantes, idempotencia de acreditación y cancelación de suscripción.
- Administración y sincronización: mínimo privilegio, contención de rutas y entornos, auditoría y rollback; no ejecutar como parte de simple lectura de APIs.

## SUPOSICIONES DETECTADAS

| Supuesto / motivo | Evidencia | Impacto |
| --- | --- | --- |
| Configurado no equivale a usado ni disponible | Web.config y ausencia de trazas runtime de esta fase | Confirmar consumidores antes de migrar SOAP/NetSuite/mensajería |
| Una guarda encontrada no prueba autorización completa | ValidateSession/ValidateEntitiesAccess y cuerpos seleccionados | Tests negativos por recurso, curso, rol y ambiente |
| Método descompilado es evidencia estática, no fuente original ni prueba remota | DLL/hash/método listados | Revalidar cuando se actualice Evolver |
| Nombres de retorno VB no siempre recuperados | FUHandler/Main con tipos anónimos | Capturar contratos reales sin datos personales antes de congelar DTO |
| SP y herencia WidgetPage no completamente reconstruidos | Consumidores safe_LMS_* y clase distribuida | Exportación de definiciones desplegadas/inspección adicional antes de reemplazar |
| Ausencia de protocolos no demostrada globalmente | Inspección acotada de manifiestos/config/controllers | Mantener incertidumbre en integraciones no observadas |

Cobertura de ejecución: **0 llamadas**. Fuentes de fichas y firmas presentes; no porcentaje global de APIs funcionales certificado. Esta ficha complementa [04](04_ANALISIS_ENVIRONMENTS.md), [05](05_ANALISIS_XMLMODELPROVIDER.md), [08](08_REGLAS_NEGOCIO.md) y [15](15_VALIDACION_FINAL.md).
