# Oznámení HW-USB-COM – návod

Program hlasem oznamuje, když do počítače připojíte nebo z něj odpojíte zařízení.
U zařízení s portem COM (USB převodníky na sériovou linku, Arduino, programátory,
Bluetooth sériové linky) řekne i číslo portu. Uslyšíte třeba:

> „Připojeno USB-SERIAL CH340, kom 15“
> „Odpojeno BT HC-05, kom 18“

Nemusíte tedy hledat ve Správci zařízení, na kterém portu zařízení je.

## Požadavky

- Windows 10 (verze 1809 nebo novější) nebo Windows 11, 64bitové.
- Hlas pro zvolený jazyk. Program umí **češtinu, angličtinu, němčinu a čínštinu**
  a hlas vybírá podle hlasů nainstalovaných ve Windows (pro češtinu bývá k dispozici
  **Microsoft Jakub**). Když hlas pro zvolený jazyk chybí, program na to upozorní
  a nabídne otevření nastavení řeči Windows, kde ho doinstalujete
  (*Nastavení → Čas a jazyk → Řeč → Přidat hlasy*). Do té doby mluví anglickým hlasem.
  Hlasy jsou součástí Windows, proto je program nemůže obsahovat sám.
- Práva správce **nejsou** potřeba. .NET ani nic dalšího instalovat nemusíte.

## Instalace

1. Rozbalte stažený soubor `OznameniHW-…-win-x64.zip` do libovolné složky.
2. Spusťte **`Instalovat.cmd`**. Případně spusťte přímo `OznameniHW.exe` a na otázku
   „Nainstalovat aplikaci do počítače?“ odpovězte **Ano**.
   Na začátku instalace vyberte **jazyk** (čeština, English, Deutsch, 中文).
3. Pokud se objeví modré okno *Systém Windows ochránil váš počítač*, klikněte na
   *Další informace → Přesto spustit*. Program není digitálně podepsaný.
4. Po instalaci se zobrazí potvrzení a program se spustí. U hodin se objeví ikona
   reproduktoru a bublina „Aplikace běží“.

Instalace provede tyto kroky:
- zkopíruje program do `%LOCALAPPDATA%\Programs\OznameniHW`,
- přidá zástupce **Oznámení HW-USB-COM** do nabídky Start,
- nastaví spouštění po přihlášení do Windows,
- přidá položku do *Nastavení → Aplikace*, odkud jde program odinstalovat.

Rozbalenou složku pak můžete smazat.

**Bez instalace:** na otázku o instalaci odpovězte **Ne** a program poběží přímo
z rozbalené složky. Po přihlášení se ale sám nespustí, dokud to nezapnete v nastavení.

**Aktualizace:** novou verzi nainstalujte stejným postupem. Běžící stará verze se sama
ukončí a nastavení zůstane zachováno.

## Ikona v oznamovací oblasti

Ikona reproduktoru je vpravo dole u hodin. Pokud ji nevidíte, klikněte na šipku **^**.
Ikonu můžete myší přetáhnout vedle hodin, aby byla vidět pořád.

- **modrý reproduktor**: hlášení jsou zapnutá,
- **šedý přeškrtnutý reproduktor**: hlášení jsou ztlumená.

Když na ikonu najedete myší, zobrazí se seznam aktuálních portů COM.

**Pravé tlačítko** na ikoně otevře nabídku:

| Položka | Co dělá |
|---|---|
| Hlasová hlášení zapnuta | rychle vypne nebo zapne mluvení |
| Porty COM ▸ | seznam připojených portů; kliknutím se port přečte nahlas |
| Oznámit připojené porty COM | přečte všechny porty, např. „Porty: kom 3, kom 12 a kom 15“ |
| Historie událostí… | seznam posledních hlášení s časem |
| Nastavení… | otevře nastavení (stejně jako dvojklik na ikonu) |
| Ukončit | ukončí program (po dalším přihlášení se zase spustí) |

## Nastavení

Nastavení otevřete dvojklikem na ikonu. Změny se projeví po stisknutí **OK** nebo **Použít**.

