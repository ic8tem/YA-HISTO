// YA-HISTO - lettura dei file ADIF (WSJT-X e altri), anche a incrementi: a ogni controllo si leggono solo i byte aggiunti
// in coda dopo l'ultimo <eor> letto. Se il file diventa piu' corto (cancellato o riscritto) si rilegge da capo.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace YaHisto
{
    public sealed class Qso
    {
        public DateTime Utc;
        public string Call = "";
        public string Band = "";      // forma normalizzata: "2m", "70cm", "20m"...
        public string Mode = "";
        public string Grid = "";      // locatore del corrispondente (4 o 6 caratteri, maiuscolo)
        public string MyGrid = "";
        public double FreqMHz;
        public int CqzAdif;           // zona CQ scritta nel file (0 se assente)
        public string Sorgente = "";
        // calcolati con cty.dat
        public CtyEntity Paese;
        public int Zona;
        public bool ZonaStimata;
        public bool GridScartato;      // locatore incompatibile con il nominativo: non conta per quadrati, ODX e zone
        public double DistanzaPaese = -1;
        public string GridOk => GridScartato ? "" : Grid;

        public string Chiave => Call + "|" + Utc.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture) + "|" + Band;
    }

    public static class Adif
    {
        /// <summary>Legge i record completi di un testo ADIF. I campi prima di &lt;eoh&gt; (intestazione) si scartano.</summary>
        public static List<Dictionary<string, string>> Record(string testo)
        {
            var lista = new List<Dictionary<string, string>>();
            var cur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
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
                nome = nome.Trim();
                if (nome.Equals("eoh", StringComparison.OrdinalIgnoreCase)) { cur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); continue; }
                if (nome.Equals("eor", StringComparison.OrdinalIgnoreCase))
                {
                    if (cur.Count > 0) lista.Add(cur);
                    cur = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    continue;
                }
                if (len > 0)
                {
                    if (i + len > n) len = n - i;
                    cur[nome] = testo.Substring(i, len);
                    i += len;
                }
            }
            return lista;
        }

        public static Qso DaRecord(Dictionary<string, string> r, string sorgente)
        {
            string call, data, ora;
            if (!r.TryGetValue("CALL", out call) || string.IsNullOrWhiteSpace(call)) return null;
            if (!r.TryGetValue("QSO_DATE", out data) || data.Trim().Length < 8) return null;
            if (!r.TryGetValue("TIME_ON", out ora)) ora = "0000";
            data = data.Trim(); ora = (ora ?? "").Trim();
            if (ora.Length < 4) ora = ora.PadLeft(4, '0');
            DateTime t;
            if (!DateTime.TryParseExact(data.Substring(0, 8) + ora.Substring(0, 4), "yyyyMMddHHmm", CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out t)) return null;
            if (ora.Length >= 6)
            {
                int s;
                if (int.TryParse(ora.Substring(4, 2), NumberStyles.Integer, CultureInfo.InvariantCulture, out s) && s >= 0 && s < 60) t = t.AddSeconds(s);
            }
            var q = new Qso { Utc = DateTime.SpecifyKind(t, DateTimeKind.Utc), Call = call.Trim().ToUpperInvariant(), Sorgente = sorgente };
            string v;
            if (r.TryGetValue("FREQ", out v)) double.TryParse(v.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out q.FreqMHz);
            if (r.TryGetValue("BAND", out v) && !string.IsNullOrWhiteSpace(v)) q.Band = Bande.Normalizza(v);
            if (q.Band == "" && q.FreqMHz > 0) q.Band = Bande.DaFrequenza(q.FreqMHz);
            if (q.Band == "") q.Band = "?";
            if (r.TryGetValue("SUBMODE", out v) && !string.IsNullOrWhiteSpace(v)) q.Mode = v.Trim().ToUpperInvariant();
            else if (r.TryGetValue("MODE", out v)) q.Mode = (v ?? "").Trim().ToUpperInvariant();
            if (r.TryGetValue("GRIDSQUARE", out v)) q.Grid = Locatore.Pulisci(v);
            if (r.TryGetValue("MY_GRIDSQUARE", out v)) q.MyGrid = Locatore.Pulisci(v);
            if (r.TryGetValue("CQZ", out v)) int.TryParse(v.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out q.CqzAdif);
            return q;
        }
    }

    /// <summary>Un file ADIF tenuto sotto controllo: ricorda fin dove e' stato letto.</summary>
    public sealed class Sorgente
    {
        public string Percorso;
        public long Posizione;
        public long Lunghezza = -1;
        public DateTime UltimaModifica;
        public bool Presente;
        public string Errore = "";
        public int Letti;

        public Sorgente(string p) { Percorso = p; }
        public string Nome => Path.GetFileName(Percorso);

        static readonly byte[] Eor = Encoding.ASCII.GetBytes("<eor>");

        /// <summary>Legge la parte nuova del file. riletto=true se il file e' stato riletto da capo (i QSO vecchi vanno tolti).</summary>
        public List<Qso> LeggiNuovi(out bool riletto)
        {
            riletto = false;
            var nuovi = new List<Qso>();
            try
            {
                var fi = new FileInfo(Percorso);
                if (!fi.Exists) { Presente = false; Errore = "file non trovato"; return nuovi; }
                Presente = true; Errore = "";
                long len = fi.Length;
                if (len == Lunghezza && fi.LastWriteTimeUtc == UltimaModifica) return nuovi;
                if (len < Posizione) { Posizione = 0; riletto = true; Letti = 0; }
                Lunghezza = len; UltimaModifica = fi.LastWriteTimeUtc;
                if (len == Posizione) return nuovi;
                // a pezzi di 8 MB (0.6.1): un log grande non si carica tutto in memoria
                using (var fs = new FileStream(Percorso, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    while (Posizione < len)
                    {
                        fs.Seek(Posizione, SeekOrigin.Begin);
                        long da = Math.Min(len - Posizione, 8L << 20);
                        var buf = new byte[da];
                        int tot = 0;
                        while (tot < da) { int k = fs.Read(buf, tot, (int)(da - tot)); if (k <= 0) break; tot += k; }
                        if (tot < da) Array.Resize(ref buf, tot);
                        int fine = UltimoEor(buf);
                        if (fine <= 0)
                        {
                            if (tot < (8L << 20) || Posizione + tot >= len) break;   // record incompleto in fondo: WSJT-X sta ancora scrivendo
                            Posizione += tot;   // un pezzo intero senza <eor> (intestazione o testo strano): si salta
                            continue;
                        }
                        string testo = Encoding.UTF8.GetString(buf, 0, fine);
                        foreach (var r in Adif.Record(testo))
                        {
                            var q = Adif.DaRecord(r, Nome);
                            if (q != null) nuovi.Add(q);
                        }
                        Posizione += fine;
                    }
                }
                Letti += nuovi.Count;
            }
            catch (Exception ex) { Errore = ex.Message; }
            return nuovi;
        }

        static int UltimoEor(byte[] b)
        {
            for (int i = b.Length - Eor.Length; i >= 0; i--)
            {
                bool ok = true;
                for (int k = 0; k < Eor.Length; k++)
                {
                    byte x = b[i + k];
                    if (x >= (byte)'A' && x <= (byte)'Z') x = (byte)(x + 32);
                    if (x != Eor[k]) { ok = false; break; }
                }
                if (ok) return i + Eor.Length;
            }
            return -1;
        }
    }
}
