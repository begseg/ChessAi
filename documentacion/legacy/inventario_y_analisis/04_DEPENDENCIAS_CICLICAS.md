# 04 · Dependencias cíclicas

Fecha: **2026-10-31 (America/Lima)**. Fuente: `D:/EVOLVER/chess.desa.evolverapps.com`. Destino: `D:/EVOLVER/ChessAI`. Inspección estática del árbol de trabajo, incluidos cambios sin commit. Git: `XMLModelProvider`, rama `master`, HEAD `c2d5bae8146a9f50c85939d706c209e7983e35fd`.

Las rutas enlazadas son absolutas. **Alta** = declaración/presencia comprobada; **media** = relación inferida de referencias estáticas; **baja** = intención o consumo no verificable. Criticidad = estimación técnica por papel estructural, no impacto de negocio validado. No se analizaron reglas de negocio, no se ejecutaron aplicaciones/builds, no se consultaron bases ni servidores remotos y no se diseñó migración.

## Método y alcance

Se calculan componentes fuertemente conexas mediante Tarjan sobre tres grafos separados: referencias físicas de carga (excluye enlaces navegables), globales JS y referencias XML de entidad. No se mezclan ciclos de enlaces de documentación con ciclos de código. No se conoce el grafo interno de los ensamblados ni de la base desplegada.

- **Entre aplicaciones independientes:** no se detectó arista entre el host y el laboratorio Python; no se detectó ciclo en el grafo disponible. No prueba ausencia de integración externa no documentada.
- **Referencias físicas de carga:** 0 componentes cíclicas no triviales detectadas.
- **Referencias de globales JS:** 2 componentes cíclicas candidatas.
- **Referencias XML de entidad:** 0 componentes no triviales; las referencias a sí mismas se enumeran aparte.

## Ciclo Api / Auth confirmado en referencias de código

```mermaid
graph LR
  Api[Api.js] -->|consulta fallo autorización| Auth[Auth.js]
  Auth -->|llamada API| Api
```

[XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:14](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:14>) llama Auth.handleApiAuthorizationFailure con guarda de existencia; [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:653](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:653>) usa Api.baseUrl y posteriormente Api.apiCall. Confianza alta en dependencia mutua; no demuestra recursión infinita ni ciclo de imports ES Modules.

## Componentes de globales y evidencia

| Componente | Origen / línea | Símbolo | Destino | Interpretación |
| --- | --- | --- | --- | --- |
| 1 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:14](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js:14>) | Auth | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js>) | Referencia mutua; revisar contexto/guardas |
| 1 | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:653](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Auth.js:653>) | Api | [XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/Api.js>) | Referencia mutua; revisar contexto/guardas |
| 2 | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:4261](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js:4261>) | Common | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js>) | Referencia mutua; revisar contexto/guardas |
| 2 | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:316](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:316>) | LMSAct | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBattle/ChessBattle.js>) | Referencia mutua; revisar contexto/guardas |
| 2 | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:666](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:666>) | BoardStudentsExerciseInstance | [XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js>) | Referencia mutua; revisar contexto/guardas |
| 2 | [XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js:783](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templex/Packages/Chess/Views/BoardStudentsExercise/BoardStudentsExercise.Client.js:783>) | Common | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js>) | Referencia mutua; revisar contexto/guardas |

La componente LMS/ChessBattle/BoardStudentsExercise describe referencias entre globals compartidos/frames; no se concluye que siempre se ejecuten recursivamente. No se modifica código en esta fase.

## Componentes cíclicas de entidades

| Componente | Entidades / archivos | Confianza |
| --- | --- | --- |


## Referencias a sí misma

| Origen / línea | Referencia |
| --- | --- |
| [Environments/Chess/Tables/FORMensaje.xml:186](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/FORMensaje.xml:186>) | FORMensaje |
| [Environments/Chess/Tables/XTPermisos.xml:190](<D:/EVOLVER/chess.desa.evolverapps.com/Environments/Chess/Tables/XTPermisos.xml:190>) | XTPermisos |

No se encontraron ciclos de workspace/package-project porque no hay proyectos de ese tipo detectados. «No detectado» no debe interpretarse como certificación de arquitectura acíclica.

## Referencias bidireccionales adicionales verificadas manualmente

No todas pueden detectarse buscando NombreGlobal.metodo: hay referencias de objeto inyectadas y acceso al documento padre. No son automáticamente defectos ni ciclos de carga.

| Relación | Arista de ida | Arista de vuelta | Clasificación / confianza |
| --- | --- | --- | --- |
| Board ↔ ChessEngine | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6853](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:6853>) | [XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:543](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/Common/ChessEngine.js:543>) | Objeto de motor mantiene referencia a Board; alta |
| Board ↔ Square | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:678](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Board.js:678>) | [XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Square.js:39](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/Chess/ChessBoard/Square.js:39>) | Referencia al propietario; alta |
| LMSCourse ↔ Common | [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1786](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:1786>) | [XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:390](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/common.js:390>) | Globals/acceso entre documentos; alta |
| LMSCourse ↔ ClassroomChatSync | [XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8843](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/script.js:8843>) | [XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:48](<D:/EVOLVER/chess.desa.evolverapps.com/XMLModelProvider/Templates/PageTemplates/LMSCourse/ChatSync.js:48>) | Referencia de curso inyectada; alta |
