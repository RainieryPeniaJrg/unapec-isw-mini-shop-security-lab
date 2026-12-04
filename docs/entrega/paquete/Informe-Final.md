# LogicStore · Informe final Blue Team

**UNAPEC · Seguridad de Software (ISW) · Proyecto Integrador Avanzado**  
**Ciclo completo de Red Team + Blue Team en una aplicación real**  
Equipo LogicStore · Entrega de referencia del 3 de diciembre de 2026

## Decisión de entrega

La rama `parte3` de LogicStore implementa y verifica las correcciones de los cinco hallazgos del laboratorio. La ejecución verde **47231701271** asocia las pruebas, el análisis estático, los escaneos y las comprobaciones de infraestructura con el commit **cbe7dee58650920092fc13d0b733d297417f13c5**. La ejecución roja **47231711696** demuestra que Semgrep bloquea los dos hallazgos High al evaluar la referencia histórica `1d64f02`. El equipo académico debe adjuntar la evidencia original de Burp, presentar la defensa y confirmar con el docente la modalidad del gate rojo. [Repositorio](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab) · [Run verde](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271) · [Run rojo](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231711696)

## 1. Aplicación y alcance

LogicStore es una tienda propia en .NET 10, ASP.NET Core MVC/Razor y API REST, PostgreSQL, Redis y Docker Compose, con código versionado en Git. Cliente inicia sesión, compra y consulta sus pedidos. Vendedor gestiona sus productos. Admin accede a la administración. La muestra usa identidades, productos, carritos y pedidos sintéticos. [Rama corregida](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/tree/parte3) · [Capturas y procedencia](Fuentes-y-Evidencias.md)

## 2. Threat modeling y CVSS

En el DFD de Fase 1 hay límites entre navegador y aplicación, herramientas de evaluación y laboratorio, aplicación y PostgreSQL, y contenedor y host. Los activos incluyen identidad y roles, sesión/JWT, catálogo y precios, comentarios, carritos, pedidos y disponibilidad. Los puntos de entrada incluyen login, búsqueda, comentarios, operaciones por ID y administración. La arquitectura final incorpora Redis y Vault. [DFD](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/threat-model/dfd.md) · [STRIDE completo](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/threat-model/stride.md)

| STRIDE | Amenazas registradas | Activo o flujo |
|---|---|---|
| S · Suplantación | S-01 enumeración de identidades · S-02 suplantación por token | Autenticación y roles |
| T · Alteración | T-01 manipulación de consultas · T-02 escritura sobre un recurso ajeno | Catálogo y carrito |
| R · Repudio | R-01 falta de trazabilidad atribuible | Cambios de producto/pedido |
| I · Divulgación | I-01 exposición de sesión · I-02 lectura de recursos ajenos · I-03 enumeración de usuarios | Sesión, pedidos e identidades |
| D · Denegación | D-01 volumen abusivo de intentos de login | Disponibilidad |
| E · Elevación | E-01 acceso administrativo desde Cliente | Funciones privilegiadas |

| Hallazgo | Vector base CVSS v3.1 | Resultado histórico |
|---|---|---|
| F1-10 · SQLi ciega · **5.3 media** | `AV:N/AC:L/PR:N/UI:N/S:U/C:L/I:N/A:N` | Registros de extracción de metadatos de la base y nombres de tablas. |
| F1-11 · XSS almacenado · **6.8 media** | `AV:N/AC:L/PR:L/UI:R/S:C/C:H/I:N/A:N` | Registros de exposición de la sesión ficticia desde contenido persistente. |
| F1-12 · IDOR/BOLA · **8.1 alta** | `AV:N/AC:L/PR:L/UI:N/S:U/C:H/I:H/A:N` | Registro de lectura de un pedido, lectura y edición de un carrito ajeno y acceso administrativo. |
| F1-13 · Autenticación débil · **5.3 media** | `AV:N/AC:L/PR:N/UI:N/S:U/C:L/I:N/A:N` | Registros de enumeración y de intentos sin limitación. |
| F1-14 · JWT con secreto débil · **8.1 alta** | `AV:N/AC:L/PR:L/UI:N/S:U/C:H/I:H/A:N` | Registro de elevación de Cliente a Admin por una debilidad de firma. |

