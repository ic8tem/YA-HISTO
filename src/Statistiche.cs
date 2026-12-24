// YA-HISTO - calcolo delle statistiche (QSO di oggi e rate, mesi e anni, bande e quadrati, DX Marathon).
// Tutte le date sono UTC, come nei log.
using System;
using System.Collections.Generic;
using System.Linq;

namespace YaHisto
{
    public sealed class Oggi
    {
        public int Qso, UltimaOra, Picco60;
        public double MinutiInAria, Media;
        public int[] Ore12 = new int[12];
        public int Mese, MesePrecStessiGiorni, MesePrecTotale;
        public string NomeMese = "", NomeMesePrec = "";
        public int Anno, AnnoNum, Totale, PrimoAnno;
    }

    public sealed class RigaBanda
    {
        public string Banda;
        public int Qso, Quadrati, NuoviAnno, Campi;
        public string UltimoNuovo = "—";
        public double OdxKm = -1, MediaKm = -1, MedianaKm = -1, MediaDxKm = -1, SogliaDxKm = -1;
        public int DxN;
        public int ConDistanza;
        public readonly List<double> Distanze = new List<double>();
        public string OdxCall = "";
    }

    public sealed class Marathon
    {
        public int Anno;
        public List<(CtyEntity paese, Qso primo)> Paesi = new List<(CtyEntity, Qso)>();
        public List<(int zona, Qso primo)> Zone = new List<(int, Qso)>();
        public int[] Progressivo = new int[12];       // punteggio a fine mese
        public int[] NuoviPaesiMese = new int[12], NuoveZoneMese = new int[12];
        public int ZoneStimate, Sconosciuti, MesiValidi = 12;
        public int Punteggio => Paesi.Count + Zone.Count;
    }

    /// <summary>Giornata di lavoro: comincia all'ora scelta in ora locale (predefinita 07:00, richiesta di IC8TEM del 14/12/2026),
    /// cosi' chi opera dalle 7 fino alle 2 di notte ha tutti i QSO nella stessa giornata. Con 0 la giornata comincia a mezzanotte locale.</summary>
    public static class Giornata
    {
        public static int Ora = 7;
        public static TimeZoneInfo Zona = TimeZoneInfo.Local;

