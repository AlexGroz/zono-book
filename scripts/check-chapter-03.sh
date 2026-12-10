#!/usr/bin/env bash
# Проверка главы 3: значимые типы, Span-форматирование, экспорт CSV, тесты на аллокации.
# Запуск: ./scripts/check-chapter-03.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PORT="${PORT:-5201}"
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

echo "== 2/4 tests (включая тесты на 0 байт аллокаций и LOH)"
# только тесты главы 3: value types (7), CSV (6), Span (3), GC (3)
dotnet test "$ROOT/tests/Zono.Domain.Tests/Zono.Domain.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~ValueTypeTests"
dotnet test "$ROOT/tests/Zono.Application.Tests/Zono.Application.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~OrderSummaryFormattingTests"
dotnet test "$ROOT/tests/Zono.Core.Tests/Zono.Core.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~SpanWriterTests|FullyQualifiedName~GcAndBoxingTests"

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
    -d "{\"customerId\":\"$1\",\"currency\":\"$2\",\"lines\":[{\"sku\":\"SKU-1\",\"quantity\":$3,\"unitPrice\":$4}]}"
}

echo "== 4/4 CSV export"
create cust-a RUB 2 100.50 >/dev/null
sleep 0.2
create cust-b usd 1 10.5 >/dev/null

HEADERS=$(mktemp)
curl -s -D "$HEADERS" -o /tmp/zono-export.csv "$BASE/api/orders/export?limit=2"
grep -qi 'content-type: text/csv' "$HEADERS" || fail "export must return text/csv"
rm -f "$HEADERS"

[[ $(head -1 /tmp/zono-export.csv) == "id,customer,status,total,createdAt" ]] || fail "bad csv header: $(head -1 /tmp/zono-export.csv)"
[[ $(wc -l < /tmp/zono-export.csv) -eq 3 ]] || fail "expected 3 lines (header + 2 rows), got $(wc -l < /tmp/zono-export.csv)"
grep -q ',cust-a,Pending,201.00,' /tmp/zono-export.csv || fail "RUB row must have 2 decimals: $(cat /tmp/zono-export.csv)"
grep -q ',cust-b,Pending,10.50,' /tmp/zono-export.csv || fail "USD row must be normalized and formatted: $(cat /tmp/zono-export.csv)"

echo "PASS: chapter 3 is green (value types, Span formatting, CSV export)"
