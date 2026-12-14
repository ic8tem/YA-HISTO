**YA-HISTO @VER@** - contatore QSO e statistiche dai file ADIF (WSJT-X), a cura di Costantino IC8TEM.

**Prima versione (0.1.0)**:
- **Finestrina sempre aggiornata**: legge solo i QSO aggiunti in coda a `wsjtx_log.adi` (e agli altri file scelti); QSO di oggi con l'andamento delle ultime 12 ore, rate degli ultimi 60 minuti e picco del giorno, media sulle ore operate, mese e anno, ultimo QSO con banda, locatore, modo e distanza.
- **Mesi e anni**: istogramma dell'anno con l'anno prima e la media di ogni mese su tutti gli anni; mese migliore dell'anno e in media, giorno record, progressivo sull'anno prima alla stessa data; tabella degli anni.
- **Mappa di calore** mesi × anni con il mese migliore di ogni anno.
- **Bande e quadrati**: QSO, quadrati, campi, quadrati nuovi dell'anno, ultimo nuovo e ODX per banda.
- **DX Marathon**: paesi (cty.dat di AD1C) + zone CQ dell'anno, punteggio progressivo mese per mese, zone mancanti, elenco dei paesi in ordine di arrivo. Le zone dei paesi su più zone (W, VE, VK, UA9, BY) si stimano dal locatore e sono segnate.
- Filtri per anno e banda, esportazione CSV, più file insieme senza doppioni, ricerca automatica dei log di WSJT-X e JTDX.

**Download**

| Sistema | File |
|---|---|
| Windows 10/11 (64 bit) | `YA-HISTO-@VER@-windows-x64-setup.exe` oppure `-windows-x64-portatile.zip` |
| Windows 7/8 | `YA-HISTO-@VER@-windows7-x64-setup.exe` (32 bit: `-windows7-x86-setup.exe`) |
| Linux Debian/Ubuntu/Mint | `ya-histo_@VER@_amd64.deb` |
| Linux Fedora/openSUSE | `ya-histo-@VER@.x86_64.rpm` |
| Linux, qualunque distribuzione | `YA-HISTO-@VER@-x86_64.AppImage` oppure `-linux-x64.tar.gz` |
| Raspberry Pi | `YA-HISTO-@VER@-raspberry-pi-64bit.tar.gz` (o `-32bit`) |
| Mac Apple Silicon / Intel | `YA-HISTO-@VER@-mac-apple-silicon.dmg` / `-mac-intel.dmg` |

Ogni file ha il suo `.sha256`; l'elenco completo è in `SHA256SUMS.txt`.
Su Mac il programma non è firmato da Apple: al primo avvio tasto destro su YA-HISTO.app > Apri.
