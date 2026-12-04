# 3. Herramientas · para qué sirven, cómo usarlas y cómo defenderlas

## 3.1 Git y GitHub Actions

- **Función.** Git identifica la revisión y conserva el diff. Actions registra qué versión pasó cada control, qué paso falló y dónde quedaron los reportes.
- **Uso.** Interpreta `git rev-parse --short HEAD`, `git diff --stat 1d64f02..HEAD` y `git diff --name-status 1d64f02..HEAD`. En GitHub, abre **Actions → security**, elige el run y abre cada job. Descarga **Artifacts**.
- **En defensa.** Explica qué cambió en búsqueda, codificación, autorización y tokens y señala una prueba del mismo requisito. El workflow de las dos ramas tiene la misma fuente. La rama roja selecciona un análisis estático de la revisión archivada. La verde valida el código final. [Workflow](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/.github/workflows/security.yml)

## 3.2 Docker, Compose, PostgreSQL y Redis

- **Función.** Docker empaqueta el runtime .NET. Compose conecta tienda, datos y herramientas. PostgreSQL guarda usuarios, recursos y rotación de refresh. Redis aplica el límite global de autenticación entre instancias.
- **Uso.** Ejecuta `bash scripts/demo.sh up`, abre el panel y usa `docker ps`. En Docker Desktop abre **Containers**, expande el proyecto y revisa estado, puertos y logs. En Linux usa `docker ps` junto al panel. El Dockerfile construye con el SDK y copia la aplicación a la imagen de runtime.
- **En defensa.** Presenta el build multietapa, el proceso no root, los puertos limitados a loopback y la separación de servicios. Señala el paso **Build and verify runtime identity** de Actions como evidencia del UID no cero. Redis y PostgreSQL cumplen funciones distintas dentro del control de intentos. [Dockerfile](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/Dockerfile) · [Job checks](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271/job/144700179784)

## 3.3 HashiCorp Vault y OpenSSL

- **Función.** Vault KV v2 entrega la configuración sensible de PostgreSQL, Redis y RS256. OpenSSL genera un certificado local y el par de claves para la demo. TLS protege el tránsito entre navegador y servicio.
- **Uso.** En el panel abre **Vault → Estado** o **Verificación**. El reporte indica tres valores proyectados. Para mostrar KV v2, abre su interfaz e inicia sesión con el token local y consulta el montaje `secret`. Para verificar el transporte usa **TLS y HTTP 413**.
- **En defensa.** Explica que el token de lectura de preparación tiene alcance acotado y que el certificado de prueba es local. En el aula se usa Vault de desarrollo. Un entorno operativo requeriría configuración persistente y gestión de identidades operativas como parte de su despliegue. Proyecta estado y versiones. [Configuración de seguridad](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/SECURITY.md)

## 3.4 Semgrep y SonarQube · SAST

