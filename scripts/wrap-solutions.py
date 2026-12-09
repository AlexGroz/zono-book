"""Прячет готовые листинги C# под спойлер «Решение · файл».

Формат книги: сначала читатель пишет код сам по описанию раздела и запускает
проверку, и только потом открывает эталон. Скрипт оборачивает пары
`<div class="file-path">…</div>` + следующий `<div class="code-wrap">…</div>` в
`<details class="solution">`, если в пути есть `.cs`.

Запуск: python3 scripts/wrap-solutions.py
"""

import pathlib
import re

ROOT = pathlib.Path(__file__).resolve().parents[1]
CHAPTERS = ROOT / "book" / "chapters"

PATTERN = re.compile(
    r'(?P<pathdiv><div class="file-path">(?P<label>[^<]*)</div>\s*)'
    r'(?P<codewrap><div class="code-wrap">\s*<pre class="code">.*?</pre>\s*</div>)',
    re.DOTALL,
)

HINT = (
    "Сначала напишите файл сами по описанию раздела и запустите проверку. "
    "Открывайте эталон, только когда ваш вариант не проходит или хочется сверить подход."
)

WORKFLOW = """      <div class="callout callout-tip">
        <span class="callout-title">Как работать с главой</span>
        Сначала пишете код сами по описанию разделов и запускаете проверки.
        Готовые листинги спрятаны под спойлер «Решение · файл» — открывайте их после своей
        попытки, чтобы сверить подход, а не копировать. Прогресс отмечается кнопкой в меню.
      </div>

"""


def wrap(text):
    count = 0

    def replace(match):
        nonlocal count
        label = match.group("label")

        if ".cs" not in label:
            return match.group(0)

        count += 1
        return (
            '<details class="solution">\n'
            f'          <summary>Решение · {label}</summary>\n'
            f'          <p class="solution-hint">{HINT}</p>\n'
            f"          {match.group('pathdiv').strip()}\n"
            f"          {match.group('codewrap').strip()}\n"
            "        </details>\n"
        )

    return PATTERN.sub(replace, text), count


def add_workflow(text):
    if "Как работать с главой" in text:
        return text, False

    marker = '      <div class="chapter-inline-toc callout callout-tip">'
    if marker not in text:
        return text, False

    return text.replace(marker, WORKFLOW + marker, 1), True


total = 0

for path in sorted(CHAPTERS.glob("*.html")):
    original = path.read_text(encoding="utf-8")
    updated, wrapped = wrap(original)
    updated, added = add_workflow(updated)

    if updated != original:
        path.write_text(updated, encoding="utf-8")

    total += wrapped
    print(f"{path.name}: wrapped {wrapped}, workflow note: {'added' if added else 'present'}")

print(f"total solutions hidden: {total}")
