# Bezpieczeństwo REXORX MAXX

## Zasady wydawania programu

REXORX MAXX ma być jawnym launcherem Minecraft Java dla Windows. Projekt nie będzie próbował wyłączać, omijać ani ukrywać się przed programami antywirusowymi.

- Kod źródłowy launchera jest udostępniany w tym repozytorium.
- Kompilacja Windows odbywa się przez oficjalne środowisko .NET i GitHub Actions.
- Nie używamy obfuskacji, podejrzanych pakowaczy ani skryptów wyłączających zabezpieczenia.
- Wydania powinny pochodzić wyłącznie z oficjalnej strony Releases tego repozytorium.
- Gdy pojawią się gotowe pliki wydania, należy publikować ich sumy SHA-256.
- Podpisywanie instalatora certyfikatem wydawcy zostanie dodane, gdy projekt będzie miał odpowiedni certyfikat.

## Ostrzeżenia antywirusowe

Brak ostrzeżeń nie może być zagwarantowany. Nowe i niepodpisane programy mogą otrzymywać ostrzeżenia reputacyjne nawet wtedy, gdy nie zawierają złośliwego kodu.

Jeśli antywirus zgłosi problem:
1. Nie wyłączaj antywirusa.
2. Nie dodawaj pliku do wyjątków tylko po to, aby go uruchomić.
3. Sprawdź, czy plik pochodzi z oficjalnego wydania tego repozytorium.
4. Zgłoś fałszywe wykrycie producentowi antywirusa i dołącz link do kodu źródłowego oraz wydania.

## Zgłaszanie problemów

Problemy dotyczące bezpieczeństwa zgłaszaj przez Issues w repozytorium. Nie publikuj haseł, tokenów ani innych danych logowania.
