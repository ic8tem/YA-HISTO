// YA-HISTO - avvio (Windows, Linux, Mac).
//  --version               versione e termina
//  --autotest <cartella>   prova del motore senza finestra (ADIF di prova, lettura a incrementi, statistiche, cty.dat) e termina
//  --schermate <cartella>  immagini delle finestre con dati di prova (per il wiki e per controllare la grafica) e termina
//  --say-qso-wrk-day, --say-all, --json ...  numeri per script esterni (vedi Riga.cs)
//  --lingua it|en|sl       lingua
using System;
using Avalonia;
using Avalonia.Media;

namespace YaHisto
{
    internal static class Program
    {
        public static bool LinguaDaRiga;

        [STAThread]
        public static int Main(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++) if (args[i] == "--lingua" || args[i] == "--lang") { Lingua.Imposta(args[i + 1]); LinguaDaRiga = true; }
            if (!LinguaDaRiga) Lingua.Imposta(Impostazioni.Carica().Get("lingua", "auto"));
            if (args.Length >= 1 && (args[0] == "--version" || args[0] == "-v")) { Riga.Console_(); Console.WriteLine("YA-HISTO " + AppPaths.Versione); return 0; }
            if (args.Length >= 1 && (args[0] == "--help" || args[0] == "-h"))
            {
                Riga.Console_();
                Console.WriteLine("YA-HISTO " + AppPaths.Versione + Lingua.L(" - contatore QSO e statistiche ADIF (IC8TEM)", " - QSO counter and ADIF statistics (IC8TEM)"));
                Console.WriteLine(Lingua.L(
                    "  --say-qso-wrk-day       QSO della giornata di lavoro (dall'ora scelta nelle impostazioni, ora locale)\n" +
                    "  --say-qso-hour          QSO degli ultimi 60 minuti\n" +
                    "  --say-qso-month         QSO del mese (UTC)\n" +
                    "  --say-qso-year          QSO dell'anno (UTC)\n" +
                    "  --say-qso-total         QSO in tutto\n" +
                    "  --say-all               tutti i valori su una riga (chiave=valore)\n" +
                    "  --json                  tutti i valori in JSON\n" +
                    "     con: --adif <file>   file ADIF da leggere (anche piu' volte; senza: quelli delle impostazioni)\n" +
                    "          --day-start <ora>  inizio della giornata di lavoro, per esempio 7 o 07:00\n" +
                    "  --lingua it|en|sl       lingua del programma\n" +
                    "  --version               versione\n" +
                    "  --autotest <cartella>   prova del motore senza finestra\n" +
                    "  --schermate <cartella>  immagini delle finestre con dati di prova",
                    "  --say-qso-wrk-day       QSOs of the work day (from the hour chosen in Settings, local time)\n" +
                    "  --say-qso-hour          QSOs in the last 60 minutes\n" +
                    "  --say-qso-month         QSOs this month (UTC)\n" +
                    "  --say-qso-year          QSOs this year (UTC)\n" +
                    "  --say-qso-total         QSOs in total\n" +
                    "  --say-all               all values on one line (key=value)\n" +
                    "  --json                  all values as JSON\n" +
                    "    with: --adif <file>   ADIF file to read (repeatable; default: the files in Settings)\n" +
                    "          --day-start <hour>  work day start, e.g. 7 or 07:00\n" +
                    "  --lang it|en|sl         program language\n" +
                    "  --version               version\n" +
                    "  --autotest <folder>     engine test without window\n" +
                    "  --schermate <folder>    window images with test data"));
                Console.WriteLine(Lingua.L(
                    "Strumenti ADIF (l'uscita non sostituisce mai senza copia: se esiste, prima si fa nome.data.bak):\n" +
                    "  --adif-colonne <file>                               campi del file e quanti QSO li usano\n" +
                    "  --adif-pulisci <in> <out> [--profilo minimo|wsjtx|log4om|tutto]   (predefinito: log4om)\n" +
                    "  --adif-togli \"APP_*,QSL_*\" <in> <out>             toglie i campi (anche con *)\n" +
                    "  --adif-tieni \"CALL,BAND,...\" <in> <out>           tiene solo quei campi, in quell'ordine\n" +
                    "  --adif-unisci <out> <in1> <in2> ... [--anche-modo] unisce senza doppioni\n" +
                    "  --adif-aggiungi CAMPO=VALORE <in> <out> [--sovrascrivi]   VALORE =banda, =paese, =zona: calcolato",
                    "ADIF tools (an existing output file is first copied to name.date.bak):\n" +
                    "  --adif-colonne <file>                               fields in the file and how many QSOs use them\n" +
                    "  --adif-pulisci <in> <out> [--profilo minimo|wsjtx|log4om|tutto]   (default: log4om)\n" +
                    "  --adif-togli \"APP_*,QSL_*\" <in> <out>             removes fields (wildcards allowed)\n" +
                    "  --adif-tieni \"CALL,BAND,...\" <in> <out>           keeps only those fields, in that order\n" +
                    "  --adif-unisci <out> <in1> <in2> ... [--anche-modo] merges without duplicates\n" +
                    "  --adif-aggiungi FIELD=VALUE <in> <out> [--sovrascrivi]   VALUE =banda, =paese, =zona: computed"));
                return 0;
            }
            if (args.Length >= 1 && args[0].StartsWith("--adif-")) return Riga.Strumenti(args);
            if (Riga.E(args)) return Riga.Esegui(args);
            if (args.Length >= 2 && args[0] == "--autotest") return Autotest.Esegui(args[1]);
            Librerie.Prepara();
            if (args.Length >= 2 && args[0] == "--schermate") App.CartellaSchermate = args[1];
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return Schermate.Esito;
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .With(new FontManagerOptions { DefaultFamilyName = "fonts:Inter#Inter" })
                .LogToTrace();
    }
}
