# Entrega final UNAPEC · Seguridad de Software ISW

**Ciclo completo de Red Team + Blue Team en una aplicación real**

LogicStore · aplicación .NET con Docker, PostgreSQL y Redis · rama `parte3`

[Repositorio](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab) · [Versión histórica](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/tree/1d64f02557710bd506788af05c374f259875f03c) · [Rama final](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/tree/parte3) · [Ejecuciones de seguridad](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml?query=branch%3Aparte3)

## Rúbrica de aceptación

| Criterio | Estado | Material de entrega |
|---|---|---|
| Aplicación, tres roles, login, CRUD, carrito, Git y Docker | Implementado y probado | El README explica cómo levantar la aplicación y enrolar las cuentas de prueba. Las regresiones cubren accesos autorizados y rechazados. [README](../../README.md) · [Pruebas](../../tests/MiniShop.Api.Tests/BlueTeamTests.cs) |
| Threat model y CVSS · 15 % | Documentado y revisado | DFD con activos, entradas y límites de confianza. Diagrama y registro STRIDE con 10 amenazas en las seis categorías. Cinco vectores CVSS calculados y trazados a evidencia. [DFD](../../threat-model/dfd.md) · [STRIDE](../../threat-model/stride.md) · [CVSS](../fase1/cvss-verificado.md) |
| Pentesting real con Burp · 25 % | Parcial | Hay registros históricos para los cinco hallazgos y un informe ZAP. Los PNG de Burp en el repositorio son ilustraciones. Falta vincular la grabación y evidencia original de Burp. [Inventario por hallazgo](../fase1/cvss-verificado.md#inventario-de-evidencia) · [Informe ZAP histórico](../../evidencias/zap-scan/zap-report.md) |
| Secure Coding · 30 % | Implementado y probado en el alcance | EF Core parametrizado y validación de entrada, salida Razor codificada, CSP y cookies seguras, roles y autorización por propietario, bcrypt 12, Redis, bloqueo tras cinco fallos, TOTP con Otp.NET, RS256 a 15 minutos y rotación DB. Vault KV v2 proyecta las credenciales y clave a la app. [Controles y pruebas](README.md) · [Secretos](../../SECURITY.md) |
| DevSecOps · 20 % | Implementado con evidencia de CI y evidencia Sonar pendiente | El workflow incluye Semgrep, SCA NuGet y Trivy, imagen no-root multietapa y ZAP en Docker. Semgrep contrasta dos hallazgos High del código archivado con el código corregido. La integración opcional de SonarQube Cloud requiere configuración del proyecto. [Workflow](../../.github/workflows/security.yml) |
| Informe y defensa · 10 % | Informe listo y defensa por realizar | Informe Blue Team con trazabilidad, carta de remediación y lecciones. La matriz ASVS revisa requisitos específicos y mantiene el inventario restante. [Informe](README.md) · [Matriz ASVS L2](asvs-l2.csv) · [Guion de defensa](#defensa-en-vivo) |

El cierre académico requiere verificar los pendientes con el equipo docente. Los pesos de la tabla corresponden a la consigna y no representan una nota calculada.

## Evidencia de CI

- En `dd26b8b`, el job `checks` aprobó pruebas, NuGet, Trivy, Docker, ZAP y el rechazo del reporte histórico. El job anterior de SonarQube Cloud falló por la ausencia de `SONAR_TOKEN`, `SONAR_ORGANIZATION` y `SONAR_PROJECT_KEY`. [Run original](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/46799718095)
- El artefacto `security-<SHA>` contiene TRX, reportes de dependencias, Trivy, ZAP JSON/HTML y la captura del informe verificado en `zap/zap.png`. El artefacto `sast-<SHA>` contiene el resultado de Semgrep para la rama y el histórico. [Runs de la rama final](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml?query=branch%3Aparte3)
- La comprobación local de esta entrega registró 2 High en el histórico y 0 en el código corregido, Vault operativo y ZAP sin alertas medias o altas. [Resultados locales](evidencia-vault-sast.json)
- La captura de SonarQube Cloud queda pendiente. Al configurar las dos variables y el secreto del repositorio, el job ejecuta su propio quality gate. Si el docente admite Semgrep como evidencia visual y técnica, adjuntar los dos reportes de Semgrep junto al run.

## Defensa en vivo

1. Presentar el DFD y STRIDE y ubicar los cinco hallazgos. Mostrar los registros históricos disponibles e identificar el commit de origen. Reservar un segmento del video auténtico para corroborar la evidencia de Burp.
2. Mostrar el diff del repositorio y la tienda final por HTTPS con Vault. Recorrer Cliente, Vendedor y Admin. Ejecutar las regresiones de búsqueda, codificación, autorización por propietario, autenticación y tokens. [Diff del código](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/compare/1d64f02...parte3)
3. Abrir el run rojo de `evidencia-gate-sast` y el run verde de `parte3`. Ambos aplican el mismo gate de Semgrep. El primero analiza estáticamente la revisión histórica archivada y el segundo verifica la rama corregida. Demostrar también cómo el gate de ZAP rechaza el informe archivado y acepta el final.
4. Mostrar la captura ZAP del artefacto y el estado de SonarQube Cloud según su configuración. Presentar la carta de remediación y explicar el alcance ASVS verificado.

La demostración roja del pipeline usa análisis estático del código existente en Git. Conviene acordar con el docente su equivalencia para la defensa. La presentación en vivo y la entrega del video de Burp son actividades del equipo.

## Alcance ASVS 5.0.0 hasta L2

La matriz contiene **253 requisitos de niveles 1 y 2**. Hay **29 verificados en el alcance**, **9 parciales**, **4 no aplicables** y **211 pendientes de evaluación**. Los estados describen cobertura de evidencia. El proyecto aún requiere una evaluación completa para acreditar conformidad con L2. [Matriz CSV](asvs-l2.csv) · [Estándar OWASP](https://asvs.owasp.org/)
