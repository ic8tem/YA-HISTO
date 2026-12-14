// YA-HISTO - archivio dei QSO letti da tutti i file, senza doppioni (stesso nominativo, minuto e banda).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace YaHisto
{
    public sealed class Archivio
    {
        public static Archivio Corrente;

        public readonly Impostazioni Imp;
        public readonly List<Sorgente> Sorgenti = new List<Sorgente>();
        public List<Qso> Tutti = new List<Qso>();          // in ordine di tempo
        readonly HashSet<string> chiavi = new HashSet<string>();
        public Cty Cty;
        public string StatoCty = "";
        public Qso Ultimo;                                 // ultimo QSO arrivato dai file (non il piu' recente per data)
        public int Versione;                               // cresce a ogni cambiamento
        public double UltimaLetturaSec;
        public Func<DateTime> Adesso = () => DateTime.UtcNow;

        public Archivio(Impostazioni imp) { Imp = imp; }

        public string MioLocatore
        {
            get
            {
                string g = Locatore.Pulisci(Imp.Get("locatore"));
                if (g != "") return g;
                for (int i = Tutti.Count - 1; i >= 0 && i >= Tutti.Count - 50; i--) if (Tutti[i].MyGrid != "") return Tutti[i].MyGrid;
                return "";
            }
        }

        public void CaricaCty()
        {
            foreach (string p in Cty.PercorsiNoti())
            {
                try
                {
                    if (!File.Exists(p)) continue;
                    var c = Cty.Carica(p);
                    if (c.Entita.Count < 100) continue;
                    Cty = c;
                    StatoCty = "cty.dat " + Fmt.DataBreve(c.Data) + " " + c.Data.Year;
                    foreach (var q in Tutti) Cty.Assegna(q);
                    Versione++;
                    return;
                }
                catch { }
            }
            StatoCty = Lingua.L("cty.dat assente", "cty.dat missing");
        }

        public void ImpostaFile(IEnumerable<string> percorsi)
        {
            Sorgenti.Clear();
            foreach (string p in percorsi) Sorgenti.Add(new Sorgente(p));
            Tutti = new List<Qso>(); chiavi.Clear(); Ultimo = null;
            Versione++;
        }

        /// <summary>Controlla i file e aggiunge i QSO nuovi. true se qualcosa e' cambiato.</summary>
        public bool Aggiorna()
        {
            var t0 = DateTime.UtcNow;
            bool cambiato = false, ricostruisci = false;
            var arrivati = new List<Qso>();
            foreach (var s in Sorgenti)
            {
                bool riletto;
                var nuovi = s.LeggiNuovi(out riletto);
                if (riletto) ricostruisci = true;
                arrivati.AddRange(nuovi);
            }
            if (ricostruisci)
            {
                // un file e' stato riscritto: si rileggono tutti da capo
                foreach (var s in Sorgenti) { s.Posizione = 0; s.Lunghezza = -1; s.Letti = 0; }
                Tutti = new List<Qso>(); chiavi.Clear(); arrivati.Clear();
                foreach (var s in Sorgenti) { bool r; arrivati.AddRange(s.LeggiNuovi(out r)); }
                cambiato = true;
            }
            if (arrivati.Count > 0)
            {
                bool inOrdine = true;
                DateTime ultimo = Tutti.Count > 0 ? Tutti[Tutti.Count - 1].Utc : DateTime.MinValue;
                foreach (var q in arrivati)
                {
                    if (!chiavi.Add(q.Chiave)) continue;
                    if (Cty != null) Cty.Assegna(q);
                    if (q.Utc < ultimo) inOrdine = false;
                    ultimo = q.Utc > ultimo ? q.Utc : ultimo;
                    Tutti.Add(q);
                    Ultimo = q;
                    cambiato = true;
                }
                if (!inOrdine) Tutti.Sort((a, b) => a.Utc.CompareTo(b.Utc));
            }
            if (cambiato) Versione++;
            UltimaLetturaSec = (DateTime.UtcNow - t0).TotalSeconds;
            return cambiato;
        }

        /// <summary>File ADIF di WSJT-X (e JTDX, MSHV) presenti su questo computer, anche delle altre copie ("WSJT-X - nome").</summary>
        public static List<string> CercaFileNoti()
        {
            var l = new List<string>();
            var cartelle = new List<string>();
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (OperatingSystem.IsWindows()) cartelle.Add(local);
            else if (OperatingSystem.IsMacOS()) cartelle.Add(Path.Combine(home, "Library", "Application Support"));
            else cartelle.Add(Path.Combine(home, ".local", "share"));
            foreach (string c in cartelle)
            {
                try
                {
                    if (!Directory.Exists(c)) continue;
                    foreach (string d in Directory.GetDirectories(c))
                    {
                        string n = Path.GetFileName(d);
                        if (!(n.StartsWith("WSJT-X", StringComparison.OrdinalIgnoreCase) || n.StartsWith("JTDX", StringComparison.OrdinalIgnoreCase))) continue;
                        foreach (string f in new[] { "wsjtx_log.adi", "jtdx_log.adi" })
                        {
                            string p = Path.Combine(d, f);
                            if (File.Exists(p)) l.Add(p);
                        }
                    }
                }
                catch { }
            }
            return l;
        }
    }
}
