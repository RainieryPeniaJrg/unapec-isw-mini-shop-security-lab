#!/usr/bin/env bash
set -euo pipefail

mode=${1:?indica current o historical}
report=${2:?indica la ruta del informe}
repository=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
scratch=$(mktemp -d)
trap 'rm -rf -- "$scratch"' EXIT

case "$mode" in
    current) source="$repository/src/MiniShop.Api" ;;
    historical)
        git -C "$repository" archive 1d64f02557710bd506788af05c374f259875f03c src/MiniShop.Api \
            | tar -x -C "$scratch"
        source="$scratch/src/MiniShop.Api"
        ;;
    *) printf 'Modo inválido: %s\n' "$mode" >&2; exit 2 ;;
esac

mkdir -p -- "$(dirname -- "$report")"
status=0
docker run --rm --network none \
    -v "$source:/src:ro" -v "$repository/security/semgrep.yml:/rules.yml:ro" \
    "${SEMGREP_IMAGE:-semgrep/semgrep:1.187.0}" \
    semgrep scan --config /rules.yml --metrics off --disable-version-check --no-git-ignore \
    --exclude '**/bin/**' --exclude '**/obj/**' --include '*.cs' --include '*.cshtml' \
    --no-rewrite-rule-ids --strict --error --json /src > "$scratch/semgrep.json" || status=$?
if (( status > 1 )); then
    jq -r '.errors[]?.message' "$scratch/semgrep.json" >&2 || true
    exit "$status"
fi

jq -e '{
    version,
    files: (.paths.scanned | length),
    findings: [.results[] | {
        rule: .check_id, path: .path, line: .start.line,
        severity: .extra.severity, finding: .extra.metadata.finding
    }]
} | select(.files > 0)' "$scratch/semgrep.json" > "$report"
exit "$status"
