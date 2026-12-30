# YA-HISTO

**Contatore QSO e statistiche dai file ADIF (WSJT-X)** per Windows, Linux e Mac, a cura di Costantino IC8TEM.

- Finestrina sempre aggiornata: legge solo i QSO aggiunti in coda a `wsjtx_log.adi`; QSO di oggi, QSO/ora, mese, anno, ultimo QSO.
- Statistiche: mesi e anni (istogramma, mese migliore dell'anno e in media, giorno record, progressivo), mappa di calore,
  bande e locatori, DX Marathon (paesi + zone CQ dell'anno).
- Più file insieme senza doppioni, filtri per anno e banda, esportazione CSV.
- Strumenti ADIF: unisci più file senza doppioni, togli/aggiungi/riordina colonne, profili "Minimo WSJT-X/JTDX" e "Togli Log4OM", anche da riga di comando (`--adif-pulisci log4om.adi pulito.adi`).
- Giornata di lavoro che comincia all'ora che vuoi (ora locale, predefinita 07:00).
- Italiano, inglese e sloveno.
- Finestrina verticale o striscia orizzontale.
- Locatori incompatibili con il nominativo scartati dai conteggi e dall'ODX, con l'elenco da correggere.
- Numeri per script esterni: `YA-HISTO --say-qso-wrk-day`, `--say-all`, `--json` (elenco con `--help`).

<p><img src="docs/schermate/01-principale.png" width="260" align="top"> <img src="docs/schermate/02-mesi-e-anni.png" width="560" align="top"></p>
<p><img src="docs/schermate/07-orizzontale.png" width="840"></p>
<p><img src="docs/schermate/03-mappa-di-calore.png" width="410"> <img src="docs/schermate/05-dx-marathon.png" width="410"></p>

Scarica l'ultima versione da [Releases](https://github.com/ic8tem/YA-HISTO/releases): ogni pacchetto ha il suo `.sha256`
e l'elenco completo è in `SHA256SUMS.txt`.

*QSO counter and ADIF statistics (WSJT-X log): QSO/hour, months and years, bands and grid squares, CQ DX Marathon.*

## Grazie
- IU5HIU Simona: versione inglese, parametri per script, striscia orizzontale, controllo dei locatori, distanza media per banda, dati provvisori dell'anno in corso

## Riconoscimenti
- cty.dat di Jim Reisert AD1C ([country-files.com](https://www.country-files.com))
- [Avalonia UI](https://avaloniaui.net) (MIT), carattere Inter (SIL OFL)

Licenza: GPL-3.0-or-later.
