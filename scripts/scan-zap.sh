#!/usr/bin/env bash
set -euo pipefail

port=${MINISHOP_PORT:-5080}
proxy_port=${ZAP_PROXY_PORT:-8080}
[[ $port =~ ^[0-9]{1,5}$ ]] && (( 10#$port >= 1 && 10#$port <= 65535 ))
[[ $proxy_port =~ ^[0-9]{1,5}$ ]] && (( 10#$proxy_port >= 1024 && 10#$proxy_port <= 65535 ))
report_dir=${1:-artifacts/security/zap}
mkdir -p -- "$report_dir"
report_dir=$(cd -- "$report_dir" && pwd)

# The packaged scanner runs as its own unprivileged UID and must write its reports.
chmod a+w -- "$report_dir"
trap 'chmod go-w -- "$report_dir"' EXIT

target=https://127.0.0.1:$port
cat > "$report_dir/zap-plan.yaml" <<PLAN
env:
  contexts:
    - name: logicstore
      urls: ["$target"]
  parameters:
    failOnError: true
    failOnWarning: false
jobs:
  - type: passiveScan-config
    parameters:
      scanOnlyInScope: true
  - type: spider
    parameters:
      context: logicstore
      url: "$target"
      maxDuration: 1
      processForm: false
      postForm: false
  - type: passiveScan-wait
    parameters:
      maxDuration: 2
  - type: report
    parameters:
      template: traditional-json
      reportDir: /zap/wrk
      reportFile: zap.json
  - type: report
    parameters:
      template: traditional-html
      reportDir: /zap/wrk
      reportFile: zap.html
  - type: report
    parameters:
      template: traditional-md
      reportDir: /zap/wrk
      reportFile: zap.md
PLAN

docker run --rm --network host --volume "$report_dir:/zap/wrk:rw" \
    "${ZAP_IMAGE:-ghcr.io/zaproxy/zaproxy:stable}" zap.sh -cmd \
    -host 127.0.0.1 -port "$proxy_port" -autorun /zap/wrk/zap-plan.yaml

bash "$(dirname -- "${BASH_SOURCE[0]}")/verify-zap-report.sh" "$report_dir/zap.json" "$target"
