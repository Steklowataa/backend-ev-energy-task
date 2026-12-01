# EV Charge London: backend
 
API w ASP.NET Core (.NET 8) do planowania ładowania samochodu elektrycznego. Wylicza miks energetyczny i najlepsze okna ładowania na podstawie danych Carbon Intensity API oraz obsługuje rezerwacje ładowarek zapisywane w PostgreSQL (Supabase). Lista ładowarek pochodzi z zewnętrznego API Open Charge Map.

## Uruchomienie
 
Wymagania: .NET 8 SDK, baza PostgreSQL (np. Supabase lub Neon).
 
1. Pakiety i narzędzie migracji:
```
dotnet restore
dotnet tool install --global dotnet-ef
```
2. Sekrety (nie trafiają do repozytorium):
```
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "Host=...;Port=5432;Database=postgres;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true"
dotnet user-secrets set "OpenChargeMap:ApiKey" "twoj_klucz"
```
   W Supabase użyj danych z *Session pooler* (połączenie bezpośrednie używa IPv6 i na wielu sieciach nie działa).
3. Konfiguracja w `appsettings.json`:
```json
{
  "CarbonIntensityApi": { "BaseUrl": "https://api.carbonintensity.org.uk" },
  "OpenChargeMap": {
    "BaseUrl": "https://api.openchargemap.io/v3/",
    "MaxChargers": 25,
    "SearchCenters": [
      { "Name": "Central", "Latitude": 51.5074, "Longitude": -0.1278 }
    ]
  }
}
```
4. Migracje (tworzą tabele i constraint na nakładanie się rezerwacji):
```
dotnet ef database update
```
5. Start:
```
dotnet run
```
   Swagger: `http://localhost:5121/swagger`. Endpointy rezerwacji wymagają nagłówka `X-Client-Id`, który wpisujesz w Swaggerze przez przycisk **Authorize** (dowolny GUID).
 
Na hostingu te same wartości ustawia się jako zmienne środowiskowe, np. `ConnectionStrings__Default` i `OpenChargeMap__ApiKey`. CORS jest skonfigurowany dla frontendu na `http://localhost:5173`.
 
 
## Założenia
 
- Aplikacja zakłada lokalizację w **Londynie**. "Dziś", "jutro" i "pojutrze" oraz godziny w odpowiedziach są liczone w strefie `Europe/London`. W bazie wszystkie czasy są w UTC.
- Czysta energia to: biomasa, atom, woda, wiatr i słońce (`FuelTypes.Clean`).
- Bez kont użytkowników: klient przesyła anonimowy identyfikator (GUID) w nagłówku `X-Client-Id`, a rezerwacje są do niego przypisane. To świadome uproszczenie, docelowo zastąpiłoby je uwierzytelnianie.
## Endpointy
 
| Metoda | Adres | Opis |
|---|---|---|
| GET | `/api/generation-mix` | zadanie 1: średni udział każdego źródła i łączny udział czystej energii na dziś, jutro i pojutrze |
| GET | `/api/charging-window?hours=3` | zadanie 2 (z małą modyfikacją): trzy najczystsze, nienakładające się okna (rank 1-3) dla `hours` od 1 do 6 |
| GET | `/api/chargers` | lista ładowarek (nazwa, adres, moc, współrzędne) liczba ładowarek - 25|
| GET | `/api/chargers/available?from=...&hours=...` | ładowarki wolne w podanym terminie |
| GET | `/api/chargers/{id}/occupied` | zajęte terminy ładowarki |
| POST | `/api/reservations` | rezerwacja ładowarki (`chargerId`, `from`, `hours`), wymaga `X-Client-Id` |
| GET | `/api/reservations` | rezerwacje danego klienta, wymaga `X-Client-Id` |
| DELETE | `/api/reservations/{id}` | anulowanie własnej rezerwacji, wymaga `X-Client-Id` |
 
Kody błędów: `400` (nieprawidłowe dane), `404` (nie znaleziono; cudza rezerwacja jest traktowana jak nieistniejąca), `409` (termin zajęty), `502` (zewnętrzne API niedostępne). Odpowiedzi błędów zawierają `{ "code": "...", "message": "..." }` (mapowane na komunikaty dla użytkownika we frontendzie).
 
## Zasady biznesowe
 
