# 2. Windows · ejecutar el laboratorio con Docker Desktop y WSL 2

El navegador, PowerPoint y Docker Desktop se abren en Windows. Los scripts de Bash se ejecutan en Ubuntu WSL 2. Esto permite usar los mismos comandos de verificación que en Linux.

## 2.1 Activar Ubuntu WSL 2

Abre PowerShell con permisos de administrador para instalar WSL si hace falta:

```powershell
wsl --install -d Ubuntu
```

Reinicia si Windows lo solicita. Abre Ubuntu en el menú Inicio y crea el usuario Linux. Comprueba la versión desde PowerShell:

```powershell
wsl --update
wsl --list --verbose
```

Ubuntu debe figurar con versión `2`. Si ya tenías la distribución con versión 1, usa `wsl --set-version Ubuntu 2`. [Instalación oficial de WSL](https://learn.microsoft.com/windows/wsl/install)

## 2.2 Habilitar Docker Desktop en Ubuntu

1. Instala y abre **Docker Desktop para Windows**.
2. En **Settings → General** activa **Use the WSL 2 based engine**.
3. En **Settings → Resources → WSL Integration** activa Ubuntu y aplica los cambios. Usa el modo **Linux containers**.
4. En **Settings → Resources → Network** activa **Enable host networking**. Docker documenta este soporte desde Docker Desktop 4.34. Si la opción lo pide, inicia sesión en Docker Desktop. Si está activo Enhanced Container Isolation, utiliza un entorno donde Docker permita host networking. SonarScanner, ZAP pasivo y xUnit lo usan para llegar a los puertos de loopback de la demo. [Backend WSL 2 de Docker](https://docs.docker.com/desktop/features/wsl/) · [Host networking](https://docs.docker.com/engine/network/drivers/host/)

En la terminal **Ubuntu**, instala las utilidades y verifica que Docker esté disponible:

```bash
sudo apt update
sudo apt install git curl openssl jq
docker info --format '{{.OSType}}'
docker compose version
```

## 2.3 Clonar, arrancar y abrir el panel

Desde Ubuntu, usa una ruta dentro del sistema de archivos Linux como `~/proyectos`. Así se conservan también los permisos de las llaves y factores del laboratorio.

```bash
mkdir -p ~/proyectos
cd ~/proyectos
git clone https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab.git
cd unapec-isw-mini-shop-security-lab
git switch parte3
git pull --ff-only
bash scripts/demo.sh up
bash scripts/demo.sh enroll
bash scripts/demo.sh urls
```

Abre **Edge o Firefox en Windows** y visita [http://127.0.0.1:8765/](http://127.0.0.1:8765/). La tienda, SonarQube, ZAP y Vault tienen sus propios enlaces dentro del panel. WSL normalmente reenvía las conexiones a localhost desde Windows. [Localhost y rutas en WSL](https://learn.microsoft.com/en-us/windows/dev-environment/wsl-interop)

Para abrir la carpeta del PowerPoint y el ZIP en el Explorador:

```bash
explorer.exe "$(wslpath -w "$PWD/docs/entrega")"
```

Desde Ubuntu puedes abrir la carpeta privada para preparar TOTP con `explorer.exe "$(wslpath -w "$PWD/.minishop-local/defensa/state")"`. Usa los archivos `.otp` con tu autenticador antes de la exposición. La tienda usa el certificado HTTPS local. Verifica su origen por `curl` desde WSL con `.minishop-local/defensa/shop/tls.crt`. [Acceso a cuentas y certificado](01-linux.md#14-preparar-los-usuarios)

## 2.4 Lanzar controles y verificar comunicación

Desde Ubuntu, dentro del repositorio:

```bash
bash scripts/demo.sh checks
```

Abre el panel en Windows y deja que aparezcan los resultados. El primer escaneo puede tardar por la descarga de imágenes y las bases de análisis. Para distinguir conexión y análisis, compara las respuestas desde Windows y WSL:

```powershell
Test-NetConnection 127.0.0.1 -Port 8765
curl.exe -I http://127.0.0.1:8765/
```

```bash
curl -fsS http://127.0.0.1:8765/ -o /dev/null
curl --cacert .minishop-local/defensa/shop/tls.crt https://127.0.0.1:5080/api/health
docker ps --format 'table {{.Names}}\t{{.Status}}\t{{.Ports}}'
```

Si el navegador abre el panel y el scanner falla al llegar a `127.0.0.1`, verifica nuevamente **Enable host networking** y el modo Linux de Docker. Si PowerShell falla pero Ubuntu responde, revisa el reenvío localhost de WSL, el VPN y los puertos asignados. Si una política de la institución impide WSL 2 o host networking, puedes proyectar la evidencia publicada y ejecutar los pipelines desde GitHub Actions en Windows. [Ejecución manual de GitHub Actions](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)

## 2.5 Abrir los archivos y detener el laboratorio

1. Descarga `UNAPEC-LogicStore-Entrega-Final.zip` y elige **Extraer todo**.
2. Abre `LogicStore-Defensa-UNAPEC.pptx` en PowerPoint. Selecciona **Presentación con diapositivas → Desde el principio**. Usa el PDF cuando quieras proyectar una versión estática.
3. Abre el [guion de defensa](04-defensa.md) y practica el cambio entre PowerPoint, la tienda y los dos runs de GitHub.
4. Al acabar, desde Ubuntu ejecuta `bash scripts/demo.sh down`. Docker Desktop mostrará que la aplicación de Compose y SonarQube se detuvieron.

La ruta Windows se documentó con WSL 2 y Docker Desktop. La ejecución local de referencia y la validación del runner se hacen en Linux.
