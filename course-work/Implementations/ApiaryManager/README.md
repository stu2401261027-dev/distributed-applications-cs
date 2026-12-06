# ApiaryManager – Система за управление на пчелни стопанства

| | |
|---|---|
| **Факултетен номер** | 2401261027 |
| **Студент** | Теодора Данкова |
| **Тема** | Система за управление на пчелни стопанства |
| **Технологии** | ASP.NET Core MVC (.NET 9), C#, Entity Framework Core 9, SQLite, ASP.NET Core Identity, Bootstrap 5, xUnit |

## Кратко описание

Уеб приложение, с което пчелар (или сдружение на пчелари) води отчет на своите **пчелини**, **кошерите** в тях,
**прегледите** на кошерите (сила на семейството, видяна майка, открити заболявания) и **добивите на мед**
(вид мед, количество, влажност, цена, продаден ли е). Началната страница е табло със статистика –
брой активни кошери, прегледи и сигнали за заболявания за последните 30 дни, добит мед за годината и по вид.

## База данни

4 свързани таблици (+ таблиците на ASP.NET Core Identity за потребители и роли):

```mermaid
erDiagram
    Apiaries ||--o{ Hives : "има"
    Hives ||--o{ Inspections : "има"
    Hives ||--o{ HoneyHarvests : "има"
```

| Таблица | Колони (тип) | Задължителни | Ограничения на текст |
|---|---|---|---|
| **Apiaries** (пчелини) | Id (int), Name (string), Location (string), Latitude (double), Longitude (double), EstablishedOn (DateTime), AreaSqMeters (decimal), IsOrganic (bool), Notes (string) | Name, Location, EstablishedOn | Name 100, Location 150, Notes 500 |
| **Hives** (кошери) | Id (int), Code (string), HiveType (enum/int), QueenBreed (string), QueenYear (int), FramesCount (int), InstalledOn (DateTime), IsActive (bool), PhotoPath (string), ApiaryId (int, FK) | Code, HiveType, InstalledOn, ApiaryId | Code 20, QueenBreed 50, PhotoPath 260 |
| **Inspections** (прегледи) | Id (int), HiveId (int, FK), InspectionDate (DateTime), Inspector (string), ColonyStrength (int), TemperatureC (double), QueenSeen (bool), DiseaseDetected (string), Notes (string) | HiveId, InspectionDate, Inspector | Inspector 100, DiseaseDetected 100, Notes 500 |
| **HoneyHarvests** (добиви) | Id (int), HiveId (int, FK), HarvestDate (DateTime), HoneyType (enum/int), QuantityKg (double), MoisturePercent (double), PricePerKg (decimal), IsSold (bool), Notes (string) | HiveId, HarvestDate, HoneyType | Notes 300 |

* Всяка таблица има ≥ 6 колони с ≥ 4 различни типа данни и ≥ 1 задължително поле освен първичния ключ.
* Всяка текстова колона има `[StringLength]` → в базата и в UI (HTML `maxlength` + клиентска валидация + брояч на символи).
* Числовите полета имат `[Range]`, който се показва като `min`/`max` в UI и се валидира и на сървъра.
* Пчелин, който има кошери, не може да бъде изтрит (`Restrict`). При изтриване на кошер прегледите и добивите му се изтриват каскадно.
* Уникални индекси: име на пчелин, код на кошер.

Базата се създава автоматично (`EnsureCreated`) при първото стартиране и се попълва с примерни данни
(8 пчелина, 36 кошера, 60 прегледа, 40 добива), така че страниционирането може да се види веднага.

## Защита и нива на достъп

Защитата е с **ASP.NET Core Identity** – потребителско име (имейл) и парола, cookie автентикация,
хеширани пароли, блокиране след 5 грешни опита, anti-forgery токени на всички POST форми.

