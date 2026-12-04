#!/usr/bin/env bash
set -euo pipefail
umask 077

target=${1:-.minishop-local}
repository=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
bash "$repository/scripts/prepare-local.sh" "$target"
target=$(cd -- "$target" && pwd)
mkdir -p -- "$target/vault-config"
if [[ ! -s "$target/vault-token" ]]; then
    openssl rand -hex 32 > "$target/vault-token"
fi

base=(docker compose -f "$repository/compose.yaml" --env-file "$target/compose.env")
vault=("${base[@]}" -f "$repository/compose.vault.yaml")
if [[ -n ${VAULT_COMPOSE_OVERLAY:-} ]]; then
    vault+=(-f "$VAULT_COMPOSE_OVERLAY")
fi
"${vault[@]}" up -d --wait --wait-timeout 45 vault

"${base[@]}" config --format json \
    | jq -e --rawfile pem "$target/shop/jwt.pem" '.services.shop.environment | {
        ConnectionStrings__Shop, ConnectionStrings__Redis, Jwt__PrivateKeyPem: $pem
    }' \
    | "${vault[@]}" exec -T vault sh -ec '
        export VAULT_TOKEN="$(cat /run/bootstrap/token)"
        vault kv put -mount=secret logicstore @/dev/stdin >/dev/null
        printf "%s\n" '"'"'path "secret/data/logicstore" { capabilities = ["read"] }'"'"' \
            | vault policy write logicstore-read -
    ' >/dev/null

response=$("${vault[@]}" exec -T vault sh -ec '
    export VAULT_TOKEN="$(cat /run/bootstrap/token)"
    reader=$(vault token create -policy=logicstore-read -no-default-policy -ttl=5m -field=token)
    trap '"'"'vault token revoke "$reader" >/dev/null'"'"' EXIT
    VAULT_TOKEN="$reader" vault kv get -format=json -mount=secret logicstore
')

for key in ConnectionStrings__Shop ConnectionStrings__Redis Jwt__PrivateKeyPem; do
    printf '%s' "$response" | jq -e -j -r --arg key "$key" '.data.data[$key] | strings | select(length > 0)' \
        > "$target/vault-config/.$key.tmp"
done
for key in ConnectionStrings__Shop ConnectionStrings__Redis Jwt__PrivateKeyPem; do
    mv -f -- "$target/vault-config/.$key.tmp" "$target/vault-config/$key"
done
printf 'Vault KV v2 proyectó 3 valores de configuración para LogicStore.\n'
