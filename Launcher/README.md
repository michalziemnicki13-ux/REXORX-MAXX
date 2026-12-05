# REXORX MAXX — launcher Minecrafta i instalator Windows

## Pobieranie instalatora Windows

GitHub Actions buduje prawdziwy instalator EXE na Windows 10/11 64-bit.

1. Otwórz zakładkę **Actions** w repozytorium.
2. Wybierz najnowsze zadanie **Build REXORX MAXX Windows Installer** zakończone statusem Success.
3. W sekcji **Artifacts** pobierz `REXORX-MAXX-Setup-Windows-x64`.
4. Rozpakuj ZIP i uruchom `REXORX-MAXX-Setup.exe`.
5. Przejdź przez kreator, wybierz opcje i kliknij instalację.

Instalator tworzy folder programu w Program Files, wpis odinstalowania w Windows oraz skróty w menu Start i opcjonalnie na pulpicie. Po instalacji można zaznaczyć uruchomienie launchera. Paczka zawiera samodzielny program i nie wymaga osobnego instalowania .NET.

## Ważne: obecny etap

To jest rzeczywisty instalator Windows z kreatorem Inno Setup, ale jego standardowe okno nie jest jeszcze wierną kopią zaprojektowanego czarno-fioletowego ekranu. Wygląd instalatora będzie dalej dopracowywany. Sam launcher po instalacji nadal jest wczesną wersją testową.

Obecny moduł uruchamiania używa sesji offline i służy do testowania uruchamiania Minecrafta oraz świata jednoosobowego. Nie loguje do konta Microsoft i nie zapewnia dostępu do serwerów wymagających autoryzacji premium. Nie wpisuj tu hasła do konta Microsoft. Katalog desktopowy potrafi pobierać mody, paczki zasobów i shadery zgodne z wybraną wersją; przy modach pobiera też wymagane zależności Modrinth. Pliki trafiają obecnie do domyślnego folderu `.minecraft`. Automatyczne instalowanie i uruchamianie loaderów (Fabric / Forge / NeoForge), Iris dla shaderów, import modpacków do osobnych profili oraz logowanie Microsoft pozostają do wykonania. Samo pobranie moda nie oznacza jeszcze, że będzie działał bez odpowiedniego loadera.

## Bezpieczeństwo

Nie wyłączaj antywirusa i nie dodawaj pliku do wyjątków tylko po to, aby go uruchomić. Nowe, niepodpisane pliki EXE mogą wywoływać ostrzeżenia reputacyjne. Plik SHA256SUMS.txt pozwala sprawdzić sumę pobranego instalatora, ale sam hash nie jest certyfikatem ani gwarancją bezpieczeństwa.
