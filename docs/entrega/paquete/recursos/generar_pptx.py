"""Construye la presentación editable y los efectos nativos de PowerPoint."""
from pathlib import Path

from PIL import Image
from pptx import Presentation
from pptx.dml.color import RGBColor
from pptx.enum.shapes import MSO_AUTO_SHAPE_TYPE, MSO_CONNECTOR
from pptx.enum.text import MSO_ANCHOR
from pptx.oxml.xmlchemy import OxmlElement
from pptx.util import Inches, Pt

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "LogicStore-Defensa-UNAPEC.pptx"
REPO = "https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab"
GREEN_RUN = REPO + "/actions/runs/47231701271"
RED_RUN = REPO + "/actions/runs/47231711696"
BLUE = REPO + "/blob/parte3/docs/fase2/"
HISTORY = REPO + "/blob/parte3/docs/fase1/cvss-verificado.md"

BG = "080E1D"
PANEL = "111D31"
STROKE = "283853"
TEXT = "F5F8FF"
MUTED = "ABBBD4"
GREEN = "63ECC6"
RED = "FF909A"
BLUE_ACC = "9EBEFF"
LIGHT = "F3F5FA"
LIGHT_TEXT = "152138"
LIGHT_MUTED = "4F6078"
FONT = "Liberation Sans"
MONO = "Liberation Mono"
W, H = 13.33333, 7.5


def rgb(value):
    return RGBColor.from_string(value)


def element(tag, **attrs):
    node = OxmlElement(tag)
    for key, value in attrs.items():
        node.set(key, str(value))
    return node


def add(parent, tag, **attrs):
    node = element(tag, **attrs)
    parent.append(node)
    return node


def shape(slide, x, y, w, h, fill, outline=None, rounded=False, shadow=False):
    geom = MSO_AUTO_SHAPE_TYPE.ROUNDED_RECTANGLE if rounded else MSO_AUTO_SHAPE_TYPE.RECTANGLE
    box = slide.shapes.add_shape(geom, Inches(x), Inches(y), Inches(w), Inches(h))
    if rounded:
        box.adjustments[0] = 0.12
    box.fill.solid()
    box.fill.fore_color.rgb = rgb(fill)
    if outline:
        box.line.color.rgb = rgb(outline)
        box.line.width = Pt(0.8)
    else:
        box.line.fill.background()
    if shadow:
        effects = add(box._element.spPr, "a:effectLst")
        outer = add(effects, "a:outerShdw", blurRad=165100, dist=76200, dir=5400000, algn="ctr", rotWithShape=0)
        color = add(outer, "a:srgbClr", val="000000")
        add(color, "a:alpha", val=32000)
    return box


def text(slide, content, x, y, w, h, size=19, color=TEXT, bold=False, font=FONT, url=None):
    box = slide.shapes.add_textbox(Inches(x), Inches(y), Inches(w), Inches(h))
    frame = box.text_frame
    frame.clear()
    frame.margin_left = frame.margin_right = 0
    frame.margin_top = frame.margin_bottom = 0
    frame.word_wrap = True
    frame.vertical_anchor = MSO_ANCHOR.TOP
    for index, line in enumerate(content.split("\n")):
        para = frame.add_paragraph() if index else frame.paragraphs[0]
        para.space_before = Pt(0)
        para.space_after = Pt(0)
        para.line_spacing = 1.02
        run = para.add_run()
        run.text = line
        run.font.name = font
        run.font.size = Pt(size)
        run.font.bold = bold
        run.font.color.rgb = rgb(color)
    if url:
        box.click_action.hyperlink.address = url
    return box


def line(slide, x, y, x2, y2, color=STROKE, width=1):
    con = slide.shapes.add_connector(MSO_CONNECTOR.STRAIGHT, Inches(x), Inches(y), Inches(x2), Inches(y2))
    con.line.color.rgb = rgb(color)
    con.line.width = Pt(width)
    return con


