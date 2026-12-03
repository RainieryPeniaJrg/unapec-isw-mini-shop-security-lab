# Cierre Blue Team · rama `parte3`

La implementación parte de `main` en `1d64f02557710bd506788af05c374f259875f03c`. El alcance y los criterios vienen del [plan maestro](../plan-maestro.md), la [especificación](../especificacion-proyecto.md) y la [matriz de entregables](../matriz-entregables.md). La evidencia de origen y las cifras de esta tabla se detallan en la [validación CVSS de Fase 1](../fase1/cvss-verificado.md).

## Hallazgos y correcciones

| Hallazgo y CVSS revisado | Control en `parte3` | Evidencia de regresión |
|---|---|---|
| F1-10 · SQLi en búsqueda · 5.3 | Búsqueda LINQ/EF Core con valores parametrizados. Máximo de 120 caracteres y rechazo de controles. Se eliminó el camino SQL del laboratorio. | `SearchMatchesLiteralTextAndRejectsExcessiveInput` comprueba búsqueda literal con signos, entradas fuera de rango y catálogo funcional. |
| F1-11 · XSS almacenado y exposición de sesión · 6.8 | Codificación Razor, CSP restrictiva, cookies `Secure`, `HttpOnly` y `SameSite=Strict`, protección CSRF. Se eliminó el colector. | `CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders` prueba HTML codificado, política de navegador, cookie y escritura sin CSRF. |
| F1-12 · IDOR/BOLA y acceso administrativo · 8.1 | Policies de rol para MVC y API. Los servicios verifican propietario de carrito, pedido, checkout y producto antes de permitir operaciones. | `OwnersAndRolePoliciesCoverReadsWritesAndCheckout` cubre lecturas y escrituras de recursos ajenos, rol administrativo y operaciones legítimas. |
| F1-13 · Enumeración y ausencia de límite · 5.3 | Respuesta uniforme, verificación ficticia equivalente en rutas de cuenta desconocida, bcrypt 12, límite IP en Redis, bloqueo por cuenta en PostgreSQL durante 15 minutos tras cinco fallos y TOTP obligatorio de un solo uso. | `LoginIsUniformAndLocksOnTheFifthFailure`, `LoginMigratesLegacyHashOnlyAfterBothFactors` y `RedisSharesAuthenticationLimitAcrossHostsAndEntryPoints`. |
| F1-14 · JWT con firma débil · 8.1 | RS256 con clave privada externa y verificación con clave pública, emisor y audiencia fijos, vigencia de 15 minutos, refresh opaco con hash, expiración absoluta de siete días y revocación de la familia ante reutilización. | `JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations` y `RefreshRotatesAtomicallyAndReplayRevokesTheFamily`. |
| ZAP · CSP, anti-clickjacking y cabeceras de aislamiento | CSP, `X-Frame-Options`, `X-Content-Type-Options`, COEP, COOP, CORP, HSTS, política de permisos y de referencia, `Cache-Control: no-store`. | Comprobación HTTPS y comparación de ZAP con el informe histórico. |

Los nombres de prueba corresponden a la [suite de seguridad](../../tests/MiniShop.Api.Tests/BlueTeamTests.cs). La migración conserva los registros de las tablas existentes. Las cuentas anteriores se enrolan por CLI y sus hashes se actualizan cuando completan ambos factores.

## Seguimiento de los entregables

