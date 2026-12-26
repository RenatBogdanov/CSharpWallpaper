# Wallpaper Manager

[![.NET CI](https://github.com/RenatBogdanov/CSharpWallpaper/actions/workflows/dotnet.yml/badge.svg?branch=master)](https://github.com/RenatBogdanov/CSharpWallpaper/actions/workflows/dotnet.yml)

ASP.NET Core MVC-приложение для просмотра коллекции обоев, выбора изображения и установки его в качестве фона рабочего стола Windows.

## Технологии

- **C# / .NET 10 LTS**
- **ASP.NET Core MVC** и Razor Views
- **Entity Framework Core 10**
- **SQLite**
- **Bootstrap** и JavaScript

## Возможности

- Главная страница со случайной подборкой изображений и переходами по категориям.
- Просмотр коллекций обоев по категориям.
- Сохранение выбранного изображения в защищённую cookie на 7 дней.
- Синхронизация записей SQLite с файлами в `wwwroot/images/wallpapers`.
- Установка выбранного изображения в качестве обоев Windows и просмотр текущих системных обоев.
- Автоматическое применение EF Core migrations при запуске приложения.
- Unit-тесты для проверки валидации путей и сохранения выбранного изображения.

## Безопасность и ограничения

- Изменяющие состояние POST-запросы защищены antiforgery-токеном.
- Для установки обоев принимаются только существующие локальные изображения из `wwwroot/images/wallpapers` с поддерживаемыми расширениями.
- Синхронизация файлов доступна только в окружении `Development`.
- Установка обоев и чтение системных настроек работают только в Windows. Просмотр каталога и веб-интерфейс построены на ASP.NET Core.

## Структура проекта

| Каталог | Назначение |
| --- | --- |
| `Controllers` | Обработка HTTP-запросов и маршрутизация |
| `Services` | Логика работы с обоями и синхронизация файлов |
| `Interfaces` | Контракты сервисов |
| `Data` | Контекст Entity Framework Core |
| `Models` | Сущности приложения |
| `ViewModels` | Модели данных для представлений |
| `Migrations` | История изменений схемы SQLite |
| `CSharpWallpaper.Tests` | Тесты валидации выбора изображения и cookie |
| `Views` | Razor-представления |
| `wwwroot` | CSS, JavaScript и изображения |

## Запуск

Требуется установленный **.NET 10 SDK**.

```bash
git clone https://github.com/RenatBogdanov/CSharpWallpaper.git
cd CSharpWallpaper
dotnet restore CSharpWallpaper.sln
dotnet build CSharpWallpaper.sln --configuration Release
cd CSharpWallpaper
dotnet run
```

Строка подключения к SQLite задаётся в `appsettings.json`. Файл базы данных `wallpapers.db` находится рядом с проектом. При старте приложение применяет все ожидающие миграции.

Чтобы добавить собственную коллекцию, поместите изображения в отдельную папку внутри `wwwroot/images/wallpapers`. Название папки используется как категория. Синхронизация файлов с базой данных доступна через защищённый POST-маршрут `/Installing/FillDb` только при локальном запуске в окружении `Development`.

## Тесты и сборка

Запустить тесты:

```bash
dotnet test CSharpWallpaper.sln --configuration Release
```

Собрать solution:

```bash
dotnet build CSharpWallpaper.sln --configuration Release
```

GitHub Actions автоматически восстанавливает зависимости и запускает тесты при push и pull request в ветку `master`.

## Идеи для дальнейшего развития

- Добавить integration-тесты для MVC-маршрутов и синхронизации файлов с SQLite.
- Вынести работу с Windows API в отдельный платформенный компонент.
- Разделить конфигурацию локального SQLite и production-хранилища.
