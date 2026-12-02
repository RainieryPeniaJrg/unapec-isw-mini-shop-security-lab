#!/usr/bin/env bash
set -euo pipefail

jq -e --arg target "$2" '
    (.site | type == "array" and length > 0)
    and any(.site[]; .["@name"] == $target)
    and all(.site[]; (.alerts | type == "array"))
    and ([.site[].alerts[] | select((.riskcode | tonumber) >= 2)] | length == 0)
' "$1"
