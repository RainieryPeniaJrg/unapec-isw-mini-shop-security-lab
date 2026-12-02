# Pruebas de la fase final

La suite xUnit usa la aplicación real y servicios desechables de PostgreSQL y Redis. La cuenta PostgreSQL debe poder crear y eliminar bases temporales. Cada fixture crea su propia base `minishop_tests_*`, usa un prefijo Redis exclusivo y genera una clave RSA y un enrolamiento TOTP de prueba.

```bash
export ConnectionStrings__Shop='Host=127.0.0.1;Port=15432;Database=postgres;Username=minishop;Password=local-test-password'
export ConnectionStrings__Redis='127.0.0.1:16379'
dotnet restore tests/MiniShop.Api.Tests/MiniShop.Api.Tests.csproj --locked-mode
dotnet test tests/MiniShop.Api.Tests/MiniShop.Api.Tests.csproj --no-restore
```

`BlueTeamTests` comprueba las búsquedas y entradas admitidas, la salida Razor codificada, cabeceras y cookies HTTPS, protección CSRF, autorización por objeto y rol, credenciales uniformes, bloqueo, TOTP, Redis compartido, JWT y rotación. `PersistenceTests` verifica migraciones, adopción de datos previos y rechazo de esquemas incompatibles. Las pruebas de regresión validan la lógica autenticada que queda fuera del recorrido pasivo de ZAP.
