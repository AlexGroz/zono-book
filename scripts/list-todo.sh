#!/usr/bin/env bash
# Показывает, что осталось реализовать в скелете (main).
# Запуск из любого каталога: ./scripts/list-todo.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

echo "== Заглушки, которые нужно заменить реализацией:"
grep -rn "NotImplementedException" src --include='*.cs' \
  | sed -E 's#^(src/[^:]+):([0-9]+):.*NotImplementedException\("([^"]+)"\).*#  \1:\2 — \3#' \
  | sort

count=$(grep -rc "NotImplementedException" src --include='*.cs' | awk -F: '{s+=$2} END {print s+0}')
files=$(grep -rl "NotImplementedException" src --include='*.cs' | wc -l)

echo
echo "Файлов с заглушками: $files, заглушек: $count"
echo "Сверка с эталоном:      git diff solution -- <файл>"
echo "Взять файл из эталона:  git checkout solution -- <файл>"
