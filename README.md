# Products API — Bootcamp CLT (.NET, Docker y Kubernetes)

API REST de productos en **.NET 10** con **Minimal API**, **Clean Architecture + CQRS** y persistencia en **PostgreSQL** (EF Core + Npgsql). Se ejecuta en contenedores con **Docker Compose** y se despliega en **Kubernetes (Minikube)** con manifiestos y con un chart de **Helm**.

## Estructura

```
BootcampCLTNoviembre.slnx
src/
  Products.Domain          Entidad Product (reglas de negocio), IProductRepository, IUnitOfWork, DomainException
  Products.Application     Commands y Queries (CQRS) + validadores (FluentValidation), ISender, ValidationBehavior
  Products.Infrastructure  AppDbContext, ProductConfiguration (Fluent API), ProductRepository, ProductsReadStore
  Products.Api             Endpoints (Minimal API), GlobalExceptionHandler, Program.cs
database/                  Scripts SQL: tabla products, datos de ejemplo y consultas
Dockerfile                 Imagen multistage (SDK para compilar, runtime Alpine para ejecutar)
docker-compose.yml         API + PostgreSQL
k8s/                       Manifiestos de Kubernetes (ConfigMap, Deployment, Service, plantilla de Secret)
k8s/seq/                   Seq para centralizar los logs
helm/products-api/         Chart de Helm
.github/workflows/         Pipeline de CI/CD (GitHub Actions)
```

Dependencias entre capas: `Api -> Application, Infrastructure`, `Infrastructure -> Application -> Domain`. **Domain no depende de nada.**

### CQRS
- **Commands** (crear, actualizar, modificar, eliminar): pasan por `IProductRepository`, cargan la entidad `Product` y aplican sus reglas.
- **Queries** (listar, obtener por id): pasan por `IProductsReadStore` y devuelven directamente el DTO, sin tracking.
- Los endpoints solo conocen `ISender`. Antes de cada handler se ejecuta el `ValidationBehavior`.

## Contrato HTTP

| Método | Ruta | Tipo | Respuestas |
|---|---|---|---|
| GET    | `/v1/api/products?search=` | Query   | 200 |
| GET    | `/v1/api/products/{id}`    | Query   | 200, 404 |
| POST   | `/v1/api/products`         | Command | 201, 400 |
| PUT    | `/v1/api/products/{id}`    | Command | 200, 400, 404 |
| PATCH  | `/v1/api/products/{id}`    | Command | 200, 400, 404 |
| DELETE | `/v1/api/products/{id}`    | Command | 204, 404 |

Los errores se devuelven en formato **ProblemDetails** (RFC 9457) desde el `GlobalExceptionHandler`:

| Situación | Código |
|---|---|
| Datos inválidos (FluentValidation) | 400, con el error de cada campo |
| Regla de negocio (nombre duplicado, etc.) | 400 |
| Producto inexistente | 404 |
| PostgreSQL no disponible | 503 |
| Error inesperado | 500, sin detalles internos |

La documentación interactiva (OpenAPI + Scalar) está en `/scalar` cuando el entorno es `Development`.

## Ejecutar con Docker Compose (recomendado)

Requisito: Docker Desktop.

```powershell
copy .env.example .env      # y completar POSTGRES_PASSWORD
docker compose up --build -d
```

- API: http://localhost:8080/scalar
- PostgreSQL: `localhost:5433` (usuario `bootcamp_user`, base `bootcamp_db`)

Al crearse la base por primera vez, PostgreSQL ejecuta los scripts de `database/` (tabla + 20 productos de ejemplo).

```powershell
docker compose logs -f api   # ver logs de la API
docker compose down          # detener (los datos se conservan)
docker compose down -v       # detener y borrar los datos
```

## Ejecutar sin Docker

Requisitos: .NET 10 SDK y PostgreSQL local con la base `bootcamp_db` creada con los scripts de `database/`.

La cadena de conexión **no está en el código**: se configura con user-secrets.

```powershell
dotnet user-secrets set "ConnectionStrings:BootcampDb" "Host=localhost;Port=5432;Database=bootcamp_db;Username=bootcamp_user;Password=<password>" --project src/Products.Api
dotnet run --project src/Products.Api
```

## Desplegar en Kubernetes (Minikube)

