"""Генератор Postman-коллекции Zono (v2.1).

Единый источник правды для `http/zono.postman_collection.json`: новые эндпоинты
добавляем здесь, затем запускаем:

    python3 scripts/generate-postman-collection.py

Формат намеренно канонический: строковые URL, только обязательные поля —
такой файл импортируется в Postman без ручных правок.
"""

import json
import pathlib

BASE_URL = "{{baseUrl}}"
COLLECTION_ID = "8f4b1f2a-7c1e-4b2a-9f3d-2b6f5f0c9a11"


def req(name, method, path, body=None, tests=()):
    request = {"method": method, "header": [], "url": BASE_URL + path}

    if body is not None:
        request["header"].append({"key": "Content-Type", "value": "application/json"})
        request["body"] = {"mode": "raw", "raw": body}

    item = {"name": name, "request": request}

    if tests:
        item["event"] = [
            {
                "listen": "test",
                "script": {"type": "text/javascript", "exec": list(tests)},
            }
        ]

    return item


def folder(name, items):
    return {"name": name, "item": items}


items = []

items.append(
    folder(
        "Глава 1. Домен и API",
        [
            req("health", "GET", "/health",
                tests=["pm.test('200 OK', () => pm.response.to.have.status(200));"]),
            req(
                "create order",
                "POST",
                "/api/orders",
                body=(
                    '{\n'
                    '  "customerId": "cust-42",\n'
                    '  "currency": "rub",\n'
                    '  "lines": [\n'
                    '    { "sku": "SKU-1", "quantity": 2, "unitPrice": 100.50 }\n'
                    "  ]\n"
                    "}"
                ),
                tests=[
                    "pm.test('201 Created', () => pm.response.to.have.status(201));",
                    "const body = pm.response.json();",
                    "pm.test('id is 32 hex', () => pm.expect(body.id).to.match(/^[0-9a-f]{32}$/));",
                    "pm.test('total is 201', () => pm.expect(body.total).to.eql(201));",
                    "pm.test('status Pending', () => pm.expect(body.status).to.eql('Pending'));",
                    "pm.collectionVariables.set('orderId', body.id);",
                ],
            ),
            req("get order by id", "GET", "/api/orders/{{orderId}}",
                tests=["pm.test('200 OK', () => pm.response.to.have.status(200));"]),
            req(
                "confirm",
                "POST",
                "/api/orders/{{orderId}}/confirm",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "pm.test('status Confirmed', () => pm.expect(pm.response.json().status).to.eql('Confirmed'));",
                ],
            ),
            req("confirm twice — 422", "POST", "/api/orders/{{orderId}}/confirm",
                tests=["pm.test('422', () => pm.response.to.have.status(422));"]),
            req("cancel — 200", "POST", "/api/orders/{{orderId}}/cancel",
                body='{ "reason": "customer request" }',
                tests=["pm.test('200 OK', () => pm.response.to.have.status(200));"]),
            req("unknown order — 404", "GET", "/api/orders/00000000000000000000000000000000",
                tests=["pm.test('404', () => pm.response.to.have.status(404));"]),
            req("malformed id — 422", "GET", "/api/orders/not-a-guid",
                tests=["pm.test('422', () => pm.response.to.have.status(422));"]),
            req(
                "empty lines — 422",
                "POST",
                "/api/orders",
                body='{\n  "customerId": "cust-42",\n  "currency": "RUB",\n  "lines": []\n}',
                tests=[
                    "pm.test('422', () => pm.response.to.have.status(422));",
                    "pm.test('detail mentions invariant', () => pm.expect(pm.response.json().detail).to.include('at least one line'));",
                ],
            ),
        ],
    )
)

items.append(
    folder(
        "Глава 2. Списки и сложность",
        [
            req(
                "list by status",
                "GET",
                "/api/orders?status=Pending&limit=20",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "const body = pm.response.json();",
                    "pm.test('has count and items', () => { pm.expect(body).to.have.property('count'); pm.expect(body).to.have.property('items'); });",
                ],
            ),
            req(
                "latest N",
                "GET",
                "/api/orders/latest?limit=5",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "pm.test('at most 5 items', () => pm.expect(pm.response.json().items.length).to.be.at.most(5));",
                ],
            ),
            req(
                "limit is clamped to 200",
                "GET",
                "/api/orders?limit=999999",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "pm.test('at most 200 items', () => pm.expect(pm.response.json().items.length).to.be.at.most(200));",
                ],
            ),
        ],
    )
)

items.append(
    folder(
        "Глава 3. CSV без аллокаций",
        [
            req(
                "export csv",
                "GET",
                "/api/orders/export?limit=10",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "pm.test('content-type text/csv', () => pm.expect(pm.response.headers.get('Content-Type')).to.include('text/csv'));",
                    "pm.test('header row', () => pm.expect(pm.response.text().split('\\n')[0]).to.eql('id,customer,status,total,createdAt'));",
                ],
            )
        ],
    )
)

items.append(
    folder(
        "Глава 5. Диагностика",
        [
            req(
                "diagnostics",
                "GET",
                "/internal/diagnostics",
                tests=[
                    "pm.test('200 OK', () => pm.response.to.have.status(200));",
                    "const body = pm.response.json();",
                    "pm.test('has counters', () => { pm.expect(body.metrics).to.have.property('indexed'); pm.expect(body.projectionQueue).to.have.property('capacity'); pm.expect(body.auditBuffer).to.have.property('capacity'); });",
                    "pm.test('audit capacity 4096', () => pm.expect(body.auditBuffer.capacity).to.eql(4096));",
                ],
            )
        ],
    )
)

collection = {
    "info": {
        "_postman_id": COLLECTION_ID,
        "name": "Zono API — проверка глав 1–5",
        "description": (
            "Ручная проверка книги Zono. Перед запуском поднимите API из корня репозитория:\n"
            "dotnet run --project src/Zono.Api --urls http://127.0.0.1:5080\n\n"
            "Переменные: baseUrl (адрес API), orderId (заполняется автоматически после create order)."
        ),
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json",
    },
    "variable": [
        {"key": "baseUrl", "value": "http://127.0.0.1:5080", "type": "string"},
        {"key": "orderId", "value": "", "type": "string"},
    ],
    "item": items,
}

target = pathlib.Path(__file__).resolve().parents[1] / "http" / "zono.postman_collection.json"
target.write_text(json.dumps(collection, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

total = sum(len(group["item"]) for group in items)
print(f"written {target} ({total} requests, {len(items)} folders)")
