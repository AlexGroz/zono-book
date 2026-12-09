"""Проверка правил книги: у каждой git-команды есть пояснение команды, флагов и аргументов.

Эвристика: для каждой строки, начинающейся с `git `, ищем в блоке комментарии `#` перед ней
и проверяем, что в них упомянуты имя команды и каждый флаг из строки.

    python3 scripts/check-git-comments.py
"""

import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1] / "book"
BLOCK = re.compile(r'<pre class="code"><code class="language-bash">(.*?)</code></pre>', re.S)
FLAG = re.compile(r"(?<![\w-])(--?[A-Za-z][\w-]*)")

problems = 0
checked = 0

for path in sorted(ROOT.rglob("*.html")):
    text = path.read_text(encoding="utf-8")
    for number, body in enumerate(BLOCK.findall(text), 1):
        if not re.search(r"^\s*git\s", body, re.M):
            continue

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

            checked += 1
            command = " ".join(line.split()[:2])
            joined = " ".join(comments)
            missing = [flag for flag in sorted(set(FLAG.findall(line))) if flag not in joined]

            if command not in joined or missing:
                problems += 1
                print(f"{path.relative_to(ROOT)} block {number}: {line}")
                if command not in joined:
                    print(f"    нет пояснения команды: {command}")
                for flag in missing:
                    print(f"    нет пояснения флага: {flag}")

            comments = []

print(f"git-команд проверено: {checked}, проблем: {problems}")
sys.exit(1 if problems else 0)
