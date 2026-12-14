// YA-HISTO - log di prova (sempre uguale) per l'autotest e per le schermate: 2019-2026, 2 m, 6 m, 70 cm e 4 m da JN70CN,
// con una sessione "oggi" (14/12/2026) fino alle 16:41 UTC.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace YaHisto
{
    public static class Prova
    {
        public static readonly DateTime Adesso = new DateTime(2026, 12, 14, 16, 45, 0, DateTimeKind.Utc);

        public sealed class R { public DateTime T; public string Call, Grid, Band, Mode; public double F; }

        // modello del nominativo (# cifra, @ lettera), quadrati possibili, peso, bande
        static readonly (string m, string[] g, int p, string b)[] Paesi =
        {
            ("I#@@@", new[]{"JN61","JN63","JN70","JN71","JN72","JN80","JN81","JN45","JN54"}, 30, "2m 70cm 6m 4m"),
            ("IK#@@@", new[]{"JN61","JN70","JN71","JN80","JN52","JN44","JN65"}, 18, "2m 70cm 6m"),
            ("IT9@@@", new[]{"JM67","JM68","JM77","JM78"}, 5, "2m 70cm 6m"),
            ("IS0@@@", new[]{"JM49","JN40","JN41"}, 3, "2m 70cm 6m"),
            ("9A#@@", new[]{"JN75","JN85","JN86","JN95"}, 8, "2m 70cm 6m"),
            ("S5#@@", new[]{"JN75","JN76","JN65"}, 5, "2m 70cm 6m"),
            ("OK#@@", new[]{"JO60","JO70","JN79","JN89","JN69"}, 7, "2m 70cm 6m"),
            ("OM#@@", new[]{"JN88","JN98","JN99","KN08"}, 4, "2m 70cm 6m"),
            ("HA#@@", new[]{"JN97","JN96","KN07","JN87"}, 6, "2m 70cm 6m"),
            ("YU#@@", new[]{"KN04","KN05","JN94","KN03"}, 4, "2m 70cm 6m"),
            ("LZ#@@", new[]{"KN12","KN22","KN32","KN13"}, 3, "2m 6m"),
            ("SV#@@@", new[]{"KM17","KM18","KM28","KM07","KM46"}, 5, "2m 70cm 6m"),
            ("DL#@@@", new[]{"JN48","JN58","JO50","JO31","JO62","JN49"}, 7, "2m 70cm 6m"),
            ("F#@@@", new[]{"JN03","JN23","JN33","IN97","JN18"}, 5, "2m 6m"),
            ("EA#@@@", new[]{"IN80","IM76","JN11","IM98","JM08"}, 4, "2m 6m"),
            ("CT#@@@", new[]{"IM58","IN51"}, 2, "6m"),
            ("G#@@@", new[]{"IO91","IO83","JO01"}, 3, "6m 2m"),
            ("SP#@@@", new[]{"JO82","KO02","JO90","KN09"}, 4, "2m 6m"),
            ("OE#@@@", new[]{"JN77","JN78","JN67"}, 3, "2m 70cm"),
            ("HB9@@@", new[]{"JN36","JN47","JN46"}, 2, "2m 6m"),
            ("YO#@@@", new[]{"KN34","KN15","KN25","KN44"}, 3, "2m 6m"),
            ("ER#@@", new[]{"KN46","KN47"}, 1, "2m 6m"),
            ("Z3#@@", new[]{"KN01","KN11"}, 1, "2m 6m"),
            ("4O#@@", new[]{"JN92","JN91"}, 1, "2m 6m"),
            ("ZA#@@", new[]{"JN91","KN00"}, 1, "2m 6m"),
            ("9H#@@", new[]{"JM75"}, 2, "2m 70cm 6m"),
            ("TA#@@@", new[]{"KN41","KM69","KM48"}, 1, "2m 6m"),
            ("5B4@@", new[]{"KM64"}, 1, "6m 2m"),
            ("4X#@@", new[]{"KM72"}, 1, "6m"),
            ("SU#@@", new[]{"KM50"}, 1, "6m"),
            ("CN8@@", new[]{"IM63","IM64"}, 1, "6m"),
            ("EA8@@@", new[]{"IL18","IL28"}, 1, "6m"),
            ("K#@@", new[]{"FN42","FN31","EM79","EL98","DM79","CN87"}, 2, "6m"),
            ("VE#@@", new[]{"FN25","FN35","EN82","DO21"}, 1, "6m"),
            ("PY#@@", new[]{"GG66","GG87"}, 1, "6m"),
            ("LU#@@", new[]{"GF05","FF97"}, 1, "6m"),
            ("JA#@@@", new[]{"PM95","QM05","PM74"}, 1, "6m"),
            ("ZS#@@", new[]{"KG33","KF05"}, 1, "6m"),
            ("VK#@@", new[]{"QF56","QG62","OF78"}, 1, "6m"),
            ("OH#@@@", new[]{"KP20","KP11"}, 1, "6m 2m"),
            ("LA#@@", new[]{"JO59","JP99"}, 1, "6m"),
        };

        static readonly int[] Stagione = { 55, 50, 62, 70, 90, 110, 118, 105, 72, 66, 54, 58 };   // QSO al mese "tipici" (x5 ~ anno)

        public static List<R> Genera()
        {
            var rnd = new Random(14);
            var l = new List<R>();
            int pesoTot = 0; foreach (var p in Paesi) pesoTot += p.p;
            var fino = Adesso.Date;
            for (var d = new DateTime(2019, 3, 1); d < fino; d = d.AddDays(1))
            {
                double crescita = 0.25 + (d.Year - 2019) * 0.07;
                double media = Stagione[d.Month - 1] * crescita * 12 / 30.0;
                int n = (int)Math.Max(0, Math.Round(media * (0.2 + rnd.NextDouble() * 1.6) * (rnd.NextDouble() < 0.18 ? 0 : 1.2)));
                if (d == new DateTime(2026, 8, 13)) n = 412;
                for (int i = 0; i < n; i++) l.Add(Uno(rnd, d.AddMinutes(rnd.Next(5 * 60, 23 * 60)), pesoTot, d.Month));
            }
            // oggi: sessioni 07:50-10:30 e 13:30-16:41
            var oggi = new List<DateTime>();
            for (int i = 0; i < 20; i++) oggi.Add(fino.AddMinutes(470 + i * 8 + rnd.Next(0, 6)));
            for (int i = 0; i < 26; i++) oggi.Add(fino.AddMinutes(810 + i * 7 + rnd.Next(0, 5)));
            oggi.Sort();
            foreach (var t in oggi) l.Add(Uno(rnd, t, pesoTot, 12, "2m"));
            l.Add(new R { T = fino.AddMinutes(16 * 60 + 41), Call = "OK1KT", Grid = "JO70", Band = "2m", Mode = "FT8", F = 144.174 });
            // locatori sbagliati da scartare (IK2JUG in AK92 e' il caso visto da IU5HIU Simona)
            l.Add(new R { T = new DateTime(2026, 9, 2, 18, 12, 0), Call = "IK2JUG", Grid = "AK92", Band = "2m", Mode = "FT8", F = 144.174 });
            l.Add(new R { T = new DateTime(2026, 7, 18, 9, 40, 0), Call = "9A2AB", Grid = "RR73", Band = "2m", Mode = "FT8", F = 144.174 });
            l.Add(new R { T = new DateTime(2025, 5, 4, 15, 3, 0), Call = "SV1ABC", Grid = "FN42", Band = "6m", Mode = "FT8", F = 50.313 });
            l.Sort((a, b) => a.T.CompareTo(b.T));
            return l;
        }

        static R Uno(Random rnd, DateTime t, int pesoTot, int mese, string banda = null)
        {
            (string m, string[] g, int p, string b) x = Paesi[0];
            string b0 = banda;
            for (int tent = 0; tent < 20; tent++)
            {
                int k = rnd.Next(pesoTot);
                foreach (var p in Paesi) { if (k < p.p) { x = p; break; } k -= p.p; }
                if (b0 == null)
                {
                    double r = rnd.NextDouble();
                    bool estate = mese >= 5 && mese <= 8;
                    b0 = r < (estate ? 0.42 : 0.06) ? "6m" : r < 0.83 ? "2m" : r < 0.97 ? "70cm" : "4m";
                }
                if (x.b.Contains(b0)) break;
                if (banda == null && tent > 10) { b0 = x.b.Split(' ')[0]; break; }
            }
            // niente prefissi di isole e territori a parte (EA8 Canarie, CT3 Madeira, VK9...): avrebbero il locatore del paese principale
            string[] aParte = { "EA6", "EA8", "EA9", "CT3", "CT8", "CT9", "VK9", "VK0", "ZS7", "ZS8", "ZS9", "SV5", "SV9", "OH0", "LA0", "JA0", "VE0" };
            StringBuilder sb;
            do
            {
                sb = new StringBuilder();
                foreach (char c in x.m) sb.Append(c == '#' ? (char)('0' + rnd.Next(1, 10)) : c == '@' ? (char)('A' + rnd.Next(26)) : c);
            } while (x.m.Contains("#") && (Array.Exists(aParte, p => sb.ToString().StartsWith(p)) || (sb.ToString().StartsWith("LU") && sb.Length > 3 && sb[3] == 'Z')));   // LU#Z: Antartide argentina
            string mode = b0 == "2m" && rnd.NextDouble() < 0.12 ? "MSK144" : b0 == "70cm" && rnd.NextDouble() < 0.3 ? "Q65" : rnd.NextDouble() < 0.07 ? "CW" : rnd.NextDouble() < 0.15 ? "FT4" : "FT8";
            double f = b0 == "2m" ? 144.174 : b0 == "6m" ? 50.313 : b0 == "70cm" ? 432.174 : 70.154;
            return new R { T = t, Call = sb.ToString(), Grid = x.g[rnd.Next(x.g.Length)], Band = b0, Mode = mode, F = f };
        }

        static string Campo(string n, string v) => "<" + n + ":" + Encoding.UTF8.GetByteCount(v) + ">" + v + " ";

        public static string Record(R r)
        {
            var sb = new StringBuilder();
            sb.Append(Campo("call", r.Call)).Append(Campo("gridsquare", r.Grid)).Append(Campo("mode", r.Mode == "FT4" ? "MFSK" : r.Mode));
            if (r.Mode == "FT4") sb.Append(Campo("submode", "FT4"));
            sb.Append(Campo("rst_sent", "-10")).Append(Campo("rst_rcvd", "-12"));
            sb.Append(Campo("qso_date", r.T.ToString("yyyyMMdd", CultureInfo.InvariantCulture))).Append(Campo("time_on", r.T.ToString("HHmmss", CultureInfo.InvariantCulture)));
            sb.Append(Campo("qso_date_off", r.T.ToString("yyyyMMdd", CultureInfo.InvariantCulture))).Append(Campo("time_off", r.T.AddMinutes(1).ToString("HHmmss", CultureInfo.InvariantCulture)));
            sb.Append(Campo("band", r.Band)).Append(Campo("freq", r.F.ToString("0.000000", CultureInfo.InvariantCulture)));
            sb.Append(Campo("station_callsign", "IC8TEM")).Append(Campo("my_gridsquare", "JN70CN"));
            sb.Append("<eor>\n");
            return sb.ToString();
        }

        public const string Intestazione = "WSJT-X ADIF Export<eoh>\n";

        public static void Scrivi(string percorso, List<R> l, int quanti)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(percorso));
            var sb = new StringBuilder(Intestazione);
            for (int i = 0; i < quanti && i < l.Count; i++) sb.Append(Record(l[i]));
            File.WriteAllText(percorso, sb.ToString(), new UTF8Encoding(false));
        }
    }
}
