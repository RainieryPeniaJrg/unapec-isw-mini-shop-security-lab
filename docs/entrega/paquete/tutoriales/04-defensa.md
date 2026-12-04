# 4. Defensa · cómo mostrar el antes, el después y los dos pipelines

## 4.1 Preparar el escritorio

1. Abre el PowerPoint en modo presentación y ten el PDF como respaldo.
2. Arranca el panel y ejecuta los escaneos con el [procedimiento Linux](01-linux.md) o el [procedimiento Windows](02-windows.md).
3. Abre tres perfiles para Cliente, Vendedor y Admin. Enróllalos previamente y deja los factores fuera de la proyección.
4. Abre los runs verde y rojo terminados. Ubica los jobs `sast`, `checks` y `sonarqube`, los artefactos y el reporte ZAP.
5. Abre el [DFD/STRIDE](../Modelo-de-Amenazas.md), el [informe](../LogicStore-Informe-Final.pdf) y el [guion por diapositiva](../Guion-Presentacion.md).
6. Verifica que el docente pueda abrir el repositorio y descargar los artefactos. Conserva el ZIP si la retención de Actions caduca.

## 4.2 Contar el antes con evidencia rastreable

Empieza con el DFD y señala qué cruza cada límite de confianza. Abre la [comparación 1d64f02 → cbe7dee](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/compare/1d64f02...cbe7dee). Observa los archivos modificados y llega desde cada hallazgo hasta su corrección. En terminal:

```bash
git rev-parse --short HEAD
git diff --stat 1d64f02..HEAD -- src tests Dockerfile .github/workflows/security.yml
git diff --name-status 1d64f02..HEAD -- src tests
```

| Hallazgo histórico | Qué consta en los registros | Qué mostrar del código corregido |
|---|---|---|
| F1-10 · SQLi ciega · CVSS 5.3 | Exposición de metadatos de la base y nombres de tablas. Semgrep registra el patrón histórico. | Búsqueda parametrizada con EF Core, validación y regresión de búsqueda literal. |
| F1-11 · XSS almacenado · CVSS 6.8 | Exposición de sesión desde contenido persistente. Semgrep registra el patrón histórico. | Codificación Razor, CSP, CSRF y cookie con `HttpOnly`, `Secure` y `SameSite=Strict`. |
| F1-12 · IDOR/BOLA · CVSS 8.1 | Registros de lectura de recursos ajenos, edición de carrito y acceso administrativo. Si se exige edición histórica del pedido, queda pendiente su registro. | Policies de rol y validación de propietario. Presenta 403 de Cliente y 200 de Admin en la misma ruta. |
| F1-13 · Autenticación · CVSS 5.3 | Respuestas distinguibles y ausencia de límite de intentos. | Respuesta uniforme, bcrypt 12, Redis, bloqueo por cuenta tras cinco fallos y TOTP. |
| F1-14 · JWT · CVSS 8.1 | Elevación histórica mediante firma simétrica débil. | RS256, expiración de 15 minutos, issuer/audience y renovación rotativa. |

Los mockups de Burp sirven como ilustraciones. Para acreditar la parte manual, adjunta el video y las capturas o sesión auténtica del equipo. [Inventario CVSS y evidencia](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/docs/fase1/cvss-verificado.md)

## 4.3 Demostrar la tienda corregida

1. En Vendedor abre **Gestionar productos**. Crea un producto de ensayo, edita nombre y precio, comprueba el cambio en el catálogo y elimínalo. Usa otro producto para checkout.
2. En Cliente abre el catálogo, consulta un producto y agrega una unidad. Abre **Carrito**, cambia cantidad, confirma el pedido y verifica el detalle en **Pedidos**.
3. Mantén la sesión de Cliente y abre `https://127.0.0.1:5080/api/admin`. En **F12 → Red** señala el estado 403.
4. Abre el panel Admin en su perfil separado. Consulta la misma ruta API y señala el estado 200.
5. Muestra CSP y los atributos de cookie en Red. Abre el TRX para explicar las regresiones, incluidas concurrencia y renovación. Si cambiaste el puerto, toma el origen desde el panel y añade `/api/admin`.

