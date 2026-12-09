#!/usr/bin/env bash
# Публикация HTML-книги на GitHub Pages через ветку gh-pages.
# Используется, пока в токене нет scope `workflow` (иначе можно включить Actions:
# см. scripts/github/pages-workflow.yml).
#
# Запуск: ./scripts/publish-book.sh
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

REMOTE="${REMOTE:-origin}"
BRANCH="gh-pages-tmp"

cleanup() {
  git branch -D "$BRANCH" >/dev/null 2>&1 || true
}
trap cleanup EXIT

if ! git diff --quiet || ! git diff --cached --quiet; then
  echo "В рабочем дереве есть незакоммиченные изменения. Сначала закоммитьте их." >&2
  exit 1
fi

echo "== собираю ветку из book/"
git subtree split --prefix book -b "$BRANCH" >/dev/null

echo "== пушу в $REMOTE:gh-pages"
git push "$REMOTE" "$BRANCH:gh-pages" --force 2>&1 | tail -3

REMOTE_URL="$(git remote get-url "$REMOTE")"
REPO_PATH="${REMOTE_URL%.git}"
REPO_PATH="${REPO_PATH#https://github.com/}"
OWNER="$(echo "${REPO_PATH%%/*}" | tr '[:upper:]' '[:lower:]')"
REPO="$(echo "${REPO_PATH##*/}" | tr '[:upper:]' '[:lower:]')"

if [ "$REPO" = "$OWNER.github.io" ]; then
  SITE="https://$OWNER.github.io/"
else
  SITE="https://$OWNER.github.io/$REPO/"
fi

echo "PASS: книга опубликована -> $SITE"
