#!/usr/bin/env bash
# Проверка главы 5: lock-free примитивы + интеграция (счётчики, ring buffer) на живой системе.
# Запуск: ./scripts/check-chapter-05.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
PORT="${PORT:-5203}"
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

diag() { curl -s "$BASE/internal/diagnostics"; }

wait_for() {
  local expr="$1" expected="$2"
  for _ in $(seq 1 200); do
    if [[ $(diag | json "$expr") == "$expected" ]]; then
      return 0
    fi
    sleep 0.05
  done
  return 1
}

echo "== 1/4 build"
dotnet build "$ROOT/Zono.sln" -v q --nologo -warnaserror
echo "== 2/4 tests (SPSC-стресс, отсутствие аллокаций, счётчики под конкуренцией)"
# только тесты главы 5: примитивы (8) и аудит-воркер (2)
dotnet test "$ROOT/tests/Zono.Core.Tests/Zono.Core.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~LockFreePrimitivesTests"
dotnet test "$ROOT/tests/Zono.Infrastructure.Tests/Zono.Infrastructure.Tests.csproj" --nologo -v q \
  --filter "FullyQualifiedName~AuditFlushWorkerTests"

echo "== 3/4 start API on $BASE"
dotnet "$API_DLL" --urls "$BASE" >"$API_LOG" 2>&1 &
API_PID=$!
for _ in $(seq 1 60); do
  curl -sf -m 1 "$BASE/health" >/dev/null && break
  kill -0 "$API_PID" 2>/dev/null || fail "API exited"
  sleep 0.5
done

echo "== 4/4 counters, ring buffer and audit drain"
BEFORE=$(diag | json 'd["metrics"]["indexed"]')
[[ "$BEFORE" == "0" ]] || fail "new process must start with zero indexed (got $BEFORE)"

for i in $(seq 1 20); do
  curl -s -X POST "$BASE/api/orders" -H 'Content-Type: application/json' \
    -d "{\"customerId\":\"cust-$i\",\"currency\":\"RUB\",\"lines\":[{\"sku\":\"SKU-1\",\"quantity\":1,\"unitPrice\":10}]}" \
    -o /dev/null
done

wait_for 'd["metrics"]["indexed"]' 20 || fail "indexed counter must reach 20: $(diag)"
wait_for 'd["metrics"]["flushed"]' 20 || fail "audit must be drained by the flush worker: $(diag)"

[[ $(diag | json 'd["metrics"]["dropped"]') == "0" ]] || fail "nothing should be dropped: $(diag)"
[[ $(diag | json 'd["projectionQueue"]["depth"]') == "0" ]] || fail "queue must be empty: $(diag)"
[[ $(diag | json 'd["auditBuffer"]["capacity"]') == "4096" ]] || fail "audit buffer capacity: $(diag)"
[[ $(diag | json 'd["auditBuffer"]["depth"]') == "0" ]] || fail "audit buffer must be drained: $(diag)"

echo "PASS: chapter 5 is green (lock-free counters, SPSC audit pipeline, diagnostics)"
