# MAXRTI — specyfikacja launchera

## Cel
Launcher dla Minecraft Java Edition na Windows. Projekt ma rozwijać się etapami; ta specyfikacja opisuje wymagania, a nie deklaruje, że wszystkie funkcje są już zaimplementowane.

## Wersje Minecrafta
- Pobieranie oficjalnego manifestu Mojang.
- Wszystkie wersje dostępne w manifeście: release, snapshot, old_beta i old_alpha.
- Lista wersji filtrowana według rodzaju.

## Loadery
Osobne kafelki: Fabric, Forge, NeoForge i OptiFine.
Po wybraniu loadera launcher pobiera jego oficjalną listę wydań i pokazuje wyłącznie wersje Minecrafta, które ten loader obsługuje.
Instalator dobiera kompatybilne wydanie loadera do wybranej wersji gry. OptiFine jest pokazywany tylko dla wersji, dla których istnieje zgodne wydanie.

## Modrinth
Zakładki: Mody, Shadery, Resource packi i Modpacki.
- Wyszukiwanie i kategorie z Modrinth API.
- Karty projektów z ikoną, nazwą, autorem i krótkim opisem.
- Szczegóły projektu po kliknięciu karty: opis, galeria obrazów, obsługiwane wersje gry i loadery, wersje plików i przycisk instalacji.
- Filtry zgodności z aktualnym profilem.
- Instalowanie, aktualizowanie, włączanie i wyłączanie dodatków.
- Ostrzeganie o niezgodnościach i wymaganych zależnościach.

## Profile i konta
- Wiele oddzielnych profili gry; każdy profil ma własną wersję, loader, katalog gry i mody.
- Przełączanie profili.
- Konta lokalne/offline do gry jednoosobowej i środowisk, które je dopuszczają.
- Logowanie Microsoft przez oficjalny przepływ OAuth/device code; launcher nie przechowuje hasła Microsoft.
- Przełączanie zapisanych kont i bezpieczne przechowywanie tokenów w systemowym magazynie poświadczeń.
- Jasne ostrzeżenie: konto lokalne nie uwierzytelnia gracza na serwerach wymagających konta premium.

## Automatyczna zgodność i optymalizacja
- Weryfikacja zgodności wersji Minecrafta, loadera, Javy i dodatków.
- Proponowanie opcjonalnych modów wydajnościowych tylko wtedy, gdy są zgodne z profilem.
- Wykrywanie konfliktów, brakujących zależności i duplikatów.
- Ustawienia pamięci RAM i argumentów JVM z bezpiecznymi wartościami domyślnymi; użytkownik może je zmienić.
- Nie obiecywać automatycznego wzrostu FPS ani nie instalować dodatków bez zgody użytkownika.

## Uruchamianie gry
- Pobieranie plików gry, bibliotek, assetów i wymaganej Javy z oficjalnych źródeł.
- Weryfikacja sum kontrolnych, gdy są udostępnione.
- Uruchamianie Minecrafta przyciskiem Graj.
- Respektowanie licencji i zasad usług Mojang/Microsoft oraz API Modrinth.

## Kolejność realizacji
1. Stabilny interfejs, manifest wersji i profile Vanilla.
2. Instalowanie i uruchamianie Vanilla z oficjalnych plików.
3. Instalatory Fabric, Forge, NeoForge i obsługa OptiFine tam, gdzie jest zgodny.
4. Przeglądarka Modrinth, szczegóły projektów i instalacja dodatków.
5. Konta Microsoft i lokalne, bezpieczne przełączanie kont.
6. Kontrola konfliktów, optymalizacja profili, aktualizacje i testy.

## Stan
To dokument wymagań. Funkcje należy implementować i testować etapami; sama obecność tej specyfikacji nie oznacza, że launcher jest już gotowy.
