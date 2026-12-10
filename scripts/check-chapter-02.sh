#!/usr/bin/env bash
# Проверка главы 2: индекс (O(1)/top-N), читающая модель, новые эндпоинты.
# Запуск: ./scripts/check-chapter-02.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PORT="${PORT:-5200}"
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
json() { python3 -c "import json,sys; d=json.load(sys.stdin); print($1)"; }

echo "== 1/4 build"
dotnet build "$ROOT/Zono.sln" -v q --nologo -warnaserror
echo "== 2/4 tests"
# только тесты главы 2: индекс (10+4) и читающая модель (5)
dotnet test "$ROOT/tests/Zono.Core.Tests/Zono.Core.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~OrderIndexTests|FullyQualifiedName~CollectionComplexityTests"
dotnet test "$ROOT/tests/Zono.Infrastructure.Tests/Zono.Infrastructure.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~InMemoryOrderReadModelTests"

echo "== 3/4 start API on $BASE"
dotnet "$API_DLL" --urls "$BASE" >"$API_LOG" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do
  curl -sf -m 1 "$BASE/health" >/dev/null && break
  kill -0 "$API_PID" 2>/dev/null || fail "API exited"
  sleep 0.5
done

create() {
  curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
    -d "{\"customerId\":\"$1\",\"currency\":\"RUB\",\"lines\":[{\"sku\":\"SKU-1\",\"quantity\":1,\"unitPrice\":$2}]}"
}

echo "== 4/4 read model scenario"
A=$(create cust-a 10 | json 'd["id"]')
sleep 0.2
B=$(create cust-b 20 | json 'd["id"]')
sleep 0.2
C=$(create cust-c 30 | json 'd["id"]')

curl -s -X POST "$BASE/api/orders/$B/confirm" -o /dev/null -w '' || fail "confirm B"

STATUS_JSON=$(curl -s "$BASE/api/orders?status=Confirmed")
[[ $(json 'd["count"]' <<<"$STATUS_JSON") == "1" ]] || fail "status=Confirmed must contain exactly 1 order: $STATUS_JSON"
[[ $(json 'd["items"][0]["id"]' <<<"$STATUS_JSON") == "$B" ]] || fail "status filter returned a wrong order: $STATUS_JSON"

LATEST_JSON=$(curl -s "$BASE/api/orders/latest?limit=2")
[[ $(json 'd["count"]' <<<"$LATEST_JSON") == "2" ]] || fail "latest must respect limit: $LATEST_JSON"
[[ $(json 'd["items"][0]["id"]' <<<"$LATEST_JSON") == "$C" ]] || fail "latest must be sorted newest first: $LATEST_JSON"
[[ $(json 'd["items"][1]["id"]' <<<"$LATEST_JSON") == "$B" ]] || fail "latest #2 must be the second newest: $LATEST_JSON"

LIST_JSON=$(curl -s "$BASE/api/orders?limit=999999")
COUNT=$(json 'len(d["items"])' <<<"$LIST_JSON")
[[ "$COUNT" -le 200 ]] || fail "limit must be clamped to 200, got $COUNT"

echo "PASS: chapter 2 is green (index, read model, list endpoints)"
