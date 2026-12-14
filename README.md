# 🛡️ BlokadaWin

Mały program na Windows, który **wyłącza klawisz Windows, kiedy grasz w Minecrafta**. Koniec z wyskakującym menu Start w środku walki z creeperem.

*A tiny Windows tray app that disables the Windows key while Minecraft is in focus.*

## Co robi

- Gdy na wierzchu jest okno Minecrafta, **lewy i prawy klawisz Win nie działają**: nie otwiera się Start i nie działają skróty typu Win+D, Win+Tab, Win+G, Win+Shift+S.
- Blokuje też **Ctrl+Esc**, bo ono również otwiera Start.
- Poza Minecraftem wszystko działa normalnie.
- Rozpoznaje Minecraft **Java**, **Bedrock**, **Lunar Client** i gry odpalane z **CurseForge** / **Modrinth**. Okna launcherów nie są blokowane.

Win+L i Ctrl+Alt+Del zawsze działają, bo system nie pozwala ich zablokować żadnemu programowi.

## Jak używać

1. Pobierz `BlokadaWin.exe` z zakładki [Releases](../../releases).
2. Uruchom. Przy zegarze pojawi się ikona tarczy.
3. **Dwuklik** na ikonie włącza i wyłącza blokadę, **prawy przycisk** otwiera menu z opcją „Zamknij”.

Żeby program startował razem z Windowsem, wciśnij `Win+R`, wpisz `shell:startup` i wrzuć tam skrót do `BlokadaWin.exe`.

> Windows Defender albo inny antywirus może marudzić, bo program przechwytuje klawiaturę. Cały kod jest w [`BlokadaWin.cs`](BlokadaWin.cs), więc możesz sprawdzić, co robi, i zbudować go sam.

## Budowanie

Nie trzeba nic instalować, kompilator C# jest w każdym Windowsie 10/11. Uruchom:

```bat
build.bat
```

i w tym samym folderze pojawi się `BlokadaWin.exe`.

## Jak to działa

Program zakłada niskopoziomowy hook klawiatury (`SetWindowsHookEx` z `WH_KEYBOARD_LL`). Przy każdym wciśnięciu klawisza Win sprawdza okno na wierzchu: tytuł zaczynający się od „Minecraft” albo „Lunar Client”, ewentualnie proces `javaw` / `java` / `Minecraft.Windows`. Jeśli to gra, zdarzenie jest połykane i nie dociera do Windowsa. Puszczenie klawisza jest blokowane tylko wtedy, gdy wcześniej zablokowano jego wciśnięcie, żeby system nie uznał, że Win wisi wciśnięty.

## Licencja

[MIT](LICENSE)