def photo(slide, path, x, y, w, h, cover=True):
    file = ROOT / path
    with Image.open(file) as source:
        sw, sh = source.size
    if not cover:
        scale = min(w / sw, h / sh)
        new_w, new_h = sw * scale, sh * scale
        return slide.shapes.add_picture(str(file), Inches(x+(w-new_w)/2), Inches(y+(h-new_h)/2),
                                        Inches(new_w), Inches(new_h))
    pic = slide.shapes.add_picture(str(file), Inches(x), Inches(y), Inches(w), Inches(h))
    source_ratio, target_ratio = sw / sh, w / h
    if source_ratio > target_ratio:
        pic.crop_left = pic.crop_right = (1 - target_ratio / source_ratio) / 2
    else:
        pic.crop_top = pic.crop_bottom = (1 - source_ratio / target_ratio) / 2
    return pic


def notes(slide, note):
    slide.notes_slide.notes_text_frame.text = note


def animate(slide, targets):
    """Aplica apariciones Fade independientes al hacer clic."""
    if not targets:
        return
    timing = add(slide._element, "p:timing")
    timeline = add(timing, "p:tnLst")
    root = add(add(timeline, "p:par"), "p:cTn", id=1, dur="indefinite", restart="never", nodeType="tmRoot")
    sequence = add(add(root, "p:childTnLst"), "p:seq", concurrent=1, nextAc="seek")
    main = add(sequence, "p:cTn", id=2, dur="indefinite", nodeType="mainSeq")
    actions = add(main, "p:childTnLst")
    for number, target in enumerate(targets):
        uid = 3 + number * 4
        click = add(add(actions, "p:par"), "p:cTn", id=uid, fill="hold")
        add(add(click, "p:stCondLst"), "p:cond", delay="indefinite")
        effect = add(add(add(click, "p:childTnLst"), "p:par"), "p:cTn",
                     id=uid+1, presetID=10, presetClass="entr", presetSubtype=0,
                     fill="hold", nodeType="clickEffect")
        add(add(effect, "p:stCondLst"), "p:cond", delay=0)
        children = add(effect, "p:childTnLst")
        visibility = add(children, "p:set")
        behavior = add(visibility, "p:cBhvr")
        add(behavior, "p:cTn", id=uid+2, dur=1, fill="hold")
        add(add(behavior, "p:tgtEl"), "p:spTgt", spid=target.shape_id)
        add(add(behavior, "p:attrNameLst"), "p:attrName").text = "style.visibility"
        add(add(visibility, "p:to"), "p:strVal", val="visible")
        fade = add(children, "p:animEffect", transition="in", filter="fade")
        fade_behavior = add(fade, "p:cBhvr")
        add(fade_behavior, "p:cTn", id=uid+3, dur=420)
        add(add(fade_behavior, "p:tgtEl"), "p:spTgt", spid=target.shape_id)
    for container, event in [("p:prevCondLst", "onPrev"), ("p:nextCondLst", "onNext")]:
        cond = add(add(sequence, container), "p:cond", evt=event, delay=0)
        add(add(cond, "p:tgtEl"), "p:sldTgt")


def slide_transition(slide, push=False):
    trans = add(slide._element, "p:transition", spd="med", advClick=1)
    if push:
        add(trans, "p:push", dir="l")
    else:
        add(trans, "p:fade")


def title(slide, label, name, subtitle=None, light=False):
    fore, muted = (LIGHT_TEXT, LIGHT_MUTED) if light else (TEXT, MUTED)
    kicker = "10745F" if light else GREEN
    text(slide, label.upper(), .66, .40, 12, .24, 10, kicker, True, MONO)
    text(slide, name, .66, .81, 12.1, .73, 36, fore, True)
    if subtitle:
        text(slide, subtitle, .68, 1.62, 11.96, .47, 15, muted)


def footer(slide, number, source="LOGICSTORE  /  UNAPEC · ISW", url=None, light=False):
    ink = LIGHT_MUTED if light else MUTED
    line(slide, .67, 7.02, 12.66, 7.02, "CAD2E0" if light else STROKE)
    text(slide, source, .68, 7.15, 11.27, .19, 9, ink, False, MONO, url)
    text(slide, f"{number:02}", 12.16, 7.14, .45, .20, 10, ink, True, MONO)