Los vectores llevan el prefijo `CVSS:3.1/`. Se usan los puntajes recalculados por la revisión final. Para F1-12 y F1-14 se aplicó `S:U` porque la autoridad de seguridad es la misma aplicación. Las imágenes históricas de Burp del repositorio se identificaron como ilustraciones. La grabación y la sesión de Burp original siguen pendientes. Si se exige evidencia histórica de edición de un pedido, también queda pendiente. [Informe CVSS y fuentes](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/docs/fase1/cvss-verificado.md) · [Especificación FIRST](https://www.first.org/cvss/v3.1/specification-document)

## 3. Secure coding · antes, después y evidencia

| Hallazgo | Antes | Después | Verificación final |
|---|---|---|---|
| F1-10 | Ruta histórica de búsqueda construía SQL con datos de entrada. | LINQ/EF Core parametrizado. SQL explícito para bloqueos transaccionales con parámetros. Lista permitida en DTO de identidad/TOTP y búsqueda de texto libre validada por longitud y caracteres de control. | `SearchMatchesLiteralTextAndRejectsExcessiveInput`. |
| F1-11 | Una vista renderizaba directamente contenido persistente. | Razor codifica el contenido, CSP restrictiva, protección CSRF y cookies `HttpOnly`, `Secure` y `SameSite=Strict`. | `CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders`. |
| F1-12 | El contexto del rol y el propietario quedaba fuera de verificaciones de rutas. | Middleware de autenticación y autorización con policies RBAC. La capa de servicio valida ownership como atributo del recurso para carrito, pedido y producto. | `OwnersAndRolePoliciesCoverReadsWritesAndCheckout`. |
| F1-13 | El login distinguía cuentas y no limitaba intentos. | Respuesta uniforme, bcrypt con costo 12, Redis compartido, bloqueo por cuenta a los 5 fallos durante 15 minutos y TOTP de un solo uso vía Otp.NET. | `LoginIsUniformAndLocksOnTheFifthFailure` y `RedisSharesAuthenticationLimitAcrossHostsAndEntryPoints`. |
| F1-14 | El token usaba una firma simétrica con secreto débil. | RS256, validación de emisor y audiencia, 15 minutos, refresh opaco con hash en PostgreSQL, rotación atómica y revocación de familia ante reutilización. | `JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations` y `RefreshRotatesAtomicallyAndReplayRevokesTheFamily`. |

Vault KV v2 entrega tres valores sensibles de configuración con una política de lectura acotada. La aplicación también admite configuración por entorno y mantiene archivos locales de configuración, certificados y factores fuera de Git. El .NET equivalente de las librerías TOTP de la consigna es Otp.NET. [Diff Git antes y después](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/compare/1d64f02...cbe7dee) · [Suite Blue Team](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/tests/MiniShop.Api.Tests/BlueTeamTests.cs) · [Secretos](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/SECURITY.md)

## 4. DevSecOps · revisión y resultados

| Capa | Resultado observado | Evidencia |
|---|---|---|
| Pruebas | 15 aprobadas, 0 fallidas. | [TRX](evidencias/checks/tests.trx) |
| SAST · Semgrep | 0 hallazgos en código final. 2 High en el histórico, F1-10 y F1-11. El job rojo falló en el gate estático. | [Final](evidencias/sast/semgrep-current.json) · [Rojo](evidencias/sast-rojo/semgrep-historical.json) |
| SAST · SonarQube | Community Build, quality gate `UNAPEC Security` aprobado con calificación A y 0 incidencias de seguridad. El tablero indica 7 incidencias de mantenibilidad. | [Tablero](evidencias/sonarqube/sonarqube.png) · [Gate](evidencias/sonarqube/quality-gate.json) |
| SCA | NuGet sin paquetes vulnerables reportados en app y pruebas. Trivy sin vulnerabilidades CRITICAL en la imagen y dentro del filtro aplicado al filesystem. | [NuGet app](evidencias/checks/nuget-app.json) · [NuGet tests](evidencias/checks/nuget-tests.json) · [Trivy FS](evidencias/checks/trivy-fs.json) · [Trivy imagen](evidencias/checks/trivy-image.json) |
| DAST · OWASP ZAP | Baseline pasivo del contenedor HTTPS. 0 altas, 0 medias, 0 bajas y 2 informativas. El informe histórico tiene 2 medias, 5 bajas y 4 informativas en otra versión y alcance de escáner. | [ZAP HTML final](evidencias/checks/zap/zap.html) · [ZAP JSON histórico](evidencias/zap-historico.json) |
| Contenedor y secretos | Dockerfile multietapa y proceso no root. Vault proyectó 3 valores, TLS 1.2 y 1.3 se verificaron y un cuerpo excedido recibió HTTP 413. | [Workflow](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/.github/workflows/security.yml) · [Vault](evidencias/checks/vault.txt) · [TLS](evidencias/checks/transport.txt) |

El gate de SonarQube mide la condición de seguridad configurada. El panel documenta alcance limitado del análisis Community Build y 0.0 % de cobertura importada. Las 15 pruebas se verifican de forma independiente en el TRX. El job opcional de SonarQube Cloud quedó omitido. El rojo se obtiene al analizar el árbol archivado de forma estática, con aceptación docente pendiente para la condición de reintroducción. ZAP pasivo prueba las rutas descubiertas en su contexto, mientras las regresiones cubren autorización, autenticación y sesiones. [Pasos GitHub](evidencias/jobs-github.json) · [Plano ZAP](evidencias/checks/zap/zap-plan.yaml) · [Política de calidad Sonar](evidencias/sonarqube/quality-gate.json)

## 5. ASVS 5.0.0 hasta nivel 2

De 253 requisitos de L1 y L2, **40** están verificados en el alcance, **12** parciales, **69** fuera de aplicación por diseño y **132** pendientes de evaluación. La matriz enlaza controles de codificación y consultas V1.2, sesiones y cabeceras V3, TOTP V6 y otras verificaciones del proyecto. La evaluación formal de conformidad integral L2 sigue abierta. [Matriz ASVS](evidencias/asvs-l2.csv) · [OWASP ASVS](https://asvs.owasp.org/)

## 6. Carta de remediación a gerencia

Estimada gerencia:

La revisión inicial reveló riesgos para la confidencialidad de sesiones y pedidos y el acceso a funciones administrativas. La versión corregida restringe cada operación al rol y al dueño autorizado. El acceso exige un segundo factor, los intentos se limitan y las credenciales temporales se renuevan de forma controlada. El pipeline conserva pruebas del código entregado y puede detener cambios que reproduzcan patrones detectados.

El equipo de desarrollo mantiene las pruebas de autorización y autenticación. La operación custodia claves y factores y revisa los resultados de cada ejecución. La evaluación integral ASVS y la validación académica de la evidencia histórica se completan como actividades de cierre.

Atentamente,  
Equipo LogicStore

## 7. Lecciones aprendidas

- La autorización debe comprobarse en el servidor para cada recurso. Las pruebas deben incluir permisos válidos y denegados.
- La parametrización y la codificación contextual son controles distintos. CSP y cookies limitan el impacto del contenido persistente.
- Los reintentos y las instancias concurrentes cuentan para login y renovación. Redis y las transacciones permiten comprobar ese comportamiento.
- Los reportes necesitan un SHA, un alcance y una fecha. Los escáneres y las pruebas de integración responden preguntas diferentes.

## 8. Matriz de la rúbrica y defensa

| Criterio final | Peso | Evidencia y estado |
|---|---:|---|
| Pentesting real con Burp | 25 % | Historial registrado para cinco casos y reporte ZAP histórico. Original de Burp y video pendientes. |
| Threat Model y CVSS | 15 % | DFD, 10 amenazas STRIDE y 5 vectores CVSS recalculados. |
| Secure Coding | 30 % | Controles vinculados al diff, a regresiones y a la verificación funcional. |
| DevSecOps | 20 % | Runs oficiales de CI, capturas SonarQube/ZAP y evidencia de rechazo SAST. |
| Documentación y defensa | 10 % | Informe, guion, panel y matriz ASVS. Exposición en vivo pendiente. |

Para la exposición, abre el panel local, muestra una regresión por hallazgo y compara los dos runs archivados. Desde Actions se pueden solicitar nuevas ejecuciones en ambas ramas. Deja visibles como respaldo las ya terminadas. [Guion de presentación](Guion-Presentacion.md) · [Guía Linux](Guia-Linux.md) · [Índice de evidencias](Fuentes-y-Evidencias.md)

## Anexo visual · capturas originales del run verde

<div class="scan-proof">
  <figure>
    <img src="evidencias/sonarqube/sonarqube.png" alt="Tablero de SonarQube: quality gate Passed y seguridad A">
    <figcaption>SonarQube · gate UNAPEC Security · artefacto 15785134436.</figcaption>
  </figure>
  <figure>
    <img src="evidencias/checks/zap/zap.png" alt="ZAP: cero alertas altas, medias o bajas y dos informativas">
    <figcaption>OWASP ZAP Baseline · artefacto 15786313527.</figcaption>
  </figure>
</div>

Las capturas a resolución original, los resultados sin resumir y sus sumas SHA-256 están en el paquete de evidencias. [Job SonarQube](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271/job/144700179998) · [Job checks](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271/job/144700179784)
