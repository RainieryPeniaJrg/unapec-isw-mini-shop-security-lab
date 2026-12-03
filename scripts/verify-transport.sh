#!/usr/bin/env bash
set -euo pipefail

certificate=${1:-.minishop-local/shop/tls.crt}
port=${MINISHOP_PORT:-5080}
[[ $port =~ ^[0-9]{1,5}$ ]] && (( 10#$port >= 1 && 10#$port <= 65535 ))
base="https://127.0.0.1:$port"
for version in 1.2 1.3; do
    curl --fail --silent --show-error --max-time 10 --cacert "$certificate" \
        "--tlsv$version" --tls-max "$version" "$base/api/health" >/dev/null
    printf 'TLS %s aceptado con certificado verificado.\n' "$version"
done

status=$(jq -nc '{username:"transport-probe",password:("a" * 70000)}' \
    | curl --silent --show-error --max-time 10 --output /dev/null --write-out '%{http_code}' \
        --cacert "$certificate" --json @- "$base/api/auth/login")
test "$status" -eq 413
printf 'Cuerpo mayor al límite rechazado con HTTP %s.\n' "$status"
