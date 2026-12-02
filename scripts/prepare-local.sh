#!/usr/bin/env bash
set -euo pipefail
umask 077

if [[ $(id -u) == 0 ]]; then
    printf 'Ejecuta este script con una cuenta local sin privilegios de root.\n' >&2
    exit 1
fi

target=${1:-.minishop-local}
mkdir -p -- "$target"
target=$(cd -- "$target" && pwd)
if [[ -f "$target/compose.env" ]]; then
    printf 'Configuración existente en %s\n' "$target/compose.env"
    exit 0
fi

mkdir -p -- "$target/shop" "$target/state/keyring"
openssl genpkey -quiet -algorithm RSA -pkeyopt rsa_keygen_bits:3072 -out "$target/shop/jwt.pem"
openssl genpkey -quiet -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out "$target/shop/tls.key"
openssl req -batch -x509 -sha256 -days 30 \
    -key "$target/shop/tls.key" -out "$target/shop/tls.crt" -subj /CN=localhost \
    -addext 'subjectAltName=DNS:localhost,IP:127.0.0.1'

db_password=$(openssl rand -hex 24)
redis_password=$(openssl rand -hex 24)
cat > "$target/redis.conf" <<REDIS
save ""
appendonly no
requirepass $redis_password
REDIS

cat > "$target/compose.env" <<ENV
MINISHOP_LOCAL_DIR='$target'
MINISHOP_UID=$(id -u)
MINISHOP_GID=$(id -g)
MINISHOP_DB_PASSWORD=$db_password
MINISHOP_REDIS_PASSWORD=$redis_password
MINISHOP_SEED_DEMO=true
ENV
printf 'Configuración creada en %s\n' "$target/compose.env"