def metric(slide, x, y, w, value, heading, caption, accent=GREEN):
    shape(slide, x, y, w, 2.55, PANEL, STROKE, True, True)
    text(slide, value, x+.25, y+.23, w-.5, .95, 48, accent, True)
    text(slide, heading, x+.26, y+1.19, w-.52, .48, 19, TEXT, True)
    text(slide, caption, x+.26, y+1.81, w-.52, .53, 13, MUTED)


def card(slide, x, y, w, h, tag, heading, body, accent=GREEN):
    shape(slide, x, y, w, h, PANEL, STROKE, True, True)
    text(slide, tag, x+.23, y+.19, w-.46, .24, 11, accent, True, MONO)
    text(slide, heading, x+.23, y+.47, w-.46, .42, 22, TEXT, True)
    text(slide, body, x+.23, y+.98, w-.46, h-1.1, 15, MUTED)


def slide(prs, light=False, push=False):
    current = prs.slides.add_slide(prs.slide_layouts[6])
    current.background.fill.solid()
    current.background.fill.fore_color.rgb = rgb(LIGHT if light else BG)
    slide_transition(current, push)
    return current


def cover(prs):
    s = slide(prs)
    photo(s, "assets/portada.png", 0, 0, W, H)
    text(s, "UNAPEC  /  SEGURIDAD DE SOFTWARE · ISW", .78, .72, 7.62, .36, 12, GREEN, True, MONO)
    text(s, "LogicStore", .74, 1.82, 7.45, 1.15, 61, TEXT, True)
    text(s, "Ciclo completo de\nRed Team + Blue Team", .78, 3.04, 6.2, 1.02, 28, TEXT, True)
    line(s, .82, 4.41, 2.31, 4.41, GREEN, 3)
    text(s, "Proyecto Integrador Avanzado\nEquipo LogicStore · Diciembre 2026", .82, 4.76, 5.36, .92, 16, MUTED)
    text(s, "DEFENSA FINAL", .82, 6.64, 5, .26, 10, GREEN, True, MONO)
    notes(s, "Presenta al equipo. LogicStore es una tienda propia preparada para estudiar controles sobre una aplicación real. Se trabajó sobre dos revisiones trazables en Git.")


def executive(prs):
    s = slide(prs)
    title(s, "Resumen de resultados", "Cinco hallazgos, quince pruebas",
          "Resultados vinculados al cambio entre la Fase 1 y la rama final parte3.")
    metric(s, .68, 2.40, 3.82, "05", "Hallazgos revisados", "SQLi, XSS, IDOR, autenticación y JWT.", RED)
    metric(s, 4.72, 2.40, 3.82, "15", "Pruebas aprobadas", "Integración y regresiones sobre el código final.")
    metric(s, 8.76, 2.40, 3.88, "02", "High bloqueados", "Semgrep detectó ambos en la referencia archivada.", BLUE_ACC)
    reveal = text(s, "Una revisión final  ·  cbe7dee  /  GitHub Actions", .70, 5.76, 12, .45, 19, GREEN, True)
    footer(s, 2, "RUN VERDE · 47231701271", GREEN_RUN)
    animate(s, [reveal])
    notes(s, "Diferencia los cinco hallazgos históricos de los dos patrones que bloquea Semgrep. La suite final contiene quince pruebas de integración y regresión.")


def application(prs):
    s = slide(prs, True)
    title(s, "Aplicación real", "Una tienda con tres responsabilidades",
          ".NET 10 · ASP.NET Core MVC/Razor y REST · PostgreSQL · Redis · Docker", True)
    entries = [
        ("Cliente", "Carrito propio y checkout", "cliente"),
        ("Vendedor", "CRUD de sus productos", "vendedor"),
        ("Admin", "Panel de administración", "admin"),
    ]
    for idx, (role, desc, file) in enumerate(entries):
        x = .68 + idx * 4.04
        shape(s, x, 2.35, 3.85, 3.66, "FFFFFF", "DEE5EE", True, True)
        photo(s, f"assets/tienda/{file}.png", x+.11, 2.48, 3.63, 2.25)
        text(s, role, x+.18, 4.92, 3.5, .35, 20, LIGHT_TEXT, True)
        text(s, desc, x+.18, 5.43, 3.5, .33, 13, LIGHT_MUTED)
    text(s, "Capturas reales de Chromium y Playwright · datos sintéticos", .70, 6.37, 12, .32, 12, LIGHT_MUTED)
    footer(s, 3, "FUENTE · LOGICSTORE / PARTE3", REPO + "/tree/parte3", True)
    notes(s, "Tres contextos de navegador autenticados por separado. El vendedor administra productos propios, el cliente compra y el administrador revisa cuentas, productos y pedidos.")


