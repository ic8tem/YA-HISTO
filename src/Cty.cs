// YA-HISTO - paese e zona CQ dal nominativo con cty.dat di AD1C (www.country-files.com).
// Le entita' con l'asterisco (*IG9, *IT9, *GM/s, *JW/b, *TA1, *4U1V) sono quelle WAE/non DXCC che il DX Marathon conta a parte.
// Zone CQ: dal campo CQZ del file se c'e'; altrimenti da cty.dat (anche le zone scritte per i singoli nominativi o prefissi);
// per i paesi su piu' zone senza indicazione precisa la zona si stima dal locatore ed e' segnata come "stimata".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace YaHisto
{
    public sealed class CtyEntity
    {
        public string Nome;
        public string Prefisso;     // prefisso principale (con * per le entita' non DXCC)
        public int Cq;
        public string Continente;
        public double Lat, Lon;     // centro del paese (cty.dat ha la longitudine positiva a ovest: qui e' gia' girata, est positiva)
        public bool NonDxcc => Prefisso.StartsWith("*");
        public override string ToString() => Nome;
    }

    public sealed class Cty
    {
        sealed class Voce { public CtyEntity E; public int Cq; public double Lat, Lon; }

        readonly Dictionary<string, Voce> esatti = new Dictionary<string, Voce>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, Voce> prefissi = new Dictionary<string, Voce>(StringComparer.OrdinalIgnoreCase);
        public readonly List<CtyEntity> Entita = new List<CtyEntity>();
        public string Percorso = "";
        public DateTime Data;
        int maxPref = 1;

        // paesi su piu' zone CQ: la zona si stima dal locatore quando cty.dat non la da' per il singolo prefisso
        static readonly HashSet<string> MultiZona = new HashSet<string> { "K", "VE", "VK", "UA9", "BY" };

        public static Cty Carica(string percorso)
        {
            var c = new Cty { Percorso = percorso };
            try { c.Data = File.GetLastWriteTime(percorso); } catch { }
            string testo = File.ReadAllText(percorso);
            c.Analizza(testo);
            return c;
        }

        void Analizza(string testo)
        {
            // ogni entita': intestazione con 8 campi separati da ':' e poi i prefissi separati da virgole fino al ';'
            int i = 0;
            while (i < testo.Length)
            {
                int[] due = new int[8];
                int p = i, k = 0;
                while (k < 8 && p < testo.Length)
                {
                    int c = testo.IndexOf(':', p);
                    if (c < 0) { p = testo.Length; break; }
                    due[k++] = c; p = c + 1;
                }
                if (k < 8) break;
                string[] f = new string[8];
                int da = i;
                for (int j = 0; j < 8; j++) { f[j] = testo.Substring(da, due[j] - da).Trim(); da = due[j] + 1; }
                int fine = testo.IndexOf(';', da);
                if (fine < 0) break;
                string lista = testo.Substring(da, fine - da);
                i = fine + 1;
                int cq; int.TryParse(f[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out cq);
                double la, lo;
                double.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out la);
                double.TryParse(f[5], NumberStyles.Float, CultureInfo.InvariantCulture, out lo);
                var e = new CtyEntity { Nome = f[0], Cq = cq, Continente = f[3], Prefisso = f[7], Lat = la, Lon = -lo };
                Entita.Add(e);
                foreach (string grezzo in lista.Split(','))
                {
                    string s = grezzo.Trim();
                    if (s.Length == 0) continue;
                    bool esatto = s.StartsWith("=");
                    if (esatto) s = s.Substring(1);
                    int zona = cq; double vla = e.Lat, vlo = e.Lon;
                    string pulito = Modificatori(s, ref zona, ref vla, ref vlo);
                    if (pulito.Length == 0) continue;
                    var v = new Voce { E = e, Cq = zona, Lat = vla, Lon = vlo };
                    if (esatto) esatti[pulito] = v;
                    else { prefissi[pulito] = v; if (pulito.Length > maxPref) maxPref = pulito.Length; }
                }
            }
        }

        static string Modificatori(string s, ref int zona, ref double lat, ref double lon)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char ch = s[i];
                char chiude = ch == '(' ? ')' : ch == '[' ? ']' : ch == '<' ? '>' : ch == '{' ? '}' : ch == '~' ? '~' : '\0';
                if (chiude != '\0')
                {
                    int j = s.IndexOf(chiude, i + 1);
                    if (j < 0) break;
                    if (ch == '<')
                    {
                        var ll = s.Substring(i + 1, j - i - 1).Split('/');
                        double x, y;
                        if (ll.Length == 2 && double.TryParse(ll[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x) && double.TryParse(ll[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) { lat = x; lon = -y; }
                    }
                    if (ch == '(')
                    {
                        int z; if (int.TryParse(s.Substring(i + 1, j - i - 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out z)) zona = z;
                    }
                    i = j; continue;
                }
                sb.Append(ch);
            }
            return sb.ToString();
        }

        static readonly HashSet<string> Suffissi = new HashSet<string> { "P", "M", "MM", "AM", "QRP", "A", "B", "R", "T", "LH", "J", "X" };

        /// <summary>Cerca paese e zona CQ (dal solo nominativo). Restituisce null se non trovato.</summary>
        public CtyEntity Cerca(string call, out int zona, out bool precisa) { double a, b; return Cerca(call, out zona, out precisa, out a, out b); }

        public CtyEntity Cerca(string call, out int zona, out bool precisa, out double lat, out double lon)
        {
            zona = 0; precisa = false; lat = lon = 0;
            if (string.IsNullOrWhiteSpace(call)) return null;
            string c = call.Trim().ToUpperInvariant();
            Voce v;
            if (esatti.TryGetValue(c, out v)) { zona = v.Cq; precisa = true; lat = v.Lat; lon = v.Lon; return v.E; }
            string pref = c;
            if (c.Contains("/"))
            {
                var parti = new List<string>();
                foreach (string x in c.Split('/')) if (x.Length > 0 && !Suffissi.Contains(x) && !(x.Length == 1 && char.IsDigit(x[0]))) parti.Add(x);
                if (parti.Count == 0) return null;
                if (parti.Count == 1) pref = parti[0];
                else
                {
                    // il pezzo piu' corto e' il prefisso (DL/IC8TEM, IC8TEM/DL); a parita' il primo
                    pref = parti[0].Length <= parti[1].Length ? parti[0] : parti[1];
                    if (esatti.TryGetValue(parti[0] + "/" + parti[1], out v)) { zona = v.Cq; precisa = true; lat = v.Lat; lon = v.Lon; return v.E; }
                }
                if (esatti.TryGetValue(pref, out v)) { zona = v.Cq; precisa = true; lat = v.Lat; lon = v.Lon; return v.E; }
            }
            for (int n = Math.Min(pref.Length, maxPref); n >= 1; n--)
            {
                if (prefissi.TryGetValue(pref.Substring(0, n), out v))
                {
                    zona = v.Cq; lat = v.Lat; lon = v.Lon;
                    precisa = v.Cq != v.E.Cq || !MultiZona.Contains(v.E.Prefisso);
                    return v.E;
                }
            }
            return null;
        }

        /// <summary>Paese e zona del QSO. La zona e' stimata dal locatore per i paesi su piu' zone.</summary>
        public void Assegna(Qso q)
        {
            int z; bool precisa; double plat, plon;
            q.Paese = Cerca(q.Call, out z, out precisa, out plat, out plon);
            q.ZonaStimata = false;
            Controlla(q, plat, plon);
            if (q.CqzAdif > 0 && q.CqzAdif <= 40) { q.Zona = q.CqzAdif; return; }
            q.Zona = z;
            if (q.Paese == null || precisa) return;
            q.ZonaStimata = true;
            double lat, lon;
            if (!Locatore.Coordinate(q.GridOk, out lat, out lon)) return;
            int s = Stima(q.Paese.Prefisso, lat, lon);
            if (s > 0) q.Zona = s;
        }

        // Locatore incompatibile con il nominativo (idea di IU5HIU Simona, 14/12/2026: IK2JUG in AK92 dava un ODX di 13.719 km in 2 m).
        // Distanza massima dal centro del paese (o del prefisso) indicato da cty.dat; i paesi grandi hanno piu' margine.
        static readonly Dictionary<string, double> Raggio = new Dictionary<string, double>
        {
            { "K", 3800 }, { "VE", 5500 }, { "UA9", 6500 }, { "UA", 2600 }, { "VK", 3200 }, { "BY", 3000 }, { "PY", 3000 }, { "LU", 2600 },
            { "CE", 3200 }, { "CE9", 4000 }, { "XE", 2400 }, { "KL", 3000 }, { "OX", 2000 }, { "JA", 1700 }, { "UN", 1800 }, { "ZS", 1500 }, { "9Q", 1500 },
            { "7X", 1600 }, { "5A", 1300 }, { "ST", 1400 }, { "TT", 1300 }, { "5U", 1200 }, { "TZ", 1200 }, { "5T", 1200 }, { "D2", 1200 },
            { "VU", 2000 }, { "YB", 3600 }, { "OA", 1400 }, { "HK", 1300 }, { "YV", 1200 }, { "CP", 1200 }, { "AP", 1200 }, { "EP", 1300 },
            { "HZ", 1500 }, { "JT", 1300 }, { "SM", 1100 }, { "LA", 1200 }, { "OH", 900 }, { "UR", 900 }, { "EA", 900 }, { "F", 900 },
        };
        public const double RaggioNormale = 1000;

        public static void Controlla(Qso q, double plat, double plon)
        {
            q.GridScartato = false; q.DistanzaPaese = -1;
            if (q.Paese == null || q.Grid == "") return;
            string c = q.Call;
            if (c.EndsWith("/MM") || c.EndsWith("/AM")) return;   // in mare o in volo: qualunque locatore
            double lat, lon;
            if (!Locatore.Coordinate(q.Grid, out lat, out lon)) return;
            if (plat == 0 && plon == 0) { plat = q.Paese.Lat; plon = q.Paese.Lon; }
            double d = Locatore.DistanzaKm(lat, lon, plat, plon);
            q.DistanzaPaese = d;
            double r;
            if (!Raggio.TryGetValue(q.Paese.Prefisso, out r)) r = RaggioNormale;
            // RR73 e' la chiusura dei modi digitali: nel log al posto del locatore capita spesso
            if (Locatore.Quadrato(q.Grid) == "RR73" && q.Paese.Prefisso != "UA9") { q.GridScartato = true; return; }
            if (d > r) q.GridScartato = true;
        }

        static int Stima(string pref, double lat, double lon)
        {
            switch (pref)
            {
                case "K":   // Stati Uniti continentali: 3 ovest, 4 centro, 5 est
                    return lon < -111 ? 3 : lon < -86.5 ? 4 : 5;
                case "VE":
                    if (lon < -120) return lat > 60 ? 1 : 3;
                    if (lat > 60 && lon < -102) return 1;
                    if (lon < -89) return 4;
                    return lat > 50 ? 2 : 5;
                case "VK":
                    return lon < 129 ? 29 : 30;
                case "BY":
                    return lon < 100 ? 23 : 24;
                case "UA9":
                    if (lat < 53 && lon > 85 && lon < 115) return 23;
                    return lon < 77 ? 17 : lon < 112 ? 18 : 19;
            }
            return 0;
        }

        // ------------------------------------------------------------ dove cercare cty.dat
        public static IEnumerable<string> PercorsiNoti()
        {
            yield return Path.Combine(AppPaths.DataDir, "cty.dat");
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (OperatingSystem.IsWindows())
            {
                yield return Path.Combine(local, "WSJT-X", "cty.dat");
                yield return @"C:\WSJT\wsjtx\share\wsjtx\cty.dat";
                yield return @"C:\WSJT\wsjtx\bin\cty.dat";
            }
            else if (OperatingSystem.IsMacOS())
            {
                yield return Path.Combine(home, "Library", "Application Support", "WSJT-X", "cty.dat");
                yield return "/Applications/wsjtx.app/Contents/Resources/cty.dat";
            }
            else
            {
                yield return Path.Combine(home, ".local", "share", "WSJT-X", "cty.dat");
                yield return "/usr/share/wsjtx/cty.dat";
                yield return "/usr/local/share/wsjtx/cty.dat";
            }
        }

        public const string Indirizzo = "https://www.country-files.com/cty/cty.dat";

        /// <summary>Scarica cty.dat nella cartella data. Restituisce null se tutto bene, altrimenti il messaggio d'errore.</summary>
        public static async Task<string> Scarica()
        {
            try
            {
                using (var h = new HttpClient { Timeout = TimeSpan.FromSeconds(40) })
                {
                    h.DefaultRequestHeaders.UserAgent.ParseAdd("YA-HISTO/" + AppPaths.Versione);
                    string t = await h.GetStringAsync(Indirizzo);
                    if (!t.Contains("Italy") || !t.Contains(";")) return Lingua.L("il file scaricato non sembra cty.dat", "the downloaded file doesn't look like cty.dat");
                    Directory.CreateDirectory(AppPaths.DataDir);
                    string dest = Path.Combine(AppPaths.DataDir, "cty.dat");
                    File.WriteAllText(dest + ".tmp", t);
                    if (File.Exists(dest)) File.Delete(dest);
                    File.Move(dest + ".tmp", dest);
                    return null;
                }
            }
            catch (Exception ex) { return ex.Message; }
        }
    }
}
