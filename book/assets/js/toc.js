// Единственный источник правды для навигации книги.
// Добавляя главу, допишите объект сюда и создайте файл в chapters/.
window.ZONO_TOC = [
  {
    part: 'Как читать',
    items: [
      { n: '0', title: 'Оглавление, план и правила', file: 'index.html', status: 'done' }
    ]
  },
  {
    part: 'Инструменты',
    items: [
      { n: 'git', title: 'Git-ритм: коммиты и проверки', file: '00-git-workflow.html', status: 'done' }
    ]
  },
  {
    part: 'Часть I. Платформа: цена решений',
    items: [
      { n: 1, title: 'От требований к walking skeleton', file: '01-requirements-to-walking-skeleton.html', status: 'done' },
      { n: 2, title: 'Структуры данных и сложность', file: '02-collections-and-complexity.html', status: 'done' },
      { n: 3, title: 'Память: стек, куча, GC', file: '03-memory-gc-value-types.html', status: 'done' },
      { n: 4, title: 'Примитивы синхронизации', file: '04-concurrency-primitives.html', status: 'done' },
      { n: 5, title: 'Модель памяти и lock-free', file: '05-memory-model-lock-free.html', status: 'done' }
    ]
  },
  {
    part: 'Часть II. Домен, данные и CQRS',
    items: [
      { n: 6, title: 'DDD-блоки и SOLID', file: '06-ddd-and-solid.html', status: 'planned' },
      { n: 7, title: 'PostgreSQL + Dapper', file: '07-postgres-dapper.html', status: 'planned' },
      { n: 8, title: 'Оптимистичная блокировка и идемпотентность', file: '08-optimistic-concurrency.html', status: 'planned' },
      { n: 9, title: 'CQRS + MediatR', file: '09-cqrs-mediatr.html', status: 'planned' },
      { n: 10, title: 'Валидация и ошибки', file: '10-validation-and-errors.html', status: 'planned' }
    ]
  },
  {
    part: 'Часть III. Надёжность, async, сообщения',
    items: [
      { n: 11, title: 'CancellationToken сквозь стек', file: '11-cancellation.html', status: 'planned' },
      { n: 12, title: 'Polly v8 и HttpClientFactory', file: '12-polly-resilience.html', status: 'planned' },
      { n: 13, title: 'async/await под капотом', file: '13-async-internals.html', status: 'planned' },
      { n: 14, title: 'Kafka', file: '14-kafka.html', status: 'planned' },
      { n: 15, title: 'Outbox/Inbox', file: '15-outbox-inbox.html', status: 'planned' },
      { n: 16, title: 'Фоновые обработчики', file: '16-background-workers.html', status: 'planned' }
    ]
  },
  {
    part: 'Часть IV. Масштаб и эксплуатация',
    items: [
      { n: 17, title: 'Архитектура v2 и оценка ресурсов', file: '17-architecture-v2.html', status: 'planned' },
      { n: 18, title: 'Сценарии отказов', file: '18-failure-modes.html', status: 'planned' },
      { n: 19, title: 'Наблюдаемость и SLO', file: '19-observability.html', status: 'planned' }
    ]
  },
  {
    part: 'Часть V. Инженерные практики',
    items: [
      { n: 20, title: 'Тестирование', file: '20-testing.html', status: 'planned' },
      { n: 21, title: 'Производительность', file: '21-performance.html', status: 'planned' },
      { n: 22, title: 'Delivery: CI/CD и миграции', file: '22-delivery.html', status: 'planned' }
    ]
  },
  {
    part: 'Часть VI. Интервью-тренажёр',
    items: [
      { n: 23, title: 'Алгоритмы и big O', file: '23-algorithms.html', status: 'planned' },
      { n: 24, title: 'Базы данных', file: '24-databases.html', status: 'planned' },
      { n: 25, title: 'System design по Zono', file: '25-system-design.html', status: 'planned' }
    ]
  }
];
