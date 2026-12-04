# MAXRTI — Windows prototype

Pierwszy uruchamialny etap launchera MAXRTI dla Minecraft Java Edition.

## Wymagania
- Windows 10 lub Windows 11 64-bit
- .NET 8 SDK (do kompilowania)
- Połączenie z internetem (lista wersji jest pobierana z oficjalnego manifestu Mojang)

## Uruchomienie z kodu
1. Zainstaluj .NET 8 SDK z https://dotnet.microsoft.com/download/dotnet/8.0
2. Otwórz folder `MAXRTI` w terminalu.
3. Wykonaj:
   ```powershell
   dotnet run
   ```

## Zbudowanie pliku EXE
W folderze `MAXRTI` wykonaj:
```powershell
dotnet publish -c Release -r win-x64 --self-contained true
``
Plik programu będzie w:
`bin\Release\net8.0-windows\win-x64\publish\MAXRTI.exe`

## Co działa w tym prototypie
- Okno Windows o nazwie MAXRTI.
- Pobieranie listy wersji Minecraft Java z oficjalnego manifestu Mojang.
- Filtrowanie wersji Release, Snapshot, Old beta i Old alpha.
- Wyświetlanie podstawowych metadanych wybranej wersji.

## Czego jeszcze nie ma
To nie jest jeszcze pełny launcher. Ten etap nie pobiera plików gry, nie instaluje Fabric/Forge/NeoForge/OptiFine, nie loguje kont Microsoft i nie uruchamia Minecrafta. Te funkcje będą dodawane i testowane w kolejnych etapach.