def dfd(prs):
    s = slide(prs, push=True)
    title(s, "Threat modeling · Fase 1", "Dónde cambia la confianza",
          "DFD simplificado con activos, entradas y límites de confianza del laboratorio.")
    nodes = [
        (.68, "NAVEGADOR", "Cliente · Vendedor\nAdmin", "Identidades y sesión"),
        (4.78, "APLICACIÓN", "ASP.NET Core MVC\nRazor + API REST", "Catálogo, carrito y pedido"),
        (8.86, "DATOS", "PostgreSQL\nEF Core / Npgsql", "Registros sintéticos"),
    ]
    for x, label, name, detail in nodes:
        shape(s, x, 2.60, 3.79, 1.98, PANEL, STROKE, True, True)
        text(s, label, x+.24, 2.80, 3.28, .28, 11, GREEN, True, MONO)
        text(s, name, x+.26, 3.19, 3.24, .76, 19, TEXT, True)
        text(s, detail, x+.26, 4.19, 3.20, .27, 11, MUTED)
    for x in (4.61, 8.70):
        line(s, x, 2.46, x, 4.87, GREEN, .8)
        text(s, "›", x-.12, 3.62, .24, .37, 20, GREEN, True)
    text(s, "ENTRADAS", .71, 5.11, 2.5, .26, 11, BLUE_ACC, True, MONO)
    text(s, "Login, búsqueda, comentarios y recursos por ID", .71, 5.47, 5.75, .50, 16, TEXT)
    text(s, "OTROS LÍMITES", 6.66, 5.11, 3.8, .26, 11, BLUE_ACC, True, MONO)
    text(s, "Herramientas → laboratorio · contenedor → host", 6.66, 5.47, 5.96, .50, 16, TEXT)
    footer(s, 4, "FUENTE · DFD FASE 1", REPO + "/blob/parte3/threat-model/dfd.md")
    notes(s, "Comienza en navegador. La aplicación valida entradas y cruza otro límite cuando transmite consultas o datos a PostgreSQL. Las herramientas de evaluación están acotadas al laboratorio. En la fase final se añaden Redis y Vault.")


