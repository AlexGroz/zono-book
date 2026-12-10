#!/usr/bin/env bash
# Проверка главы 1: сборка без предупреждений, тесты, живой HTTP-сценарий.
# Запуск: ./scripts/check-chapter-01.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PORT="${PORT:-5199}"
BASE="http://127.0.0.1:${PORT}"
API_DLL="$ROOT/src/Zono.Api/bin/Debug/net8.0/Zono.Api.dll"
API_LOG="$(mktemp)"

cleanup() {
  if [[ -n "${API_PID:-}" ]] && kill -0 "$API_PID" 2>/dev/null; then
    kill "$API_PID" 2>/dev/null || true
    wait "$API_PID" 2>/dev/null || true
  fi
  rm -f "$API_LOG"
}
trap cleanup EXIT

fail() { echo "FAIL: $*" >&2; [[ -s "$API_LOG" ]] && tail -30 "$API_LOG" >&2; exit 1; }
code() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

echo "== 1/4 build (warnings are errors)"
dotnet build "$ROOT/Zono.sln" -v q --nologo -warnaserror

echo "== 2/4 unit tests (chapter 1)"
# только тесты главы 1: остальные появятся/включатся в следующих главах
dotnet test "$ROOT/tests/Zono.Domain.Tests/Zono.Domain.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~MoneyTests|FullyQualifiedName~OrderTests"
dotnet test "$ROOT/tests/Zono.Application.Tests/Zono.Application.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~OrderServiceTests"

echo "== 3/4 start API on $BASE"
dotnet "$API_DLL" --urls "$BASE" >"$API_LOG" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do
  curl -sf -m 1 "$BASE/health" >/dev/null && break
  kill -0 "$API_PID" 2>/dev/null || fail "API process exited"
  sleep 0.5
done
curl -sf -m 2 "$BASE/health" >/dev/null || fail "health check did not answer"

echo "== 4/4 HTTP scenario"
CREATE_RAW=$(curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-42","currency":"rub","lines":[{"sku":"SKU-1","quantity":2,"unitPrice":100.50}]}' \
  -w $'\n%{http_code}')
CREATE_CODE=${CREATE_RAW##*$'\n'}
CREATE_JSON=${CREATE_RAW%$'\n'*}
[[ "$CREATE_CODE" == "201" ]] || fail "create: expected 201, got $CREATE_CODE ($CREATE_JSON)"

ID=$(python3 -c 'import json,sys; print(json.load(sys.stdin)["id"])' <<<"$CREATE_JSON")
[[ "$ID" =~ ^[0-9a-f]{32}$ ]] || fail "id must be a flat 32-hex string, got '$ID'"
grep -q '"total":201.00' <<<"$CREATE_JSON" || fail "total must be 201.00, got $CREATE_JSON"
grep -q '"status":"Pending"' <<<"$CREATE_JSON" || fail "new order must be Pending"

[[ $(code "$BASE/api/orders/$ID") == "200" ]] || fail "get by id"
[[ $(code -X POST "$BASE/api/orders/$ID/confirm") == "200" ]] || fail "confirm"
[[ $(code -X POST "$BASE/api/orders/$ID/cancel" -H 'Content-Type: application/json' -d '{"reason":"customer request"}') == "200" ]] || fail "cancel"
[[ $(code -X POST "$BASE/api/orders/$ID/confirm") == "422" ]] || fail "confirm after cancel must be 422"
[[ $(code "$BASE/api/orders/00000000000000000000000000000000") == "404" ]] || fail "unknown order must be 404"
[[ $(code "$BASE/api/orders/not-a-guid") == "422" ]] || fail "malformed id must be 422"

echo "PASS: chapter 1 is green (build, tests, HTTP contract)"
