# REXORX MAXX — moduł uruchamiania Minecrafta

## Pobieranie EXE na Windows

Gotowy plik programu jest budowany automatycznie przez GitHub Actions.

1. Otwórz zakładkę **Actions** w repozytorium.
2. Wybierz ostatnie zakończone powodzeniem zadanie **Build REXORX MAXX Windows EXE**.
3. W sekcji **Artifacts** pobierz `REXORX-MAXX-Windows-x64`.
4. Rozpakuj ZIP i uruchom `REXORX-MAXX.exe`.

Paczka jest samodzielna i zawiera środowisko .NET potrzebne do uruchomienia. Jest przeznaczona dla Windows 10/11 64-bit. GitHub przechowuje artefakt przez 30 dni. Na tym etapie jest to plik EXE launchera, a nie podpisany certyfikatem instalator MSI.

Jeżeli kompilacja nie zakończy się powodzeniem albo artefakt nie będzie widoczny, plik EXE nie jest jeszcze gotowy do pobrania. Nie pobieraj rzekomych wydań z nieoficjalnych stron.

## Uruchomienie z kodu źródłowego

Wymagany jest Windows 10/11 64-bit oraz .NET 8 SDK. W folderze Launcher uruchom `URUCHOM-REXORX-MAXX.bat` albo wykonaj `dotnet run`.

Przy pierwszym uruchomieniu CmlLib pobierze pliki wybranej wersji Minecrafta i wymagane biblioteki.

## Ważne ograniczenia obecnej wersji

Ten pierwszy moduł używa sesji offline i służy do testowania uruchamiania gry oraz świata jednoosobowego. Nie loguje do konta Microsoft i nie zapewnia dostępu do serwerów wymagających autoryzacji premium. Logowanie Microsoft będzie osobnym etapem. Nie wpisuj tu hasła do konta Microsoft.

Katalog Modrinth w interfejsie WWW jest osobnym modułem. Automatyczne instalowanie projektów Modrinth do profilu gry będzie dodane w kolejnym etapie.

## Bezpieczeństwo

Nie wyłączaj antywirusa i nie dodawaj pliku do wyjątków tylko po to, aby go uruchomić. Nowe, niepodpisane pliki EXE mogą wywoływać ostrzeżenia reputacyjne. Plik SHA256SUMS.txt w paczce pozwala sprawdzić, czy pobrany EXE ma oczekiwaną sumę kontrolną. Sam hash nie jest certyfikatem ani gwarancją bezpieczeństwa.