### Obecné
- **Jazyk**: jazyk oken i hlášení. Po změně se texty hlášení a hlas přepnou na nový
  jazyk (vlastní upravené texty zůstanou). Když pro jazyk chybí hlas, program nabídne
  jeho doinstalování.
- **Hlasová hlášení zapnuta**: hlavní vypínač mluvení.
- **Spouštět automaticky po přihlášení do Windows**: po instalaci je zapnuto.
- **Po spuštění oznámit připojené porty COM**: hned po startu přečte seznam portů.
- **Zobrazovat text hlášení i v bublině**: kromě hlasu se zobrazí i text u ikony.
- **Co hlásit**:
  - *USB a další zařízení*. Volba *jen zařízení, která mají port COM* vypne hlášení
    myší, klávesnic, flash disků apod.
  - *Bluetooth zařízení*: připojení a odpojení spárovaných zařízení (sluchátka,
    Bluetooth sériové moduly…). Volba *včetně Bluetooth LE* zapne i úsporná zařízení,
    jako jsou hodinky nebo senzory. Ta se ale připojují a odpojují často sama.
  - *Hlásit i odpojení*.
- **Nejvýše hlášení najednou**: když se najednou změní hodně zařízení (třeba po
  připojení dokovací stanice), řekne jen prvních několik a pak „a další 4 zařízení“.

### Hlas
- **Hlas, Rychlost**: výběr hlasu a rychlosti řeči. Volba *automaticky podle jazyka*
  vybere první hlas zvoleného jazyka. Tlačítko *Nastavení řeči Windows…* otevře
  stránku, kde se dají přidat další hlasy.
- **Hlasitost**: 0–200 %. Nad 100 % program zvuk sám zesiluje, aby bylo hlášení slyšet
  i v hlučném prostředí. Při nejvyšších hodnotách může být zvuk mírně zkreslený.
- **Výslovnost portu**: jak se má port vyslovit, `{n}` je číslo portu. Výchozí je
  „kom {n}“, můžete zadat např. „port {n}“.
- **Zkouška hlasu**: napište text a klikněte na *Přehrát*.

### Texty hlášení
Tady můžete upravit, co program říká. `{name}` je název zařízení, `{com}` je port.
Hlášení můžete zkrátit, třeba jen na „Připojen {com}“.

### Filtry a názvy
- **Ignorovaná zařízení**: jedno na řádek. Zařízení, které obsahuje uvedený text v názvu
  nebo v ID, se nehlásí. Řádky začínající `^` se porovnávají se začátkem ID zařízení.
  ID najdete ve *Správci zařízení → Vlastnosti → Podrobnosti → Cesta k instanci zařízení*.
- **Vlastní názvy**: ve tvaru `vzor = název`. Zařízení se pak bude hlásit vaším názvem:
  ```
  VID_1A86&PID_7523 = převodník CH340
  HC-05 = robot
  Sound Blaster = zvuková karta
  ```

Tlačítko **Výchozí texty a filtry** vrátí texty a filtry na původní hodnoty.

## Odinstalace

*Nastavení Windows → Aplikace → Oznámení HW-USB-COM → Odinstalovat.*
Program se ukončí a odstraní. Nakonec se zeptá, jestli má smazat i nastavení.

## Řešení problémů

| Problém | Co udělat |
|---|---|
| Ikona není vidět | klikněte na šipku **^** u hodin |
| Program nemluví | zkontrolujte, že ikona není šedá (ztlumeno), hlasitost Windows a v *Nastavení → Hlas* zkuste *Přehrát* |
| Mluví jiným jazykem / divně | pro zvolený jazyk není nainstalován hlas: *Nastavení → Hlas → Nastavení řeči Windows…* → Přidat hlasy, pak se odhlaste a přihlaste |
| Hlásí zařízení, které nechci | přidejte část jeho názvu do *Filtry a názvy → Ignorovaná zařízení* |
| Zařízení se hlásí nesrozumitelným názvem | nastavte mu *vlastní název* |
| „Aplikace už běží“ | program už je spuštěný, ikona je u hodin |

Záznamy pro hledání chyb jsou ve složce `%APPDATA%\OznameniHW`:
`trace.log` (průběh) a `error.log` (chyby). Nastavení je v souboru `settings.json`.
