# Kpz.Lab5 — Field Service CRM (Avalonia)

Лабораторна №5 з КПЗ: настільний клієнт на Avalonia UI (MVVM + Mapperly) для варіанта 27
«CRM для виїзного сервісу». Працює з REST API лабораторної №3 (`../Kpz.Lab3`), вхід — через Keycloak
(Authorization Code + PKCE із loopback-перенаправленням, RFC 8252). Демонстраційна ОС — macOS.

## Версії

| Компонент | Версія |
|-----------|--------|
| .NET SDK | 10.0.203 (`net10.0`) |
| Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter | 12.1.6 |
| Avalonia.Controls.DataGrid | 12.1.2 |
| CommunityToolkit.Mvvm | 8.4.2 |
| Riok.Mapperly | 4.3.1 |
| Microsoft.Extensions.DependencyInjection, Microsoft.Extensions.Http | 10.0.16 |
| Тести: xunit.v3 3.2.2, Avalonia.Headless.XUnit 12.1.6, Microsoft.NET.Test.Sdk 17.14.1 | |

Проєкт створено шаблоном `avalonia.mvvm` (Avalonia.Templates 12.1.6, `-m CommunityToolkit -rvl`):
ViewLocator із рефлексією замінено явними `DataTemplate` в `App.axaml`.

## Структура

```
Kpz.Lab5.Desktop/
  Models/        DTO контрактів API лаб. 3, моделі редагування з валідацією (ObservableValidator)
  ViewModels/    головне вікно, вхід, «Заявки» (+ картка заявки), «Клієнти», моделі рядків, Dialogs/
  Views/         AXAML-представлення сторінок і модальних вікон (Dialogs/)
  Services/      інтерфейси й HTTP-реалізації сервісів, Keycloak (PKCE), DialogService, ProblemDetails
  Mapping/       перетворювачі Mapperly (ClientMapper, RequestMapper)
  Converters/    IValueConverter для підписів статусу/пріоритету
  Controls/      SearchBox і StatusBadge (UserControl зі StyledProperty)
  Resources/     Theme.axaml (кольори, пензлі) і Styles.axaml (стилі із селекторами)
  App.axaml.cs   корінь композиції (Microsoft.Extensions.DependencyInjection)
Kpz.Lab5.Tests/  тести ViewModel, mapper-ів і headless-тести представлень (клавіатура, фокус, розмір)
docs/            вивід тестів, діагностика помилкового binding, згенерований код Mapperly
```

## Запуск

1. Бекенд лабораторної №3: SQL Server (`docker start kpz-sql`), Keycloak (`../Kpz.Lab3/keycloak/start.sh`)
   і API (`cd ../Kpz.Lab3/Kpz.Lab3.Api && dotnet run` → http://localhost:5080).
   У realm `kpz` додано публічний клієнт `kpz-desktop` (redirect `http://127.0.0.1:47821/callback`).
2. Застосунок:
   ```bash
   dotnet run --project Kpz.Lab5.Desktop
   ```
   «Увійти через Keycloak» відкриває сторінку входу в браузері; після входу застосунок отримує код
   на порт 47821 і обмінює його на маркер. Адреси можна змінити змінними `KPZ_API_URL`, `KPZ_AUTHORITY`.
3. Тести (без вікон і без бекенду):
   ```bash
   dotnet test
   ```

Тестові користувачі — ті самі, що в лабораторній №3: `dispatcher1` (заявки й клієнти), `tech1`/`tech2`
(лише власні заявки, роботи й матеріали), `admin1` (усе, зокрема видалення клієнтів).

## Клавіатура

| Клавіші | Дія |
|---------|-----|
| Tab / Shift+Tab | перехід між полями |
| ↑ / ↓ у таблиці | вибір рядка (відкриває картку) |
| Enter у полі пошуку | пошук |
| F5 | оновити список |
| Ctrl+S / ⌘S | зберегти картку |
| Ctrl+N / ⌘N | новий клієнт |
| Enter / Esc у діалозі | підтвердити / скасувати |