| ID | Resultado esperado y evidencia |
|---|---|
| F2-01 a F2-02 | LINQ/EF y parámetros SQL explícitos donde se requiere bloqueo transaccional. Validación de búsquedas y DTO de actualización. |
| F2-03 a F2-05 | Cabeceras comprobables por HTTPS, cookies seguras, policies y validación de ownership por servicio. |
| F2-06 a F2-09 | Hash bcrypt 12, contraseña completa preprocesada con SHA-384, migración del hash anterior, Redis compartido, bloqueo durable y enrolamiento TOTP fuera de banda por CLI. El formulario entrega ambos factores en una sola solicitud. |
| F2-10 a F2-11 | JWT RS256 de 15 minutos. Rotación y revocación de refresh bajo bloqueo de fila por cuenta. |
| F2-12 | Configuración local excluida de Git y Docker. CI utiliza Vault KV v2 para proyectar credenciales y la clave RSA. El anillo de protección está cifrado. [Configuración](../../SECURITY.md) |
| F2-13 | Regresiones defensivas y trazabilidad Antes/Después de los cinco hallazgos documentados. |
| F2-14, F2-16 a F2-19 | `security.yml` ejecuta pruebas, NuGet, Trivy, verificación no-root y ZAP pasivo. El índice de entrega enlaza las ejecuciones en GitHub. |
| F2-15 y F2-20 | Semgrep valida dos hallazgos High históricos y el código final. CI publica capturas de ZAP y SonarQube Community Build. El gate de SonarQube exige calificación A de seguridad sobre el código analizado. |
| F2-21 | El filtro ZAP rechaza el informe archivado con alertas Medium. La rama `evidencia-gate-sast` ejecuta el gate Semgrep sobre el código histórico como demostración controlada. |
| F2-22 a F2-25 | Esta tabla, el diff respecto de `main`, la carta, las lecciones aprendidas y la matriz ASVS recogen la evidencia. |
| F2-26 a F2-27 | Guion y referencias locales `fase1-redteam` y `fase2-blueteam`. Quedan la defensa presencial, la verificación del acceso del docente y la publicación de las referencias remotas. |

## Regresiones y reportes

ZAP Baseline recorre rutas públicas por HTTPS sin escaneo activo. El gate acepta informes del objetivo esperado sin alertas Medium o High. Las comprobaciones autenticadas de roles, propiedad y sesiones las ejecuta xUnit. NuGet audita el árbol directo y transitivo. Trivy bloquea CRITICAL y conserva los reportes JSON.

