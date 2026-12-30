// YA-HISTO - strumenti ADIF (richiesta di IC8TEM, 30/12/2026): unire piu' file senza doppioni, togliere, aggiungere e riordinare
// colonne, profili pronti. Si salva sempre in un file nuovo: gli originali non si toccano.
// Campi letti davvero dai programmi (verificato nel sorgente il 30/12/2026):
//   WSJT-X (logbook/WorkedBefore.cpp): CALL, MODE, SUBMODE, GRIDSQUARE (primi 4 caratteri), BAND
//   JTDX (logbook/adif.cpp): STATION_CALLSIGN, MY_GRIDSQUARE, QSO_DATE, TIME_ON, CALL, BAND, MODE, SUBMODE, GRIDSQUARE, NAME
//   NBMODES-IC8TEM (logbook/WorkedBefore.cpp): CALL, BAND, MODE, SUBMODE, GRIDSQUARE, QSO_DATE, TIME_ON
//   MSHV: non ancora verificato.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace YaHisto
{
    /// <summary>Un QSO con tutti i suoi campi, nell'ordine del file (nomi in maiuscolo).</summary>
    public sealed class RecordAdif
    {
        public readonly List<KeyValuePair<string, string>> Campi = new List<KeyValuePair<string, string>>();
        public string Sorgente = "";

        public string Get(string n)
        {
            foreach (var kv in Campi) if (kv.Key == n) return kv.Value;
            return null;
        }

        public void Set(string n, string v)
        {
            for (int i = 0; i < Campi.Count; i++) if (Campi[i].Key == n) { Campi[i] = new KeyValuePair<string, string>(n, v); return; }
            Campi.Add(new KeyValuePair<string, string>(n, v));
        }

        public string Banda
        {
            get
            {
                string b = Get("BAND");
                if (!string.IsNullOrWhiteSpace(b)) return Bande.Normalizza(b);
                double f;
                if (double.TryParse((Get("FREQ") ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out f)) return Bande.DaFrequenza(f);
                return "";
            }
        }

        public string Momento
        {
            get
            {
                string d = (Get("QSO_DATE") ?? "").Trim(), t = (Get("TIME_ON") ?? "").Trim();
                if (t.Length < 4) t = t.PadLeft(4, '0');
                return d + t.Substring(0, 4);
            }
        }

        public string Chiave(bool conModo)
        {
            string m = (Get("MODE") ?? "").ToUpperInvariant();
            if (m == "" || m == "MFSK") m = (Get("SUBMODE") ?? m).ToUpperInvariant();
            return (Get("CALL") ?? "").Trim().ToUpperInvariant() + "|" + Momento + "|" + Banda + (conModo ? "|" + m : "");
        }
    }

    public sealed class Profilo
    {
        public string Nome, Descrizione;
        public string[] Tieni;          // elenco e ordine dei campi (null = tutti)
        public string[] Togli;          // campi da togliere, anche con * finale
    }

    public static class AdifStrumenti
    {
        public static readonly string[] LettiWsjtx = { "CALL", "MODE", "SUBMODE", "GRIDSQUARE", "BAND", "QSO_DATE", "TIME_ON", "STATION_CALLSIGN", "MY_GRIDSQUARE", "NAME" };

        public static readonly string[] Log4omDaTogliere = { "APP_*", "QSL_*", "QSLSDATE", "QSLRDATE", "QSLMSG", "LOTW_*", "EQSL_*", "CLUBLOG_*", "QRZCOM_*", "HRDLOG_*", "HAMQTH_*", "HAMLOGEU_*", "DCL_*" };

        public static List<Profilo> Profili => new List<Profilo>
        {
            new Profilo { Nome = "minimo", Descrizione = Lingua.L("Solo i campi che leggono WSJT-X, JTDX e NBMODES, più frequenza: per il «worked before» basta questo.", "Only the fields WSJT-X, JTDX and NBMODES read, plus frequency: enough for “worked before”."),
                Tieni = new[] { "CALL", "QSO_DATE", "TIME_ON", "BAND", "FREQ", "MODE", "SUBMODE", "GRIDSQUARE", "MY_GRIDSQUARE", "STATION_CALLSIGN", "NAME" } },
            new Profilo { Nome = "wsjtx", Descrizione = Lingua.L("Gli stessi campi, nello stesso ordine, che WSJT-X scrive nel suo log.", "The same fields, in the same order, that WSJT-X writes in its log."),
                Tieni = new[] { "CALL", "GRIDSQUARE", "MODE", "SUBMODE", "RST_SENT", "RST_RCVD", "QSO_DATE", "TIME_ON", "QSO_DATE_OFF", "TIME_OFF", "BAND", "FREQ",
                                "STATION_CALLSIGN", "MY_GRIDSQUARE", "TX_PWR", "COMMENT", "NAME", "OPERATOR", "PROPMODE", "CONTEST_ID", "SRX", "STX", "SRX_STRING", "STX_STRING" } },
            new Profilo { Nome = "log4om", Descrizione = Lingua.L("Toglie i campi APP_ (Log4OM e altri programmi) e quelli di QSL, LoTW, eQSL, Club Log, QRZ; il resto resta.", "Removes APP_ fields (Log4OM and other programs) and the QSL, LoTW, eQSL, Club Log, QRZ ones; the rest stays."),
                Togli = Log4omDaTogliere },
            new Profilo { Nome = "tutto", Descrizione = Lingua.L("Tutte le colonne, come nei file originali.", "All columns, as in the original files.") },
        };

        public static bool Corrisponde(string campo, string schema)
        {
            schema = schema.Trim().ToUpperInvariant();
            if (schema.EndsWith("*")) return campo.StartsWith(schema.Substring(0, schema.Length - 1), StringComparison.Ordinal);
            return campo == schema;
        }

        // ------------------------------------------------------------------ lettura
        // 0.6.1 (richiesta di IC8TEM, 30/12/2026, dopo la prova con 126.000 QSO e 129 colonne): il file si legge a pezzi
        // e non tutto in memoria, e i nomi dei campi si conservano una volta sola; pulisci, togli e tieni lavorano a flusso.
        const int Pezzo = 4 << 20;   // caratteri letti alla volta

        public static List<RecordAdif> Leggi(string percorso)
        {
            var l = new List<RecordAdif>();
            Scorri(percorso, l.Add);
            return l;
        }

        /// <summary>Legge il file un QSO alla volta, senza tenerlo tutto in memoria. Restituisce il numero di QSO.</summary>
        public static int Scorri(string percorso, Action<RecordAdif> ciascuno)
        {
            string sorgente = Path.GetFileName(percorso);
            var nomi = new Dictionary<string, string>(StringComparer.Ordinal);
            int n = 0;
            bool dopoIntestazione = false;
            using (var sr = new StreamReader(percorso, Encoding.UTF8, true, 1 << 16))
            {
                var buf = new char[Pezzo];
                var resto = new StringBuilder();
                bool primo = true;
                while (true)
                {
                    int k = sr.ReadBlock(buf, 0, buf.Length);
                    if (k > 0) resto.Append(buf, 0, k);
                    bool fine = k == 0;
                    string t = resto.ToString();
                    int taglio = fine ? t.Length : UltimoEor(t);
                    if (taglio > 0)
                    {
                        string parte = t.Substring(0, taglio);
                        // l'intestazione puo' stare solo all'inizio: nei pezzi successivi un <eoh> non c'e'
                        foreach (var r in Analizza(parte, sorgente, nomi, primo && !dopoIntestazione)) { ciascuno(r); n++; }
                        primo = false;
                        resto.Clear(); resto.Append(t, taglio, t.Length - taglio);
                    }
                    if (fine) break;
                }
            }
            return n;
        }

        static int UltimoEor(string t)
        {
            int i = t.LastIndexOf("<eor>", StringComparison.OrdinalIgnoreCase);
            return i < 0 ? 0 : i + 5;
        }

        public static List<RecordAdif> Analizza(string testo, string sorgente = "") => Analizza(testo, sorgente, new Dictionary<string, string>(StringComparer.Ordinal), true).ToList();

        static IEnumerable<RecordAdif> Analizza(string testo, string sorgente, Dictionary<string, string> nomi, bool puoAvereIntestazione)
        {
            var cur = new RecordAdif { Sorgente = sorgente };
            int i = 0, n = testo.Length;
            while (i < n)
            {
                int a = testo.IndexOf('<', i);
                if (a < 0) break;
                int b = testo.IndexOf('>', a + 1);
                if (b < 0) break;
                string tag = testo.Substring(a + 1, b - a - 1).Trim();
                i = b + 1;
                string nome = tag; int len = 0;
                int c = tag.IndexOf(':');
                if (c >= 0)
                {
                    nome = tag.Substring(0, c);
                    string resto = tag.Substring(c + 1);
                    int c2 = resto.IndexOf(':');
                    if (c2 >= 0) resto = resto.Substring(0, c2);
                    int.TryParse(resto.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out len);
                }
                nome = nome.Trim().ToUpperInvariant();
                string uguale;
                if (nomi.TryGetValue(nome, out uguale)) nome = uguale; else nomi[nome] = nome;
                if (nome == "EOH") { cur = new RecordAdif { Sorgente = sorgente }; continue; }
                if (nome == "EOR")
                {
                    if (cur.Campi.Count > 0) { cur.Campi.TrimExcess(); yield return cur; }
                    cur = new RecordAdif { Sorgente = sorgente };
                    continue;
                }
                if (len > 0 && nome.Length > 0)
                {
                    if (i + len > n) len = n - i;
                    cur.Campi.Add(new KeyValuePair<string, string>(nome, testo.Substring(i, len)));
                    i += len;
                }
            }
        }

        /// <summary>Colonne di un file letto a flusso (solo i conteggi, non i QSO).</summary>
        public static List<(string nome, int quanti, string esempio)> ColonneFile(string percorso, out int qso)
        {
            var ordine = new List<string>();
            var conta = new Dictionary<string, int>();
            var esempio = new Dictionary<string, string>();
            qso = Scorri(percorso, q =>
            {
                foreach (var kv in q.Campi)
                {
                    int k;
                    if (!conta.TryGetValue(kv.Key, out k)) { ordine.Add(kv.Key); k = 0; }
                    conta[kv.Key] = k + 1;
                    if (!esempio.ContainsKey(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value)) esempio[kv.Key] = kv.Value;
                }
            });
            return ordine.Select(x => (x, conta[x], esempio.ContainsKey(x) ? esempio[x] : "")).ToList();
        }

        /// <summary>Riscrive il file tenendo solo le colonne date, un QSO alla volta (memoria minima). Restituisce QSO scritti e copia .bak.</summary>
        public static int ScriviFiltrato(string ingresso, string uscita, IList<string> colonne, out string copia)
        {
            copia = null;
            if (File.Exists(uscita))
            {
                copia = uscita + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".bak";
                File.Copy(uscita, copia, false);
            }
            string tmp = uscita + ".tmp";
            int n = 0;
            using (var w = new StreamWriter(tmp, false, new UTF8Encoding(false), 1 << 16))
            {
                w.Write(Intestazione());
                Scorri(ingresso, q => { if (ScriviRecord(w, q, colonne)) n++; });
            }
            if (File.Exists(uscita)) File.Delete(uscita);
            File.Move(tmp, uscita);
            return n;
        }

        /// <summary>Unisce piu' elenchi senza doppioni (nominativo, minuto, banda e a scelta modo), in ordine di tempo.</summary>
        public static List<RecordAdif> Unisci(IEnumerable<List<RecordAdif>> elenchi, bool conModo, out int doppioni)
        {
            var visti = new HashSet<string>();
            var r = new List<RecordAdif>();
            doppioni = 0;
            foreach (var l in elenchi)
                foreach (var q in l)
                {
                    if (string.IsNullOrWhiteSpace(q.Get("CALL"))) { r.Add(q); continue; }
                    if (visti.Add(q.Chiave(conModo))) r.Add(q); else doppioni++;
                }
            return r.Select((q, k) => (q, k)).OrderBy(x => x.q.Momento, StringComparer.Ordinal).ThenBy(x => x.k).Select(x => x.q).ToList();
        }

        /// <summary>Campi presenti, nell'ordine in cui compaiono la prima volta, con quanti QSO li usano e un esempio.</summary>
        public static List<(string nome, int quanti, string esempio)> Colonne(List<RecordAdif> l)
        {
            var ordine = new List<string>();
            var conta = new Dictionary<string, int>();
            var esempio = new Dictionary<string, string>();
            foreach (var q in l)
                foreach (var kv in q.Campi)
                {
                    int k;
                    if (!conta.TryGetValue(kv.Key, out k)) { ordine.Add(kv.Key); k = 0; }
                    conta[kv.Key] = k + 1;
                    if (!esempio.ContainsKey(kv.Key) && !string.IsNullOrWhiteSpace(kv.Value)) esempio[kv.Key] = kv.Value;
                }
            return ordine.Select(x => (x, conta[x], esempio.ContainsKey(x) ? esempio[x] : "")).ToList();
        }

        /// <summary>Applica un profilo all'elenco dei campi: restituisce i campi tenuti, nell'ordine.</summary>
        public static List<string> Applica(Profilo p, List<string> presenti)
        {
            if (p.Tieni != null)
            {
                var r = p.Tieni.Where(presenti.Contains).ToList();
                return r;
            }
            if (p.Togli != null) return presenti.Where(c => !p.Togli.Any(s => Corrisponde(c, s))).ToList();
            return presenti.ToList();
        }

        /// <summary>Nuova colonna: valore fisso, oppure calcolato ("=banda" dalla frequenza, "=paese" e "=zona" da cty.dat).</summary>
        public static int AggiungiColonna(List<RecordAdif> l, string campo, string valore, bool soloDoveManca, Cty cty)
        {
            campo = campo.Trim().ToUpperInvariant();
            int fatti = 0;
            foreach (var q in l)
            {
                string c = q.Get(campo);
                if (soloDoveManca && !string.IsNullOrWhiteSpace(c)) continue;
                string v = valore;
                if (valore == "=banda") v = Bande.DaFrequenza(ParseD(q.Get("FREQ")));
                else if (valore == "=paese" || valore == "=zona")
                {
                    if (cty == null) continue;
                    int z; bool p;
                    var e = cty.Cerca(q.Get("CALL") ?? "", out z, out p);
                    if (e == null) continue;
                    v = valore == "=paese" ? e.Nome : z.ToString(CultureInfo.InvariantCulture);
                }
                if (string.IsNullOrEmpty(v)) continue;
                q.Set(campo, v);
                fatti++;
            }
            return fatti;
        }

        static double ParseD(string s)
        {
            double d; return double.TryParse((s ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0;
        }

        // ------------------------------------------------------------------ scrittura
        static string Intestazione()
        {
            string ts = DateTime.UtcNow.ToString("yyyyMMdd HHmmss", CultureInfo.InvariantCulture);
            return "YA-HISTO ADIF\n" + T("ADIF_VER", "3.1.4") + T("PROGRAMID", "YA-HISTO") + T("PROGRAMVERSION", AppPaths.Versione) + T("CREATED_TIMESTAMP", ts) + "<EOH>\n";
        }

        static bool ScriviRecord(TextWriter w, RecordAdif q, IList<string> colonne)
        {
            bool qualcosa = false;
            foreach (string c in colonne)
            {
                string v = q.Get(c);
                if (string.IsNullOrEmpty(v)) continue;
                w.Write('<'); w.Write(c.ToLowerInvariant()); w.Write(':'); w.Write(v.Length.ToString(CultureInfo.InvariantCulture)); w.Write('>'); w.Write(v); w.Write(' ');
                qualcosa = true;
            }
            if (qualcosa) w.Write("<eor>\n");
            return qualcosa;
        }

        public static string Testo(List<RecordAdif> l, IList<string> colonne)
        {
            var sw = new StringWriter();
            sw.Write(Intestazione());
            foreach (var q in l) ScriviRecord(sw, q, colonne);
            return sw.ToString();
        }

        static string T(string n, string v) => "<" + n + ":" + v.Length.ToString(CultureInfo.InvariantCulture) + ">" + v + " ";

        /// <summary>Scrive il file. Se esiste gia' ne fa prima una copia accanto (nome.aaaammgg-hhmmss.bak).</summary>
        public static string Scrivi(string percorso, List<RecordAdif> l, IList<string> colonne)
        {
            string copia = null;
            if (File.Exists(percorso))
            {
                copia = percorso + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".bak";
                File.Copy(percorso, copia, false);
            }
            string tmp = percorso + ".tmp";
            using (var w = new StreamWriter(tmp, false, new UTF8Encoding(false), 1 << 16))
            {
                w.Write(Intestazione());
                foreach (var q in l) ScriviRecord(w, q, colonne);
            }
            if (File.Exists(percorso)) File.Delete(percorso);
            File.Move(tmp, percorso);
            return copia;
        }

        public static bool SembraLogWsjtx(string percorso)
        {
            string n = Path.GetFileName(percorso).ToLowerInvariant();
            return n == "wsjtx_log.adi" || n == "jtdx_log.adi" || n.Contains("mshv") || n.Contains("nbmodes");
        }
    }
}
