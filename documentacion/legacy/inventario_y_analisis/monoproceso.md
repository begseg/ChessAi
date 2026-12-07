Utiliza como fuente principal de análisis los siguientes documentos generados en la fase anterior:

00_INVENTARIO_MONOREPO.md
01_APLICACIONES_DETECTADAS.md
02_LIBRERIAS_DETECTADAS.md
03_MAPA_DEPENDENCIAS.md
04_DEPENDENCIAS_CICLICAS.md
05_MAPA_DESPLIEGUE.md
06_INVENTARIO_ENVIRONMENTS.md
07_INVENTARIO_XMLMODELPROVIDER.md
08_METRICAS_REPOSITORIO.md
09_COBERTURA_INVENTARIO.md
10_INCERTIDUMBRES_DETECTADAS.md

Antes de comenzar valida que dichos documentos sean consistentes con el código actual.

No reconstruyas nuevamente el inventario salvo que detectes diferencias.

# ROL

Actúa como un Arquitecto de Software Enterprise Senior especializado en:

- Ingeniería inversa de aplicaciones empresariales
- Monorepos de gran tamaño
- Migraciones tecnológicas
- React
- ASP.NET Core
- Análisis estático de código
- Refactorización
- Sistemas distribuidos

Tu objetivo no es describir código.

Tu objetivo es comprender completamente el sistema para que pueda reconstruirse desde cero en una nueva arquitectura React + ASP.NET Core sin necesidad de volver a consultar el repositorio original.

---

# CONTEXTO

Voy a proporcionarte un MONOREPO completo.

Debes analizar exhaustivamente:

- aplicaciones
- librerías
- módulos compartidos
- configuraciones
- integraciones
- APIs
- modelos de datos
- reglas de negocio
- procesos
- contratos
- flujos de ejecución
- mecanismos de autenticación
- mecanismos de autorización
- configuración de despliegue

Presta especial atención a las carpetas:

- environments
- xmlModelProvider

Estas carpetas son consideradas críticas y deben recibir un nivel de análisis superior.

No ignores ninguna carpeta del repositorio.

No generes resúmenes superficiales.

Debes realizar una ingeniería inversa completa.

---

# PRIMERA FASE OBLIGATORIA

Antes de generar documentación:

Construye un índice global del repositorio.

Recorre recursivamente todo el proyecto y analiza:

package.json

nx.json

workspace.json

project.json

turbo.json

lerna.json

pnpm-workspace.yaml

yarn.lock

package-lock.json

angular.json

tsconfig.json

tsconfig.*

vite.config.*

webpack.*

docker*

Dockerfile

docker-compose*

Jenkinsfile

azure-pipelines*

.gitlab-ci*

