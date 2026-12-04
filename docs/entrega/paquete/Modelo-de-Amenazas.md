# Modelo de amenazas · LogicStore

Diagrama de Fase 1 y registro de cobertura STRIDE. El entorno final agrega Redis, Vault y renovación rotativa.

![DFD visual de Fase 1](assets/dfd.svg)

```mermaid
flowchart LR
    U["Cliente · Vendedor · Admin"]
    Z["Herramientas de evaluación"]
    A["ASP.NET Core MVC + API"]
    D[("PostgreSQL")]
    L["Salida de logs"]
    U -->|"Formularios, IDs, sesión o JWT"| A
    A -->|"HTML / JSON"| U
    Z -->|"Tráfico de evaluación en loopback"| A
    A -->|"EF Core / Npgsql"| D
    A -->|"Eventos de operación"| L
```

Los límites de confianza separan el navegador de la aplicación, las herramientas del servicio de laboratorio, la aplicación del proceso PostgreSQL y el contenedor del host. La identidad, la sesión, los datos del catálogo, los comentarios, los carritos y los pedidos requieren controles específicos.

![Diagrama visual STRIDE](assets/stride.svg)

```mermaid
flowchart TB
    A["LogicStore · 10 amenazas"]
    A --> S["Suplantación · S-01 / S-02"]
    A --> T["Alteración · T-01 / T-02"]
    A --> R["Repudio · R-01"]
    A --> I["Divulgación · I-01 / I-02 / I-03"]
    A --> D["Denegación · D-01"]
    A --> E["Elevación · E-01"]
```

[Registro STRIDE completo y activos por escenario](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/threat-model/stride.md) · [DFD fuente](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/threat-model/dfd.md) · [Vectores y verificación CVSS](Informe-Final.md#2-threat-modeling-y-cvss)
