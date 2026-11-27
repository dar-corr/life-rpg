
# Life RPG

Веб-приложение для геймификации повседневной жизни,
управления личными целями и развития навыков
с использованием механик ролевых игр.

Проект разрабатывается в рамках дипломной работы.

## Технологии

- React 19
- React Router
- Vite
- ASP.NET Core 10
- Entity Framework Core
- ASP.NET Core Identity
- Microsoft SQL Server

## Структура проекта

- `LifeRPG.Api` — серверная часть приложения.
- `life-rpg-client` — клиентская часть приложения.

## Требования

- .NET 10 SDK
- Node.js и npm
- Microsoft SQL Server
- Entity Framework Core CLI

## Настройка проекта

### База данных

Создать файл `LifeRPG.Api/appsettings.Development.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=LifeRPG_Dev;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

При необходимости изменить имя экземпляра SQL Server.

Установить EF Core CLI, если он ещё не установлен:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.12
```

Восстановить зависимости и применить миграции:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet restore LifeRPG.Api
dotnet ef database update --project LifeRPG.Api
```

### Клиентская часть

Создать файл `life-rpg-client/.env`:

```ini
VITE_API_URL=http://localhost:5131
```

Установить зависимости:

```powershell
cd life-rpg-client
npm ci
```

## Запуск приложения

### Серверная часть

Из корня репозитория:

```powershell
dotnet run --project LifeRPG.Api --launch-profile http
```

Адрес API: http://localhost:5131

### Клиентская часть

В отдельном терминале из корня репозитория:

```powershell
cd life-rpg-client
npm run dev
```

Адрес приложения: http://localhost:5173
