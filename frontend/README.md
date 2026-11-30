# Frontend - EV Green Charging (React + TypeScript)

Aplikacja webowa dla kierowcy auta elektrycznego:

1. **Miks energii** - udział czystej energii w Wielkiej Brytanii na dziś, jutro i pojutrze, z wyróżnionym najczystszym dniem.
2. **Najlepszy moment na ładowanie** - użytkownik wybiera 1-6 h i dostaje najczystsze okno (początek, koniec, % czystej energii) oraz wykres z zaznaczonym oknem.
3. **Rezerwacje** - formularz, kalendarz zajętości wybranej ładowarki i lista własnych rezerwacji z anulowaniem.

## Uruchomienie lokalne

Wymagania: Node.js 22+, działający backend (patrz `backend/README.md`).

```bash
cd frontend
npm install
npm run dev          # http://localhost:5173
```

Adres API ustawia zmienna `VITE_API_URL` (domyślnie `http://localhost:5204`). Przykład w `.env.example`.

| Skrypt | Opis |
|---|---|
| `npm run dev` | serwer deweloperski |
| `npm test` | testy (Vitest) |
| `npm run lint` | linter (oxlint) |
| `npm run build` | sprawdzenie typów i build produkcyjny |
| `npm run generate:api` | generuje typy API z `backend/openapi/openapi.json` |

## Stack i decyzje

- **Vite + React 19 + TypeScript (strict)**. Prosty, szybki setup bez SSR, bo aplikacja nie potrzebuje SEO ani renderowania po stronie serwera.
- **TanStack Query** do komunikacji z API: cache, stany ładowania i błędów oraz odświeżanie listy po utworzeniu lub anulowaniu rezerwacji (`invalidateQueries`) bez ręcznego zarządzania stanem.
- **React Router** z dwiema stronami. Strony są ładowane leniwie (`lazy`), więc kod kalendarza pobiera się dopiero po wejściu w rezerwacje.
- **Recharts** do wykresów: słupki skumulowane (miks źródeł dla 3 dni) i wykres obszarowy (udział czystej energii co pół godziny).
- **FullCalendar** do widoku kalendarza. Kliknięcie wolnego pola ustawia godzinę w formularzu. Po najechaniu kursorem podświetla się tylko jedna komórka (dzień i pół godziny), a nie cały wiersz tygodnia (`SlotHoverHighlight`).
- **Zwykły CSS ze zmiennymi** zamiast biblioteki UI. Interfejs jest prosty, a jeden plik `index.css` łatwo przejrzeć; tryb ciemny to tylko inny zestaw zmiennych.
- **Typy API są generowane** z kontraktu OpenAPI backendu narzędziem `openapi-typescript` do `src/api/schema.ts` (pliku nie edytuje się ręcznie). `src/api/types.ts` nadaje im tylko krótkie nazwy, np. `Reservation = components['schemas']['ReservationResponse']`. Zmiana pola w C# daje błąd kompilacji TypeScript dokładnie w miejscu użycia. CI generuje typy od nowa przed sprawdzeniem typów, więc nowy endpoint w backendzie nie wymaga zmian we froncie, a zmiana łamiąca kontrakt zatrzymuje build. Lokalnie po zmianie kontraktu wystarczy `npm run generate:api`. Generator działa przez `npx` z TypeScript 5, bo projekt używa TypeScript 7, który nie udostępnia API kompilatora, z którego korzysta `openapi-typescript`.
- **Bez logowania.** Przy pierwszej wizycie generowany jest UUID (`crypto.randomUUID`), zapisywany w `localStorage` i wysyłany w nagłówku `X-User-Id`.
- **Błędy** przychodzą z backendu jako Problem Details z polem `code`. Frontend tłumaczy kod na komunikat w wybranym języku (`errors.*` w `src/i18n/translations.ts`), więc teksty dla użytkownika są w jednym miejscu.
- **Czas.** API zwraca czas w UTC, a interfejs pokazuje go w strefie czasowej przeglądarki (z informacją, jaka to strefa). Formularz wysyła czas jako ISO 8601 w UTC.

## Struktura

```
src/
  api/            klient HTTP (fetch + ApiError), typy, wywołania endpointów
  components/     layout, komunikaty ładowania i błędów
  pages/          strony podpięte pod routing, składają sekcje z features
  features/
    energy/       miks energii, wykresy, wyszukiwarka okna ładowania
    reservations/ formularz, kalendarz, lista rezerwacji
  i18n/           tłumaczenia PL/EN i provider
  lib/            daty, formatowanie, kolory źródeł, eksport CSV/ICS, motyw
  test/           MSW, dane testowe, helper renderujący z providerami
```

`pages/` zawiera tylko komponenty stron (jedna na trasę). Układają one sekcje i trzymają stan wspólny dla kilku sekcji, np. szkic rezerwacji współdzielony przez formularz i kalendarz. Właściwe widoki i logika są w `features/`, podzielone według funkcji, a nie typów plików, więc wszystko, co dotyczy rezerwacji, jest w jednym katalogu.

## Dodatki

- Tryb jasny (domyślny) i ciemny, wybór jest zapamiętywany.
- Wersja polska i angielska (domyślnie według języka przeglądarki).
- Responsywny layout (telefon, tablet, desktop). Na wąskim ekranie kalendarz startuje w widoku dnia.
- Wykres udziału czystej energii co pół godziny z zaznaczonym znalezionym oknem.
- Przycisk „Zarezerwuj ten termin” przenosi znalezione okno do formularza rezerwacji.
- Eksport rezerwacji do CSV oraz pojedynczej rezerwacji do kalendarza (`.ics`).
- Informacja o niepełnych danych prognozy dla danego dnia.

## Testy

Vitest, React Testing Library i MSW (Mock Service Worker). MSW przechwytuje prawdziwe żądania `fetch`, więc testy sprawdzają cały przepływ od kliknięcia do wywołania API i wyświetlenia wyniku, bez mockowania modułów aplikacji.

Co jest testowane i dlaczego:

- **Formularz rezerwacji**: wysyłane dane (ładowarka, start w UTC, czas trwania), potwierdzenie, komunikat przy zajętym terminie (409), blokada rezerwacji w przeszłości bez wysyłania żądania, wypełnianie formularza z linku „Zarezerwuj ten termin”. To główna ścieżka użytkownika i miejsce, gdzie najłatwiej o błąd ze strefami czasowymi.
- **Lista rezerwacji**: podział na nadchodzące i historię, anulowanie z potwierdzeniem, rezygnacja z anulowania, komunikat błędu z backendu.
- **Okno ładowania**: wysłany czas trwania, wyświetlony wynik, link do rezerwacji, brak zapytania przed kliknięciem, komunikat przy braku danych.
- **Miks energii**: wartości dla 3 dni, wyróżnienie tylko najczystszego dnia, ostrzeżenie o niepełnych danych, błąd 503 i ponowienie.
- **Klient HTTP**: nagłówek `X-User-Id` (ten sam przy kolejnych żądaniach), zamiana Problem Details na `ApiError`, błąd sieci.
- **Funkcje pomocnicze**: daty (zaokrąglanie do pół godziny, przejście przez północ), eksport CSV/ICS, tłumaczenie kodów błędów.

Kalendarz (FullCalendar) i wykresy (Recharts) nie są testowane bezpośrednio, bo to biblioteki zewnętrzne, a jsdom nie renderuje ich układu. Ich dane wejściowe pochodzą z tych samych zapytań, które są przetestowane.

