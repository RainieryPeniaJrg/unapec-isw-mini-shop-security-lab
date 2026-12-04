#!/usr/bin/env bash
set -eu
root=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
repo=https://github.com/RainieryPeniaJrg/unapec-isw-mini-shop-security-lab
if ! command -v zenity >/dev/null 2>&1; then
    exec xdg-open "$root/index.html"
fi
if ! choice=$(zenity --list --title="LogicStore · Defensa UNAPEC" \
  --text="Elige qué abrir en el navegador" --column=Destino --height=270 \
  'Panel local' 'Pipeline verde' 'Pipeline rojo' 'Lanzar workflow en GitHub'); then
    exit 0
fi
case "$choice" in
    'Panel local') exec xdg-open "$root/index.html" ;;
    'Pipeline verde') exec xdg-open "$repo/actions/runs/47231701271" ;;
    'Pipeline rojo') exec xdg-open "$repo/actions/runs/47231711696" ;;
    'Lanzar workflow en GitHub') exec xdg-open "$repo/actions/workflows/security.yml" ;;
esac
