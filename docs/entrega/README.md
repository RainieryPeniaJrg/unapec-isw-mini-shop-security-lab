# Entrega final UNAPEC · LogicStore

Proyecto Integrador Avanzado de Seguridad de Software. La referencia histórica es `1d64f02`. La rama de entrega es `parte3` y la rama `evidencia-gate-sast` selecciona el gate rojo sobre el código archivado.

## Acceso directo

| Quiero | Recurso |
|---|---|
| Descargar la entrega completa | [ZIP](UNAPEC-LogicStore-Entrega-Final.zip) |
| Editar y presentar | [PowerPoint](paquete/LogicStore-Defensa-UNAPEC.pptx) · [Diapositivas PDF](paquete/LogicStore-Defensa-UNAPEC.pdf) |
| Leer el cierre Blue Team | [Informe PDF](paquete/LogicStore-Informe-Final.pdf) · [Markdown editable](paquete/Informe-Final.md) |
| Arrancar o rehacer la demo | [Tutorial Linux](paquete/tutoriales/01-linux.md) · [Tutorial Windows + WSL 2](paquete/tutoriales/02-windows.md) |
| Aprender las herramientas y preparar preguntas | [Manual de herramientas](paquete/tutoriales/03-herramientas.md) |
| Practicar el antes/después y los pipelines | [Guía de defensa](paquete/tutoriales/04-defensa.md) |
| Preparar el PPTX, los PDF y el ZIP | [Tutorial de presentación y entrega](paquete/tutoriales/05-presentacion-y-entrega.md) |
| Consultar evidencia directa | [Índice de artefactos de CI](paquete/Fuentes-y-Evidencias.md) · [Resultados locales exportados](evidencia-demo-local/) |

## Arranque rápido

Desde la raíz de `parte3`, en Bash de Linux o Ubuntu WSL 2:

```bash
bash scripts/demo.sh up
bash scripts/demo.sh enroll
bash scripts/demo.sh checks
```

Abre el [panel Docker](http://127.0.0.1:8765/). Los resultados nuevos aparecen a medida que termina cada herramienta. Se documentan credenciales de prueba, puertos y diagnóstico en los tutoriales. Para cerrar la demo usa `bash scripts/demo.sh down`.

La carpeta de entrega conserva la evidencia original del run verde **47231701271** y el run rojo **47231711696**, ambos en **cbe7dee**. Las nuevas ejecuciones quedan enlazadas desde Actions. El paquete distingue el registro histórico, las regresiones actuales, el alcance de ASVS y los elementos pendientes de Burp. [Workflow y runs recientes](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml)
