import sys
import pathlib
import re

root = pathlib.Path(__file__).resolve().parents[1]
book = root / "book"
missing = []

for page in sorted(book.rglob("*.html")):
    text = page.read_text(encoding="utf-8")
    for raw in re.findall(r'(?:href|src)="([^"]+)"', text):
        if raw.startswith(("http://", "https://", "#", "mailto:", "data:")):
            continue
        target = (page.parent / raw.split("#", 1)[0]).resolve()
        if not target.exists():
            missing.append("%s -> %s" % (page.relative_to(root), raw))

toc = (book / "assets/js/toc.js").read_text(encoding="utf-8")
entries = re.findall(
    r"\{ n: [^,]+, title: '[^']*', file: '([^']+)', status: '(\w+)' \}",
    toc,
)
for file_name, status in entries:
    if status == "planned":
        continue
    target = book / ("index.html" if file_name == "index.html" else "chapters/" + file_name)
    if not target.exists():
        missing.append("toc.js -> " + str(target.relative_to(book)))

if missing:
    print("MISSING:")
    for m in missing:
        print("  ", m)
    sys.exit(1)

print("all local links and toc entries resolve")
