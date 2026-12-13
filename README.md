# Lease Manager

Aplikacja webowa do zarządzania klientami i umowami leasingowymi. Pulpit prezentuje wartość finansowania, liczbę klientów, rozkład statusów i ostatnio dodane umowy. Listy obsługują wyszukiwanie, filtrowanie, sortowanie i paginację.

## Architektura

| Usługa | Funkcja |
|---|---|
| `nginx` | Obsługa HTTPS, serwowanie HTML, CSS i JavaScript oraz reverse proxy dla `/api/` i `/health` |
| `api` | ASP.NET Core Web API (.NET 10), uwierzytelnianie JWT, autoryzacja i dostęp do danych przez EF Core |
| `sqlserver` | SQL Server 2022, trwałe dane w wolumenie `sqlserver_data` |

Frontend wysyła żądania przez `fetch()` pod ten sam adres HTTPS. Nginx przekazuje je do `api:8080` w sieci Docker Compose. API łączy się z bazą pod adresem `sqlserver:1433`.

## Konfiguracja w Windows

Wymagane są Docker Desktop z kontenerami Linux na x86-64, Docker Compose v2 i PowerShell. Domyślne porty hosta to 8443 dla HTTPS i 1433 dla SQL Server. Zmieniają je odpowiednio `HTTPS_PORT` i `MSSQL_PORT` w `.env`.

W katalogu z `compose.yaml` wykonaj poniższy blok, aby wygenerować hasła i klucz JWT. Jeśli korzystasz z istniejącej bazy, zachowaj jej `.env` i przejdź do uruchomienia.

```powershell
$path = Join-Path (Get-Location).Path '.env'
if (Test-Path -LiteralPath $path) { throw 'Plik .env już istnieje' }
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
try {
    $config = Get-Content -LiteralPath .\.env.example -Raw -ErrorAction Stop
    foreach ($key in 'MSSQL_SA_PASSWORD','ADMIN_PASSWORD','USER_PASSWORD','JWT_KEY') {
        $bytes = New-Object byte[] 48
        $rng.GetBytes($bytes)
        $value = [Convert]::ToBase64String($bytes)
        if ($key -ne 'JWT_KEY') { $value = 'Lm9!' + $value }
        $config = $config.Replace("$key=", "$key=$value")
    }
    $file = [IO.File]::Open($path,[IO.FileMode]::CreateNew)
    try {
        $data = [Text.Encoding]::UTF8.GetBytes($config)
        $file.Write($data,0,$data.Length)
    } finally { $file.Dispose() }
} finally { $rng.Dispose() }
```

Przy konfiguracji ręcznej skopiuj `.env.example` do `.env` i uzupełnij cztery puste pola. `JWT_KEY` musi zawierać co najmniej 32 losowe bajty zakodowane w Base64. Nie publikuj pliku `.env`.

## Uruchomienie

```powershell
docker compose up --build -d
docker compose ps
```

