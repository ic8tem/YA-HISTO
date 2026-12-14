// YA-HISTO - cartelle e impostazioni. Come YA-NEC: tutto nella cartella "data" accanto al programma (su Mac accanto a YA-HISTO.app),
// mai in AppData. Se la cartella del programma non e' scrivibile si usa la cartella personale dell'utente.
// Le impostazioni (data/ya-histo.ini, chiave=valore) conservano anche le chiavi che il programma non conosce.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace YaHisto
{
    public static class AppPaths
    {
        static string data;

        public static string Versione
        {
            get
            {
                var a = Assembly.GetExecutingAssembly();
                var iv = a.GetCustomAttribute<AssemblyInformationalVersionAttribute>();
                string v = iv != null ? iv.InformationalVersion : a.GetName().Version.ToString();
                int p = v.IndexOf('+');
                return p > 0 ? v.Substring(0, p) : v;
            }
        }

        public static string Base
        {
            get
            {
                string b = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                // Mac: .../YA-HISTO/YA-HISTO.app/Contents/MacOS -> .../YA-HISTO
                if (b.EndsWith(Path.Combine(".app", "Contents", "MacOS"), StringComparison.Ordinal))
                    b = Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(b)));
                return b;
            }
        }

        public static string DataDir
        {
            get
            {
                if (data != null) return data;
                string d = Path.Combine(Base, "data");
                try
                {
                    Directory.CreateDirectory(d);
                    string prova = Path.Combine(d, ".prova");
                    File.WriteAllText(prova, "");
                    File.Delete(prova);
                }
                catch
                {
                    d = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "YA-HISTO", "data");
                    try { Directory.CreateDirectory(d); } catch { }
                }
                data = d;
                return d;
            }
            set { data = value; }
        }
    }

    public sealed class Impostazioni
    {
        readonly Dictionary<string, string> v = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        readonly List<string> ordine = new List<string>();
        string File => Path.Combine(AppPaths.DataDir, "ya-histo.ini");
        public bool Nuove { get; private set; } = true;

        public static Impostazioni Carica()
        {
            var s = new Impostazioni();
            try
            {
                if (System.IO.File.Exists(s.File))
                {
                    s.Nuove = false;
                    foreach (string r in System.IO.File.ReadAllLines(s.File))
                    {
                        int i = r.IndexOf('=');
                        if (i <= 0 || r.TrimStart().StartsWith("#")) continue;
                        s.Imposta(r.Substring(0, i).Trim(), r.Substring(i + 1));
                    }
                }
            }
            catch { }
            return s;
        }

        void Imposta(string k, string val)
        {
            if (!v.ContainsKey(k)) ordine.Add(k);
            v[k] = val;
        }

        public string Get(string k, string def = "") { string r; return v.TryGetValue(k, out r) ? r : def; }
        public bool GetBool(string k, bool def = false) { string r = Get(k, def ? "1" : "0"); return r == "1" || r.Equals("true", StringComparison.OrdinalIgnoreCase); }
        public double GetD(string k, double def)
        {
            double d; return double.TryParse(Get(k, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d) ? d : def;
        }

        public void Set(string k, string val) { Imposta(k, val ?? ""); Salva(); }
        public void Set(string k, bool b) => Set(k, b ? "1" : "0");
        public void Set(string k, double d) => Set(k, d.ToString(System.Globalization.CultureInfo.InvariantCulture));

        public List<string> FileAdif
        {
            get
            {
                var l = new List<string>();
                foreach (string x in Get("file_adif").Split('|')) if (x.Trim().Length > 0) l.Add(x.Trim());
                return l;
            }
            set { Set("file_adif", string.Join("|", value)); }
        }

        public void Salva()
        {
            try
            {
                // si rilegge il file per non perdere chiavi scritte da un'altra copia del programma
                var su = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                if (System.IO.File.Exists(File))
                    foreach (string r in System.IO.File.ReadAllLines(File))
                    {
                        int i = r.IndexOf('=');
                        if (i > 0 && !r.TrimStart().StartsWith("#")) { string k = r.Substring(0, i).Trim(); su[k] = r.Substring(i + 1); if (!v.ContainsKey(k)) Imposta(k, su[k]); }
                    }
                var righe = new List<string> { "# YA-HISTO - impostazioni" };
                foreach (string k in ordine) righe.Add(k + "=" + v[k]);
                System.IO.File.WriteAllLines(File, righe);
                Nuove = false;
            }
            catch { }
        }
    }
}
