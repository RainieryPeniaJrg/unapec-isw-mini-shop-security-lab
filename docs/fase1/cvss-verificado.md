# Validación de CVSS v3.1 y evidencia de Fase 1

La revisión usa el código de referencia `1d64f02` y los archivos ya capturados. Las puntuaciones base se recalcularon con los vectores de la tabla y la fórmula de FIRST. La limitación del laboratorio a loopback corresponde al entorno de prueba. Los vectores evalúan los endpoints de la aplicación. [Especificación CVSS v3.1 de FIRST](https://www.first.org/cvss/v3.1/specification-document)

| Hallazgo | Vector base CVSS v3.1 | Puntuación | Justificación del impacto |
|---|---|---:|---|
| F1-10 · SQLi ciega | `CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:L/I:N/A:N` | **5.3 Media** | La búsqueda pública expuso metadatos de PostgreSQL. Los registros muestran la base y nombres de tablas. El impacto registrado corresponde a confidencialidad limitada. |
| F1-11 · XSS almacenado | `CVSS:3.1/AV:N/AC:L/PR:L/UI:R/S:C/C:H/I:N/A:N` | **6.8 Media** | La publicación requiere una cuenta y la ejecución depende de la visita de otra persona. La evidencia registra exposición y uso de su sesión en el navegador. |
| F1-12 · IDOR/BOLA y acceso administrativo | `CVSS:3.1/AV:N/AC:L/PR:L/UI:N/S:U/C:H/I:H/A:N` | **8.1 Alta** | Una cuenta Cliente pudo consultar datos protegidos y cambiar el contenido de un carrito ajeno. La autorización, los datos y las operaciones pertenecen a la misma aplicación. |
| F1-13 · Autenticación débil | `CVSS:3.1/AV:N/AC:L/PR:N/UI:N/S:U/C:L/I:N/A:N` | **5.3 Media** | Las respuestas permitían inferir cuentas existentes y los intentos registrados continuaron sin limitación. El cálculo acredita la divulgación demostrada. |
| F1-14 · JWT con clave débil | `CVSS:3.1/AV:N/AC:L/PR:L/UI:N/S:U/C:H/I:H/A:N` | **8.1 Alta** | El escenario archivado parte de un Cliente y obtiene permisos Admin. La API de tareas privilegiadas y la validación del JWT usan la misma autoridad de seguridad de LogicStore, por lo que se usa `S:U`. |

Estos valores son la referencia para la entrega final. El DOCX histórico y el resumen de pentesting se conservan como documentación de la Fase 1. Los valores discrepantes de esos materiales quedan corregidos por esta revisión. [Informe histórico](informe-fase1-minishop.docx) · [Registro histórico](../../evidencias/RESUMEN-PENTESTING.txt)

## Inventario de evidencia

| Hallazgo | Material verificable en el repositorio | Evidencia adicional para la rúbrica |
|---|---|---|
| F1-10 | Salidas archivadas de sqlmap con metadatos y tablas. [Archivos](../../evidencias/F1-10-sqli/) | Capturas o sesión Burp original y segmento del video. |
| F1-11 | Registros de comentario persistente y de sesión del laboratorio. [Archivos](../../evidencias/F1-11-xss/) | Capturas o sesión Burp original y segmento del video. |
| F1-12 | Registros de lectura de carrito y pedido, escritura de carrito y acceso administrativo. [Archivos](../../evidencias/F1-12-idor/) | Capturas o sesión Burp original y segmento del video. Si la rúbrica exige también edición histórica de pedidos, falta adjuntar ese registro. |
| F1-13 | Registros de enumeración y de intentos sin limitación. [Archivos](../../evidencias/F1-13-auth/) | Sesión Burp original y video del ejercicio de fuerza bruta. |
| F1-14 | Comparación archivada de respuestas de la API administrativa. [Archivos](../../evidencias/F1-14-jwt/) | Capturas o sesión Burp original y segmento del video. |

El historial identifica las imágenes de `evidencias/burp-screenshots/` como **mockups** introducidos en `b42a139`. Se usan como ilustraciones. La entrega de Burp debe vincularse a la grabación real y a la sesión o captura original. La búsqueda en el repositorio y en Google Drive por términos del proyecto no localizó una grabación vinculada. [Guion existente](video-guion.md) · [Informe ZAP histórico](../../evidencias/zap-scan/zap-report.md)