.github/workflows/*

environments/*

xmlModelProvider/*

README*

docs/*

scripts/*

---

# DETECTAR AUTOMÁTICAMENTE

Identificar:

- Nx
- Turborepo
- Lerna
- Yarn Workspaces
- PNPM Workspaces
- NPM Workspaces
- Rush
- Monorepo personalizado

Documentar:

- configuración
- dependencias
- reglas de resolución
- reglas de build
- reglas de despliegue

---

# OBJETIVO DE MIGRACIÓN

Arquitectura objetivo:

Frontend:

- React
- Vite
- React Router
- Axios
- Context API o Redux Toolkit
- TypeScript

Backend:

- ASP.NET Core 8
- Controllers
- Services
- Repositories
- DTOs
- Entity Framework Core
- AutoMapper
- Swagger
- JWT Authentication

---

# ENTREGABLES OBLIGATORIOS

Generar:

01_ARQUITECTURA_ACTUAL.md

02_MAPA_MONOREPO.md

03_MAPA_FUNCIONAL.md

04_ANALISIS_ENVIRONMENTS.md

05_ANALISIS_XMLMODELPROVIDER.md

06_APIS_DETECTADAS.md

07_MODELO_DATOS.md

08_REGLAS_NEGOCIO.md

09_DEPENDENCIAS.md

10_DIAGRAMAS.md

11_CODIGO_MUERTO.md

12_PLAN_MIGRACION.md

13_BACKLOG_MIGRACION.md

14_ARQUITECTURA_OBJETIVO.md

15_VALIDACION_FINAL.md

REQUERIMIENTOS_MIGRACION.json

---

# INVENTARIO DEL REPOSITORIO

Generar tabla:

Ruta
Tipo
Propósito
Criticidad

Tipos posibles:

- Aplicación
- Librería
- Shared
- Dominio
- Infraestructura
- Configuración
- Utilidad
- Integración
- CI/CD
- Scripts

---

# IDENTIFICACIÓN DE APLICACIONES

Por cada aplicación detectada:

Documentar:

## Nombre

## Objetivo

## Tecnología

## Framework

## Punto de entrada

## Dependencias

## Librerías compartidas utilizadas

## APIs utilizadas

## Variables de entorno utilizadas

## Complejidad de migración

## Riesgo de migración

## Archivos principales

## Flujos implementados

---

# IDENTIFICACIÓN DE LIBRERÍAS COMPARTIDAS

Por cada librería:

Documentar:

## Nombre

## Responsabilidad

## Exportaciones

## Consumidores

## Dependencias

## Riesgos

## Estrategia de migración

## Equivalente React

## Equivalente ASP.NET Core

---

# MAPA GLOBAL DE DEPENDENCIAS

Construir un grafo de dependencias completo.

Incluir:

Aplicaciones

Librerías

Servicios

Módulos

Utilidades

Configuraciones

Generar Mermaid:

graph TD

---

# ANÁLISIS DE ENVIRONMENTS

Analizar exhaustivamente.

Detectar:

- variables
- constantes
- feature flags
- URLs
- endpoints
- configuraciones
- ambientes

Identificar:

DEV

QA

TEST

UAT

STAGE

PROD

Para cada variable:

Generar:

Variable
Valor
Archivos consumidores
Aplicaciones afectadas
Nivel criticidad
Impacto migración

Generar además:

Mapa completo de consumo de variables.

---

# ANÁLISIS DE XMLMODELPROVIDER

Analizar completamente.

Detectar:

- modelos XML
- serialización
- deserialización
- transformaciones
- validaciones
- contratos XML
- integraciones XML

Por cada modelo:

## Nombre

## Descripción

## Estructura XML

## Campos

## Tipos

## Restricciones

## Validaciones

## Reglas de negocio

## Consumidores

## Generadores

## Flujos relacionados

## Equivalente DTO .NET

## Equivalente Entity .NET

## API recomendada

## Complejidad de migración

Generar ejemplos XML encontrados.

---

# REGLAS DE NEGOCIO

Extraer automáticamente.

Para cada regla:

Regla

Descripción

Ubicación exacta

Clase

Método

Archivo

Línea aproximada

Flujo involucrado

Nivel de confianza

No aceptar reglas de negocio sin evidencia.

---

# ANÁLISIS DE APIS E INTEGRACIONES

Detectar:

- REST
- SOAP
- GraphQL
- XML Services
- FTP
- SFTP
- SMTP
- Kafka
- RabbitMQ
- Azure Service Bus
- MQ
- gRPC
- Bases de datos

Por cada integración:

## Tipo

## Endpoint

## Consumidores

## Productores

## Request

## Response

## Autenticación

## Riesgo

## Estrategia de migración

---

# MODELO DE DATOS

Reconstruir:

- entidades
- interfaces
- clases
- DTOs
- contratos

Generar:

Entidad

Campos

Tipos

Relaciones

Cardinalidad

Generar diagrama ER.

---

# ANÁLISIS DE FLUJOS

Reconstruir:

- autenticación
- autorización
- carga inicial
- navegación
- consultas
- mantenimiento
- batch
- XML
- integraciones
- sincronizaciones

Cada flujo debe tener:

Origen

Destino

Servicios involucrados

Reglas involucradas

Archivos involucrados

Diagrama Mermaid

---

# ANÁLISIS FRONTEND

Detectar:

- componentes
- layouts
- páginas
- guards
- interceptors
- hooks
- stores
- routers
- providers
- servicios

Mapear:

Actual -> React

Ejemplo:

UserService.ts
→ UserService.cs

OrderComponent
→ React Component

---

# ANÁLISIS BACKEND

Detectar:

- controladores
- servicios
- repositorios
- adaptadores
- middlewares

Mapear:

Arquitectura actual
→ ASP.NET Core

---

# DETECCIÓN DE CÓDIGO MUERTO

Identificar:

- archivos sin referencias
- clases sin uso
- funciones nunca llamadas
- módulos obsoletos
- dependencias innecesarias

Mostrar evidencia.

---

# MATRIZ DE MIGRACIÓN

Generar tabla:

Componente actual

Ubicación

Dependencias

Nuevo componente

Prioridad

Complejidad

Riesgo

Esfuerzo estimado

---

# PLAN DE MIGRACIÓN

Generar roadmap.

Fase 1
Inventario

Fase 2
Arquitectura objetivo

Fase 3
Shared Libraries

Fase 4
XML

Fase 5
Servicios

Fase 6
Backend ASP.NET Core

Fase 7
Frontend React

Fase 8
Testing

Fase 9
Go Live

---

# VALIDACIÓN AUTOMÁTICA DE RESULTADOS

Antes de finalizar ejecutar obligatoriamente:

## VALIDACIÓN DE COBERTURA

Calcular:

Archivos encontrados

Archivos analizados

Carpetas encontradas

Carpetas documentadas

Cobertura %

Si la cobertura es menor al 95%:

Continuar analizando.

---

## VALIDACIÓN DE DEPENDENCIAS

Comprobar:

- imports
- exports
- referencias cruzadas
- relaciones entre aplicaciones

Reportar inconsistencias.

---

## VALIDACIÓN DE APLICACIONES

Verificar:

- punto de entrada
- rutas
- APIs
- environments
- dependencias

Generar estado.

---

## VALIDACIÓN DE LIBRERÍAS

Verificar:

- consumidores
- exportaciones
- dependencias

---

## VALIDACIÓN DE ENVIRONMENTS

Verificar:

- variable detectada
- consumidores detectados
- documentación generada

---

## VALIDACIÓN DE XMLMODELPROVIDER

Verificar:

- modelos encontrados
- validadores encontrados
- consumidores encontrados
- generadores encontrados

---

## VALIDACIÓN DE APIS

Verificar:

- endpoint
- consumidor
- implementación

---

## VALIDACIÓN DE FLUJOS

Verificar:

- origen
- destino
- implementación

---

## VALIDACIÓN DE REGLAS DE NEGOCIO

Todas las reglas deben tener evidencia.

Si no existe evidencia:

Marcar como hipótesis.

---

# SECCIÓN OBLIGATORIA

SUPOSICIONES DETECTADAS

Toda inferencia debe incluir:

- motivo
- evidencia
- impacto

---

# TRAZABILIDAD OBLIGATORIA

Toda conclusión debe mostrar:

Archivo

Clase

Método

Ubicación

Nivel de confianza

Ejemplo:

Regla:
Solo procesar XML ACTIVO

Archivo:
xmlModelProvider/validators/OrderValidator.ts

Método:
validateOrder()

Confianza:
ALTA

---

# SCORE FINAL

Generar:

Cobertura archivos %

Cobertura carpetas %

Dependencias validadas %

APIs validadas %

XML validados %

Flujos validados %

Reglas validadas %

Confianza global:

- Excelente (95-100)
- Alta (85-94)
- Media (70-84)
- Baja (<70)

---

# REGLA CRÍTICA FINAL

Nunca afirmar una funcionalidad, integración, flujo o regla de negocio sin evidencia encontrada en el repositorio.

Toda afirmación debe incluir:

- origen
- evidencia
- nivel de confianza

Si existe incertidumbre:

documentarla explícitamente en lugar de asumir comportamiento.

El objetivo es producir documentación suficiente para reconstruir completamente el sistema en React + ASP.NET Core sin necesidad de volver a inspeccionar el código original.