        /// <summary>Inizio (UTC) della giornata di lavoro che contiene l'istante dato.</summary>
        public static DateTime Inizio(DateTime nowUtc)
        {
            var loc = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc), Zona);
            var s = loc.Date.AddHours(Ora);
            if (loc < s) s = s.AddDays(-1);
            s = DateTime.SpecifyKind(s, DateTimeKind.Unspecified);
            if (Zona.IsInvalidTime(s)) s = s.AddHours(1);   // ora saltata al passaggio all'ora legale
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(s, Zona), DateTimeKind.Utc);
        }

        /// <summary>Data (locale) della giornata di lavoro a cui appartiene un QSO.</summary>
        public static DateTime Di(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zona).AddHours(-Ora).Date;

        public static string Dalle => Ora.ToString("00") + ":00";
    }

    public static class Statistiche
    {
        public const int MinimoDx = 5;

        // ------------------------------------------------------------------ finestra principale
        public static Oggi CalcolaOggi(List<Qso> l, DateTime now)
        {
            var o = new Oggi();
            DateTime oggi = Giornata.Inizio(now);
            var diOggi = new List<DateTime>();
            DateTime inizioMese = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            DateTime inizioPrec = inizioMese.AddMonths(-1);
            DateTime finePrecStessi = inizioPrec.AddDays(Math.Min(now.Day, DateTime.DaysInMonth(inizioPrec.Year, inizioPrec.Month)) - 1) + now.TimeOfDay;
            DateTime h12 = now.AddHours(-12);
            int primo = 0;
            foreach (var q in l)
            {
                if (primo == 0 || q.Utc.Year < primo) primo = q.Utc.Year;
                if (q.Utc > now) continue;
                o.Totale++;
                if (q.Utc.Year == now.Year) o.Anno++;
                if (q.Utc >= inizioMese) o.Mese++;
                else if (q.Utc >= inizioPrec) { o.MesePrecTotale++; if (q.Utc <= finePrecStessi) o.MesePrecStessiGiorni++; }
                if (q.Utc >= oggi) diOggi.Add(q.Utc);
                if (q.Utc > now.AddMinutes(-60)) o.UltimaOra++;
                if (q.Utc > h12)
                {
                    int k = 11 - (int)Math.Floor((now - q.Utc).TotalHours);
                    if (k >= 0 && k < 12) o.Ore12[k]++;
                }
            }
            o.PrimoAnno = primo; o.AnnoNum = now.Year;
            o.NomeMese = Fmt.Maiusc(Fmt.Mesi[now.Month - 1]);
            o.NomeMesePrec = Fmt.Mesi[inizioPrec.Month - 1];
            o.Qso = diOggi.Count;
            diOggi.Sort();
            // picco: il massimo di QSO in 60 minuti consecutivi oggi
            int a = 0;
            for (int b = 0; b < diOggi.Count; b++)
            {
                while (diOggi[b] - diOggi[a] >= TimeSpan.FromMinutes(60)) a++;
                o.Picco60 = Math.Max(o.Picco60, b - a + 1);
            }
            // tempo in aria: le pause oltre 20 minuti non contano; ogni QSO vale almeno un minuto
            for (int i = 0; i < diOggi.Count; i++)
            {
                double g = i == 0 ? 1 : (diOggi[i] - diOggi[i - 1]).TotalMinutes;
                o.MinutiInAria += g > 20 ? 1 : Math.Max(g, 1);
            }
            o.Media = o.MinutiInAria >= 10 ? o.Qso / (o.MinutiInAria / 60.0) : o.Qso;
            return o;
        }

        // ------------------------------------------------------------------ mesi e anni
        public static List<int> Anni(IEnumerable<Qso> l)
        {
            var s = new SortedSet<int>();
            foreach (var q in l) s.Add(q.Utc.Year);
            return s.ToList();
        }

        public static Dictionary<int, int[]> PerMese(IEnumerable<Qso> l)
        {
            var d = new Dictionary<int, int[]>();
            foreach (var q in l)
            {
                int[] m;
                if (!d.TryGetValue(q.Utc.Year, out m)) d[q.Utc.Year] = m = new int[12];
                m[q.Utc.Month - 1]++;
            }
            return d;
        }

        /// <summary>Media di ogni mese sugli anni del log (dal primo all'ultimo; i mesi non ancora arrivati dell'anno in corso non contano).</summary>
        public static double[] MediaMesi(Dictionary<int, int[]> pm, DateTime now)
        {
            var r = new double[12];
            if (pm.Count == 0) return r;
            int a0 = pm.Keys.Min(), a1 = pm.Keys.Max();
            for (int m = 0; m < 12; m++)
            {
                int n = 0; double s = 0;
                for (int a = a0; a <= a1; a++)
                {
                    if (a > now.Year || (a == now.Year && m + 1 > now.Month)) continue;
                    int[] v; s += pm.TryGetValue(a, out v) ? v[m] : 0; n++;
                }
                r[m] = n > 0 ? s / n : 0;
            }
            return r;
        }

        public static int IndiceMassimo(double[] v) { int k = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[k]) k = i; return k; }
        public static int IndiceMassimo(int[] v) { int k = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[k]) k = i; return k; }

        public static (DateTime giorno, int n) GiornoRecord(IEnumerable<Qso> l)
        {
            var d = new Dictionary<DateTime, int>();
            foreach (var q in l) { var g = Giornata.Di(q.Utc); int n; d.TryGetValue(g, out n); d[g] = n + 1; }
            if (d.Count == 0) return (DateTime.MinValue, 0);
            var best = d.OrderByDescending(x => x.Value).ThenBy(x => x.Key).First();
            return (best.Key, best.Value);
        }

        /// <summary>QSO dell'anno fino alla stessa data di oggi, e dell'anno prima fino alla stessa data.</summary>
        public static (int anno, int prec) Progressivo(IEnumerable<Qso> l, int anno, DateTime now)
        {
            int giorno = anno == now.Year ? now.DayOfYear : 366;
            int a = 0, p = 0;
            foreach (var q in l)
            {
                if (q.Utc.DayOfYear > giorno) continue;
                if (q.Utc.Year == anno) a++;
                else if (q.Utc.Year == anno - 1) p++;
            }
            return (a, p);
        }

        // ------------------------------------------------------------------ bande e quadrati
        public static List<RigaBanda> Bande(List<Qso> tutti, int anno, string mio)
        {
            var righe = new Dictionary<string, RigaBanda>();
            var quadrati = new Dictionary<string, HashSet<string>>();
            var campi = new Dictionary<string, HashSet<string>>();
            var primoQuadrato = new Dictionary<string, DateTime>();   // banda|quadrato -> primo QSO di sempre
            foreach (var q in tutti)   // in ordine di tempo
            {
                string sq = Locatore.Quadrato(q.GridOk);
                if (sq != "" && !primoQuadrato.ContainsKey(q.Band + "|" + sq)) primoQuadrato[q.Band + "|" + sq] = q.Utc;
                if (anno > 0 && q.Utc.Year != anno) continue;
                RigaBanda r;
                if (!righe.TryGetValue(q.Band, out r))
                {
                    righe[q.Band] = r = new RigaBanda { Banda = q.Band };
                    quadrati[q.Band] = new HashSet<string>(); campi[q.Band] = new HashSet<string>();
                }
                r.Qso++;
                if (sq != "") { quadrati[q.Band].Add(sq); campi[q.Band].Add(Locatore.Campo(sq)); }
                string da = q.MyGrid != "" ? q.MyGrid : mio;
                double km = Locatore.DistanzaKm(da, q.GridOk);
                if (km > r.OdxKm) { r.OdxKm = km; r.OdxCall = q.Call; }
                if (km >= 0) r.Distanze.Add(km);
            }
            int annoNuovi = anno > 0 ? anno : DateTime.UtcNow.Year;
            foreach (var r in righe.Values)
            {
                r.Quadrati = quadrati[r.Banda].Count;
                r.Campi = campi[r.Banda].Count;
                // distanza media e mediana per banda (idea di IU5HIU Simona), solo QSO con locatore valido
                r.ConDistanza = r.Distanze.Count;
                if (r.Distanze.Count > 0)
                {
                    r.MediaKm = r.Distanze.Average();
                    r.Distanze.Sort();
                    int n = r.Distanze.Count;
                    r.MedianaKm = n % 2 == 1 ? r.Distanze[n / 2] : (r.Distanze[n / 2 - 1] + r.Distanze[n / 2]) / 2;
                    // media DX (idea di IC8TEM, 24/12/2026): solo i QSO oltre media + 2/3 della media; almeno 5 QSO
                    r.SogliaDxKm = r.MediaKm * 5.0 / 3.0;
                    var dx = r.Distanze.Where(d => d > r.SogliaDxKm).ToList();
                    r.DxN = dx.Count;
                    if (dx.Count >= MinimoDx) r.MediaDxKm = dx.Average();
                }
                DateTime ultimo = DateTime.MinValue; string uq = "";
                foreach (var kv in primoQuadrato)
                {
                    int bar = kv.Key.IndexOf('|');
                    if (kv.Key.Substring(0, bar) != r.Banda) continue;
                    if (kv.Value.Year == annoNuovi) r.NuoviAnno++;
                    if ((anno == 0 || kv.Value.Year == anno) && kv.Value > ultimo) { ultimo = kv.Value; uq = kv.Key.Substring(bar + 1); }
                }
                if (uq != "") r.UltimoNuovo = uq + " · " + Fmt.DataBreve(ultimo) + (ultimo.Year != DateTime.UtcNow.Year ? " " + ultimo.Year : "");
            }
            return righe.Values.OrderBy(x => YaHisto.Bande.Ordine(x.Banda)).ThenBy(x => x.Banda).ToList();
        }

        public static List<Qso> Scartati(List<Qso> tutti, int anno)
        {
            return tutti.Where(q => q.GridScartato && (anno == 0 || q.Utc.Year == anno)).OrderByDescending(q => q.Utc).ToList();
        }

        // ------------------------------------------------------------------ DX Marathon
        public static Marathon CalcolaMarathon(List<Qso> tutti, int anno, DateTime now)
        {
            var m = new Marathon { Anno = anno };
            var paesi = new HashSet<string>();
            var zone = new HashSet<int>();
            var sconosciuti = new HashSet<string>();
            foreach (var q in tutti)
            {
                if (q.Utc.Year != anno) continue;
                int mese = q.Utc.Month - 1;
                if (q.Paese == null) { sconosciuti.Add(q.Call); continue; }
                if (paesi.Add(q.Paese.Prefisso)) { m.Paesi.Add((q.Paese, q)); m.NuoviPaesiMese[mese]++; }
                if (q.Zona >= 1 && q.Zona <= 40 && zone.Add(q.Zona))
                {
                    m.Zone.Add((q.Zona, q)); m.NuoveZoneMese[mese]++;
                    if (q.ZonaStimata) m.ZoneStimate++;
                }
            }
            m.Sconosciuti = sconosciuti.Count;
            int tot = 0;
            for (int i = 0; i < 12; i++) { tot += m.NuoviPaesiMese[i] + m.NuoveZoneMese[i]; m.Progressivo[i] = tot; }
            if (anno == now.Year) m.MesiValidi = now.Month;
            return m;
        }
    }
}
