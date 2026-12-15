# DockerKubernetesProject

.NET 10 Minimal API'nin Docker ile container'a alınıp Kubernetes üzerinde çalıştırıldığı, aşama aşama geliştirilen örnek bir öğrenme projesidir.

## Kapsam
- Docker multi-stage imaj, root olmayan kullanıcı
- docker-compose ile API + PostgreSQL
- Kubernetes: Deployment, Service, ConfigMap, Secret, StatefulSet + PVC, Ingress, HPA
- Helm chart ile paketleme
- GitHub Actions: build, GHCR'ye push, kind kümesinde Helm ile deploy + smoke test
- Prometheus metrikleri (`/metrics`), opsiyonel ServiceMonitor

## Mimari
```
 Kullanıcı ─► Ingress ─► Service ─► products-api Pod'ları (HPA: 2-10) ─► PostgreSQL (StatefulSet + PVC)
 (products.localhost)                  ▲            ▲         │
								   ConfigMap      Secret      └─► /metrics ◄─ Prometheus ◄─ Grafana
```

## Proje yapısı
| Yol | Açıklama |
|---|---|
| `DockerKubernetesProject/` | .NET 10 Minimal API (EF Core + PostgreSQL) |
| `DockerKubernetesProject/Dockerfile` | Multi-stage Docker imajı |
| `docker-compose.yml` | Yerel geliştirme: API + PostgreSQL |
| `k8s/` | Düz Kubernetes manifestleri |
| `helm/products-api/` | Helm chart |
| `.github/workflows/docker.yml` | CI/CD: build, GHCR push, kind deploy testi |

## API
| Endpoint | Açıklama |
|---|---|
| `GET /` | Mesaj ve isteği karşılayan pod adı |
| `GET /api/products` | Ürün listesi |
| `GET /api/products/{id}` | Tek ürün |
| `POST /api/products` | Ürün ekle |
| `DELETE /api/products/{id}` | Ürün sil |
| `GET /api/stress?ms=200` | CPU yükü üretir (HPA demosu) |
| `GET /health/live` | Liveness |
| `GET /health/ready` | Readiness (veritabanı kontrolü) |
| `GET /metrics` | Prometheus metrikleri |

## 1. docker-compose
```powershell
docker compose up -d --build
curl http://localhost:8080/api/products
docker compose down -v
```

## 2. Kubernetes (düz manifestler)
Docker Desktop'ta Kubernetes açık olmalı.
```powershell
kubectl apply -f k8s/
kubectl get pods,svc,pvc
```
Tarayıcı: http://localhost:30080

Ingress için önce NGINX Ingress Controller kurulmalı:
```powershell
helm upgrade --install ingress-nginx ingress-nginx --repo https://kubernetes.github.io/ingress-nginx -n ingress-nginx --create-namespace
```
Sonra: http://products.localhost

## 3. HPA demosu
HPA için metrics-server gerekir:
```powershell
kubectl apply -f https://github.com/kubernetes-sigs/metrics-server/releases/latest/download/components.yaml
kubectl run load --image=busybox --restart=Never -- /bin/sh -c "while true; do wget -q -O- http://products-api/api/stress?ms=500; done"
kubectl get hpa -w
kubectl delete pod load
```
Docker Desktop'ta metrics-server çalışmazsa deployment'a `--kubelet-insecure-tls` argümanı eklenmelidir.

## 4. Helm
```powershell
kubectl delete -f k8s/          # düz manifestlerle kurulduysa
helm install demo helm/products-api
helm upgrade demo helm/products-api --set app.message="Yeni mesaj"
helm uninstall demo
```

## 5. CI/CD
`.github/workflows/docker.yml`:
1. **build**: .NET build, imajı `ghcr.io/ulaskarakayadogus/dockerkubernetesproject/products-api` olarak push eder.
2. **kind-deploy-test**: kind kümesi kurar, imajı yükler, `helm lint` + `helm install` yapar, health ve CRUD smoke testlerini çalıştırır.

## 6. İzleme (Prometheus + Grafana)
```powershell
helm upgrade --install monitoring kube-prometheus-stack --repo https://prometheus-community.github.io/helm-charts -n monitoring --create-namespace
helm upgrade --install demo helm/products-api --set serviceMonitor.enabled=true
kubectl port-forward -n monitoring svc/monitoring-grafana 3000:80
```
Grafana: http://localhost:3000. Örnek sorgu: `rate(http_requests_received_total[1m])`.

## Güvenlik notu
`k8s/postgres-secret.yaml` ve `values.yaml` içindeki parolalar demo amaçlıdır. Gerçek ortamda Sealed Secrets, External Secrets veya CI secret'ları kullanılmalıdır.

## Yol haritası
- [x] Dockerfile, Kubernetes manifestleri, CI
- [x] docker-compose ile API + PostgreSQL
- [x] Kubernetes'te PostgreSQL (StatefulSet + PVC + Secret)
- [x] Ingress ve HPA
- [x] Helm chart
- [x] CI'da kind ile otomatik deploy testi
- [x] Prometheus + Grafana izleme
