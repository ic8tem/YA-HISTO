**YA-HISTO @VER@** - contatore QSO e statistiche dai file ADIF (WSJT-X), a cura di Costantino IC8TEM.

**Novità della 0.6.1** / *What's new*:
- **Strumenti ADIF molto più leggeri sui log grandi**: provati con un log "alla Log4OM" da 126.000 QSO, 129 colonne e 298 MB. `--adif-pulisci`, `--adif-togli` e `--adif-tieni` ora lavorano a flusso, un QSO alla volta; l'unione e la scheda Strumenti leggono il file a pezzi e conservano i nomi dei campi una volta sola; anche i log sotto controllo si leggono a pezzi di 8 MB. *Much lower memory use on large logs.*
- Striscia orizzontale: il grafico delle ultime 12 ore non copre più il testo quando la scheda è stretta e, senza QSO, non disegna una riga piatta; note più corte ("in attesa", "+5 ultima ora"). Segnalato da IU5HIU Simona. *Strip: sparkline no longer overlaps the text.*

**Dalla 0.6.0**:
- **Strumenti ADIF**, nuova scheda delle statistiche (richiesta di IC8TEM): unisce più file ADIF senza doppioni e in ordine di tempo; elenca le colonne con quanti QSO le usano e permette di toglierle, rimetterle e riordinarle; aggiunge colonne con un valore fisso (per esempio MY_GRIDSQUARE) o calcolate (BAND dalla frequenza, COUNTRY e CQZ da cty.dat), anche solo dove mancano. Salva sempre in un file nuovo; se il file esiste ne fa prima una copia .bak, e per `wsjtx_log.adi` chiede di chiudere WSJT-X. *ADIF tools: merge, remove/add/reorder columns.*
- **Profili pronti**: "Minimo WSJT-X/JTDX" (solo i campi che leggono davvero WSJT-X, JTDX e NBMODES, verificati nel loro codice), "Come lo scrive WSJT-X", "Togli Log4OM" (via i campi APP_ e quelli di QSL, LoTW, eQSL, Club Log, QRZ), "Tieni tutto". *Ready-made profiles.*
- **Da riga di comando**: `--adif-colonne`, `--adif-pulisci <in> <out> --profilo minimo|wsjtx|log4om`, `--adif-togli "APP_*,QSL_*"`, `--adif-tieni`, `--adif-unisci`, `--adif-aggiungi CAMPO=VALORE`. *Command line ADIF tools.*

**Dalla 0.5.2**:
- Nomi più chiari nella scheda Bande, che ora si chiama **Bande e locatori**: "Locatori (JN70)" al posto di "Quadrati" e "Campi (JN)", cioè le prime due lettere del locatore. Osservazione di IU5HIU Simona. *Clearer names: "Grids (JN70)" and "Fields (JN)".*
- Tabelle con colonne di larghezza diversa: "Ultimo nuovo" e "ODX con" non si tagliano più; se una cella resta tagliata (finestra stretta) il testo intero compare passandoci sopra col mouse. Segnalato da IU5HIU Simona. *Wider columns where needed; full text on hover.*

**Dalla 0.5.1**:
- Pulsanti **GitHub** (la pagina del programma) e **Ko-fi** nella finestra principale. *GitHub and Ko-fi buttons in the main window.*

**Novità della 0.4.1** / *What's new*:
- **Sloveno** (Slovenščina), terza lingua dopo italiano e inglese: automatica dal sistema, oppure nelle Impostazioni o con `--lingua sl`. *Slovenian language.*

**Dalla 0.5.0**:
- **Media DX per banda**: media delle distanze dei soli QSO oltre la soglia "media + 2/3 della media" (almeno 5 QSO); passando il mouse si vedono soglia e numero di QSO. Anche nelle schede colorate e nel CSV. Idea di IC8TEM. *DX average per band.*
- **Striscia orizzontale adattabile**: non esce più dallo schermo, anche su Linux col ridimensionamento al 125–150%; si allarga e si stringe col mouse e, se manca spazio, nasconde prima "Media ore op." e poi "Anno". "picco 23" non si taglia più. Segnalato da IU5HIU Simona. *Horizontal strip fits the screen and can be resized.*
- Tendine Anno e Banda leggibili al passaggio del mouse.

**Dalla 0.4.0**:
- **Distanza media per banda**: nuova colonna nella scheda Bande (solo QSO con locatore valido); passando il mouse si vede anche la mediana, che risente meno dei pochi QSO DX. Anche nelle schede colorate e nel CSV. *Average (and median) distance per band.*
- **Dati provvisori dell'anno in corso tra parentesi**: mese migliore, giorno record, anno migliore, mese migliore in media se è il mese in corso; nella tabella degli anni "2026 (in corso)", nella mappa di calore il bordo del mese migliore dell'anno in corso è tratteggiato. *Records of the current year shown as provisional.*

**Dalla 0.3.0**:
- **Locatori sbagliati scartati**: se il locatore nel log è incompatibile con il nominativo (troppo lontano dal paese indicato da cty.dat, oppure RR73 finito nel log al posto del locatore), il QSO conta lo stesso ma il locatore non entra in quadrati, ODX e stima delle zone. Nella scheda Bande c'è l'elenco dei QSO da correggere. Idea di IU5HIU Simona (IK2JUG in AK92 dava un ODX di 13.719 km in 2 m). *Locators incompatible with the callsign are discarded.*
- **Finestrina orizzontale**: con la pillola ⇆ in testata (o nelle Impostazioni) la finestrina diventa una striscia bassa da mettere sopra o sotto lo schermo; ⇅ la riporta verticale. Idea di IU5HIU Simona. *Horizontal strip layout.*

**Dalla 0.2.0**:
- **Giornata di lavoro**: la giornata comincia all'ora scelta in ora locale (predefinita 07:00), così chi opera dalle 7 fino alle 2 di notte ha tutti i QSO nella stessa giornata. Valgono per la giornata di lavoro i QSO di oggi, il picco, il tempo in aria e il giorno record; mesi e anni restano solari. Idea di IC8TEM. *Work day starting at a chosen local hour.*
- **Italiano e inglese**: lingua automatica dal sistema, oppure scelta nelle Impostazioni o con `--lingua it|en`. Idea di IU5HIU Simona. *Italian and English.*
- **Riga di comando per script** (idea di IU5HIU Simona): `--say-qso-wrk-day`, `--say-qso-hour`, `--say-qso-month`, `--say-qso-year`, `--say-qso-total`, `--say-all`, `--json`, con `--adif <file>` e `--day-start <ora>`; stampano i numeri e chiudono senza aprire la finestra. `--help` per l'elenco. *Command line output for scripts.*

**Dalla 0.1.0**: finestrina con QSO della giornata, rate 60 min, media sulle ore operate, mese, anno e ultimo QSO; statistiche per mesi e anni, mappa di calore, bande e quadrati, DX Marathon con cty.dat; filtri per anno e banda, CSV, più file ADIF senza doppioni.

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
