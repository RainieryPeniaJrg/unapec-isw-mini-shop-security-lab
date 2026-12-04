#!/usr/bin/env bash
set -euo pipefail

repository=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
cd "$repository"

mode=${1:-}
case "$mode" in
    up|checks|enroll|down|urls) ;;
    *) printf 'Uso: bash scripts/demo.sh {up|checks|enroll|down|urls}\n' >&2; exit 2 ;;
esac

export COMPOSE_PROJECT_NAME=${COMPOSE_PROJECT_NAME:-logicstore-demo}
export MINISHOP_PORT=${MINISHOP_PORT:-5080}
export ZAP_UI_PORT=${ZAP_UI_PORT:-8080}
export VAULT_UI_PORT=${VAULT_UI_PORT:-8200}
export DEMO_PANEL_PORT=${DEMO_PANEL_PORT:-8765}
export SONAR_PORT=${SONAR_PORT:-19090}
export ZAP_PROXY_PORT=${ZAP_PROXY_PORT:-18090}
state=$(realpath -m -- "${DEMO_STATE_DIR:-.minishop-local/defensa}")
DEMO_REPORT_DIR=$(realpath -m -- "${DEMO_REPORT_DIR:-artifacts/defensa-local/reportes}")
export DEMO_REPORT_DIR
export DEMO_WEB_DIR="$state/web"
export DEMO_TRIVY_CACHE_DIR="$state/trivy-cache"
export VAULT_COMPOSE_OVERLAY="$repository/demo/compose.ui.yaml"
export SONAR_CONTAINER_NAME="$COMPOSE_PROJECT_NAME-sonar"

shop_url="https://127.0.0.1:$MINISHOP_PORT"
print_urls() {
    printf 'Panel:      http://127.0.0.1:%s/\n' "$DEMO_PANEL_PORT"
    printf 'Tienda:     %s/\n' "$shop_url"
    printf 'ZAP:        http://127.0.0.1:%s/zap/\n' "$ZAP_UI_PORT"
    printf 'Vault:      http://127.0.0.1:%s/ui/\n' "$VAULT_UI_PORT"
    printf 'SonarQube:  http://127.0.0.1:%s/dashboard?id=logicstore (después de checks)\n' "$SONAR_PORT"
}
if [[ $mode == urls ]]; then
    print_urls
    exit
fi

export MINISHOP_IMAGE=${MINISHOP_IMAGE:-minishop:defensa}
compose=(docker compose -f compose.yaml -f compose.vault.yaml -f "$VAULT_COMPOSE_OVERLAY"
    --env-file "$state/compose.env")
if [[ $mode != up && ! -f $state/compose.env ]]; then
    printf 'Ejecuta primero bash scripts/demo.sh up.\n' >&2
    exit 1
fi

case "$mode" in
    up)
        mkdir -p "$DEMO_WEB_DIR" "$DEMO_REPORT_DIR"
        chmod 700 "$state"
        chmod 755 "$DEMO_WEB_DIR"
        jq -n --arg shop "$shop_url" \
            --arg zap "http://127.0.0.1:$ZAP_UI_PORT/zap/" \
            --arg vault "http://127.0.0.1:$VAULT_UI_PORT/ui/" \
            --arg vaultHealth "http://127.0.0.1:$VAULT_UI_PORT/v1/sys/health" \
            --arg sonar "http://127.0.0.1:$SONAR_PORT/dashboard?id=logicstore" \
            --arg state "$state" \
            '{shop:$shop,zap:$zap,vault:$vault,vaultHealth:$vaultHealth,sonar:$sonar,state:$state}' \
            > "$DEMO_WEB_DIR/links.json"
        chmod 644 "$DEMO_WEB_DIR/links.json"
        bash scripts/prepare-vault.sh "$state" | tee "$DEMO_REPORT_DIR/vault.txt"
        build=--build
        if [[ ${DEMO_NO_BUILD:-0} == 1 ]]; then build=--no-build; fi
        "${compose[@]}" up -d "$build" --wait --wait-timeout 180
        curl --fail --silent --show-error --retry 10 --retry-delay 1 --retry-all-errors \
            --cacert "$state/shop/tls.crt" "$shop_url/api/health"
        printf '\n'
        bash scripts/verify-transport.sh "$state/shop/tls.crt" | tee "$DEMO_REPORT_DIR/transporte.txt"
        print_urls
        ;;
    enroll)
        for account in cliente-a vendedor-lab admin-lab; do
            if [[ ! -s $state/state/$account.otp ]]; then
                "${compose[@]}" exec -T shop dotnet MiniShop.Api.dll \
                    enroll-totp "$account" "/data/$account.otp" >/dev/null
            fi
        done
        printf 'Factores de prueba guardados en %s/state/.\n' "$state"
        ;;
    checks)
        curl --fail --silent --show-error --cacert "$state/shop/tls.crt" "$shop_url/api/health"
        printf '\n'
        bash scripts/demo-checks.sh
        print_urls
        ;;
    down)
        if docker container inspect "$SONAR_CONTAINER_NAME" >/dev/null 2>&1; then
            docker stop "$SONAR_CONTAINER_NAME" >/dev/null
        fi
        "${compose[@]}" down
        ;;
esac
