# CrossApp

Наскрізний навчальний проєкт з дисципліни «Крос-платформне програмування» (предметна область: **Бібліотека**).

## Архітектура та напрямок залежностей

Залежності спрямовані строго всередину — до доменного ядра `Core`:

- `Core` — доменні сутності (`BookCopy`, `Loan`), інваріанти, абстракції сховищ (`IBookStore`), DTO (`BookDto`) та доменні винятки (`DomainException`). **Не посилається на жоден внутрішній проєкт чи зовнішній NuGet-пакет** (без EF Core, ASP.NET, Blazor).
- `Infrastructure -> Core` — доступ до бази даних SQLite через Entity Framework Core (`AppDbContext`, міграції, сутності БД, реалізація `EfBookStore`).
- `Api -> Core, Infrastructure` — REST API (Minimal API), валідація вхідних контрактів (`SaveBookRequest`), уніфіковані помилки у форматі RFC 9457 `ProblemDetails`, політика CORS та реєстрація залежностей у DI.
- `Cli -> Core` — консольний клієнт та демонстрація роботи сервісного шару `LendingService`.
- `Web -> лише HTTP-контракт API` — браузерний клієнт Blazor Web App (`InteractiveServer`), який взаємодіє з `Api` через типізований `BooksApiClient` без доступу до `Infrastructure` та БД.
- `Core.Tests -> Core` — модульні тести доменних інваріантів, сервісів та імпорту/експорту.

## База даних та міграції (EF Core + SQLite)

```bash
# Створення нової міграції
dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api

# Застосування міграцій до бази даних SQLite
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

## Збірка, перевірка стилю та тестування

```bash
dotnet restore
dotnet format --verify-no-changes
dotnet build -warnaserror
dotnet test
```

## Запуск застосунків

1. **Backend API (порт `5080`, Scalar UI: `http://localhost:5080/scalar/v1`):**
   ```bash
   dotnet run --project src/Api --urls http://localhost:5080
   ```
2. **Blazor Web-клієнт (порт `5090`, каталог: `http://localhost:5090/books`):**
   ```bash
   dotnet run --project src/Web --urls http://localhost:5090
   ```

## Запуск у Docker

### Основні команди керування
```bash
# Збірка образу та запуск контейнера у фоновому режимі
docker compose up --build -d

# Перегляд стану контейнерів та логів застосунку
docker compose ps
docker compose logs -f api

# Зупинка та видалення контейнера (дані БД у ./data зберігаються)
docker compose down

# Повна зупинка з видаленням named volumes
docker compose down -v
```

### Доступ, міграції та конфігурація
- **Адреса API з хоста:** `http://localhost:8081` (перевірка працездатності: `http://localhost:8081/health`, каталог: `http://localhost:8081/api/books`).
- **Якщо порт зайнятий:** змініть ліву частину зіставлення портів у `docker-compose.yml` (наприклад, `"8082:8080"`) без перезбирання коду.
- **Персистентність та міграції БД:** файл SQLite монтується з локального каталогу `./data` у `/app/data/app.db` через змінну середовища `ConnectionStrings__AppDb`. Міграції EF Core (`Database.Migrate()`) застосовуються автоматично під час запуску контейнера.
- **Підключення Blazor Web-клієнта:** для роботи локального `Web` із контейнером задайте базову адресу API `http://localhost:8081` у `src/Web/appsettings.json` (та за потреби відповідний `Cors__WebOrigin` у `docker-compose.yml`).
