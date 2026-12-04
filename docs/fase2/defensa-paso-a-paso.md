# Defensa final paso a paso · LogicStore

Usa la rama `parte3` para la aplicación final y `evidencia-gate-sast` para demostrar el rechazo del código histórico. El mismo workflow `security` ejecuta los dos casos. [Rúbrica, informe y artefactos](entrega-final.md)

[Tutorial de defensa ampliado](../entrega/paquete/tutoriales/04-defensa.md) · [Linux](../entrega/paquete/tutoriales/01-linux.md) · [Windows](../entrega/paquete/tutoriales/02-windows.md)

## 1. Preparar antes de entrar al aula

1. Abre las pestañas de la [rama final](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/tree/parte3), el [pipeline verde](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml?query=branch%3Aparte3) y el [pipeline rojo](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml?query=branch%3Aevidencia-gate-sast). Descarga los artefactos de las ejecuciones que vas a presentar.
2. Ten a mano las tres cuentas ficticias y sus factores. Usa un perfil de navegador por rol, o cierra sesión antes de cambiar de usuario. Sincroniza la hora del dispositivo autenticador y el equipo de la demo.
3. Lleva una copia local de los informes. En el artefacto `security-<SHA>` están `tests.trx`, NuGet, Trivy, `vault.txt`, `transport.txt` y `zap/zap.png`. En `sast-<SHA>` están los reportes de Semgrep. En `sonarqube-<SHA>` están `sonarqube.png`, `quality-gate.json` y el SHA analizado.
4. Deja disponible la grabación de Burp y la evidencia original que traiga el equipo. Los archivos del repositorio ya identificados como ilustraciones sirven para explicar el contexto. [Inventario y revisión CVSS](../fase1/cvss-verificado.md)

### Encender el laboratorio final

Desde el repositorio, con Docker Compose, OpenSSL, `jq` y `curl` disponibles:

```bash
git switch parte3
git pull --ff-only
bash scripts/prepare-vault.sh
docker compose -f compose.yaml -f compose.vault.yaml \
  --env-file .minishop-local/compose.env up -d --build
curl --cacert .minishop-local/shop/tls.crt https://127.0.0.1:5080/api/health
bash scripts/verify-transport.sh
```

Debes ver `Healthy`, dos conexiones TLS verificadas y `HTTP 413` para el cuerpo fuera del límite. Abre `https://127.0.0.1:5080` con el certificado local configurado en el navegador.

### Enrolar las cuentas una vez

```bash
for account in cliente-a vendedor-lab admin-lab; do
  docker compose -f compose.yaml -f compose.vault.yaml \
    --env-file .minishop-local/compose.env exec -T shop \
    dotnet MiniShop.Api.dll enroll-totp "$account" "/data/$account.otp"
done
```

Importa las URI privadas en el autenticador antes de presentar. Si ya enrolaste una cuenta, usa el factor existente. Los archivos `.otp` son material de preparación y deben quedar fuera de la pantalla y de los artefactos. [Cuentas sintéticas](../../src/MiniShop.Api/Data/LabDataSeeder.cs)

## 2. Presentar el caso y el antes

1. Abre el [DFD](../../threat-model/dfd.md) y señala el navegador, la aplicación, PostgreSQL y los límites de confianza. En el [STRIDE](../../threat-model/stride.md), muestra las seis categorías y las diez amenazas.
2. Identifica `1d64f02` como referencia de Fase 1. Usa el [informe CVSS](../fase1/cvss-verificado.md) para explicar el impacto de cada hallazgo y la evidencia que lo sustenta.
3. Por cada hallazgo, presenta el registro histórico disponible y la corrección del [diff](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/compare/1d64f02...parte3). Para el requisito de Burp, usa la grabación auténtica del equipo.

## 3. Presentar el después en la tienda

| Orden | Acción | Resultado esperado |
|---|---|---|
| 1 | Iniciar sesión como **Vendedor** con contraseña y TOTP. Crear un producto, editar el nombre y el precio, comprobarlo en el catálogo y eliminarlo. | Se muestran los cambios del producto propio. Haz este recorrido antes del checkout o usa un producto distinto al que compras. |
| 2 | Iniciar sesión como **Cliente**. Agregar un producto, cambiar unidades, confirmar el pedido y consultar el detalle. | El pedido aparece en su cuenta y el carrito queda vacío. |
| 3 | Con la cuenta **Cliente**, abrir `/Admin` por navegación directa. | El servidor devuelve `403`. |
| 4 | Iniciar sesión como **Admin** y abrir su panel. | El panel se abre con esa identidad. |
| 5 | Mostrar `Set-Cookie` y `Content-Security-Policy` en el inspector del navegador. | La cookie de sesión incluye `HttpOnly`, `Secure` y `SameSite=Strict`. La respuesta trae CSP. |

