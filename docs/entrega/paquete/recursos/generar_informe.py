"""Exporta los Markdown del paquete como HTML local y el informe como PDF."""
from html import escape
from pathlib import Path
import re
from urllib.parse import urlsplit

import markdown
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
DOCS = (
    "README", "Informe-Final", "Fuentes-y-Evidencias", "Guion-Presentacion", "Guia-Linux",
    "Modelo-de-Amenazas", "tutoriales/README", "tutoriales/01-linux", "tutoriales/02-windows",
    "tutoriales/03-herramientas", "tutoriales/04-defensa", "tutoriales/05-presentacion-y-entrega",
)
REPO = "https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab"
GREEN = REPO + "/actions/runs/47231701271"
RED = REPO + "/actions/runs/47231711696"
BLUE = REPO + "/blob/parte3/docs/fase2/"
CSS = """
:root { color-scheme:light; --text:#132039; --muted:#4f6078; --green:#086955; }
* { box-sizing:border-box; }
body { margin:0; color:var(--text); background:#edf1f7; font:16px/1.52 system-ui,sans-serif; }
main { max-width:1010px; margin:26px auto; padding:35px 44px 45px; background:white; box-shadow:0 12px 32px #34456c24; }
nav { border-bottom:1px solid #d9e2ef; padding-bottom:9px; }
nav a { color:var(--green); text-decoration:none; font-weight:700; }
h1 { font-size:clamp(2rem,5vw,3.3rem); letter-spacing:-.045em; line-height:1.06; margin:22px 0 17px; }
h2 { color:var(--green); font-size:1.28rem; margin:25px 0 4px; }
h3 { font-size:1.03rem; margin:18px 0 4px; }
p { margin:8px 0 12px; }
p,li { overflow-wrap:break-word; }
a { color:#19549b; text-underline-offset:2px; }
table { border-collapse:collapse; width:100%; margin:13px 0; font-size:.89rem; }
th,td { padding:8px; border:1px solid #d8e2ee; text-align:left; vertical-align:top; }
th { background:#113249; color:white; }
tr:nth-child(even) { background:#f2f5fa; }
code { font: .86em ui-monospace,monospace; color:#153f68; overflow-wrap:anywhere; }
pre { padding:10px 13px; overflow:auto; background:#f2f5fa; border-radius:6px; }
img { max-width:100%; }
.scan-proof { display:grid; grid-template-columns:1fr 1fr; gap:12px; }
.scan-proof figure { margin:10px 0; padding:8px; border:1px solid #d8e2ee; break-inside:avoid; }
.scan-proof img { width:100%; height:235px; object-fit:contain; display:block; }
.scan-proof figcaption { font-size:.82em; color:var(--muted); }
@media(max-width:760px) { main { margin:0; padding:18px; } table { display:block; overflow:auto; } }
@page { size:A4; margin:15mm 13mm 16mm; }
@media print {
  body { background:white; font-size:10.4pt; line-height:1.35; }
  main { width:auto; max-width:none; margin:0; padding:0; box-shadow:none; }
  nav { display:none; }
  h1 { font-size:28pt; margin:0 0 16px; }
  h2,h3 { break-after:avoid; }
  tr, pre { break-inside:avoid; }
  thead { display:table-header-group; }
  a { color:#19549b; text-decoration:none; }
  table { font-size:8.6pt; }
  .scan-proof { break-inside:avoid; }
  .scan-proof img { height:150pt; }
  th,td { padding:5px; }
}
"""


def pdf_destination(link):
    for prefix, artifact in (
        ("evidencias/checks/", GREEN + "/artifacts/15786313527"),
        ("evidencias/sast/", GREEN + "/artifacts/15786163361"),
        ("evidencias/sast-rojo/", RED + "/artifacts/15786038393"),
        ("evidencias/sonarqube/", GREEN + "/artifacts/15785134436"),
    ):
        if link.startswith(prefix):
            return artifact
    return {
        "Fuentes-y-Evidencias.html": BLUE + "entrega-final.md",
        "Guion-Presentacion.html": BLUE + "defensa-paso-a-paso.md",
        "Guia-Linux.html": BLUE + "defensa-paso-a-paso.md",
        "evidencias/asvs-l2.csv": BLUE + "asvs-l2.csv",
        "evidencias/jobs-github.json": GREEN,
        "evidencias/zap-historico.json": REPO + "/blob/parte3/evidencias/zap-scan/zap-report.json",
    }[link]


def html_doc(stem, for_pdf=False):
    document = ROOT / f"{stem}.md"
    source = document.read_text(encoding="utf-8")

    def local_html_link(match):
        target = match[1]
        if urlsplit(target).scheme:
            return match[0]
        path = (document.parent / target).resolve()
        if path.is_relative_to(ROOT) and path.relative_to(ROOT).as_posix() in DOCS:
            return f"]({target}.html"
        return match[0]

    source = re.sub(r"\]\(([^\s)#]+)\.md(?=[)#])", local_html_link, source)
    body = markdown.markdown(source, extensions=["extra", "toc", "sane_lists"])
    if for_pdf:
        body = re.sub(r'href="(?!https://)([^"]+)"', lambda m: f'href="{pdf_destination(m[1])}"', body)
    title = source.splitlines()[0].lstrip("# ").strip()
    dashboard_link = "../" * len(Path(stem).parent.parts) + "index.html"
    return f"""<!doctype html>
<html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>{escape(title)}</title><style>{CSS}</style></head>
<body><main><nav><a href="{dashboard_link}">Volver al panel de defensa</a></nav>{body}</main></body></html>"""


def main():
    for stem in DOCS:
        (ROOT / f"{stem}.html").write_text(html_doc(stem))
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(executable_path="/usr/bin/chromium", headless=True)
        page = browser.new_page()
        page.goto((ROOT / "Informe-Final.html").as_uri())
        page.set_content(html_doc("Informe-Final", for_pdf=True), wait_until="load")
        page.pdf(
            path=str(ROOT / "LogicStore-Informe-Final.pdf"),
            prefer_css_page_size=True,
            print_background=True,
            display_header_footer=True,
            header_template="<span></span>",
            footer_template=("<div style='width:100%;text-align:right;padding-right:13mm;"
                             "font:8px sans-serif;color:#4f6078'>UNAPEC · LOGICSTORE &nbsp; "
                             "<span class='pageNumber'></span> / <span class='totalPages'></span></div>"),
        )
        browser.close()


if __name__ == "__main__":
    main()
