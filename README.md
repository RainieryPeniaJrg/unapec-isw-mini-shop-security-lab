# LogicStore · Fase final

Mini tienda académica de UNAPEC con ASP.NET Core MVC y API, PostgreSQL y Redis. La rama `parte3` aplica la remediación Blue Team a los hallazgos de Fase 1. Consulta el [índice de entrega final](docs/fase2/entrega-final.md) para ver la rúbrica, los artefactos y la evidencia de CI.

## Entrega final y demo con Docker

[Documentación completa](docs/entrega/README.md) · [Tutorial Linux](docs/entrega/paquete/tutoriales/01-linux.md) · [Tutorial Windows](docs/entrega/paquete/tutoriales/02-windows.md) · [Guion de defensa](docs/entrega/paquete/tutoriales/04-defensa.md)

En Linux o Ubuntu WSL 2, `bash scripts/demo.sh up` abre la demo en [http://127.0.0.1:8765/](http://127.0.0.1:8765/). Usa `bash scripts/demo.sh enroll` para preparar las cuentas y `bash scripts/demo.sh checks` para ejecutar las verificaciones locales.

## Inicio local

Necesitas Docker con Compose, OpenSSL y una cuenta local sin privilegios de root.

```bash
bash scripts/prepare-local.sh
docker compose --env-file .minishop-local/compose.env up -d --build
curl --cacert .minishop-local/shop/tls.crt https://127.0.0.1:5080/api/health
```

Abre `https://127.0.0.1:5080` y confía en el certificado local según la configuración de tu navegador. El script genera una clave JWT independiente, un certificado TLS local y credenciales aleatorias para PostgreSQL y Redis. Ejecutarlo de nuevo conserva la configuración existente. El Compose publica la tienda en loopback y mantiene PostgreSQL y Redis en la red interna.

### Ejecutar con Vault

La configuración que usa CI requiere Docker Compose compatible con `!reset` y `!override`, OpenSSL y `jq`.

```bash
bash scripts/prepare-vault.sh
docker compose -f compose.yaml -f compose.vault.yaml \
  --env-file .minishop-local/compose.env up -d --build
curl --cacert .minishop-local/shop/tls.crt https://127.0.0.1:5080/api/health
```

El Compose de esta variante obtiene la configuración de PostgreSQL, Redis y firma RSA de los archivos proyectados por Vault. Usa ambos archivos Compose también en los comandos `exec`, `logs` y `down`. [Alcance y configuración de secretos](SECURITY.md)

### Enrolar una cuenta de demostración

El Compose local incluye cuentas ficticias. Un operador debe enrolar cada cuenta antes de que pueda iniciar sesión.

```bash
docker compose --env-file .minishop-local/compose.env exec shop \
  dotnet MiniShop.Api.dll enroll-totp cliente-a /data/cliente-a.otp
```

Importa la URI de `.minishop-local/state/cliente-a.otp` en la aplicación autenticadora o configura manualmente su campo `secret` como TOTP de seis dígitos y 30 segundos. Entrega el dato de enrolamiento por un canal privado y elimina el archivo local cuando termine la entrega. El comando se rechaza si la cuenta ya está enrolada. El inicio de sesión de `cliente-a` usa la contraseña ficticia `LabClienteA2026!` y el código actual. Las demás cuentas de prueba están en [los datos de demostración](src/MiniShop.Api/Data/LabDataSeeder.cs).

### API

| Operación | Método y ruta | Cuerpo JSON |
|---|---|---|
| Iniciar sesión | `POST /api/auth/login` | `username`, `password`, `totp` |
| Renovar sesión | `POST /api/auth/refresh` | `refreshToken` |
| Revocar la renovación | `POST /api/auth/logout` | `refreshToken` |

El inicio de sesión y la renovación devuelven `token`, `refreshToken`, `expiresIn` y `user`. Envía el token de acceso con `Authorization: Bearer …`. Sustituye el refresh anterior por el nuevo después de cada renovación y sincroniza las renovaciones en el cliente. Las escrituras API autenticadas con cookie requieren el encabezado `X-CSRF-TOKEN` con un token antifalsificación válido.

## Verificación

```bash
bash scripts/scan-zap.sh
```

La [guía de pruebas](tests/README.md) describe la ejecución contra PostgreSQL y Redis desechables. El [workflow de seguridad](.github/workflows/security.yml) publica evidencias de Semgrep, pruebas, auditoría NuGet, Trivy y ZAP ligadas al SHA del run. El [informe Blue Team](docs/fase2/README.md) registra los resultados y los requisitos que dependen de servicios externos.

Para la presentación, sigue la [defensa paso a paso](docs/fase2/defensa-paso-a-paso.md). Incluye el recorrido por roles, la comprobación TLS, SonarQube Community Build y los pipelines rojo y verde.

## Historial del laboratorio

La etiqueta local `fase1-redteam` identifica el commit `1d64f02557710bd506788af05c374f259875f03c` de `main`. La etiqueta local `fase2-blueteam` conserva la revisión verificada antes de publicar `parte3`. Los entornos de las dos fases usan configuraciones y volúmenes separados. [Documentación de Fase 1](docs/fase1/README.md) · [Validación CVSS](docs/fase1/cvss-verificado.md)
