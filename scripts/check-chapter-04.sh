#!/usr/bin/env bash
# Проверка главы 4: lock-free чтение индекса, ограниченная очередь, воркер проекции
# и eventual consistency на живом HTTP (запись видна с небольшой задержкой).
# Запуск: ./scripts/check-chapter-04.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PORT="${PORT:-5202}"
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

# Ждём, пока асинхронная проекция догонит: читающая модель обновляется воркером.
wait_for_count() {
  local url="$1" expected="$2"
  for _ in $(seq 1 200); do
    if [[ $(curl -s "$url" | json 'd["count"]') == "$expected" ]]; then
      return 0
    fi
    sleep 0.05
  done
  return 1
}

echo "== 1/4 build"
dotnet build "$ROOT/Zono.sln" -v q --nologo -warnaserror
echo "== 2/4 tests (конкурентность, backpressure, отмена, дренаж воркера)"
# только тесты главы 4: конкурентный индекс (2), очередь (4), воркер (3)
dotnet test "$ROOT/tests/Zono.Core.Tests/Zono.Core.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~OrderIndexConcurrencyTests"
dotnet test "$ROOT/tests/Zono.Infrastructure.Tests/Zono.Infrastructure.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~InMemoryOrderProjectionQueueTests|FullyQualifiedName~OrderProjectionWorkerTests"

echo "== 3/4 start API on $BASE"
dotnet "$API_DLL" --urls "$BASE" >"$API_LOG" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do
  curl -sf -m 1 "$BASE/health" >/dev/null && break
  kill -0 "$API_PID" 2>/dev/null || fail "API exited"
  sleep 0.5
done

echo "== 4/4 eventual consistency scenario"
A=$(curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-a","currency":"RUB","lines":[{"sku":"SKU-1","quantity":1,"unitPrice":10}]}' | json 'd["id"]')
B=$(curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-b","currency":"RUB","lines":[{"sku":"SKU-1","quantity":2,"unitPrice":10}]}' | json 'd["id"]')
C=$(curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
  -d '{"customerId":"cust-c","currency":"RUB","lines":[{"sku":"SKU-1","quantity":3,"unitPrice":10}]}' | json 'd["id"]')

wait_for_count "$BASE/api/orders?status=Pending" 3 || fail "projection did not catch up to 3 pending orders"
echo "   projection caught up: 3 pending"

curl -s -X POST "$BASE/api/orders/$B/confirm" -o /dev/null
wait_for_count "$BASE/api/orders?status=Confirmed" 1 || fail "projection did not catch up to 1 confirmed order"
wait_for_count "$BASE/api/orders?status=Pending" 2 || fail "confirmed order must leave the pending bucket"

# Агрегат (read-your-writes через репозиторий) доступен сразу, проекция - с задержкой.
[[ $(curl -s -o /dev/null -w '%{http_code}' "$BASE/api/orders/$C") == "200" ]] || fail "aggregate read failed"
[[ $(curl -s "$BASE/api/orders?status=Confirmed" | json 'd["items"][0]["id"]') == "$B" ]] || fail "wrong order in confirmed bucket"

echo "PASS: chapter 4 is green (lock-free reads, bounded queue, async projection)"