| Control | Nombre en el TRX |
|---|---|
| SQLi | `SearchMatchesLiteralTextAndRejectsExcessiveInput` |
| XSS y cabeceras | `CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders` |
| RBAC y propiedad | `OwnersAndRolePoliciesCoverReadsWritesAndCheckout` |
| Bloqueo y Redis | `LoginIsUniformAndLocksOnTheFifthFailure`, `RedisSharesAuthenticationLimitAcrossHostsAndEntryPoints` |
| JWT y refresh | `JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations`, `RefreshRotatesAtomicallyAndReplayRevokesTheFamily` |

[Suite Blue Team](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/tests/MiniShop.Api.Tests/BlueTeamTests.cs)

## 4.4 Ejecutar los pipelines desde GitHub

1. Inicia sesión en GitHub con permiso de escritura y entra a **Actions → security**. Pulsa **Run workflow** y abre **Branch**.
2. Elige **evidencia-gate-sast** y confirma. Abre **sast → Semgrep gate against the archived source**. El rojo esperado es **2 High bloqueantes** con salida 1. El gate usa el código archivado `1d64f02`.
3. Vuelve a **Run workflow** y elige **parte3**. Abre **sast**, **checks** y **sonarqube**. Señala Semgrep en cero, 15 pruebas, NuGet, Trivy, Vault, TLS, ZAP y el gate Sonar. El job opcional de SonarQube Cloud puede quedar omitido.
4. En los dos runs verifica fecha, rama, SHA y paso decisivo. Descarga los ZIP en **Artifacts**. Muestra las capturas originales de SonarQube y ZAP.
5. Mientras corren los nuevos, presenta el [verde verificado](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271) y el [rojo verificado](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231711696). Para la condición de reintroducción, confirma si el docente acepta el gate sobre código archivado.

Si **Run workflow** no aparece, verifica sesión, permiso de escritura y que elegiste `security` en el lateral de Actions. Puedes repetir también el contraste defensivo local. [Guía de GitHub](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)

```bash
mkdir -p artifacts/defensa
status=0
bash scripts/scan-semgrep.sh historical artifacts/defensa/semgrep-historical.json || status=$?
printf 'Código del gate histórico: %s\n' "$status"
jq -r '.findings[] | "\(.finding) \(.severity)"' artifacts/defensa/semgrep-historical.json
bash scripts/scan-semgrep.sh current artifacts/defensa/semgrep-current.json
jq '.findings | length' artifacts/defensa/semgrep-current.json
```

## 4.5 Preguntas para el ensayo

- **¿Por qué falla el rojo?** Aplica reglas bloqueantes al árbol de Fase 1. Dos coincidencias High determinan el estado rojo. El reporte apunta a F1-10 y F1-11.
- **¿Qué sustenta el cambio de autorización?** La policy valida el rol y el servicio valida el propietario. 403/200 prueba la ruta administrativa y la suite abarca lecturas, escrituras y checkout.
- **¿Qué significa el verde de ZAP?** El gate verificó cero medias o altas en el contexto pasivo. El reporte enumera también los avisos informativos.
- **¿Por qué SAST y DAST?** SAST revisa patrones y propiedades de código. DAST examina respuestas del servicio. Las pruebas aportan evidencia de roles, sesiones y consistencia.
- **¿Está acreditado ASVS L2?** Se verificaron 40 requisitos en el alcance, con 12 parciales, 69 no aplicables y 132 pendientes. Enseña una fila de la matriz y su evidencia.
- **¿Qué queda para el cierre académico?** La evidencia original de Burp, la aceptación de la modalidad del gate rojo y la defensa en vivo.
