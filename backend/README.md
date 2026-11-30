# Backend - API (.NET 10)

REST API, które:
1. liczy średni miks energetyczny Wielkiej Brytanii na dziś, jutro i pojutrze,
2. wyznacza najczystsze okno ładowania (1-6 h),
3. obsługuje rezerwacje ładowarek (PostgreSQL).

Dokumentacja API (OpenAPI + Scalar) jest dostępna pod `/scalar`, a sama specyfikacja pod `/openapi/v1.json`.

## Uruchomienie lokalne

Wymagania: .NET SDK 10, Docker.

```bash
# z katalogu głównego repozytorium
docker compose up -d                      # lokalny PostgreSQL 17
cd backend
dotnet run --project src/EvCharging.Api   # http://localhost:5204/scalar
```

Migracje i dane przykładowe (5 ładowarek) wgrywają się automatycznie przy starcie (`Database:MigrateOnStartup`).

Testy (integracyjne same uruchamiają Postgresa w Dockerze przez Testcontainers):

```bash
dotnet test
```

### Konfiguracja

| Klucz | Zmienna środowiskowa | Opis |
|---|---|---|
| `ConnectionStrings:Database` | `ConnectionStrings__Database` | Connection string do PostgreSQL (np. Neon) |
| `Cors:AllowedOrigins` | `Cors__AllowedOrigins__0` | Adres frontendu |
| `Database:MigrateOnStartup` | `Database__MigrateOnStartup` | Czy stosować migracje przy starcie (domyślnie `true`) |
| `CarbonIntensity:CacheMinutes` | `CarbonIntensity__CacheMinutes` | Czas cache odpowiedzi zewnętrznego API |

Nowa migracja: `dotnet ef migrations add <Nazwa> -p src/EvCharging.Infrastructure -s src/EvCharging.Api -o Persistence/Migrations` (narzędzie: `dotnet tool restore`).

## API

| Metoda | Ścieżka | Opis | Kody |
|---|---|---|---|
| GET | `/api/energy-mix` | Średni miks + % czystej energii dla 3 dni, najczystszy dzień | 200, 503 |
| GET | `/api/energy-mix/intervals` | Dane półgodzinne dla 3 dni (do wykresów) | 200, 503 |
| GET | `/api/charging-window?durationHours=3` | Najczystsze okno ładowania | 200, 400, 422, 503 |
| GET | `/api/chargers` | Lista ładowarek | 200 |
| GET | `/api/reservations/schedule?chargerId=&from=&to=` | Zajęte terminy (kalendarz) | 200, 400, 404 |
| GET | `/api/reservations` | Moje rezerwacje | 200, 400 |
| GET | `/api/reservations/{id}` | Moja rezerwacja | 200, 404 |
| POST | `/api/reservations` | Nowa rezerwacja | 201, 400, 404, **409** |
| POST | `/api/reservations/{id}/cancel` | Anulowanie | 200, 404, 409 |

Endpointy rezerwacji wymagają nagłówka `X-User-Id` (UUID). Błędy są zwracane jako **RFC 7807 Problem Details** z polem `code` (np. `RESERVATION_SLOT_TAKEN`). Frontend tłumaczy je na komunikaty PL/EN.

### Kontrakt OpenAPI

Specyfikacja jest zapisywana do pliku [`openapi/openapi.json`](openapi/openapi.json) przy każdym buildzie projektu Api (pakiet `Microsoft.Extensions.ApiDescription.Server`), więc nie trzeba uruchamiać aplikacji, żeby ją pobrać. Plik jest w repozytorium, a backend CI sprawdza, czy jest aktualny względem kodu (`git diff --exit-code`). Frontend CI generuje z niego typy TypeScript od nowa i sprawdza, czy frontend się kompiluje. Dodanie endpointu albo pola przechodzi bez zmian we froncie, a zmiana łamiąca kontrakt (usunięcie lub zmiana nazwy pola używanego przez frontend) kończy się czerwonym buildem.

## Architektura

```
src/
  EvCharging.Core            domena i logika (czyste C#, bez zależności): algorytmy, reguły, serwisy, interfejsy
  EvCharging.Infrastructure  EF Core + PostgreSQL, klient Carbon Intensity API, cache
  EvCharging.Api             Minimal API: endpointy, mapowanie błędów, OpenAPI, CORS, health check
tests/
  EvCharging.Core.Tests             testy jednostkowe logiki
  EvCharging.Api.IntegrationTests   testy HTTP na prawdziwym Postgresie (Testcontainers)
```

Warstwa Core definiuje interfejsy (`IGenerationDataSource`, `IReservationRepository`), które implementuje Infrastructure. Dzięki temu cała logika biznesowa jest testowalna bez bazy i bez sieci. Świadomie **nie** użyłem pełnego Clean Architecture przy tej skali projektu.

