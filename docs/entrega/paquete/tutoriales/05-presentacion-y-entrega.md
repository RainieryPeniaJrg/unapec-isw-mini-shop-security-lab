# 5. Presentación y entrega · PPTX, informe, fuentes y ZIP

## 5.1 Preparar la presentación

1. Descarga el ZIP y extrae la carpeta completa. Conserva juntas las carpetas `assets`, `evidencias`, `recursos` y `tutoriales`.
2. Abre [LogicStore-Defensa-UNAPEC.pptx](../LogicStore-Defensa-UNAPEC.pptx). En Windows usa PowerPoint y elige **Presentación con diapositivas → Desde el principio**. En Linux usa LibreOffice Impress y elige **Presentación → Desde la primera diapositiva**. En ambos puedes usar **F5**.
3. En la vista de notas ensaya las 17 diapositivas. Las transiciones están codificadas en el PPTX y seis diapositivas tienen una aparición al hacer clic. Comprueba en el equipo de proyección el ritmo y el cambio a las pestañas. Para una proyección estática abre [el PDF](../LogicStore-Defensa-UNAPEC.pdf).
4. Si necesitas cambiar la identificación del equipo, edita la portada y las notas. Mantén visibles el SHA, el ID y el alcance que corresponden a cada captura. Las dos últimas secciones del guion tienen la secuencia de demo y cierre. [Guion por diapositiva](../Guion-Presentacion.md)

## 5.2 Regenerar el material editable

Elige PowerPoint o Impress si los ajustes son manuales. Para regenerar las fuentes en Linux, abre una terminal dentro de la carpeta extraída:

```bash
python3 -m venv .venv
. .venv/bin/activate
python -m pip install -r recursos/requirements.txt
python recursos/generar_pptx.py
python recursos/generar_informe.py
libreoffice --headless --convert-to pdf LogicStore-Defensa-UNAPEC.pptx
```

`generar_informe.py` usa Chromium instalado para generar el PDF del informe. Los Markdown ya están exportados como HTML y el paquete incluye los PDF listos. En Windows puedes regenerar con Python en Ubuntu WSL 2 y Chromium y LibreOffice disponibles en la distribución, o editar el PPTX en PowerPoint y exportar el PDF con **Archivo → Exportar**. Para el texto del informe, conserva [Informe-Final.md](../Informe-Final.md) como fuente y revisa el PDF antes de entregar.

## 5.3 Interpretar y conservar la evidencia

1. Abre [Fuentes-y-Evidencias](../Fuentes-y-Evidencias.md). Cada artefacto indica origen, SHA y tipo. Usa el nombre de la evidencia en las diapositivas para identificarla.
2. Conserva en el ZIP los JSON, reportes HTML, TRX y capturas originales del run de referencia. Vincula cualquier nueva evidencia con su run y commit. Las verificaciones Docker locales tienen registros separados en el repositorio.
3. Verifica integridad desde la raíz de la carpeta extraída en Linux o WSL:

```bash
sha256sum -c evidencias/SHA256SUMS.txt
```

En PowerShell puedes calcular un hash individual con `Get-FileHash -Algorithm SHA256 .\assets\portada.png` y compararlo con el manifiesto.
4. Conserva el [ASVS CSV](../evidencias/asvs-l2.csv), el [modelo de amenazas](../Modelo-de-Amenazas.md), la carta de remediación y el [diff de Git](https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab/compare/1d64f02...cbe7dee). Los gráficos DFD y STRIDE se pueden reutilizar en PowerPoint.

## 5.4 Lista de entrega y ensayo

| Pieza | Comprobación antes de enviar |
|---|---|
| Repositorio y ramas | El docente puede abrir el repositorio y los dos runs. |
| PPTX y PDF | Se leen desde el proyector y las fuentes permanecen disponibles. |
| Informe | Incluye STRIDE/DFD, CVSS, antes/después, carta a gerencia, lecciones y ASVS. |
| Pipeline | Run verde y run rojo enlazados. Se puede abrir la sección de artefactos. |
| Evidencia de Burp | Adjunta el original del equipo y el enlace al video cuando estén disponibles. |
| Defensa | Ensaya cada perfil, un 403 frente a un 200, el gate rojo y el verde. Si el docente pide reintroducción en ramas, confirma si acepta el análisis del código archivado. |

[Volver al manual](README.md) · [Guion de defensa](04-defensa.md) · [Informe final](../LogicStore-Informe-Final.pdf)
