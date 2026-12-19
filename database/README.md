# Despliegue en Minikube

La API usa PostgreSQL. Los valores incluidos apuntan a `host.minikube.internal:5432`,
que permite acceder desde Minikube a una instancia ejecutada en el equipo anfitrion.
Antes de desplegar, reemplaza `CHANGE_ME` en la cadena de conexion y vuelve a codificarla.

## Preparar imagen y secreto

Desde la raiz del repositorio:

```powershell
minikube start

# Publica la imagen local en Docker Hub.
docker tag bootcamp-clt-api:1.0 19942709/bootcamp-clt-api:1.0
docker login --username 19942709
docker push 19942709/bootcamp-clt-api:1.0

$connection = 'Host=host.minikube.internal;Port=5432;Database=bootcamp_db;Username=bootcamp_user;Password=TU_PASSWORD'
[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($connection))
```

Copia el resultado en `k8s/secret.yaml`.

## Aplicar los manifiestos Kubernetes

```powershell
kubectl apply -f k8s/configmap.yaml
kubectl apply -f k8s/secret.yaml
kubectl apply -f k8s/deployment.yaml
kubectl apply -f k8s/service.yaml
kubectl rollout status deployment/bootcamp-api
minikube service bootcamp-api --url
```

El Deployment usa `19942709/bootcamp-clt-api:1.0` con
`imagePullPolicy: IfNotPresent`. Minikube descarga la imagen desde Docker Hub
cuando todavia no existe en el nodo. El repositorio debe ser publico; si es
privado, Kubernetes necesita un `imagePullSecret`.

La documentacion Scalar queda en `<URL>/scalar/v1` porque el entorno por defecto
para Minikube es `Development`.

Base64 solo codifica el valor: no lo cifra. No se debe versionar una clave real.