- **Miks energetyczny:** udział czystej energii jest liczony z niezaokrąglonych średnich, a zaokrąglany dopiero na końcu. Zakres to dokładnie trzy dni londyńskie.
- **Najlepsze okno:** przesuwane okno po slotach 30-minutowych (suma kroczące, bez ponownego liczenia), na danych z jutra i pojutrza. Okno może zaczynać się jednego dnia, a kończyć następnego. Przy remisie wygrywa wcześniejsze okno. Drugie i trzecie miejsce to najlepsze okna, które nie nakładają się na wcześniej wybrane (bez tego, wynik składałby się z trzech przesunięć o 30 minut tego samego terminu).
- **Rezerwacja:** start nie w przeszłości, czas od 1 do 6 pełnych godzin, dowolny termin (nie musi pokrywać się z najczystszym oknem).
- **Brak nakładania:** terminy tej samej ładowarki nie mogą się nakładać, a różne ładowarki mogą być zajęte w tym samym czasie. Zabezpieczone dwukrotnie: sprawdzeniem w serwisie (czytelny komunikat) i **exclusion constraint w PostgreSQL** (`btree_gist`), który gwarantuje spójność także przy równoległych żądaniach. Rezerwacja kończąca się o 14:00 i zaczynająca o 14:00 jest dozwolona, a anulowane rezerwacje nie blokują terminu.
## Ładowarki z Open Charge Map
 
Ładowarki nie są wpisane na sztywno w migracji, tylko pobierane z zewnętrznego API [Open Charge Map](https://openchargemap.org/site/develop/api).
 
- `OpenChargeMapClient` pobiera stacje w okolicy Londynu (współrzędne, promień i limit wyników w konfiguracji).
- `ChargerImportService` zapisuje je w bazie. Stacje są rozpoznawane po `OpenChargeMapId`, więc ponowny import aktualizuje istniejące rekordy zamiast je dublować. Moc to największa moc złącza stacji (kW), a stacje bez poprawnych współrzędnych są pomijane.
- `DbSeeder` przy pierwszym uruchomieniu, gdy tabela ładowarek jest pusta, pobiera stacje z kilku części Londynu (centrum, północ, wschód, południe, zachód), usuwa duplikaty i zapisuje do 25 unikalnych lokalizacji, żeby ładowarki były rozproszone po mieście.
- Dane są zapisane w bazie, więc listę ładowarek i rezerwacje obsługuje się bez odpytywania zewnętrznego API przy każdym żądaniu.
Klucz API Open Charge Map jest darmowy (rejestracja na stronie serwisu).
 
## Struktura
 
```
backend/
├── Controllers/   EnergyController, ChargersController, ReservationsController
├── Services/      klient Carbon Intensity, GenerationMixService, ChargingWindowService,
│                  ChargerService, ReservationService, klient i import Open Charge Map, LondonTime
├── Models/        Api (odpowiedzi zewnętrznych API), Dto (odpowiedzi dla frontendu), Entities (baza)
├── Data/          AppDbContext, DbSeeder
└── Migrations/
```
 
Klient HTTP Carbon Intensity jest wydzielony za interfejsem (`ICarbonIntensityClient`), więc logikę można testować bez internetu.
 
## Testy
 
```
dotnet test backend.Tests
```
 
Testy jednostkowe (xUnit, EF InMemory) obejmują:
- miks energetyczny: trzy dni, średnie, udział czystej energii z niezaokrąglonych wartości, pomijanie slotów spoza zakresu,
- okna ładowania: okno przechodzące przez północ, trzy nienakładające się okna w kolejności malejącej, remisy, sortowanie slotów, brak danych, czas w strefie londyńskiej,
- rezerwacje: walidacja czasu i przeszłości, nakładanie na tej samej ładowarce, ten sam termin na różnych ładowarkach, terminy stykające się, anulowanie zwalniające termin, cudze rezerwacje, wolne ładowarki.
Provider InMemory nie wymusza exclusion constraint, więc ten mechanizm bazy sprawdza się ręcznie na PostgreSQL.
 
## Świadome uproszczenia
 
- Brak kont użytkowników (anonimowy `X-Client-Id`).
- Okna ładowania liczone są na prognozie generacji z Carbon Intensity API na dwa kolejne dni, a dostępność tych danych zależy od zewnętrznego serwisu.
- Dla stacji bez podanej mocy w Open Charge Map pole mocy jest puste.
- Dla uproszczenia RLS w Supabase jest wyłączone: backend łączy się bezpośrednio z PostgreSQL i nie używa API Supabase.
 
