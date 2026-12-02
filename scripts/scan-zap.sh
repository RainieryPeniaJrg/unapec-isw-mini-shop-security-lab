#!/usr/bin/env bash
set -euo pipefail

port=${MINISHOP_PORT:-5080}
[[ $port =~ ^[0-9]{1,5}$ ]] && (( 10#$port >= 1 && 10#$port <= 65535 ))
report_dir=${1:-artifacts/security/zap}
mkdir -p -- "$report_dir"
report_dir=$(cd -- "$report_dir" && pwd)

# The packaged scanner runs as its own unprivileged UID and must write its reports.
chmod a+w -- "$report_dir"
trap 'chmod go-w -- "$report_dir"' EXIT

target=https://127.0.0.1:$port
docker run --rm --network host --volume "$report_dir:/zap/wrk:rw" \
    "${ZAP_IMAGE:-ghcr.io/zaproxy/zaproxy:stable}" zap-baseline.py \
    -t "$target" -m 1 -I -r zap.html -J zap.json -w zap.md \
    -z "-config spider.processForm=false -config spider.postForm=false"

bash "$(dirname -- "${BASH_SOURCE[0]}")/verify-zap-report.sh" "$report_dir/zap.json" "$target"
