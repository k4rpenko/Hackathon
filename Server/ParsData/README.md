# ParsData — парсинг реальних даних для BTS (Братислава) і KSC (Košice)

Фоновий сервіс (.NET 10 Worker) наповнює всі 8 таблиць із `Core.Entities`.
Кожна таблиця має власний парсер зі своїм інтервалом; помилка одного парсера не зупиняє інші.

| Таблиця | Парсер | Джерело (безкоштовне) | Оновлення |
|---|---|---|---|
| `DataSources` | `DataSourcesParser` | `SourceCatalog.cs` (картки джерел) | при старті + раз на добу |
| `Airports` | `AirportsParser` | OurAirports (public domain) | раз на добу |
| `Airlines` | `AirlinesParser` (+ `FlightWriter` додає нових) | OpenFlights (ODbL) | раз на добу |
| `Flights` | `FlightsParser` | Avionio (BTS+KSC), офіційне табло bts.aero | **кожну хвилину** |
| `FlightObservations` | `FlightsParser` / `FlightWriter` | ті самі (кожне джерело = окремі спостереження) | **кожну хвилину** |
| `Aircraft` | `AircraftParser` | adsb.lol (ADS-B) + adsbdb.com | **кожну хвилину** |
| `TransitDepartures` | `TransitParser` | GTFS DPB (CC-BY-4.0) для BTS; CSV/GTFS для KSC | щогодини (ETag), вікно дат — щодня |
| `AirportFacts` | `FactsParser` | офіційні сторінки аеропортів + перевірка, що джерело живе | щогодини |
| `AirportFacts` (погода) | `WeatherParser` | NOAA AWC METAR (LZIB, LZKZ) | **кожну хвилину** |

## Запуск
1. Покладіть папку `ParsData` поруч із `Core`, `Application`, `Server` (csproj посилається на `..\Core\Core.csproj`).
2. У `appsettings.json` вкажіть `Npgsql:ConnectionString` (той самий ключ, що в Server) і свій e-mail у `Parser:UserAgent`.
3. Таблиці: або додайте 8 `DbSet` у ваш `AppDbContext` і зробіть міграцію (назви таблиць у `Db/ParsDbContext.cs`:
   Airports, Airlines, Aircraft, Flights, FlightObservations, AirportFacts, DataSources, TransitDepartures),
   або на порожній БД поставте `"EnsureSchema": true` (створить таблиці сам).
4. `dotnet run --project ParsData`

## ОБОВ'ЯЗКОВО перед демо: перевірка розмітки (без БД)
```
dotnet run -- probe avionio BTS dep
dotnet run -- probe avionio KSC arr
dotnet run -- probe bts dep
dotnet run -- probe iata "LONDON-STANSTED"
```
Має надрукувати розпізнані рейси. `0 рядків` = сайт змінив розмітку.

## Як це живить «рушій довіри»
* Кожен рядок має `SourceKey` -> `DataSources` (картка джерела: видавець, назва, URL, розділ).
* `FlightObservations.RetrievedAtUtc / RefreshAfterUtc`: якщо `now > RefreshAfterUtc` — джерело мовчить -> жовтий/червоний бейдж.
* Два незалежні джерела для BTS (Avionio і bts.aero) -> їх можна порівнювати; розбіжність = «дані суперечливі».
* `AirportFacts.CheckedOn / ReviewAfter`: якщо URL джерела перестав відповідати, `CheckedOn` НЕ оновлюється, факт старіє.
* Два факти свідомо позначені невизначеними (`bts.transit.bus61.stop_location` — офіційні сторінки BTS суперечать одна одній;
  `bts.tickets.bus` — потребує перевірки). Це готовий матеріал для демо «чесної невпевненості».
* Метеофакти: реальний час спостереження в `ValueJson.observedAtUtc`.

## Чесно про обмеження (що я НЕ зміг перевірити)
1. Я не міг скомпілювати й запустити код (у моєму середовищі немає .NET SDK та доступу до цих сайтів).
   Селектори писані за текстовими копіями сторінок; можливі дрібні помилки першої збірки. Командою `probe` це видно за хвилину.
2. Офіційне онлайн-табло KSC (airportkosice.sk) я не знайшов -> KSC-рейси беруться з Avionio.
   Якщо знайдете URL — додайте ще один `BoardRow`-джерело за зразком `BtsBoard`.
3. URL прильотів bts.aero (`current-arrivals`) складено за аналогією з підтвердженим `current-departures`.
4. Для KSC немає публічного GTFS (не знайшов). Лінію 23 заповніть вручну в `Data/ksc_line23.csv`
   (формат: `route,stop,direction,days,time`, де `days` — цифри ISO 1=Пн…7=Нд, напр. `23,Letisko,Staničné námestie,12345,HH:mm`)
   з розкладу на imhd.sk / dpmk.sk, або вкажіть `Url` GTFS у `Parser:Gtfs`. Пусто = таблиця для KSC не заповнюється (парсер це логує).
5. `Aircraft`: серійний номер і рік випуску у вільних джерелах відсутні -> `NULL` (не вигадуємо).
6. Статус «Delayed» також виставляється евристикою: очікуваний час ≥ +15 хв від планового.
7. Умови використання: Avionio і bts.aero — скрейпінг сторінок (опитування раз на хвилину, зі своїм User-Agent);
   adsb.lol — некомерційне використання, ≤1 запит/сек. Для хакатону прийнятно; у питчі вказуйте джерела.
8. Довідник OpenFlights застарілий (останнє оновлення ~2017), тому нових перевізників з табло додає `FlightWriter`.
