# 1. Linux · preparar y ejecutar todo con Docker

## 1.1 Instalar o comprobar los requisitos

Necesitas Docker Engine en modo Linux, el plugin Docker Compose, Bash, Git, OpenSSL, curl y jq. Para visualizar el paquete usa Firefox o Chromium y LibreOffice Impress. Los contenedores proporcionan .NET, PostgreSQL, Redis, Vault, SonarQube, ZAP, Semgrep y Trivy. El primer arranque descarga imágenes y NuGet. El primer análisis de Trivy también descarga su base de vulnerabilidades.

1. Instala Docker Engine y Docker Compose con la guía oficial de tu distribución. [Docker Engine](https://docs.docker.com/engine/install/)
2. En Debian o Ubuntu instala las utilidades si faltan. En distribuciones diferentes usa su gestor de paquetes.

```bash
sudo apt update
sudo apt install git curl openssl jq xdg-utils
```

3. Comprueba el daemon, Compose y las herramientas.

```bash
docker info --format '{{.OSType}}'
docker compose version
git --version
openssl version
jq --version
```

La primera línea debe mostrar `linux`. Si el socket indica `permission denied`, revisa la configuración de acceso a Docker y vuelve a iniciar sesión tras un cambio de grupo. El arranque genera archivos para tu usuario local. [Acceso a Docker en Linux](https://docs.docker.com/engine/install/linux-postinstall/)

## 1.2 Obtener la revisión de entrega

Si ya tienes el repositorio, abre su carpeta y usa las dos últimas líneas. Si empiezas desde otra máquina, usa el bloque completo.

```bash
git clone https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab.git
cd unapec-isw-mini-shop-security-lab
git switch parte3
git pull --ff-only
git rev-parse --short HEAD
```

Guarda el SHA mostrado para la defensa. Cuando el repositorio pida acceso usa la cuenta del equipo.

## 1.3 Abrir los servicios y el panel

Ejecuta desde la raíz:

```bash
bash scripts/demo.sh up
bash scripts/demo.sh urls
xdg-open http://127.0.0.1:8765/
```

Compose crea PostgreSQL, Redis, Vault, LogicStore, ZAP Webswing y el panel nginx. El arranque compila la imagen de la revisión actual y verifica `Healthy`, TLS 1.2 y 1.3 y HTTP 413 para un cuerpo de tamaño excesivo. SonarQube inicia con `checks`.

| Servicio | Dirección |
|---|---|
| Panel principal | [http://127.0.0.1:8765/](http://127.0.0.1:8765/) |
| Tienda y autenticación | [https://127.0.0.1:5080/](https://127.0.0.1:5080/) |
| Interfaz ZAP | [http://127.0.0.1:8080/zap/](http://127.0.0.1:8080/zap/) |
| Vault | [http://127.0.0.1:8200/ui/](http://127.0.0.1:8200/ui/) |
| SonarQube | [http://127.0.0.1:19090/dashboard?id=logicstore](http://127.0.0.1:19090/dashboard?id=logicstore) |
| PowerPoint y PDF | [http://127.0.0.1:8765/entrega/](http://127.0.0.1:8765/entrega/) |

Si el navegador avisa sobre el certificado local, verifica el extremo mediante `curl` con el certificado público del propio laboratorio. En un navegador que admita la excepción por sitio, aplica la excepción solo a este origen de prueba.

```bash
curl --cacert .minishop-local/defensa/shop/tls.crt https://127.0.0.1:5080/api/health
openssl x509 -in .minishop-local/defensa/shop/tls.crt -noout -fingerprint -sha256
```

## 1.4 Preparar los usuarios

```bash
bash scripts/demo.sh enroll
ls .minishop-local/defensa/state/*.otp
```

En privado, incorpora el URI de cada archivo a tu aplicación autenticadora. Si tu aplicación permite entrada manual, usa el secreto que figura en el URI con tipo TOTP de seis dígitos y periodo de 30 segundos. Usa las cuentas ficticias `cliente-a`, `vendedor-lab` y `admin-lab` y sus contraseñas del seeder. Mantén sincronizado el reloj del equipo y el autenticador. [Seeder de prueba](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/src/MiniShop.Api/Data/LabDataSeeder.cs)

Para abrir Vault, usa **Method → Token** y el valor local de `.minishop-local/defensa/vault-token`. Durante la exposición puedes enseñar el estado, el montaje KV v2 y la proyección de tres valores desde el panel de reportes. Los factores y tokens pertenecen al directorio privado de preparación.

## 1.5 Ejecutar todas las comprobaciones

Abre otra terminal en el repositorio y ejecuta:

```bash
bash scripts/demo.sh checks
```

El comando ejecuta Semgrep histórico y actual, ZAP pasivo, SonarQube, NuGet, xUnit y Trivy. El panel lee los resultados de `artifacts/defensa-local/reportes/`. SonarQube sigue ejecutándose tras un análisis exitoso. La evidencia original de CI está disponible en el paquete mientras se generan los nuevos reportes.

| Comprobación | Qué buscar |
|---|---|
| Semgrep | Histórico con 2 High, código actual con 0 hallazgos |
| ZAP Baseline | 0 alertas medias o altas en el contexto final |
| SonarQube | Gate `UNAPEC Security` aprobado con A |
| NuGet | Auditoría de app y pruebas, dependencias directas y transitivas |
| xUnit | 15 aprobadas en la revisión de referencia |
| Trivy | Cero hallazgos con severidad CRITICAL en el alcance configurado |

## 1.6 Parar o resolver un bloqueo frecuente

```bash
docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}'
docker logs --tail 50 logicstore-demo-shop-1
bash scripts/demo.sh down
```

`down` detiene los contenedores de esta demo y conserva el volumen de PostgreSQL, los factores y los reportes. Ejecuta `up` para continuar. Para una instancia adicional con puertos libres usa Bash y conserva estas variables en las terminales que uses para `up`, `checks`, `enroll` y `down`.

```bash
export COMPOSE_PROJECT_NAME=logicstore-ensayo
export DEMO_STATE_DIR=.minishop-local/ensayo
export DEMO_REPORT_DIR=artifacts/ensayo/reportes
export MINISHOP_PORT=25080 ZAP_UI_PORT=28080 VAULT_UI_PORT=28200
export DEMO_PANEL_PORT=28765 SONAR_PORT=29090 ZAP_PROXY_PORT=28090
bash scripts/demo.sh up
```

En el equipo que ya tiene abierto el panel de la defensa anterior, usa esos puertos alternativos para ensayar en paralelo. Si aparece `Address already in use`, consulta `docker ps` y verifica el puerto. Si SonarQube tarda en arrancar, sigue `docker logs` del contenedor cuyo nombre termina en `-sonar`. Si falla una descarga, comprueba que Docker pueda acceder al registro informado y vuelve a lanzar el paso.

Sigue con el [manual de herramientas](03-herramientas.md) y el [guion de defensa](04-defensa.md).