Requisitos: Minikube, kubectl y Helm. La API usa el PostgreSQL del compose (`docker compose up -d db`), al que accede mediante `host.minikube.internal:5433`.

### 1. Preparar el clúster y la imagen

```powershell
minikube start --driver=docker
docker build -t products-api:1.2 .
minikube image load products-api:1.2

kubectl create namespace bootcamp
kubectl config set-context --current --namespace=bootcamp
```

### 2. Crear el Secret (no se versiona)

```powershell
kubectl create secret generic products-api-secret --from-literal="ConnectionStrings__BootcampDb=Host=host.minikube.internal;Port=5433;Database=bootcamp_db;Username=bootcamp_user;Password=<password>"
```

`k8s/secret.example.yaml` es solo una plantilla de referencia, sin credenciales reales.

### 3a. Opción A: manifiestos

```powershell
kubectl apply -f k8s/configmap.yaml -f k8s/deployment.yaml -f k8s/service.yaml
```

### 3b. Opción B: Helm

```powershell
helm lint helm/products-api
helm upgrade --install products-api helm/products-api --namespace bootcamp
```

Los valores se cambian sin editar YAML, por ejemplo: `helm upgrade products-api helm/products-api --set replicaCount=3`.

### 4. Verificar y acceder

```powershell
kubectl get pods
kubectl port-forward service/products-api 8081:80
```

API: http://localhost:8081/scalar

## Observabilidad (Serilog + Seq)

- **Logging estructurado con Serilog:** los mensajes usan propiedades con nombre (`{ProductId}`, `{StatusCode}`, `{RequestPath}`…), no texto concatenado. Todos los eventos llevan además `Application`, `Environment` y `MachineName` (en Kubernetes, el nombre del pod).
- **Un log por petición HTTP** (`UseSerilogRequestLogging`) con el nivel según el resultado:

| Resultado | Nivel |
|---|---|
| 2xx / 3xx | Information |
| 4xx (error del cliente) | Warning |
| 5xx o excepción | Error |
| Documentación (`/scalar`, `/openapi`) | Debug (no se registra con el nivel por defecto) |

- **Logs de negocio** en los handlers: `Producto creado`, `actualizado`, `modificado parcialmente` y `eliminado`, con sus propiedades.
- **Centralización:** los pods envían los logs a **Seq**, desplegado en Kubernetes (namespace `logging`, manifiestos en `k8s/seq/`). La URL llega por configuración (`Seq__ServerUrl`).

```powershell
kubectl apply -f k8s/seq/00-namespace.yaml
kubectl apply -f k8s/seq
kubectl port-forward -n logging service/seq-ui 5380:80
```

Interfaz de Seq: http://localhost:5380. Filtros útiles: `@Level = 'Warning'`, `StatusCode >= 400`, `ProductId = 21`, `MachineName = '<nombre-del-pod>'`.

## CI/CD (GitHub Actions)

El pipeline `.github/workflows/ci-cd.yml` se ejecuta en cada push y pull request a `main`:

- **CI:** restore y build de la solución en Release, validación del chart (`helm lint` y `helm template`) y build de la imagen Docker.
- **CD (simulado):** crea un clúster de Kubernetes efímero con **kind**, carga la imagen etiquetada con el commit, despliega con **Helm** y verifica el despliegue (`rollout status` y una prueba HTTP desde dentro del clúster).

Las versiones se marcan con tags de Git (`v1.0`, `v1.1`, …) y las imágenes con la versión o el commit, nunca con `latest`.

## Decisiones de diseño

- **Entidad rica:** `Product` solo cambia por `Create`/`Update`, que validan sus reglas; nunca queda en un estado inválido.
- **Dos niveles de validación:** FluentValidation valida el formato (devuelve todos los errores juntos) y el dominio es la última defensa.
- **Sin credenciales en el repositorio:** user-secrets en local, `.env` (ignorado por Git) en Docker y Secret creado por comando en Kubernetes.
- **Imagen liviana y segura:** build multistage, runtime `aspnet:10.0-alpine`, usuario sin privilegios.
- **Kubernetes:** 2 réplicas, probes de inicio, disponibilidad y vida, límites de recursos, sistema de archivos de solo lectura y `runAsNonRoot`.
- **Helm:** todos los parámetros en `values.yaml` y etiquetas reutilizables en `_helpers.tpl`.