| Verificación local en `parte3` | Resultado |
|---|---|
| xUnit y EF Core | 15 pruebas aprobadas, 0 fallos y 0 omitidas. La instantánea de EF coincide con la última migración. |
| Docker y HTTPS | La imagen multietapa arranca con UID 1654. Se verificaron enrolamiento CLI, inicio de sesión TOTP, carrito propio, renovación y revocación usando el certificado del Compose. |
| NuGet Audit | 0 avisos en dependencias directas o transitivas de los proyectos de aplicación y pruebas. |
| Trivy 0.77.0 | 0 vulnerabilidades CRITICAL en el árbol y en la imagen final. El escaneo del árbol tampoco detectó secretos CRITICAL. |
| ZAP 2.17.1 | 14 URL públicas recorridas con envío de formularios deshabilitado. El baseline archivado tenía 2 alertas medias y 5 bajas. El final registró 0 altas, 0 medias, 0 bajas y 2 informativas asociadas a caché y gestión de sesión. |
| SonarQube Community Build | El primer gate señaló S2077 en el DDL de validación del esquema histórico. La revisión liga el nombre como parámetro de transacción y PostgreSQL lo delimita como identificador mediante `format('%I', ...)`. Las pruebas de persistencia cubren la adopción y el rollback. [Documentación PostgreSQL](https://www.postgresql.org/docs/18/plpgsql-statements.html) |
| actionlint | Workflow aceptado por el validador local. |

Los conteos, versiones, referencia del código y datos de la imagen quedaron en la [evidencia local](evidencia-local.json).

```bash
bash scripts/verify-zap-report.sh evidencias/zap-scan/zap-report.json http://127.0.0.1:5081
```

El comando anterior debe devolver código 1 por las alertas Medium del informe histórico. El [workflow](../../.github/workflows/security.yml) liga cada artefacto a su SHA, referencia y hora UTC.

## Carta de remediación

Al equipo responsable de LogicStore:

La evaluación inicial identificó fallas que permitían acceder a pedidos ajenos, asumir permisos de administrador y comprometer sesiones. La versión final comprueba los permisos y la propiedad antes de acceder a esos datos, exige un segundo factor y limita el uso de las credenciales de sesión. También protege las páginas y reduce la exposición de los servicios de datos.

El equipo de desarrollo mantiene las pruebas de cada corrección. La persona responsable del pipeline debe registrar el último resultado asociado al código entregado, incluyendo SonarQube Cloud. El operador debe custodiar las claves y verificar la identidad del titular antes de recuperar un segundo factor. La preparación de la defensa y la entrega formal corresponden al equipo académico.

## Lecciones aprendidas

- La revisión del catálogo debe comprobar que ninguna configuración habilite consultas construidas con texto de la solicitud.
- Un botón oculto deja de ser relevante en cuanto se llama a la API directamente. La verificación pertenece al servidor y debe cubrir cada recurso.
- Una prueba del formulario y una prueba de la API aportan evidencia distinta. Conviene validar también qué ocurre cuando el login cruza réplicas o el cliente reintenta una renovación.
- Un escaneo público de cabeceras tiene alcance diferente a una prueba autenticada de autorización. Los resultados deben quedar asociados al commit y a su entorno.

## Guion de defensa

1. Abrir la matriz de hallazgos y la revisión de referencia. Mostrar la evidencia de Fase 1 y las correcciones en `git diff 1d64f02..c71e740 -- src`.
2. Iniciar el Compose final en HTTPS. Enrolar una cuenta ficticia, iniciar sesión con TOTP y comprobar que la cuenta accede a su carrito. Abrir las regresiones de propiedad, sesión, comentarios y búsqueda.
3. Mostrar que el gate rechaza el informe ZAP archivado y que aprueba el informe generado en el entorno final. Revisar NuGet y Trivy junto con el origen de los reportes.
4. Presentar el gate de SonarQube Community Build y los runs de CI. Verificar el acceso del docente a los artefactos. [Defensa paso a paso](defensa-paso-a-paso.md)

## Selección ASVS 5.0.0 hasta nivel 2

| Requisito | Control y evidencia | Alcance |
|---|---|---|
| V1.2.1, V1.2.4 | Codificación de comentarios en HTML y consultas EF parametrizadas. Regresiones de comentarios y búsqueda. | Catálogo y comentarios. |
| V3.3.1, V3.3.2, V3.3.4 | Cookies HTTPS, `SameSite=Strict` y `HttpOnly`. Regresión MVC. | Cookie de sesión y antifalsificación. |
| V3.4.1, V3.4.3, V3.4.6 | HSTS, CSP y defensa de enmarcado. Cabeceras de HTTPS y ZAP. | Interfaz local. |
| V6.5.1, V6.5.3, V6.5.5 | Semilla aleatoria de 160 bits, paso TOTP de 30 segundos y rechazo de reutilización. | Segundo factor de la tienda. |
| V6.3.1, V6.3.3, V6.3.4 | Límite distribuido, bloqueo por cuenta y factores obligatorios en MVC y API. | Inicio de sesión. |
| V8.2.1, V8.2.2 | Policies y verificación de propietario. Regresión de permisos y operaciones legítimas. | Catálogo, carrito, pedidos y administración. |
| V9.1.1, V9.2.1, V9.2.2, V9.2.3 | Validación de firma RS256, vigencia, tipo y audiencia. Regresión de confianza JWT. | Tokens de acceso API. |
| V10.4.5, V10.4.8 | Rotación, revocación y expiración absoluta. La rotación se verifica por HTTP. | Referencia para el diseño del refresh propio. |
| V2.4.1 | Redis limita los puntos de entrada de autenticación. | Parcial. La evaluación cubre los puntos de entrada de autenticación. |
| V10.4.9 | Revocación por API. | Parcial. La interfaz web para listar y revocar sesiones API queda pendiente. |
| V1.2.6 | Integración LDAP. | No aplicable al alcance, que autentica con PostgreSQL y TOTP. |

La matriz completa inventaría los 253 requisitos de niveles 1 y 2. El estado de conformidad general queda abierto. [Matriz ASVS](asvs-l2.csv) · [OWASP ASVS 5.0.0](https://github.com/OWASP/ASVS/tree/v5.0.0/5.0/en)

## Flujos de la fase final

```mermaid
flowchart LR
    B[Navegador y cliente API] -->|HTTPS| A[LogicStore MVC y API]
    A -->|Consultas parametrizadas y transacciones| P[(PostgreSQL)]
    A -->|Contador IP y TTL| R[(Redis)]
    S[Configuración privada y anillo de claves] --> A
    O[Operador de enrolamiento] -->|CLI local| A
    C[Pipeline] -->|HTTPS en Compose efímero| A
```
