// YA-HISTO - riga di comando per script esterni (idea di IU5HIU Simona): stampa i numeri e termina, senza finestra.
// Legge i file ADIF delle impostazioni (o quelli dati con --adif) e usa l'ora di inizio della giornata di lavoro scelta.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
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
