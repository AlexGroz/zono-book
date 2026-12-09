import sys
import pathlib
import html.parser


VOID = {
    "area", "base", "br", "col", "embed", "hr", "img", "input",
    "link", "meta", "param", "source", "track", "wbr",
}


class Checker(html.parser.HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.stack = []
        self.errors = []

    def handle_starttag(self, tag, attrs):
        if tag not in VOID:
            self.stack.append(tag)

    def handle_endtag(self, tag):
        if tag in VOID:
            return
        if not self.stack:
            self.errors.append("unexpected </%s>" % tag)
            return
        if self.stack[-1] != tag:
            self.errors.append("mismatch: expected </%s>, got </%s>" % (self.stack[-1], tag))
            if tag in self.stack:
                while self.stack and self.stack.pop() != tag:
                    pass
            return
        self.stack.pop()


bad = 0
root = pathlib.Path(__file__).resolve().parents[1]
for path in sorted(root.rglob("*.html")):
    checker = Checker()
    checker.feed(path.read_text(encoding="utf-8"))
    problems = list(checker.errors)
    if checker.stack:
        problems.append("unclosed: %s" % checker.stack)

    if problems:
        bad += 1
        print("FAIL", path.relative_to(root))
        for p in problems[:8]:
            print("    ", p)
    else:
        print("OK  ", path.relative_to(root))

print("checked files with problems:", bad)
sys.exit(1 if bad else 0)
