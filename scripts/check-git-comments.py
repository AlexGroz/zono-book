"""Проверки правил книги для git-команд:

1. Перед каждым блоком с git-командами есть метка «Выполните сейчас» или «Справочник».
2. У каждой git-команды в комментариях пояснены имя команды и каждый флаг.

    python3 scripts/check-git-comments.py
"""

import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1] / "book"

BLOCK = re.compile(
    r'(?P<label><div class="code-label[^"]*">[^<]*</div>\s*)?'
    r'<div class="code-wrap">\s*<pre class="code"><code class="language-bash">(?P<body>.*?)</code></pre>',
    re.S,
)
FLAG = re.compile(r"(?<![\w-])(--?[A-Za-z][\w-]*)")
GIT_LINE = re.compile(r"^\s*git\s", re.M)

missing_labels = 0
missing_comments = 0
commands = 0
blocks = 0

for path in sorted(ROOT.rglob("*.html")):
    text = path.read_text(encoding="utf-8")
    for number, match in enumerate(BLOCK.finditer(text), 1):
        body = match.group("body")
        if not GIT_LINE.search(body):
            continue

        blocks += 1
        if not match.group("label"):
            missing_labels += 1
            print(f"{path.relative_to(ROOT)} block {number}: нет метки перед блоком")

        comments = []
        for raw in body.splitlines():
            line = raw.strip()
            if not line:
                comments = []
                continue
            if line.startswith("#"):
                comments.append(line)
                continue
            if not line.startswith("git "):
                comments = []
                continue

            commands += 1
            command = " ".join(line.split()[:2])
            joined = " ".join(comments)
            missing = [flag for flag in sorted(set(FLAG.findall(line))) if flag not in joined]

            if command not in joined or missing:
                missing_comments += 1
                print(f"{path.relative_to(ROOT)} block {number}: {line}")
                if command not in joined:
                    print(f"    нет пояснения команды: {command}")
                for flag in missing:
                    print(f"    нет пояснения флага: {flag}")

            comments = []

print(
    f"блоков с git: {blocks}, команд: {commands}, "
    f"без метки: {missing_labels}, без пояснений: {missing_comments}"
)
sys.exit(1 if missing_labels or missing_comments else 0)