def stride(prs):
    s = slide(prs)
    title(s, "Threat modeling · STRIDE", "Diez amenazas en seis categorías",
          "Cada escenario se vincula a un activo, una superficie y un control esperado.")
    entries = [
        ("S · 02", "Suplantación", "Enumeración de cuentas y suplantación de identidad por token."),
        ("T · 02", "Alteración", "Manipulación de consultas y escritura en carritos ajenos."),
        ("R · 01", "Repudio", "Acciones de negocio con trazabilidad insuficiente."),
        ("I · 03", "Divulgación", "Exposición de sesión, pedidos ajenos y usuarios."),
        ("D · 01", "Denegación", "Volumen abusivo de intentos de autenticación."),
        ("E · 01", "Elevación", "Acceso de un Cliente a funciones administrativas."),
    ]
    for idx, (tag, heading, body) in enumerate(entries):
        card(s, .68+(idx%3)*4.04, 2.29+(idx//3)*2.11, 3.85, 1.91, tag, heading, body,
             GREEN if idx < 3 else BLUE_ACC)
    footer(s, 5, "FUENTE · REGISTRO STRIDE", REPO + "/blob/parte3/threat-model/stride.md")
    notes(s, "Presenta cada categoría. La autorización por objeto abarca confidencialidad de lectura e integridad de escritura. Repudio corresponde a trazabilidad de las acciones.")


def cvss(prs):
    s = slide(prs, True)
    title(s, "Fase 1 · CVSS v3.1", "Impacto histórico por hallazgo",
          "Puntuaciones base recalculadas. Dos hallazgos alcanzaron severidad alta.", True)
    values = [
        ("F1-10", "SQLi ciega", 5.3),
        ("F1-11", "XSS almacenado", 6.8),
        ("F1-12", "IDOR / BOLA", 8.1),
        ("F1-13", "Autenticación", 5.3),
        ("F1-14", "JWT con clave débil", 8.1),
    ]
    for idx, (id_, name, value) in enumerate(values):
        y = 2.37 + idx*.64
        text(s, id_, .73, y+.03, .9, .26, 12, LIGHT_MUTED, True, MONO)
        text(s, name, 1.69, y-.03, 3.11, .38, 17, LIGHT_TEXT, True)
        shape(s, 4.85, y, 6.04, .28, "E3E8F2", rounded=True)
        shape(s, 4.85, y, 6.04*value/10, .28, "B23C51" if value >= 7 else "386DC1", rounded=True)
        text(s, f"{value:.1f}", 11.12, y-.04, 1.2, .36, 17, LIGHT_TEXT, True)
    text(s, "Burp: original y video pendientes de adjuntar.", .73, 6.18, 11.6, .41, 15, "9B3049", True)
    footer(s, 6, "FUENTE · VECTORES Y EVIDENCIA CVSS", HISTORY, True)
    notes(s, "Los vectores se recalcularon con la fórmula FIRST. Para IDOR y JWT, la autoridad de seguridad es la misma aplicación. Los registros históricos están identificados en el informe. Usa solo las capturas auténticas del equipo para acreditar Burp.")


def coding(prs):
    s = slide(prs, push=True)
    title(s, "Remediación · F1-10 y F1-11", "Consulta y salida bajo control",
          "Dos cambios que Semgrep enlaza con los hallazgos High del código histórico.")
    card(s, .68, 2.36, 5.85, 2.70, "F1-10  /  SQLI", "Entrada acotada, SQL parametrizado",
         "Consultas LINQ en EF Core y parámetros para SQL explícito. DTO con listas permitidas y búsqueda con validación de longitud.")
    card(s, 6.75, 2.36, 5.89, 2.70, "F1-11  /  XSS", "Salida codificada, sesión protegida",
         "Razor codifica comentarios. CSP y CSRF. Cookie HttpOnly, Secure y SameSite=Strict.")
    reveal = text(s, "Resultado de regresión  /  búsqueda literal y comentario tratado como texto",
                  .71, 5.61, 11.89, .61, 18, GREEN, True)
    footer(s, 7, "FUENTE · DIFF 1D64F02 → CBE7DEE", REPO + "/compare/1d64f02...cbe7dee")
    animate(s, [reveal])
    notes(s, "Señala en el diff las correcciones y en el TRX los casos de búsqueda literal y comentarios codificados. Los High de Semgrep corresponden al flujo SQL y la salida Razor del árbol archivado.")


def access(prs):
    s = slide(prs)
    title(s, "Remediación · F1-12", "Rol y propiedad antes del acceso",
          "Las policies aplican RBAC y los servicios verifican el propietario para cada recurso.")
    metric(s, .68, 2.32, 5.85, "403", "Cliente · /api/admin", "Solicitud de cuenta autenticada sin privilegio administrativo.", RED)
    metric(s, 6.75, 2.32, 5.89, "200", "Admin · /api/admin", "Solicitud de cuenta autenticada con el rol requerido.")
    reveal = text(s, "Regresión del servidor  /  lectura y escritura por propietario",
                  .72, 5.53, 11.8, .50, 18, BLUE_ACC, True)
    footer(s, 8, "FUENTE · SUITE BLUETEAMTESTS / CAPTURA LOCAL", REPO + "/blob/parte3/tests/MiniShop.Api.Tests/BlueTeamTests.cs")
    animate(s, [reveal])
    notes(s, "Abre /api/admin con las sesiones de Cliente y Admin. Los metadatos Playwright corresponden a estas mismas dos respuestas. Identifica en la suite la cobertura de carritos, pedidos, checkout y roles.")


def identity(prs):
    s = slide(prs)
    title(s, "Remediación · F1-13 y F1-14", "Identidad y tokens bajo control",
          "Se exige un segundo factor y se delimita el periodo de confianza de la sesión API.")
    card(s, .68, 2.34, 5.85, 3.41, "AUTENTICACIÓN", "TOTP + bcrypt 12",
         "Redis limita los intentos entre instancias. Respuesta uniforme y bloqueo de 15 minutos tras cinco fallos por cuenta. TOTP de un solo uso con Otp.NET.")
    card(s, 6.75, 2.34, 5.89, 3.41, "SESIÓN API", "RS256 · 15 min",
         "Firma RSA con validación de emisor y audiencia. El refresh opaco rota de forma atómica en PostgreSQL y su reutilización revoca la familia.", BLUE_ACC)
    footer(s, 9, "FUENTE · IMPLEMENTACIÓN BLUE TEAM", BLUE + "README.md")
    notes(s, "Explica respuesta uniforme, bcrypt cost 12, Redis, bloqueo durable y TOTP. El JWT es breve. En el refresh la revocación evita que una credencial reutilizada conserve una familia activa.")


def hardening(prs):
    s = slide(prs, True)
    title(s, "Infraestructura y secretos", "Aislamiento en cada límite",
          "Los archivos de transporte y Vault forman parte del mismo artefacto de verificación.", True)
    entries = [
        ("Vault KV v2", "3 valores proyectados", "Credenciales PostgreSQL y Redis, y clave RSA fuera de Git."),
        ("Docker", "Proceso no root", "Dockerfile multietapa y runtime con UID 1654."),
        ("HTTPS", "TLS 1.2 y 1.3 verificados", "Cuerpo excedido rechazado con HTTP 413."),
    ]
    for idx, (label, value, description) in enumerate(entries):
        y = 2.41 + idx * 1.28
        shape(s, .70, y, 11.9, 1.04, "FFFFFF", "D9E0EC", True, True)
        text(s, label, .89, y+.16, 2.16, .31, 16, "10745F", True)
        text(s, value, 3.14, y+.14, 4.25, .41, 18, LIGHT_TEXT, True)
        text(s, description, 7.60, y+.17, 4.76, .66, 13, LIGHT_MUTED)
    footer(s, 10, "FUENTE · JOB CHECKS · DOCKER / VAULT / TLS", GREEN_RUN + "/job/144700179784", True)
    notes(s, "Abre vault.txt y transport.txt. La política de lectura de Vault se limita a la ruta proyectada. La imagen corre como usuario no root. No proyectes material privado de factores ni claves.")


def pipeline(prs):
    s = slide(prs, push=True)
    title(s, "DevSecOps · GitHub Actions", "Qué valida el pipeline",
          "El workflow security.yml reúne evidencia del código, la imagen y el servicio ejecutándose.")
    cards = [
        ("01  /  SAST", "Semgrep", "Reglas de SQLi y salida Razor.", GREEN),
        ("02  /  SAST", "SonarQube", "Gate de seguridad con calificación A.", GREEN),
        ("03  /  SCA", "NuGet + Trivy", "Dependencias, filesystem e imagen.", BLUE_ACC),
        ("04  /  DAST", "OWASP ZAP", "Baseline pasivo sobre HTTPS.", BLUE_ACC),
    ]
    for idx, (tag, heading, body, accent) in enumerate(cards):
        card(s, .68+idx*3.02, 2.63, 2.86, 2.36, tag, heading, body, accent)
    reveal = text(s, "Prerrequisitos comprobados  /  xUnit · Docker no root · Vault · TLS",
                  .71, 5.66, 11.90, .48, 18, TEXT, True)
    footer(s, 11, "FUENTE · .GITHUB/WORKFLOWS/SECURITY.YML", REPO + "/blob/parte3/.github/workflows/security.yml")
    animate(s, [reveal])
    notes(s, "Recorre el YAML y el job checks. Semgrep y SonarQube analizan el código, NuGet y Trivy las dependencias y la imagen, y ZAP el servicio HTTPS en ejecución.")


def pipelines(prs):
    s = slide(prs)
    title(s, "DevSecOps · evidencia de GitHub", "Dos ramas, dos resultados",
          "Ejecuciones del 3 de diciembre de 2026 UTC · revisión del workflow cbe7dee.")
    shape(s, .68, 2.32, 5.86, 3.47, "102923", "267B61", True, True)
    shape(s, 6.73, 2.32, 5.91, 3.47, "301D2A", "874351", True, True)
    for x, width, header, ref, body, url, accent in [
        (.68, 5.86, "PASÓ", "parte3", "15 pruebas aprobadas\nSemgrep 0 · Sonar gate A · ZAP 0 medias o altas", GREEN_RUN, GREEN),
        (6.73, 5.91, "FALLÓ", "evidencia-gate-sast", "Semgrep bloqueó 2 High · salida 1\nAnálisis estático del árbol archivado 1d64f02", RED_RUN, RED),
    ]:
        text(s, header, x+.23, 2.54, width-.5, .65, 35, accent, True)
        text(s, ref, x+.26, 3.25, width-.52, .37, 17, TEXT, True, MONO)
        text(s, body, x+.26, 3.88, width-.52, .99, 16, TEXT)
        text(s, "ABRIR EJECUCIÓN OFICIAL  ›", x+.26, 5.31, width-.48, .28, 12, accent, True, MONO, url)
    footnote = text(s, "Modalidad del gate histórico sujeta a aceptación del docente.",
                    .73, 6.20, 11.92, .39, 15, MUTED)
    footer(s, 12, "GITHUB ACTIONS · 47231701271 / 47231711696")
    animate(s, [footnote])
    notes(s, "Abre el run rojo y el paso Semgrep gate against the archived source. El job falló por dos hallazgos High. Abre el run verde y confirma sus jobs. Comenta que el rojo analiza código archivado y su aceptación como modalidad de reintroducción debe confirmarse.")


def report_slide(prs, number, label, name, path, metrics, caption, source, url, narrative):
    s = slide(prs, True)
    title(s, label, name, caption, True)
    shape(s, .68, 2.12, 7.97, 4.53, "FFFFFF", "D9E0EC", True, True)
    photo(s, path, .77, 2.19, 7.79, 4.38, False)
    for idx, (value, heading, detail) in enumerate(metrics):
        y = 2.35 + idx * 1.46
        text(s, value, 8.93, y, 3.78, .70, 34, "08715E", True)
        text(s, heading, 8.94, y+.70, 3.70, .32, 15, LIGHT_TEXT, True)
        text(s, detail, 8.94, y+1.02, 3.70, .32, 11, LIGHT_MUTED)
    footer(s, number, source, url, True)
    notes(s, narrative)


def asvs(prs):
    s = slide(prs, push=True)
    title(s, "Verificación ASVS 5.0.0", "Qué se verificó hasta nivel 2",
          "Inventario de 253 requisitos L1 y L2 con trazabilidad a evidencia o decisión de alcance.")
    x = .70
    segments = [
        (40, "Verificados", GREEN),
        (12, "Parciales", "FFCE7C"),
        (69, "No aplicables", BLUE_ACC),
        (132, "Por evaluar", "788CA9"),
    ]
    for amount, _, color in segments:
        width = 11.92 * amount / 253
        shape(s, x, 2.61, width, .53, color)
        x += width
    for idx, (amount, label, color) in enumerate(segments):
        x = .72 + idx * 3.01
        text(s, str(amount), x, 3.75, 2.78, .86, 46, color, True)
        text(s, label, x, 4.60, 2.78, .35, 15, TEXT, True)
    reveal = text(s, "Conformidad integral ASVS L2 · evaluación pendiente",
                  .72, 5.74, 12, .45, 19, GREEN, True)
    footer(s, 15, "FUENTE · MATRIZ ASVS-L2.CSV / OWASP 5.0.0", BLUE + "asvs-l2.csv")
    animate(s, [reveal])
    notes(s, "Explica que hay cuarenta requisitos verificados dentro del alcance. Por ejemplo, señala codificación y consultas V1.2 o TOTP V6. La evaluación formal de conformidad ASVS L2 sigue abierta.")


def live(prs):
    s = slide(prs)
    title(s, "Defensa en vivo · Linux", "Del panel a la demostración",
          "Navegador para Actions y los informes. Impress o PowerPoint para las diapositivas.")
    tasks = [
        ("01", "Tienda local", "Recorre Vendedor y Cliente. Contrasta Cliente 403 y Admin 200."),
        ("02", "GitHub Actions", "Abre los runs oficiales y lanza ambas ramas desde Run workflow."),
        ("03", "Escaneos y pruebas", "Abre SonarQube, ZAP y el TRX. Señala el SHA y el alcance de cada prueba."),
    ]
    for idx, (n, name, note) in enumerate(tasks):
        y = 2.31+idx*1.29
        shape(s, .68, y, 11.96, 1.05, PANEL, STROKE, True, True)
        text(s, n, .94, y+.22, .71, .43, 19, GREEN, True, MONO)
        text(s, name, 1.72, y+.21, 3.53, .40, 20, TEXT, True)
        text(s, note, 5.33, y+.21, 6.99, .60, 15, MUTED)
    footer(s, 16, "ABRIR GITHUB ACTIONS · SECURITY", REPO + "/actions/workflows/security.yml")
    notes(s, "Abre el panel local index.html. Completa CRUD y checkout con sesiones separadas. Compara las regresiones y los dos runs. Usa los runs existentes de respaldo. Muestra el botón Run workflow si la cuenta de GitHub tiene permiso de escritura.")


def close(prs):
    s = slide(prs)
    photo(s, "assets/portada.png", 0, 0, W, H)
    text(s, "CONCLUSIONES  /  LOGICSTORE", .80, .74, 6.0, .32, 11, GREEN, True, MONO)
    text(s, "Las correcciones\ntienen evidencia", .75, 1.58, 7.15, 1.94, 47, TEXT, True)
    text(s, "Código, pruebas y escaneos enlazados\na la misma revisión de Git.", .80, 3.81, 5.77, .81, 19, TEXT)
    text(s, "Cierre académico pendiente\nBurp original · defensa · aceptación del gate rojo", .82, 5.20, 5.40, .90, 14, MUTED)
    text(s, "ABRIR REPOSITORIO  ›", .82, 6.62, 5.38, .31, 12, GREEN, True, MONO, REPO)
    notes(s, "Indica el informe final, el ZIP y las referencias. Agradece las preguntas. Distingue los pendientes académicos de la evaluación formal ASVS L2, que figura en la matriz.")


def main():
    prs = Presentation()
    prs.slide_width, prs.slide_height = Inches(W), Inches(H)
    prs.core_properties.title = "LogicStore · Defensa final UNAPEC"
    prs.core_properties.author = "Equipo LogicStore"
    prs.core_properties.subject = "Seguridad de Software ISW · Proyecto Integrador Avanzado"
    cover(prs)
    executive(prs)
    application(prs)
    dfd(prs)
    stride(prs)
    cvss(prs)
    coding(prs)
    access(prs)
    identity(prs)
    hardening(prs)
    pipeline(prs)
    pipelines(prs)
    report_slide(
        prs, 13, "SAST · captura original", "SonarQube: gate aprobado",
        "evidencias/sonarqube/sonarqube.png",
        [("A", "Calificación de seguridad", "Condición UNAPEC Security"),
         ("0", "Incidencias de seguridad", "7 de mantenibilidad")],
        "El tablero corresponde a la revisión cbe7dee y al gate UNAPEC Security.",
        "ARTEFACTO SONARQUBE · 15785134436", GREEN_RUN + "/artifacts/15785134436",
        "Presenta la captura original y el JSON del gate. La edición Community Build declara alcance limitado. El tablero no tiene cobertura importada, por lo que las quince pruebas se demuestran con el TRX.",
    )
    report_slide(
        prs, 14, "DAST · captura original", "OWASP ZAP: baseline en verde",
        "evidencias/checks/zap/zap.png",
        [("0", "Altas, medias y bajas", "ZAP 2.17.1 · contenedor final"),
         ("2", "Informativas", "Cache-control y sesión")],
        "Exploración y análisis pasivo de LogicStore sobre HTTPS dentro del pipeline.",
        "ARTEFACTO SECURITY · 15786313527", GREEN_RUN + "/artifacts/15786313527",
        "Muestra el alcance pasivo y los cuatro conteos. El informe histórico registró dos alertas medias, cinco bajas y cuatro informativas con otro contexto. Las regresiones de acceso y autenticación complementan el escaneo.",
    )
    asvs(prs)
    live(prs)
    close(prs)
    prs.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
