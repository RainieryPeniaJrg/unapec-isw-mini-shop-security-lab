#!/usr/bin/env bash
set -euo pipefail
umask 077

repository=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)
output=${1:-artifacts/entrega-final/sonarqube}
port=${SONAR_PORT:-19090}
[[ $port =~ ^[0-9]{1,5}$ ]] && (( 10#$port >= 1024 && 10#$port <= 65535 ))
mkdir -p -- "$output"
output=$(cd -- "$output" && pwd)
scratch=$(mktemp -d)
server=
retain=false
cleanup() {
    if [[ -n $server && $retain == false ]]; then docker stop "$server" >/dev/null || true; fi
    rm -rf -- "$scratch"
}
trap cleanup EXIT

revision=$(git -C "$repository" rev-parse HEAD)
mkdir -p -- "$scratch/checkout"
git -C "$repository" archive "$revision" src/MiniShop.Api .editorconfig | tar -x -C "$scratch/checkout"
base="http://127.0.0.1:$port"
server_options=()
if [[ -n ${SONAR_CONTAINER_NAME:-} ]]; then
    server_options+=(--name "$SONAR_CONTAINER_NAME")
fi
server=$(docker run --detach --rm "${server_options[@]}" --publish "127.0.0.1:$port:9000" \
    --env SONAR_ES_BOOTSTRAP_CHECKS_DISABLE=true \
    sonarqube:26.11.0.134175-community)
ready=false
for attempt in {1..90}; do
    if curl --silent --fail "$base/api/system/status" | jq -e '.status == "UP"' >/dev/null; then
        ready=true
        break
    fi
    sleep 2
done
if [[ $ready != true ]]; then
    docker logs --tail 35 "$server" >&2
    exit 1
fi

printf 'user = "admin:admin"\n' > "$scratch/admin.curl"
request() {
    local route=$1
    shift
    local status=0
    curl --config "$scratch/admin.curl" --silent --show-error --fail-with-body \
        --output "$scratch/response.json" "$base/api/$route" "$@" || status=$?
    if (( status != 0 )); then
        printf 'SonarQube API: %s\n' "$route" >&2
        jq -r '.errors[]?.msg' "$scratch/response.json" >&2 || true
        return "$status"
    fi
    cat "$scratch/response.json"
}
password="Aa1!$(openssl rand -hex 24)"
printf '%s' "$password" | request users/change_password --data login=admin --data previousPassword=admin \
    --data-urlencode password@- >/dev/null
printf 'user = "admin:%s"\n' "$password" > "$scratch/admin.curl"
unset password
project=logicstore
gate='UNAPEC Security'
request projects/create --data "project=$project" --data name=LogicStore --data visibility=public >/dev/null
request settings/set --data key=sonar.forceAuthentication --data value=false >/dev/null
request qualitygates/create --data-urlencode "name=$gate" >/dev/null
request qualitygates/create_condition --data-urlencode "gateName=$gate" \
    --data metric=software_quality_security_rating --data op=GT --data error=1 >/dev/null
request qualitygates/select --data-urlencode "gateName=$gate" --data "projectKey=$project" >/dev/null
request user_tokens/generate --data name=logicstore-analysis --data type=PROJECT_ANALYSIS_TOKEN \
    --data "projectKey=$project" | jq -er '.token' > "$scratch/analysis-token"

scan_status=0
docker run --rm --network host --user "$(id -u):$(id -g)" \
    --env HOME=/tmp --env DOTNET_CLI_HOME=/tmp --env DOTNET_ROLL_FORWARD=Major \
    --env "SONAR_BASE=$base" --env "SONAR_REVISION=$revision" \
    --volume "$scratch/checkout:/work" \
    --volume "$scratch/analysis-token:/run/logicstore-sonar-token:ro" \
    --workdir /work mcr.microsoft.com/dotnet/sdk:10.0 bash -euc '
        token=$(cat /run/logicstore-sonar-token)
        dotnet tool install --tool-path /tmp/sonar dotnet-sonarscanner --version 12.1.0
        project=src/MiniShop.Api/MiniShop.Api.csproj
        dotnet restore "$project" --locked-mode
        /tmp/sonar/dotnet-sonarscanner begin /k:logicstore /v:"${SONAR_REVISION:0:8}" \
            /d:sonar.host.url="$SONAR_BASE" /d:sonar.token="$token" \
            /d:sonar.scm.disabled=true /d:sonar.qualitygate.wait=true /d:sonar.scanner.scanAll=false \
            /d:sonar.exclusions="**/Data/Migrations/**" \
            /d:sonar.scanner.metadataFilePath=/work/src/report-task.txt
        dotnet build "$project" --no-restore
        /tmp/sonar/dotnet-sonarscanner end /d:sonar.token="$token"
    ' || scan_status=$?

if [[ ! -f "$scratch/checkout/src/report-task.txt" ]]; then
    printf 'SonarQube no generó el informe de análisis.\n' >&2
    exit 1
fi
cp "$scratch/checkout/src/report-task.txt" "$output/report-task.txt"
request qualitygates/project_status --get --data "projectKey=$project" > "$output/quality-gate.json"
request issues/search --get --data ps=100 --data resolved=false \
    | jq '[.issues[] | select(any(.impacts[]?; .softwareQuality == "SECURITY")) |
        {rule, component, line, impacts}]' > "$output/security-issues.json"
printf 'commit=%s\nproject=%s\ngate=%s\nutc=%s\n' "$revision" "$project" "$gate" "$(date -u +%FT%TZ)" \
    > "$output/run.txt"
if (( scan_status != 0 )); then
    jq '.projectStatus | {status, conditions}' "$output/quality-gate.json"
    cat "$output/security-issues.json"
    exit "$scan_status"
fi
jq -e '.projectStatus.status == "OK" and (.projectStatus.conditions | length > 0)' "$output/quality-gate.json"

if [[ ${SONAR_CAPTURE:-1} == 1 ]]; then
    browser=$(command -v google-chrome || command -v chromium)
    "$browser" --headless --no-sandbox --disable-background-networking \
        --user-data-dir="$scratch/browser" --window-size=1365,1024 --virtual-time-budget=15000 \
        --screenshot="$output/sonarqube.png" "$base/dashboard?id=$project"
    test -s "$output/sonarqube.png"
fi
if [[ ${SONAR_KEEP_RUNNING:-0} == 1 ]]; then
    retain=true
fi
