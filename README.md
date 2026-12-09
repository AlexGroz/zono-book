# Zono — книга-практикум по enterprise .NET

**Сайт книги:** https://alexgroz.github.io/zono-book/
**Репозиторий:** https://github.com/AlexGroz/zono-book

Рядом живёт вторая книга: https://alexgroz.github.io/dotnet-backend-book/

Репозиторий содержит две связанные вещи:

1. **Книгу** — `book/index.html` (Bootstrap, без сборки: открывается в браузере).
2. **Рабочий код** — сервис заказов `Zono`, который собирается по книге глава за главой.

## Формат книги: код пишете вы

В каждой главе есть блок «Задание главы»: какие файлы и типы написать и когда считать готовым.
Эталонные листинги спрятаны под спойлер «Решение · файл» — открывайте их после своей попытки,
чтобы сверить подход. Команды, ожидаемый вывод, HTTP-запросы и таблицы остаются видимыми:
это критерии проверки, а не решение.

## Две ветки: скелет и эталон

- **`main`** — скелет: решение собирается (`dotnet build -warnaserror` зелёный), но реализация
  домена, ядра, сценариев и адаптеров бросает `NotImplementedException` с подсказкой номера главы.
  Тесты красные — это и есть ваша работа.
- **`solution`** — эталон: тот же проект с полной реализацией, 84 зелёных теста. Ветка только
  для сверки, в неё не коммитим.

```bash
git switch -c my-work          # работаете в своей ветке (main можно не трогать)

./scripts/list-todo.sh         # что осталось реализовать (файл, строка, глава)
dotnet build -warnaserror      # после каждой порции кода
dotnet test                    # красное → ещё не всё

git diff solution -- src/Zono.Domain/Ordering/Order.cs   # сверить свой файл с эталоном
git checkout solution -- src/Zono.Domain/Ordering/Order.cs  # взять файл целиком (если застряли)
```

Проверки глав (`scripts/check-chapter-NN.sh`) в скелете падают ровно до тех пор, пока глава не
реализована — это ожидаемо и служит индикатором прогресса.

## Как открыть книгу

```bash
# вариант 1: просто открыть файл
xdg-open book/index.html     # macOS: open, Windows: start

# вариант 2: локальный сервер (если браузер ругается на file://)
python3 -m http.server 8099 --directory book
# затем http://127.0.0.1:8099
```

## План книги

`BOOK_PLAN.md` — главный план: части, главы, разделы, статусы. Перед каждой новой главой
сверяемся с ним. Сейчас готовы главы 1–5 (часть I «Платформа»).

`REQUIREMENTS.md` — **документ требований**: исходные требования, обязательный стек
(включая **Serilog** и **JWT**), ФТ/НФТ и матрица «требование → глава».

| # | Глава | Статус |
|---|---|---|
| 1 | От требований к walking skeleton | ✅ |
| 2 | Структуры данных и вычислительная сложность | ✅ |
| 3 | Память: стек, куча, GC, значимые типы | ✅ |
| 4 | Примитивы синхронизации и потокобезопасные коллекции | ✅ |
| 5 | Модель памяти и lock-free | ✅ |
| 6–25 | DDD, PostgreSQL/Dapper, CQRS/MediatR, Polly, Kafka, архитектура, интервью | ⏳ план |

## Структура

```
src/
  Zono.Domain          — агрегаты, value objects, инварианты
  Zono.Core            — индексы, Span-утилиты, конкурентность, счётчики
  Zono.Application     — use cases, порты, DTO, форматирование
  Zono.Infrastructure  — in-memory адаптеры, Channel-очередь, воркеры
  Zono.Api             — minimal API, ProblemDetails, диагностика
  Zono.Benchmarks      — BenchmarkDotNet
tests/                 — Domain / Core / Application / Infrastructure
book/                  — HTML-книга (index + 5 глав + assets)
http/                  — Postman-коллекция и .http для ручной проверки
scripts/               — проверки глав, HTML и ссылок
```

## Быстрый старт

Все команды выполняются **из корня репозитория** — там, где лежит `Zono.sln`
(иначе MSBuild скажет `MSB1003: Specify a project or solution file`).

```bash
cd ~/Projects/zono          # ваш путь к репозиторию

dotnet --version            # ожидается 8.0.x
dotnet build -warnaserror
dotnet test

./scripts/check-chapter-01.sh
./scripts/check-chapter-02.sh
./scripts/check-chapter-03.sh
./scripts/check-chapter-04.sh
./scripts/check-chapter-05.sh

python3 scripts/check-html.py    # структура HTML книги
python3 scripts/check-links.py   # локальные ссылки и оглавление
python3 scripts/check-git-comments.py  # у каждой git-команды есть пояснение команды/флагов/аргументов
```

