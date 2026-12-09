"""Прогон Postman-коллекции без Postman.

Читает `http/zono.postman_collection.json`, подставляет переменные и выполняет
запросы по порядку, сверяя коды с теми, что описаны в скриптах коллекции.

    python3 scripts/run-postman-collection.py [--base-url http://127.0.0.1:5080]
"""

import argparse
import json
import pathlib
import re
import sys
import urllib.error
import urllib.request

STATUS_RE = re.compile(r"to\.have\.status\((\d{3})\)")
VAR_RE = re.compile(r"\{\{(\w+)\}\}")


def flatten(items):
    for item in items:
        if "item" in item:
            yield from flatten(item["item"])
        else:
            yield item


def expected_status(item):
    for event in item.get("event", []):
        for line in event.get("script", {}).get("exec", []):
            match = STATUS_RE.search(line)
            if match:
                return int(match.group(1))
    return None


def substitute(text, variables):
    return VAR_RE.sub(lambda m: str(variables.get(m.group(1), m.group(0))), text)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--collection", default="http/zono.postman_collection.json")
    parser.add_argument("--base-url", default=None)
    args = parser.parse_args()

    collection_path = pathlib.Path(args.collection)
    collection = json.loads(collection_path.read_text(encoding="utf-8"))

    variables = {v["key"]: v.get("value", "") for v in collection.get("variable", [])}
    if args.base_url:
        variables["baseUrl"] = args.base_url

    failures = 0
    checked = 0

    for item in flatten(collection["item"]):
        request = item["request"]
        method = request["method"]
        url = substitute(request["url"], variables)

        headers = {h["key"]: h["value"] for h in request.get("header", [])}
        body = None
        if "body" in request:
            body = substitute(request["body"].get("raw", ""), variables).encode("utf-8")

        req = urllib.request.Request(url, data=body, method=method, headers=headers)

        try:
            with urllib.request.urlopen(req, timeout=15) as response:
                status = response.status
                payload = response.read()
        except urllib.error.HTTPError as error:
            status = error.code
            payload = error.read()
        except Exception as error:  # noqa: BLE001 - выводим как есть
            print(f"FAIL {method:5} {url} -> {error}")
            failures += 1
            continue

        # имитируем скрипт create order: запоминаем id для следующих запросов
        try:
            document = json.loads(payload) if payload else None
            if isinstance(document, dict) and "id" in document and method == "POST":
                variables["orderId"] = document["id"]
        except json.JSONDecodeError:
            pass

        expected = expected_status(item)
        checked += 1

        if expected is not None and status != expected:
            print(f"FAIL {method:5} {url} -> {status}, expected {expected}")
            failures += 1
        else:
            suffix = f" (expected {expected})" if expected is not None else ""
            print(f"OK   {method:5} {url} -> {status}{suffix}")

    print(f"\nchecked {checked} requests, failures: {failures}")
    sys.exit(1 if failures else 0)


if __name__ == "__main__":
    main()
