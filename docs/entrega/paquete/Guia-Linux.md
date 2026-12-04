# Linux · panel gráfico, pipeline y defensa

## 1. Abrir la mesa de control

Extrae el ZIP completo y abre [index.html](index.html) con Firefox o Chromium. El panel funciona en local con los informes guardados y abre GitHub para las acciones en remoto.

```bash
xdg-open ./index.html
```

En escritorios GNOME puedes usar el lanzador gráfico con Zenity. Abre el panel o las ejecuciones seleccionadas con el navegador predeterminado.

```bash
bash recursos/abrir_panel.sh
```

## 2. Ejecutar las dos ramas desde el navegador

1. Inicia sesión en GitHub con una cuenta que tenga permiso de escritura en el repositorio.
2. Abre [Actions → security](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/workflows/security.yml). El workflow de `main` ya declara `workflow_dispatch`.
3. Pulsa **Run workflow**, elige **evidencia-gate-sast** en **Branch** y confirma. El job `sast` debe fallar en **Semgrep gate against the archived source**. [Ejecución roja verificada](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231711696)
4. Repite en **parte3**. Abre **sast**, **checks** y **sonarqube**. La barra de resumen y la sección **Artifacts** permiten seguir los pasos y descargar los informes. [Ejecución verde verificada](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/actions/runs/47231701271)

El panel estático abre la vista oficial de Actions. El lanzamiento y la autorización ocurren en GitHub. Confirma la rama en la interfaz antes de ejecutar. Mantén a la vista las dos ejecuciones terminadas mientras las nuevas corren. [Documentación oficial de ejecución manual](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/manually-run-a-workflow)

## 3. Mostrar la aplicación y los escaneos

- **Firefox o Chromium.** Abre la tienda HTTPS en loopback con su certificado local, y abre los reportes estáticos de ZAP y Sonar desde el panel. Sigue los pasos de preparación del laboratorio para Docker y los factores. [Preparación](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/blob/parte3/docs/fase2/defensa-paso-a-paso.md)
- **SonarQube.** El tablero web es la GUI de revisión del gate. La captura oficial se incluye con el archivo `quality-gate.json`.
- **OWASP ZAP.** El reporte HTML ofrece resumen y detalle. El pipeline corre el plan pasivo en Docker. Las opciones de repetición local están en el repositorio.
- **LibreOffice Impress.** Abre el PPTX en Linux y activa **Presentación → Desde la primera diapositiva**. El PDF de diapositivas ofrece una versión plana para proyección. Los efectos se incorporaron como OOXML nativo de PowerPoint y su reproducción puede variar en Impress. Prueba el modo presentación que usarás en el aula.
- **Playwright local.** Se usó el paquete oficial de Python y Chromium. El script admite una revisión explícita, rutas locales de factores y solicita las contraseñas sin mostrarlas. Evita proyectar las rutas o contenidos de los factores.

## 4. Regenerar la presentación y los PDF

Desde la carpeta extraída, con Python, Chromium y LibreOffice instalados:

```bash
python3 -m venv .venv
. .venv/bin/activate
python -m pip install -r recursos/requirements.txt
python recursos/generar_pptx.py
python recursos/generar_informe.py
libreoffice --headless --convert-to pdf LogicStore-Defensa-UNAPEC.pptx
```

[Fuentes y evidencia](Fuentes-y-Evidencias.md) · [Guion completo](Guion-Presentacion.md) · [Panel](index.html)
