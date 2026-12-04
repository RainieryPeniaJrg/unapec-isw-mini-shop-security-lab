"""Captura la interfaz de la versión corregida. Solo acepta loopback HTTPS."""
import argparse
import base64
import getpass
import hmac
import ipaddress
import json
import os
import struct
import time
from datetime import datetime, timezone
from pathlib import Path
from urllib.parse import parse_qs, urlsplit

from playwright.sync_api import expect, sync_playwright

ROOT = Path(__file__).resolve().parents[1]
ACCOUNTS = {
    "cliente": "cliente-a",
    "vendedor": "vendedor-lab",
    "admin": "admin-lab",
}


def next_code(uri):
    secret = parse_qs(urlsplit(uri.strip()).query)["secret"][0].upper()
    key = base64.b32decode(secret + "=" * (-len(secret) % 8))
    remaining = 30 - (time.time() % 30)
    if remaining < 6:
        time.sleep(remaining + 0.5)
    counter = struct.pack(">Q", int(time.time()) // 30)
    digest = hmac.digest(key, counter, "sha1")
    offset = digest[-1] & 15
    value = struct.unpack(">I", digest[offset:offset + 4])[0] & 0x7FFFFFFF
    return f"{value % 1_000_000:06d}"


def login(page, base, name, password, uri):
    page.goto(f"{base}/Account/Login")
    page.locator("#username").fill(name)
    page.locator("#password").fill(password)
    page.locator("#totp").fill(next_code(uri))
    page.get_by_role("button", name="Entrar").click()
    page.wait_for_url(lambda url: "/Account/Login" not in url, timeout=15000)


def capture(page, filename, heading):
    expect(page.get_by_role("heading", name=heading, exact=True)).to_be_visible()
    page.evaluate("document.fonts.ready")
    page.screenshot(path=str(filename), animations="disabled")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--base", default="https://127.0.0.1:5080")
    parser.add_argument("--otp-dir", required=True, type=Path)
    parser.add_argument("--chromium", default="/usr/bin/chromium")
    parser.add_argument("--output", default=ROOT / "assets" / "tienda", type=Path)
    parser.add_argument("--revision", required=True)
    args = parser.parse_args()
    target = urlsplit(args.base)
    if (
        target.scheme != "https"
        or not target.hostname
        or not ipaddress.ip_address(target.hostname).is_loopback
        or target.username
        or target.path not in ("", "/")
        or target.query
        or target.fragment
    ):
        parser.error("Usa una URL HTTPS de loopback sin usuario ni ruta.")
    base = args.base.rstrip("/")
    passwords = {
        role: os.environ.get(f"LOGICSTORE_{role.upper()}_PASSWORD")
        or getpass.getpass(f"Contraseña ficticia de {account}: ")
        for role, account in ACCOUNTS.items()
    }
    args.output.mkdir(parents=True, exist_ok=True)
    results = {}
    with sync_playwright() as playwright:
        browser = playwright.chromium.launch(executable_path=args.chromium, headless=True)
        for role, account in ACCOUNTS.items():
            context = browser.new_context(
                viewport={"width": 1400, "height": 850}, ignore_https_errors=True
            )
            page = context.new_page()
            login(page, base, account, passwords[role], (args.otp_dir / f"{account}.otp").read_text())
            if role == "cliente":
                page.goto(base)
                capture(page, args.output / "catalogo.png", "Catálogo de productos")
                page.get_by_role("link", name="Ver producto").first.click()
                page.get_by_role("button", name="Agregar al carrito").click()
                capture(page, args.output / "cliente.png", "Tu carrito")
                denied = page.request.get(f"{base}/api/admin")
                if denied.status != 403:
                    raise RuntimeError(f"Se esperaba HTTP 403 para el rol Cliente. Recibido {denied.status}.")
                results["cliente_admin"] = denied.status
            elif role == "vendedor":
                page.goto(f"{base}/Seller/Products")
                capture(page, args.output / "vendedor.png", "Mis productos")
            else:
                page.goto(f"{base}/Admin")
                capture(page, args.output / "admin.png", "Administración del laboratorio")
                allowed = page.request.get(f"{base}/api/admin")
                if allowed.status != 200:
                    raise RuntimeError(f"Se esperaba HTTP 200 para el rol Admin. Recibido {allowed.status}.")
                results["admin_admin"] = allowed.status
            context.close()
    metadata = {
        "commit": args.revision,
        "captured_at_utc": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "environment": "Docker local, datos sintéticos",
        "browser": "Chromium automatizado con Playwright para Python",
        "origin": base,
        "checks_http": results,
    }
    (args.output / "capturas.json").write_text(json.dumps(metadata, ensure_ascii=False, indent=2) + "\n")


if __name__ == "__main__":
    main()