Usa los nombres de las regresiones para enlazar cada hallazgo con su prueba en el TRX o en el código. [Suite Blue Team](../../tests/MiniShop.Api.Tests/BlueTeamTests.cs)

| Hallazgo | Prueba que debes mostrar | Evidencia esperada |
|---|---|---|
| SQLi | `SearchMatchesLiteralTextAndRejectsExcessiveInput` | El buscador trata texto de prueba como datos y rechaza entradas fuera de límite. |
| XSS | `CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders` | El marcado de ejemplo se muestra como texto y la sesión usa cookies seguras. |
| IDOR/BOLA | `OwnersAndRolePoliciesCoverReadsWritesAndCheckout` | El propietario y el Admin autorizado obtienen acceso permitido. Las solicitudes sobre recursos ajenos reciben `403`. |
| Autenticación | `LoginIsUniformAndLocksOnTheFifthFailure` y `RedisSharesAuthenticationLimitAcrossHostsAndEntryPoints` | Respuesta uniforme, bloqueo tras cinco fallos y límite compartido entre instancias. |
| JWT | `JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations` y `RefreshRotatesAtomicallyAndReplayRevokesTheFamily` | RS256 con vigencia de 15 minutos, rechazo de tokens ajenos o vencidos y renovación rotativa en base de datos. |

Para ejecutar las pruebas en vivo, prepara PostgreSQL y Redis con la [guía de pruebas](../../tests/README.md). Con los dos servicios listos:

```bash
dotnet test tests/MiniShop.Api.Tests/MiniShop.Api.Tests.csproj \
  --filter FullyQualifiedName~BlueTeamTests \
  --logger 'console;verbosity=normal'
```

## 4. Mostrar los dos pipelines de GitHub

### Rojo · `evidencia-gate-sast`

1. En GitHub abre **Actions → security** y elige una ejecución de `evidencia-gate-sast`.
2. Abre **sast → Semgrep gate against the archived source**.
3. Señala **2 findings, 2 blocking** y **exit code 1**. Descarga `semgrep-historical.json` y ubica F1-10 y F1-11. El gate analiza el código archivado de `1d64f02`.
4. Explica que el estado rojo viene de la política de seguridad aplicada a ese código, mientras la rama corregida conserva sus controles. Confirma previamente con el docente que esta modalidad satisface su criterio de defensa.

### Verde · `parte3`

1. Abre la ejecución de `parte3` y muestra el SHA de la revisión.
2. En **sast**, muestra que Semgrep aprobó el código final y reconoció los dos hallazgos del histórico.
3. En **checks**, muestra las pruebas, NuGet, Trivy, la imagen no-root, Vault, HTTPS y ZAP. Abre la captura de ZAP y señala el umbral de alertas medias y altas.
4. En **sonarqube**, muestra el gate de seguridad de SonarQube Community Build. Abre `quality-gate.json` y la captura del mismo artefacto. El job `sonar-cloud` corresponde a una integración opcional con cuenta externa.

### Repetir la demostración

En **Actions → security → Run workflow**, selecciona primero `evidencia-gate-sast` y después `parte3`. Cada ejecución aplica el comportamiento de su rama. En el aula, usa las ejecuciones terminadas como respaldo mientras corren las nuevas.

Puedes comprobar el gate sin esperar al runner:

```bash
mkdir -p artifacts/defensa
status=0
bash scripts/scan-semgrep.sh historical artifacts/defensa/semgrep-historical.json || status=$?
test "$status" -eq 1
jq '.findings[] | {finding, severity, rule}' artifacts/defensa/semgrep-historical.json

bash scripts/scan-semgrep.sh current artifacts/defensa/semgrep-current.json
jq '.findings | length' artifacts/defensa/semgrep-current.json
```

Espera dos hallazgos `HIGH` en el primer informe y `0` en el segundo. Para repetir ZAP o SonarQube localmente usa `bash scripts/scan-zap.sh artifacts/defensa/zap` y `bash scripts/scan-sonarqube.sh artifacts/defensa/sonarqube`.

## 5. Cerrar la presentación

- Entrega el enlace a `parte3`, el informe de Fase 1, el informe Blue Team, los runs rojo y verde, las capturas y la matriz ASVS.
- Explica el alcance evaluado de ASVS y las brechas registradas. Cierra con la carta a gerencia y las lecciones aprendidas. [Informe Blue Team](README.md)
- Cuando termine la prueba local, detén el entorno con los dos archivos de Compose.

```bash
docker compose -f compose.yaml -f compose.vault.yaml \
  --env-file .minishop-local/compose.env down
```
