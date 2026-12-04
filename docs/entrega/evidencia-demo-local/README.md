# Resultados de la sesión Docker local

Sesión de demostración en Linux del 4 de diciembre de 2026 UTC contra el código `cbe7dee`. Los resultados de este directorio corresponden a la sesión local y los archivos del paquete principal corresponden a los runs de GitHub. La sesión usó datos ficticios y puertos en loopback.

| Control | Resultado conservado |
|---|---|
| xUnit | [TRX, 15 aprobadas](tests.trx) |
| Semgrep | [Histórico, 2 High](semgrep-rojo.json) · [Actual, 0](semgrep-verde.json) |
| SonarQube | [Gate aprobado](sonarqube/quality-gate.json) · [Captura del tablero](sonarqube/sonarqube.png) |
| OWASP ZAP | [Reporte HTML](zap/zap.html) · [JSON](zap/zap.json) |
| SCA | [NuGet app](nuget-app.json) · [NuGet pruebas](nuget-tests.json) · [Trivy archivos](trivy-fs.json) · [Trivy imagen](trivy-image.json) |
| Vault y transporte | [3 valores proyectados](vault.txt) · [TLS y HTTP 413](transporte.txt) |

[Volver a la entrega](../README.md)