- **Semgrep.** Aplica reglas al código fuente. En el panel abre el JSON histórico y el actual. Busca `findings`, `severity` y el identificador de Fase 1. Explica los dos High históricos, F1-10 por construcción de SQL y F1-11 por salida Razor directa. El gate histórico devuelve 1 y el actual tiene 0 coincidencias con esas dos reglas.
- **SonarQube.** Inspecciona el código y evalúa el quality gate. En **Projects → LogicStore → Summary** enseña **Passed** y seguridad **A**. En **Issues** filtra por **Security**. El artefacto incluye el JSON de la condición, las incidencias y una captura original. El alcance de Community Build y la métrica de cobertura importada se ven en el tablero. Las pruebas se verifican con el TRX.
- **En defensa.** Semgrep prueba el bloqueo por patrones específicos. SonarQube aplica la política de calidad configurada y aporta un tablero navegable. Cuando pregunten por los dos High, señala el gate de Semgrep y sus reglas. [Reglas Semgrep](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/security/semgrep.yml) · [Quality Gates en SonarQube](https://docs.sonarsource.com/sonarqube-community-build/quality-standards-administration/managing-quality-gates/introduction-to-quality-gates)

## 3.5 NuGet y Trivy · componentes e imagen

- **NuGet.** Audita paquetes .NET directos y transitivos tras restaurar con lockfile. En el panel abre **NuGet app** y **NuGet tests**. Confirma el proyecto, la opción `--include-transitive` y los resultados de dependencias vulnerables.
- **Trivy.** Escanea el filesystem y la imagen final. En el panel abre **Trivy archivos** e **imagen**. Distingue vulnerabilidades del sistema o dependencias y coincidencias del escáner de secretos. El gate aplica el filtro CRITICAL.
- **En defensa.** Explica que dependencias e imagen tienen superficies diferentes. El conteo corresponde a las bases del escáner y al alcance de esa ejecución. Enseña cómo GitHub conserva el informe y el SHA. [Auditoría NuGet](https://learn.microsoft.com/nuget/concepts/auditing-packages) · [Trivy](https://trivy.dev/docs/)

## 3.6 OWASP ZAP y Burp Suite

- **ZAP.** El contenedor de CI ejecuta un baseline pasivo acotado a LogicStore HTTPS. En el panel abre **Reporte local**. Recorre **Summary of Alerts → Alerts** y señala el conteo por nivel. La interfaz Webswing permite enseñar la aplicación gráfica. Los resultados del baseline se consultan en su reporte HTML y JSON.
- **Burp Suite.** Sirve para revisar tráfico HTTP y documentar observaciones de la fase manual. Si el equipo conserva un proyecto o una captura auténtica, abre ese material y explica la respuesta observada, el impacto y el control asociado. Conserva fecha, revisión y contexto. Los mockups del repositorio son material ilustrativo y el original sigue pendiente.
- **En defensa.** ZAP revisa el servicio y sus cabeceras dentro del contexto visitado. Burp aporta evidencia histórica de un caso observado, si está disponible. xUnit complementa la cobertura de recursos autenticados, roles y sesiones. [ZAP Baseline](https://www.zaproxy.org/docs/docker/baseline-scan/) · [Documentación de Burp](https://portswigger.net/burp/documentation) · [Índice de evidencia](../Fuentes-y-Evidencias.md)

## 3.7 xUnit, Chromium y Playwright

- **xUnit.** Ejecuta regresiones con ASP.NET Core, PostgreSQL y Redis. En el panel busca **Pruebas TRX**. Muestra los contadores y los nombres que cubren comentarios, autenticación, propiedad, JWT y refresh. El runner prepara servicios desechables en Docker y los detiene al terminar.
- **Chromium y Playwright.** Abre sesiones independientes para Cliente, Vendedor y Admin. Las capturas de la tienda vienen de esa automatización y los metadatos documentan el 403 de Cliente y el 200 de Admin. Para mostrar las cabeceras, usa **F12 → Red → Headers** en una sesión ficticia. Señala los atributos de cookie con su valor fuera de la proyección.
- **En defensa.** El TRX acredita las regresiones y el navegador acredita la experiencia observada. La vista muestra las acciones del rol y la aplicación decide los permisos en el servidor. [Suite Blue Team](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/tests/MiniShop.Api.Tests/BlueTeamTests.cs) · [Capturas con Playwright](https://playwright.dev/python/docs/screenshots)

## 3.8 STRIDE, DFD, CVSS y ASVS

- **DFD y STRIDE.** El DFD describe activos, flujos y fronteras. STRIDE clasifica las amenazas. Presenta 10 amenazas en seis categorías y distingue amenaza del modelo, hallazgo y control verificado. [Modelo](../Modelo-de-Amenazas.md)
- **CVSS v3.1.** Identifica vector y puntuación de cada hallazgo. Los dos 8.1 afectan permisos y recursos dentro de la misma autoridad de LogicStore. Usa los vectores de la revisión final. [CVSS e inventario](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/docs/fase1/cvss-verificado.md)
- **ASVS 5.0.0 hasta L2.** Muestra el inventario de 253 requisitos, con 40 verificados en el alcance, 12 parciales, 69 no aplicables y 132 pendientes. Abre una fila y explica cómo enlazaste el requisito con una prueba, una cabecera o una decisión de alcance. [Matriz CSV](../evidencias/asvs-l2.csv) · [OWASP ASVS](https://asvs.owasp.org/)
