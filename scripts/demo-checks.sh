#!/usr/bin/env bash
set -euo pipefail

reports=${DEMO_REPORT_DIR:?ejecuta bash scripts/demo.sh checks}
reports=$(cd "$reports" && pwd)
project=${COMPOSE_PROJECT_NAME:?ejecuta bash scripts/demo.sh checks}
image=${MINISHOP_IMAGE:?ejecuta bash scripts/demo.sh checks}
work=$(mktemp -d)
pg="$project-test-pg-$$"
redis="$project-test-redis-$$"
cleanup() {
    docker stop "$pg" "$redis" >/dev/null 2>&1 || true
    rm -rf -- "$work"
}
trap cleanup EXIT

semgrep_status=0
bash scripts/scan-semgrep.sh historical "$reports/semgrep-rojo.json" || semgrep_status=$?
test "$semgrep_status" -eq 1
jq -e '[.findings[] | select(.severity == "HIGH") | .finding] | sort == ["F1-10","F1-11"]' \
    "$reports/semgrep-rojo.json"
bash scripts/scan-semgrep.sh current "$reports/semgrep-verde.json"
jq -e '.findings | length == 0' "$reports/semgrep-verde.json"

bash scripts/scan-zap.sh "$reports/zap"
if docker container inspect "$SONAR_CONTAINER_NAME" >/dev/null 2>&1; then
    docker stop "$SONAR_CONTAINER_NAME" >/dev/null
fi
SONAR_KEEP_RUNNING=1 SONAR_CAPTURE=${SONAR_CAPTURE:-0} \
    bash scripts/scan-sonarqube.sh "$reports/sonarqube"
chmod 755 "$reports/sonarqube"
find "$reports/sonarqube" -maxdepth 1 -type f -exec chmod 644 {} +

mkdir -p "$work/revision"
git archive HEAD src tests Dockerfile compose.yaml | tar -x -C "$work/revision"
docker run -d --rm --name "$pg" -e POSTGRES_USER=minishop \
    -e POSTGRES_PASSWORD=local-test-password -p 127.0.0.1::5432 postgres:18-alpine >/dev/null
docker run -d --rm --name "$redis" -p 127.0.0.1::6379 redis:8-alpine >/dev/null
for _ in {1..40}; do
    if docker exec "$pg" pg_isready -h 127.0.0.1 -U minishop -d postgres >/dev/null; then break; fi
    sleep 1
done
docker exec "$pg" pg_isready -h 127.0.0.1 -U minishop -d postgres >/dev/null
pg_address=$(docker port "$pg" 5432/tcp)
redis_address=$(docker port "$redis" 6379/tcp)
docker run --rm --network host --user "$(id -u):$(id -g)" \
    -e DOTNET_CLI_HOME=/tmp -e NUGET_PACKAGES=/tmp/nuget -e DOTNET_NOLOGO=1 \
    -e "ConnectionStrings__Shop=Host=127.0.0.1;Port=${pg_address##*:};Database=postgres;Username=minishop;Password=local-test-password" \
    -e "ConnectionStrings__Redis=127.0.0.1:${redis_address##*:}" \
    -v "$work/revision:/work" -v "$reports:/reports" -w /work mcr.microsoft.com/dotnet/sdk:10.0 \
    bash -euc '
        tests=tests/MiniShop.Api.Tests/MiniShop.Api.Tests.csproj
        dotnet restore "$tests" --locked-mode -p:NuGetAuditMode=all
        dotnet package list --project src/MiniShop.Api/MiniShop.Api.csproj --no-restore \
            --include-transitive --vulnerable --format json > /reports/nuget-app.json
        dotnet package list --project "$tests" --no-restore --include-transitive --vulnerable \
            --format json > /reports/nuget-tests.json
        dotnet test "$tests" --no-restore --results-directory /reports --logger "trx;LogFileName=tests.trx"
    '
docker stop "$pg" "$redis" >/dev/null

mkdir -p "$work/scan-source" "$work/trivy" "$DEMO_TRIVY_CACHE_DIR"
git archive HEAD src tests Dockerfile compose.yaml | tar -x -C "$work/scan-source"
docker image save --output "$work/logicstore.tar" "$image"
trivy=(docker run --rm --user "$(id -u):$(id -g)" -v "$work:/work"
    -v "$DEMO_TRIVY_CACHE_DIR:/cache" aquasec/trivy:0.77.0 --cache-dir /cache --quiet)
"${trivy[@]}" fs --scanners vuln,secret --severity CRITICAL --format json \
    --output /work/trivy/fs.json /work/scan-source
"${trivy[@]}" image --input /work/logicstore.tar --scanners vuln --severity CRITICAL \
    --format json --output /work/trivy/image.json
jq '(.Results[]?.Secrets[]?) |= {RuleID,Category,Severity,Title,StartLine,EndLine}' \
    "$work/trivy/fs.json" > "$reports/trivy-fs.json"
cp "$work/trivy/image.json" "$reports/trivy-image.json"
jq -e '[(.Results[]? | (.Vulnerabilities[]?, .Secrets[]?)) | select(.Severity == "CRITICAL")] | length == 0' \
    "$reports/trivy-fs.json" "$reports/trivy-image.json"
