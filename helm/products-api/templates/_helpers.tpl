{{- define "products-api.name" -}}
{{- .Chart.Name -}}
{{- end -}}

{{- define "products-api.fullname" -}}
{{- .Release.Name -}}
{{- end -}}

{{/* Etiquetas comunes para todos los recursos */}}
{{- define "products-api.labels" -}}
app.kubernetes.io/name: {{ include "products-api.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
app.kubernetes.io/version: {{ .Chart.AppVersion | quote }}
app.kubernetes.io/managed-by: {{ .Release.Service }}
helm.sh/chart: {{ printf "%s-%s" .Chart.Name .Chart.Version }}
{{- end -}}

{{/* Etiquetas que usan el Deployment y el Service para encontrar los pods */}}
{{- define "products-api.selectorLabels" -}}
app.kubernetes.io/name: {{ include "products-api.name" . }}
app.kubernetes.io/instance: {{ .Release.Name }}
{{- end -}}