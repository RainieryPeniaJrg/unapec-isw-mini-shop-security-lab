# Guion de exposición · 16 a 19 minutos

Abre el [panel de defensa](index.html), las dos ejecuciones terminadas y la tienda local. Prueba el proyector con el PPTX en modo presentación. Los clics revelan conclusiones en algunas diapositivas. Si abres el PDF, el contenido ya aparece completo. Usa sesiones de navegador separadas para Cliente, Vendedor y Admin. [Guía Linux](Guia-Linux.md)

| Diapositiva | Tiempo | Qué decir o mostrar |
|---|---:|---|
| 1 · LogicStore | 0:35 | «Construimos una tienda real de laboratorio y conservamos pruebas del cambio entre dos revisiones de Git». Presenta al equipo. |
| 2 · Cinco hallazgos, quince pruebas | 0:45 | Presenta los cinco hallazgos revisados, las 15 pruebas aprobadas y los dos resultados opuestos del mismo workflow. |
| 3 · Una tienda con tres responsabilidades | 0:50 | Señala el catálogo, el carrito, la gestión propia y la administración. Explica que las capturas provienen de tres sesiones y datos sintéticos. |
| 4 · Dónde cambia la confianza | 0:55 | Sigue el recorrido navegador → app → PostgreSQL. Cita búsqueda, login, comentarios y operaciones por ID. Distingue el modelo de Fase 1 de la incorporación de Redis y Vault en la fase final. |
| 5 · Diez amenazas STRIDE | 0:50 | Enumera las seis clasificaciones y usa la lectura de pedidos y la escritura de carrito como ejemplos de dos tipos de impacto sobre recursos. |
| 6 · Impacto histórico | 1:00 | Presenta los cinco CVSS. Para IDOR/JWT explica el alcance sin cambio y la calificación 8.1. Si el equipo dispone del material original, muestra los extractos de Burp. Registra su ausencia si sigue pendiente. |
| 7 · Consulta y salida | 0:55 | Muestra la corrección de las consultas EF y de la salida Razor. Lleva la evidencia de pruebas y las cabeceras HTTPS en pestañas listas. |
| 8 · Rol y propiedad | 1:10 | Navega a la sección admin con Cliente y luego con Admin. Enseña el 403 y el 200 para esas identidades. Señala la regresión que cubre lectura y escritura por propietario. |
| 9 · Identidad y tokens | 1:00 | Muestra respuesta uniforme, redistribución del límite usando Redis, bloqueo tras cinco errores, TOTP y la ventana de 15 minutos. Localiza la prueba de rotación. |
| 10 · Aislamiento y secretos | 0:40 | Señala Vault KV v2, no-root, TLS y el rechazo por tamaño. Abre los archivos de evidencia sin exponer claves ni factores. |
| 11 · El pipeline | 0:50 | Muestra el YAML y el orden de lectura de los jobs. Explica cómo SAST, SCA y DAST se complementan. |
| 12 · Verde y rojo | 1:40 | Abre ambos runs. Rojo → `sast` → gate histórico fallido, luego verde → `sast` y `checks` aprobados. El gate rojo evalúa el código archivado `1d64f02`. Deja clara la modalidad y su aceptación docente pendiente. |
| 13 · SonarQube | 0:45 | Abre el tablero original y el JSON. Enseña el gate Passed y A de seguridad. Menciona las siete incidencias de mantenibilidad y que las pruebas se acreditan en el TRX. |
| 14 · OWASP ZAP | 0:50 | Enseña el reporte real y los cuatro conteos. Explica el alcance pasivo. Las alertas históricas sirven como contraste contextual. |
| 15 · ASVS | 0:45 | Explica los cuatro estados. Usa un ejemplo de cookies o TOTP y declara que la evaluación formal L2 sigue pendiente. |
| 16 · Defensa en vivo | 3:30 | Alterna al panel gráfico, muestra el recorrido autorizado, contrasta regresiones y pide ambas ejecuciones nuevas si hay tiempo. Abre las ya terminadas mientras corren. |
| 17 · Cierre y evidencias | 0:45 | Recapitula la trazabilidad por SHA. Indica entregables, material Burp pendiente, aceptación del gate rojo y brecha ASVS. |

## Comprobaciones para demostrar en vivo

1. **Tienda.** En el perfil Vendedor crea, edita y elimina un producto propio. En Cliente agrega un producto al carrito, cambia la cantidad y confirma el pedido. En Admin abre su panel. [Guía del repositorio](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/docs/fase2/defensa-paso-a-paso.md)
2. **Regresiones.** Abre el [TRX oficial](evidencias/checks/tests.trx) y localiza `SearchMatchesLiteralTextAndRejectsExcessiveInput`, `CommentsRenderAsTextAndHttpsSessionHasSecurityHeaders`, `OwnersAndRolePoliciesCoverReadsWritesAndCheckout`, `LoginIsUniformAndLocksOnTheFifthFailure` y `JwtUsesRs256AndRejectsExpiredOrOtherTrustConfigurations`. Muestra también `RefreshRotatesAtomicallyAndReplayRevokesTheFamily`. Si el entorno .NET de pruebas ya está preparado, ejecútalas en vivo. [Preparación de integración](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/tests/README.md)
3. **Gate rojo.** Abre el job oficial. Señala que el gate detuvo el run y abre el JSON con los dos High. [Job rojo](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231711696/job/144700212872) · [Artefacto local](evidencias/sast-rojo/semgrep-historical.json)
4. **Gate verde.** Abre el run oficial y presenta el SHA, los pasos aprobados, SonarQube y ZAP. En **Run workflow** se elige la rama de cada nuevo run. [Run verde](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271)
5. **Preguntas y cierre.** Usa el informe y muestra la carta breve a gerencia. Entrega el ZIP con el PPTX, los PDF y los artefactos fuente. [Informe final](Informe-Final.md)
