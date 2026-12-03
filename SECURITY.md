# Seguridad y alcance

`parte3` contiene la versión Blue Team del laboratorio académico. El entorno Compose de demostración usa datos ficticios y publica la tienda en loopback por HTTPS. Los [resultados y el alcance de la validación](docs/fase2/README.md) se conservan con la entrega.

## Configuración de secretos

La aplicación consume `ConnectionStrings__Shop`, `ConnectionStrings__Redis` y una clave privada RSA vía `Jwt__PrivateKeyPath` o `Jwt__PrivateKeyPem`. En desarrollo también puede leer secretos de usuario si el host se configura con un identificador User Secrets. Un almacén de secretos externo, como Vault mediante Vault Agent, puede proyectar archivos individuales en `/run/minishop/config` con esos mismos nombres. Limita los permisos del montaje a la identidad del proceso. Mantén `Demo__Seed=false` en entornos con datos reales.

`scripts/prepare-vault.sh` ejecuta la variante de laboratorio con HashiCorp Vault KV v2. Vault escucha únicamente en el loopback de su contenedor, sin red ni puerto publicado. La preparación crea el secreto con credenciales desechables. Un token temporal de solo lectura obtiene los tres valores y se revoca después de proyectarlos. La app recibe los archivos por un montaje de solo lectura y los carga mediante el proveedor Key-per-file de .NET. El token de arranque y los archivos locales generados quedan excluidos de Git y Docker. Reinicia la preparación si se recrea Vault. Para producción usa un Vault gestionado y proyecta los valores con una identidad de servicio. [Modo de desarrollo de Vault](https://developer.hashicorp.com/vault/docs/concepts/dev-server)

Configura `Security__KeyRingPath` como un volumen persistente y privado y protege el anillo con un certificado dedicado a través de `Security__KeyEncryptionCertificatePath` y `Security__KeyEncryptionPrivateKeyPath`. Las réplicas comparten el anillo, el certificado, el emisor, la audiencia y el material de firma, además del prefijo de Redis. El Compose reutiliza su certificado local para proteger el anillo. Respalda ambos materiales y conserva los certificados de descifrado mientras haya claves del anillo protegidas con ellos. Si se rota la clave JWT se rechazan los access tokens firmados con la anterior y un refresh aún válido permite obtener uno nuevo. El Compose configura TLS directamente en Kestrel. Si se usa un proxy, configura explícitamente los proxies de confianza antes de aceptar encabezados reenviados.

El bloqueo dura 15 minutos tras cinco fallos de contraseña o segundo factor. Cumplido el plazo, un inicio válido restablece el contador. Los secretos TOTP se almacenan cifrados. La pérdida de un dispositivo exige que el operador verifique la identidad del titular antes de reemplazar el segundo factor y revocar las sesiones que correspondan. El laboratorio provee enrolamiento inicial por CLI. La sustitución de un factor perdido permanece como procedimiento operativo.

## Reportar un problema

Contacta al mantenedor por un canal privado. Retira tokens, cookies, credenciales, secretos TOTP y datos personales de la evidencia antes de publicar un reporte.