| Ниво | Кой | Права |
|---|---|---|
| **0 – Гост** | нерегистриран посетител | Само Read изгледите (списъци и детайли). Вижда първата страница с подредба по подразбиране – параметрите за търсене/сортиране/страници се игнорират на сървъра. |
| **1 – Потребител** (роля `User`) | всеки нов регистриран | + търсене (2–3 критерия), сортиране по всяка колона, странициране и избор на брой редове на страница, експорт в CSV. |
| **2 – Администратор** (роля `Admin`) | | + Create / Edit / Delete за всички таблици + изглед **„Потребители и права“** (`/Users`), в който сменя нивото на потребителите, блокира или изтрива акаунти. |

Начални акаунти (създават се автоматично):

| Роля | Имейл | Парола |
|---|---|---|
| Администратор | `admin@apiary.bg` | `Admin123!` |
| Потребител | `user@apiary.bg` | `User123!` |

## Read изгледи: търсене, сортиране, странициране

| Изглед | Критерий 1 (текст) | Критерий 2 | Критерий 3 |
|---|---|---|---|
| Пчелини | име или местоположение | биологичен / конвенционален | – |
| Кошери | код или порода на майката | тип кошер | пчелин |
| Прегледи | пчелар, код на кошер или заболяване | състояние (заболяване, без заболяване, без майка, слабо семейство) | кошер |
| Добиви на мед | код на кошер или бележка | вид мед | пчелин |
| Потребители и права | име или имейл | роля | – |

Всяка колона в заглавието на таблицата е линк за сортиране (▲/▼). Сортирането е по „бял списък“ от колони,
така че от URL не може да се подаде произволен израз.

## Допълнителни функционалности (бонус)

* **Качване на снимки** на кошерите (JPG/PNG/WEBP/GIF до 2 MB, проверка на тип и размер, преглед преди качване, замяна/премахване).
* **Unit тестове** – 38 xUnit теста (EF Core InMemory): странициране, права по нива, търсене/филтри/сортиране, CRUD в контролерите, валидация на моделите, CSV експорт.
* **Табло със статистика** на началната страница.
* **Експорт в CSV** на филтрираните добиви на мед (отваря се директно в Excel).
* Изцяло **български интерфейс** и съобщения за грешки, брояч на оставащите символи в текстовите полета.
* Бизнес правила: уникални имена/кодове, датите на преглед/добив не може да са в бъдещето, админ не може да отнеме своите права или да изтрие себе си.

## Инсталация и стартиране

**Изисквания:** [.NET SDK 9](https://dotnet.microsoft.com/download) или по-нов. Не е нужен отделен сървър за база данни – използва се SQLite (файлът `apiary.db` се създава автоматично).

```bash
git clone <адрес-на-вашия-fork>
cd <fork>/course-work/implementations/ApiaryManager
dotnet run --project src/ApiaryManager.Web --launch-profile http
```

След това отворете **http://localhost:5043** в браузъра.
(С `--launch-profile https` приложението слуша и на https://localhost:7139.)

Visual Studio / Rider: отворете `ApiaryManager.sln` и стартирайте проекта `ApiaryManager.Web`.

**Тестове:**

```bash
dotnet test
```

**Начално състояние на базата:** спрете приложението и изтрийте `src/ApiaryManager.Web/apiary.db` –
при следващото стартиране базата и примерните данни се създават наново.

## Структура на проекта

```
ApiaryManager/
├── ApiaryManager.sln
├── src/ApiaryManager.Web/
│   ├── Controllers/       Apiaries, Hives, Inspections, Harvests (CRUD), Account, Users (права), Home (табло)
│   ├── Models/            Apiary, Hive, Inspection, HoneyHarvest, ApplicationUser, Roles
│   ├── Data/              ApiaryDbContext, DbSeeder (роли, акаунти, примерни данни)
│   ├── Infrastructure/    ListQuery (търсене/сортиране/права), PaginatedList, PhotoService, помощни методи
│   ├── ViewModels/
│   ├── Views/             Razor изгледи (общи partial-и за търсачка, сортиране и странициране)
│   └── wwwroot/           CSS, JS, качени снимки (uploads/hives)
└── tests/ApiaryManager.Tests/   xUnit тестове
```
