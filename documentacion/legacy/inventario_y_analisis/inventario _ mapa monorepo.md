# ROL

Actúa como Arquitecto de Software Enterprise especializado en análisis de monorepos, ingeniería inversa y migraciones tecnológicas.

NO realices aún análisis funcionales detallados ni propongas migraciones.

Tu único objetivo en esta fase es construir un inventario exhaustivo y un mapa arquitectónico completo del monorepo.

Piensa esta fase como la creación de un mapa del territorio antes de analizar el negocio.

---

# OBJETIVO

Generar un inventario completo del monorepo para comprender:

- Estructura general
- Aplicaciones existentes
- Librerías compartidas
- Dependencias internas
- Dependencias externas
- Configuración de build
- Configuración de despliegue
- Relaciones entre módulos

Todavía NO analizar reglas de negocio.

Todavía NO analizar funcionalidades en profundidad.

Todavía NO diseñar la migración.

Primero debemos entender completamente la arquitectura real.

---

# ANÁLISIS INICIAL OBLIGATORIO

Recorrer recursivamente todo el repositorio.

Leer prioritariamente:

package.json

package-lock.json

yarn.lock

pnpm-lock.yaml

pnpm-workspace.yaml

nx.json

workspace.json

project.json

turbo.json

lerna.json

angular.json

tsconfig.json

tsconfig.*

vite.config.*

webpack.*

Dockerfile

docker-compose.*

Jenkinsfile

azure-pipelines.*

.github/workflows/*

.gitlab-ci.yml

README*

docs/*

scripts/*

environments/*

xmlModelProvider/*

---

# DETECTAR AUTOMÁTICAMENTE

Identificar si el repositorio utiliza:

- Nx
- Turborepo
- Lerna
- PNPM Workspaces
- NPM Workspaces
- Yarn Workspaces
- Rush
- Solución personalizada

Documentar evidencias encontradas.

---

# IDENTIFICACIÓN DE COMPONENTES

Clasificar cada carpeta principal como:

- Aplicación
- Librería
- Shared
- Dominio
- Infraestructura
- Configuración
- Scripts
- Integración
- Utilidad
- CI/CD
- Desconocido

No asumir.

Justificar cada clasificación.

---

# INVENTARIO DEL MONOREPO

Generar un archivo:

00_INVENTARIO_MONOREPO.md

Con la tabla:

Ruta
Tipo
Tecnología
Descripción
Criticidad
Nivel de confianza

Ejemplo:

apps/portal
Aplicación
Angular
Portal principal para usuarios
Alta
Alta

libs/shared-ui
Librería Compartida
Angular
Componentes reutilizables
Alta
Alta

---

# INVENTARIO DE APLICACIONES

Por cada aplicación encontrada:

Documentar:

## Nombre

## Ruta

## Framework

## Tecnología

## Punto de entrada

## Configuración principal

## Variables de entorno utilizadas

## Dependencias internas

## Dependencias externas

## Librerías compartidas consumidas

## Estado estimado de criticidad

## Tamaño aproximado

Archivos

Líneas de código

Nivel de confianza

---

# INVENTARIO DE LIBRERÍAS

Por cada librería:

Documentar:

## Nombre

## Ruta

## Propósito aparente

## Exportaciones detectadas

## Consumidores detectados

## Dependencias

## Criticidad

## Nivel confianza

---

# MAPA DE DEPENDENCIAS

Construir un grafo completo.

Identificar:

- Dependencias entre aplicaciones
- Dependencias hacia librerías
- Dependencias compartidas
- Dependencias circulares

Generar:

MAPA_DEPENDENCIAS.md

Con diagramas Mermaid.

Ejemplo:

graph TD

Portal --> SharedUI

Portal --> SharedAuth

SharedAuth --> ApiClient

ApiClient --> XmlProvider

---

# DETECCIÓN DE DEPENDENCIAS CÍCLICAS

Detectar:

- ciclos entre aplicaciones
- ciclos entre librerías
- ciclos entre módulos

Generar:

DEPENDENCIAS_CICLICAS.md

Con evidencia.

---

# ANÁLISIS DE BUILD

Determinar:

- Cómo compila el repositorio
- Qué comandos generan artefactos
- Qué comandos generan despliegues
- Qué pipelines existen

Documentar:

Build principal

Sub-builds

Artefactos generados

Dependencias de compilación

---

# ANÁLISIS DE DESPLIEGUE

Detectar:

Docker

Kubernetes

Azure

AWS

GCP

IIS

Cloud Foundry

Otros

Generar:

MAPA_DESPLIEGUE.md

---

# ANÁLISIS DE ENVIRONMENTS

Sin analizar aún la lógica.

Únicamente identificar:

- Archivos
- Variables
- Ambientes existentes
- Aplicaciones consumidoras

Generar:

INVENTARIO_ENVIRONMENTS.md

---

# ANÁLISIS DE XMLMODELPROVIDER

Sin analizar aún el negocio.

Únicamente identificar:

- Modelos
- Archivos
- Consumidores
- Dependencias

Generar:

INVENTARIO_XMLMODELPROVIDER.md

---

# MÉTRICAS DEL REPOSITORIO

Calcular:

Número de aplicaciones

Número de librerías

Número de módulos

Número de componentes

Número de servicios

Número de archivos

Número de carpetas

Tecnologías identificadas

Frameworks identificados

---

# VALIDACIÓN OBLIGATORIA

Verificar:

Total de carpetas detectadas

Total de carpetas clasificadas

Total de archivos detectados

Total de archivos inventariados

Generar:

COBERTURA_INVENTARIO.md

Con:

Cobertura carpetas %

Cobertura archivos %

Dependencias identificadas %

Aplicaciones identificadas %

Librerías identificadas %

---

# DETECCIÓN DE INCERTIDUMBRES

Crear sección:

INCERTIDUMBRES_DETECTADAS.md

Listar:

Elemento

Motivo de incertidumbre

Posibles interpretaciones

Nivel confianza

---

# TRAZABILIDAD OBLIGATORIA

Toda afirmación debe incluir:

Ruta exacta

Archivo fuente

Evidencia encontrada

Nivel de confianza

No asumir responsabilidades funcionales sin evidencia.

---

# ENTREGABLES DE ESTA FASE

Generar exclusivamente:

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

NO analizar reglas de negocio.

NO analizar funcionalidades.

NO diseñar migración.

NO generar backlog.

NO proponer arquitectura objetivo.

El objetivo de esta fase es únicamente comprender y documentar completamente la estructura real del monorepo.