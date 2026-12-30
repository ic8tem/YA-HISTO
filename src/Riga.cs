// YA-HISTO - riga di comando per script esterni (idea di IU5HIU Simona): stampa i numeri e termina, senza finestra.
// Legge i file ADIF delle impostazioni (o quelli dati con --adif) e usa l'ora di inizio della giornata di lavoro scelta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace YaHisto
{
    public static class Riga
    {
        public static readonly string[] Comandi = { "--say-qso-wrk-day", "--say-qso-hour", "--say-qso-month", "--say-qso-year", "--say-qso-total", "--say-all", "--json" };

        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);

        /// <summary>Su Windows il programma non ha una console: si aggancia a quella da cui e' stato avviato (se l'uscita non e' gia' rediretta).</summary>
        public static void Console_()
        {
            try
            {
                if (!OperatingSystem.IsWindows() || Console.IsOutputRedirected) return;
                if (AttachConsole(-1))
                {
                    var w = new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true };
                    Console.SetOut(w);
                    Console.WriteLine();
                }
            }
            catch { }
        }

        // ------------------------------------------------------------------ strumenti ADIF (30/12/2026)
        public static int Strumenti(string[] args)
        {
            Console_();
            try
            {
                var opz = args.Where(x => x.StartsWith("--") ).ToList();
                bool conModo = args.Contains("--anche-modo"), sovrascrivi = args.Contains("--sovrascrivi");
                string profilo = "log4om";
                var pos = new List<string>();
                for (int i = 1; i < args.Length; i++)
                {
                    if (args[i] == "--profilo" && i + 1 < args.Length) { profilo = args[++i].ToLowerInvariant(); continue; }
                    if (args[i].StartsWith("--")) continue;
                    pos.Add(args[i]);
                }
                string cmd = args[0];
                Func<int, string> P = k => k < pos.Count ? pos[k] : throw new ArgumentException(Lingua.L("mancano dei file: vedi --help", "missing files: see --help"));
                switch (cmd)
                {
                    case "--adif-colonne":
                    {
                        int nq;
                        var cc = AdifStrumenti.ColonneFile(P(0), out nq);
                        Console.WriteLine(nq + " QSO");
                        foreach (var c in cc)
                            Console.WriteLine(c.nome.PadRight(22) + c.quanti.ToString().PadLeft(8) + "  " + (nq > 0 ? (100.0 * c.quanti / nq).ToString("0", CultureInfo.InvariantCulture) + "%" : "").PadLeft(5) + "  " + (c.esempio.Length > 30 ? c.esempio.Substring(0, 30) + "…" : c.esempio));
                        return 0;
                    }
                    case "--adif-pulisci":
                    {
                        var pr = AdifStrumenti.Profili.FirstOrDefault(x => x.Nome == profilo) ?? throw new ArgumentException(Lingua.L("profilo sconosciuto: minimo, wsjtx, log4om, tutto", "unknown profile: minimo, wsjtx, log4om, tutto"));
                        int nq;
                        var col = AdifStrumenti.Applica(pr, AdifStrumenti.ColonneFile(P(0), out nq).Select(c => c.nome).ToList());
                        return SalvaFlusso(P(0), P(1), col);
                    }
                    case "--adif-togli":
                    case "--adif-tieni":
                    {
                        var schemi = P(0).Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        int nq;
                        var pres = AdifStrumenti.ColonneFile(P(1), out nq).Select(c => c.nome).ToList();
                        var col = cmd == "--adif-togli" ? pres.Where(c => !schemi.Any(x => AdifStrumenti.Corrisponde(c, x))).ToList()
                                                        : schemi.SelectMany(x => pres.Where(c => AdifStrumenti.Corrisponde(c, x))).Distinct().ToList();
                        return SalvaFlusso(P(1), P(2), col);
                    }
                    case "--adif-unisci":
                    {
                        if (pos.Count < 3) throw new ArgumentException(Lingua.L("servono il file di uscita e almeno due file da unire", "an output file and at least two input files are needed"));
                        var el = pos.Skip(1).Select(AdifStrumenti.Leggi).ToList();
                        int dop;
                        var l = AdifStrumenti.Unisci(el, conModo, out dop);
                        Console.WriteLine(Lingua.L("letti ", "read ") + el.Sum(x => x.Count) + Lingua.L(" QSO, doppioni scartati ", " QSOs, duplicates dropped ") + dop);
                        return Salva(P(0), l, AdifStrumenti.Colonne(l).Select(c => c.nome).ToList());
                    }
                    case "--adif-aggiungi":
                    {
                        string[] kv = P(0).Split(new[] { '=' }, 2);
                        if (kv.Length != 2) throw new ArgumentException("CAMPO=VALORE");
                        var l = AdifStrumenti.Leggi(P(1));
                        Cty cty = null;
                        if (kv[1].StartsWith("=")) foreach (string c in Cty.PercorsiNoti()) { try { if (File.Exists(c)) { cty = Cty.Carica(c); break; } } catch { } }
                        int n = AdifStrumenti.AggiungiColonna(l, kv[0], kv[1], !sovrascrivi, cty);
                        Console.WriteLine(kv[0].ToUpperInvariant() + Lingua.L(": scritto in ", ": written in ") + n + " QSO");
                        var col = AdifStrumenti.Colonne(l).Select(c => c.nome).ToList();
                        return Salva(P(2), l, col);
                    }
                }
                Console.Error.WriteLine(Lingua.L("comando sconosciuto: vedi --help", "unknown command: see --help"));
                return 2;
            }
            catch (Exception ex) { Console.Error.WriteLine("YA-HISTO: " + ex.Message); return 1; }
        }

        static int SalvaFlusso(string ingresso, string uscita, List<string> col)
        {
            string copia;
            int n = AdifStrumenti.ScriviFiltrato(ingresso, uscita, col, out copia);
            Console.WriteLine(Lingua.L("scritto ", "written ") + uscita + ": " + n + " QSO, " + col.Count + Lingua.L(" colonne", " columns"));
            if (copia != null) Console.WriteLine(Lingua.L("il file c'era gia': copia in ", "the file already existed: copy in ") + copia);
            if (AdifStrumenti.SembraLogWsjtx(uscita)) Console.WriteLine(Lingua.L("se WSJT-X, JTDX, MSHV o NBMODES sono aperti, chiudili e riaprili per rileggere il log", "if WSJT-X, JTDX, MSHV or NBMODES are open, restart them to reload the log"));
            return 0;
        }

        static int Salva(string uscita, List<RecordAdif> l, List<string> col)
        {
            string copia = AdifStrumenti.Scrivi(uscita, l, col);
            Console.WriteLine(Lingua.L("scritto ", "written ") + uscita + ": " + l.Count + " QSO, " + col.Count + Lingua.L(" colonne", " columns"));
            if (copia != null) Console.WriteLine(Lingua.L("il file c'era gia': copia in ", "the file already existed: copy in ") + copia);
            if (AdifStrumenti.SembraLogWsjtx(uscita)) Console.WriteLine(Lingua.L("se WSJT-X, JTDX, MSHV o NBMODES sono aperti, chiudili e riaprili per rileggere il log", "if WSJT-X, JTDX, MSHV or NBMODES are open, restart them to reload the log"));
            return 0;
        }

        public static bool E(string[] args)
        {
            foreach (string a in args) if (Array.IndexOf(Comandi, a) >= 0) return true;
            return false;
        }

        public static int Esegui(string[] args)
        {
            Console_();
            try
            {
                var imp = Impostazioni.Carica();
                Giornata.Ora = Math.Max(0, Math.Min(23, (int)imp.GetD("inizio_giornata", 7)));
                var file = new List<string>();
                int? ora = null;
                for (int i = 0; i < args.Length; i++)
                {
                    if (args[i] == "--adif" && i + 1 < args.Length) file.Add(args[++i]);
                    else if (args[i] == "--day-start" && i + 1 < args.Length) { int h; if (int.TryParse(args[++i].Split(':')[0], out h) && h >= 0 && h < 24) ora = h; }
                }
                if (ora.HasValue) Giornata.Ora = ora.Value;
                if (file.Count == 0) file = imp.Get("file_adif", null) == null ? Archivio.CercaFileNoti() : imp.FileAdif;
                var a = new Archivio(imp);
                a.ImpostaFile(file);
                a.Aggiorna();
                var now = DateTime.UtcNow;
                var o = Statistiche.CalcolaOggi(a.Tutti, now);
                var u = a.Tutti.Count > 0 ? a.Tutti[a.Tutti.Count - 1] : null;
                foreach (string c in args)
                {
                    switch (c)
                    {
                        case "--say-qso-wrk-day": Console.WriteLine(o.Qso); break;
                        case "--say-qso-hour": Console.WriteLine(o.UltimaOra); break;
                        case "--say-qso-month": Console.WriteLine(o.Mese); break;
                        case "--say-qso-year": Console.WriteLine(o.Anno); break;
                        case "--say-qso-total": Console.WriteLine(o.Totale); break;
                        case "--say-all":
                            Console.WriteLine("wrkday=" + o.Qso + " hour=" + o.UltimaOra + " peak=" + o.Picco60 + " rate=" + o.Media.ToString("0.0", CultureInfo.InvariantCulture) +
                                              " month=" + o.Mese + " year=" + o.Anno + " total=" + o.Totale + " last=" + (u != null ? u.Call : "-"));
                            break;
                        case "--json": Console.WriteLine(Json(o, u, now)); break;
                    }
                }
                foreach (var s in a.Sorgenti) if (!s.Presente) Console.Error.WriteLine("YA-HISTO: " + s.Percorso + ": " + s.Errore);
                if (a.Sorgenti.Count == 0) Console.Error.WriteLine(Lingua.L("YA-HISTO: nessun file ADIF (impostazioni vuote; usa --adif <file>)", "YA-HISTO: no ADIF file (empty settings; use --adif <file>)"));
                return 0;
            }
            catch (Exception ex) { Console.Error.WriteLine("YA-HISTO: " + ex.Message); return 1; }
        }

        static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

        static string Json(Oggi o, Qso u, DateTime now)
        {
            var inizio = Giornata.Inizio(now);
            var sb = new StringBuilder("{");
            sb.Append("\"version\":" + Q(AppPaths.Versione));
            sb.Append(",\"utc\":" + Q(now.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)));
            sb.Append(",\"workday_start_utc\":" + Q(inizio.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)));
            sb.Append(",\"workday_start_local\":" + Q(Giornata.Dalle));
            sb.Append(",\"wrkday\":" + o.Qso + ",\"hour\":" + o.UltimaOra + ",\"peak60\":" + o.Picco60);
            sb.Append(",\"rate\":" + o.Media.ToString("0.0", CultureInfo.InvariantCulture) + ",\"on_air_min\":" + Math.Round(o.MinutiInAria).ToString(CultureInfo.InvariantCulture));
            sb.Append(",\"month\":" + o.Mese + ",\"year\":" + o.Anno + ",\"total\":" + o.Totale);
            if (u != null)
                sb.Append(",\"last\":{\"call\":" + Q(u.Call) + ",\"band\":" + Q(u.Band) + ",\"mode\":" + Q(u.Mode) + ",\"grid\":" + Q(u.Grid) +
                          ",\"utc\":" + Q(u.Utc.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture)) + "}");
            sb.Append("}");
            return sb.ToString();
        }
    }
}