Скрипты `check-chapter-NN.sh` сами вычисляют корень репозитория, поэтому их можно
запускать из любого каталога (например, `~/Projects/zono/scripts/check-chapter-01.sh`).
Это не относится к `dotnet build`/`dotnet test` — они ищут решение в текущем каталоге.

Каждый скрипт `check-chapter-NN.sh` делает одно и то же: сборка без предупреждений,
все тесты и живой HTTP-сценарий через `curl` на свободном порту.

## Что уже умеет сервис

`GET /health`, `POST /api/orders`, `GET /api/orders/{id}`, `POST /api/orders/{id}/confirm`,
`POST /api/orders/{id}/cancel`, `GET /api/orders?status=&limit=`, `GET /api/orders/latest`,
`GET /api/orders/export` (CSV), `GET /internal/diagnostics` (счётчики, очередь, аудит-буфер).

## Публикация книги на GitHub Pages

Сайт: https://alexgroz.github.io/zono-book/ — обслуживается из ветки `gh-pages`
(в корне ветки лежит содержимое `book/`, плюс `.nojekyll`, чтобы GitHub не прогонял Jekyll).
Это project site: рядом с книгой `dotnet-backend-book`, а не в корне домена.

```bash
./scripts/publish-book.sh      # пересобрать gh-pages из текущего book/ и запушить
```

Почему не GitHub Actions: для пуша файлов из `.github/workflows/` у токена нужен scope
`workflow`. Готовый workflow лежит в `scripts/github/pages-workflow.yml` — как только
scope добавлен, его можно скопировать в `.github/workflows/pages.yml` и включить автодеплой:

```bash
mkdir -p .github/workflows
cp scripts/github/pages-workflow.yml .github/workflows/pages.yml
git add . && git commit -m "ci: auto-deploy book" && git push
```

## Git-ритм

Git в книге — не «сохранить файлы», а рабочий процесс: страница
[`book/chapters/00-git-workflow.html`](book/chapters/00-git-workflow.html) (и блок «Git: что и
когда коммитить» в каждой главе) объясняет:

- ветки `main` (скелет), `solution` (эталон), `my-work` (ваша работа);
- 2–4 точки коммита на главу и правило «push — после зелёной проверки»;
- Conventional Commits: `feat(ch02): add order index with status buckets`;
- что смотреть до коммита (`status`, `diff`, `diff --staged`) и после (`show --stat`, `log --graph`);
- как сверить свой файл с эталоном: `git diff solution -- <файл>`;
- что не коммитить, как откатиться (`restore`/`revert`/`stash`/`reflog`) и как оформить PR.

Требования к Git зафиксированы в [`REQUIREMENTS.md`](REQUIREMENTS.md) (раздел 9).

## Ручная проверка (как на работе)

Кроме автоскриптов, каждая глава проверяется руками — так, как это делает программист:

1. **Консоль/логи:** `dotnet run --project src/Zono.Api --urls http://127.0.0.1:5080`,
   смотрим строки старта, воркеров, аудита; ошибки — `fail:` / `Unhandled exception`.
2. **Отладчик:** breakpoints в конкретных методах главы, значения в Locals/Watch,
   окно исключений должно быть пустым (кроме намеренных 422-сценариев).
3. **Postman / HTTP-клиент:**
   - `http/zono.postman_collection.json` — Import → Run, тесты внутри проверяют коды и тела;
   - `http/zono.http` — VS Code REST Client / Rider / Visual Studio, запросы по одному;
   - без клиента — те же запросы через `curl`.
4. **Автоскрипт** `scripts/check-chapter-NN.sh` — регрессия для CI, дополняет ручную проверку.

Правило зафиксировано в `BOOK_PLAN.md` («Обязательный формат проверки в каждой главе»):
новая глава не считается готовой без всех четырёх уровней.

## Postman и HTTP-клиент

- `http/zono.postman_collection.json` — коллекция Postman **v2.1** (проверена по официальной
  схеме). Импорт: Postman → **Import → File**; файл скачивайте через кнопку **Raw** на GitHub,
  иначе сохранится HTML-страница и Postman скажет `incorrect format`.
- Проверить формат локально: `python3 scripts/check-postman.py http/zono.postman_collection.json`
  (нужен `pip install jsonschema`, схема лежит в `http/postman-collection-v2.1.schema.json`).
- Прогнать все запросы без Postman: `python3 scripts/run-postman-collection.py --base-url http://127.0.0.1:5080`.
- После добавления эндпоинтов пересобрать коллекцию: `python3 scripts/generate-postman-collection.py`.
- `http/zono.http` — те же запросы для VS Code REST Client / Rider / Visual Studio.

## Требования

- .NET SDK 8.0.x
- bash + curl + python3 (для скриптов проверки)
- Docker/PostgreSQL понадобятся с главы 7