## Najważniejsze decyzje

- **Strefa czasowa Europe/London.** Dane dotyczą brytyjskiej sieci, więc dziś / jutro / pojutrze to doby brytyjskie (GMT/BST). Wszystkie instanty są przechowywane i zwracane w UTC. Doba może mieć 46 lub 50 interwałów (zmiana czasu) i jest to uwzględnione.
- **Niepełne dane z API.** API zwraca też interwał kończący się dokładnie w `from` (jest odrzucany) i zwykle nie ma prognozy do końca pojutrza. Średnie są liczone z dostępnych interwałów, a odpowiedź zawiera `intervalCount`, `expectedIntervalCount` i `isComplete`, żeby UI mogło to pokazać.
- **Najlepsze okno ładowania** to okno przesuwne `durationHours × 2` interwałów z sumą kroczącą (O(n)). Okna nie przeskakują przez dziury w danych. Przy remisie wygrywa wcześniejsze okno. Przeszukiwany zakres to **jutro i pojutrze** (dwie kolejne pełne doby, czyli dane prognozowane), a okno może przechodzić przez północ.
- **Brak nakładania się rezerwacji jest gwarantowany na dwóch poziomach:**
  1. w aplikacji: zapytanie o kolizję daje czytelne `409`,
  2. w bazie: **exclusion constraint PostgreSQL** (`EXCLUDE USING gist (charger_id WITH =, tstzrange(start, end, '[)') WITH &&) WHERE status = 'Active'`). Chroni to przed wyścigiem dwóch równoczesnych żądań, co sprawdza test z 8 równoległymi requestami.
  Koniec przedziału jest otwarty (`[)`), więc rezerwacje 10:00-12:00 i 12:00-13:00 mogą istnieć obok siebie.
- **Reguły rezerwacji:** start nie w przeszłości, na pełnej godzinie lub pół godzinie (ta sama granulacja co prognoza, więc zaproponowane okno da się zarezerwować 1:1), czas trwania 1-6 h, maks. 60 dni do przodu.
- **Anulowanie to soft delete** (`status = Cancelled`): zostaje historia, a termin się zwalnia. Rezerwacji, która już się zaczęła, nie można anulować.
- **Użytkownik bez logowania:** frontend generuje UUID i wysyła go w `X-User-Id`. To świadome uproszczenie, bo zadanie nie wymaga kont. Cudza rezerwacja zwraca 404, a nie 403, żeby nie ujawniać, że istnieje.
- **Odporność na zewnętrzne API:** standardowy resilience handler (retry, timeout, circuit breaker), cache 15 min, a przy awarii API serwowane są ostatnie poprawne dane (do 12 h). Jeśli danych nie ma wcale, zwracane jest `503` z kodem `ENERGY_DATA_UNAVAILABLE`.
- **Result pattern zamiast wyjątków** dla błędów biznesowych. Wyjątki są tylko dla sytuacji nieoczekiwanych, obsługiwanych globalnie (`GlobalExceptionHandler`).
- **`TimeProvider`** jest wstrzykiwany wszędzie, gdzie liczy się teraz, więc testy mają deterministyczny czas.
- **Ścisłe liczby w JSON** (`JsonNumberHandling.Strict`). Domyślnie ASP.NET akceptuje liczby wysłane jako tekst (`"1"`), przez co specyfikacja opisywała każde pole liczbowe jako `integer | string`. Po zmianie API przyjmuje tylko prawdziwe liczby, a wygenerowane typy na froncie to po prostu `number`.

## Testy: co i dlaczego

Najwięcej testów jest tam, gdzie jest logika i największe ryzyko błędu:

- **Algorytm okna ładowania** (`ChargingWindowFinderTests`): przejście przez północ, dziury w danych, remisy, zakres wyszukiwania, nieposortowane i zduplikowane dane, a także porównanie z wersją brute force na losowych danych.
- **Agregacja miksu** (`DailyEnergyMixCalculatorTests`): średnie, definicja czystej energii, niepełne dni, czas letni i dni zmiany czasu.
- **Reguły i serwis rezerwacji**: wszystkie warianty nakładania się, back-to-back, inne ładowarki, anulowanie, dostęp do cudzych rezerwacji.
- **Testy integracyjne** (prawdziwy PostgreSQL w kontenerze): migracje i seed, kody HTTP i Problem Details, **exclusion constraint** (również z pominięciem warstwy aplikacji) oraz równoległe rezerwacje.
- **Kontrakt klienta Carbon Intensity** na nagranej odpowiedzi: format URL, parsowanie dat bez sekund, błędy upstream, cache i fallback.

Nie testuję kodu frameworka (routing, serializacja) ani trywialnych mapowań. Są i tak pokryte pośrednio przez testy integracyjne.