Gdy trzy usługi osiągną stan `healthy`, otwórz [https://localhost:8443](https://localhost:8443). Nginx generuje samopodpisany certyfikat w wolumenie `tls_data`, dlatego przeglądarka może wyświetlić ostrzeżenie.

## Baza danych i konta testowe

Przy starcie API stosuje migracje EF Core. Gdy tabele `Users`, `Clients` i `LeaseContracts` są puste, `DatabaseSeeder` tworzy dwa konta, 20 klientów i 60 umów. Zmiana `.env` nie resetuje haseł w istniejącej bazie.

| Login | Rola | Uprawnienia | Hasło w lokalnym .env |
|---|---|---|---|
| user | User | Odczyt, tworzenie i edycja obu zasobów | USER_PASSWORD |
| admin | Admin | Powyższe oraz usuwanie, również cudzych umów | ADMIN_PASSWORD |

Każdy klient ma unikalny NIP i może mieć wiele umów. Usunięcie klienta z umowami jest zablokowane. Numer umowy (`Name`) jest unikalny. API ustala autora (`CreatedById`) na podstawie JWT.

## REST API

Frontend zapisuje token w `sessionStorage` i wysyła go w nagłówku `Authorization: Bearer <token>`. Polityka `AdminOnly` ogranicza operacje DELETE do administratorów.

| Metoda | Ścieżka | Dostęp i wynik |
|---|---|---|
| GET | /health | Publiczny, 200 Healthy lub 503 |
| GET | /api/info | Publiczny, informacje o API |
| POST | /api/auth/login | Publiczny, JSON z username i password, zwraca accessToken |
| GET | /api/profile | Zalogowany, własny profil |
| GET, POST | /api/clients | Zalogowany, lista lub utworzenie klienta |
| GET, PUT, DELETE | /api/clients/{id} | Szczegóły, edycja, usunięcie tylko dla Admin |
| GET | /api/clients/{id}/contracts | Zalogowany, umowy klienta |
| GET, POST | /api/contracts | Zalogowany, lista lub utworzenie umowy |
| GET, PUT, DELETE | /api/contracts/{id} | Szczegóły, edycja, usunięcie tylko dla Admin |

### Filtrowanie i edycja

`GET /api/contracts?search=Volvo&page=1&pageSize=10&sortBy=createdAt&sortOrder=desc`

Rozmiar strony wynosi 1–100 rekordów. Klientów można filtrować po `city`, a umowy po `status`. Modele żądań i odpowiedzi znajdują się w `api/Contracts`.

Przy PUT przekaż `rowVersion` z ostatniego GET szczegółów. Jeśli inny użytkownik zapisał zmiany, API zwróci `409 Conflict`. Pobierz aktualny rekord i porównaj zmiany przed ponownym zapisem.

GET i PUT zwracają 200, utworzenie rekordu 201, a DELETE 204. API zwraca błędy w formacie Problem Details. Kody obejmują 400 (walidacja), 401 (brak ważnego tokenu lub błędne logowanie), 403 (brak uprawnień), 404 (brak zasobu), 409 (konflikt) i 500 (błąd serwera). Nagłówek `X-Correlation-ID` pozwala powiązać odpowiedź z logami API.

## Diagnostyka

```powershell
curl.exe -ksS -i https://localhost:8443/health
curl.exe -ksS -i https://localhost:8443/api/info
curl.exe -ksS -i https://localhost:8443/api/contracts
curl.exe -kI https://localhost:8443/
curl.exe -kI https://localhost:8443/css/app.css
curl.exe -ksS -D - -o NUL -H "Accept-Encoding: gzip" https://localhost:8443/js/app.js
docker compose exec nginx nginx -t
docker compose logs --tail 30 api nginx sqlserver
```

Pierwsze trzy żądania powinny zwrócić kolejno 200, 200 i 401. Opcja `-k` pomija weryfikację lokalnego certyfikatu. Dla HTML sprawdź CSP, `X-Content-Type-Options`, `X-Frame-Options` i `Referrer-Policy`, dla CSS `max-age=3600`, a dla JS `Content-Encoding: gzip`.

## Testy integracyjne

Testy xUnit wymagają SDK .NET 10, Docker Compose z obsługą `!override` i wolnego portu 19443. Uruchamiają osobny projekt Compose z własną bazą i usuwają jego wolumeny po zakończeniu.

```powershell
dotnet test .\tests\LeaseManager.IntegrationTests\LeaseManager.IntegrationTests.csproj
```

## Wariant z dwiema instancjami API

```powershell
docker compose -f compose.yaml -f compose.lb.yaml up --build -d
docker compose -f compose.yaml -f compose.lb.yaml ps
```

Po uruchomieniu usług nagłówek `X-Upstream-Addr` wskazuje instancję obsługującą żądanie. Poniższy blok zlicza odpowiedzi według adresu i zatrzymuje wariant z dwiema instancjami.

```powershell
1..20 | ForEach-Object {
    curl.exe -kfsS -D - -o NUL https://localhost:8443/api/info |
        Select-String '^X-Upstream-Addr:'
} | Group-Object Line | Select-Object Name,Count
docker compose -f compose.yaml -f compose.lb.yaml down
```

## Zatrzymanie i trwałość

W wariancie podstawowym dodaj klienta, zanotuj NIP i wykonaj poniższe polecenia. Po ponownym zalogowaniu wyszukaj ten sam NIP.

```powershell
docker compose down
docker compose up -d
```

Aby zatrzymać wariant podstawowy z zachowaniem danych, użyj `docker compose down`. **Flaga `-v` usuwa również bazę danych i certyfikat.** Dla niezależnej instalacji ustaw inne porty hosta i używaj odrębnej nazwy projektu (`-p`) we wszystkich poleceniach Compose.
