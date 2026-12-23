// YA-HISTO - bande radioamatoriali, locatori Maidenhead, distanze.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace YaHisto
{
    public static class Bande
    {
        // nome ADIF (minuscolo), limiti in MHz, nome da mostrare
        static readonly (string n, double lo, double hi, string vista)[] T =
        {
            ("2190m",0.1357,0.1378,"2190 m"),("630m",0.472,0.479,"630 m"),("160m",1.8,2.0,"160 m"),("80m",3.5,4.0,"80 m"),
            ("60m",5.06,5.45,"60 m"),("40m",7.0,7.3,"40 m"),("30m",10.1,10.15,"30 m"),("20m",14.0,14.35,"20 m"),
            ("17m",18.068,18.168,"17 m"),("15m",21.0,21.45,"15 m"),("12m",24.89,24.99,"12 m"),("10m",28.0,29.7,"10 m"),
            ("8m",40.0,45.0,"8 m"),("6m",50.0,54.0,"6 m"),("5m",54.000001,69.9,"5 m"),("4m",70.0,71.0,"4 m"),
            ("2m",144.0,148.0,"2 m"),("1.25m",222.0,225.0,"1.25 m"),("70cm",420.0,450.0,"70 cm"),("33cm",902.0,928.0,"33 cm"),
            ("23cm",1240.0,1300.0,"23 cm"),("13cm",2300.0,2450.0,"13 cm"),("9cm",3300.0,3500.0,"9 cm"),("6cm",5650.0,5925.0,"6 cm"),
            ("3cm",10000.0,10500.0,"3 cm"),("1.25cm",24000.0,24250.0,"1.25 cm"),("6mm",47000.0,47200.0,"6 mm"),("4mm",75500.0,81000.0,"4 mm"),
        };

        public static string Normalizza(string b)
        {
            string s = (b ?? "").Trim().ToLowerInvariant().Replace(" ", "").Replace(",", ".");
            return s;
        }

        public static string DaFrequenza(double mhz)
        {
            foreach (var x in T) if (mhz >= x.lo && mhz <= x.hi) return x.n;
            return "";
        }

        public static string Vista(string n)
        {
            foreach (var x in T) if (x.n == n) return x.vista;
            return n;
        }

        /// <summary>Ordine delle bande: dalla piu' lunga alla piu' corta, le sconosciute in fondo.</summary>
        public static int Ordine(string n)
        {
            for (int i = 0; i < T.Length; i++) if (T[i].n == n) return i;
            return 1000;
        }
    }

    public static class Locatore
    {
        public static string Pulisci(string g)
        {
            string s = (g ?? "").Trim().ToUpperInvariant();
            if (s.Length >= 4 && Valido(s.Substring(0, 4))) return s.Length >= 6 ? s.Substring(0, 6) : s.Substring(0, 4);
            return "";
        }

        public static bool Valido(string s4)
        {
            return s4.Length >= 4 && s4[0] >= 'A' && s4[0] <= 'R' && s4[1] >= 'A' && s4[1] <= 'R' && char.IsDigit(s4[2]) && char.IsDigit(s4[3]);
        }

        public static string Quadrato(string g) => g != null && g.Length >= 4 ? g.Substring(0, 4) : "";
        public static string Campo(string g) => g != null && g.Length >= 2 ? g.Substring(0, 2) : "";

        /// <summary>Centro del locatore in gradi (lat, lon).</summary>
        public static bool Coordinate(string g, out double lat, out double lon)
        {
            lat = lon = 0;
            if (string.IsNullOrEmpty(g) || g.Length < 4 || !Valido(g)) return false;
            lon = (g[0] - 'A') * 20 - 180 + (g[2] - '0') * 2;
            lat = (g[1] - 'A') * 10 - 90 + (g[3] - '0');
            if (g.Length >= 6 && char.IsLetter(g[4]) && char.IsLetter(g[5]))
            {
                lon += (char.ToUpperInvariant(g[4]) - 'A') * (2.0 / 24) + 1.0 / 24;
                lat += (char.ToUpperInvariant(g[5]) - 'A') * (1.0 / 24) + 0.5 / 24;
            }
            else { lon += 1; lat += 0.5; }
            return true;
        }

        public static double DistanzaKm(string a, string b)
        {
            double la1, lo1, la2, lo2;
            if (!Coordinate(a, out la1, out lo1) || !Coordinate(b, out la2, out lo2)) return -1;
            return DistanzaKm(la1, lo1, la2, lo2);
        }

        public static double DistanzaKm(double la1, double lo1, double la2, double lo2)
        {
            double r = Math.PI / 180;
            double d = Math.Sin((la2 - la1) * r / 2), e = Math.Sin((lo2 - lo1) * r / 2);
            double h = d * d + Math.Cos(la1 * r) * Math.Cos(la2 * r) * e * e;
            return 2 * 6371.0 * Math.Asin(Math.Min(1, Math.Sqrt(h)));
        }
    }

    /// <summary>Numeri e date all'italiana senza dipendere dalle impostazioni internazionali del sistema.</summary>
    public static class Fmt
    {
        static readonly string[] MesiIt = { "gennaio", "febbraio", "marzo", "aprile", "maggio", "giugno", "luglio", "agosto", "settembre", "ottobre", "novembre", "dicembre" };
        static readonly string[] MesiEn = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };
        static readonly string[] BreviIt = { "gen", "feb", "mar", "apr", "mag", "giu", "lug", "ago", "set", "ott", "nov", "dic" };
        static readonly string[] BreviEn = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        static readonly string[] MesiSl = { "januar", "februar", "marec", "april", "maj", "junij", "julij", "avgust", "september", "oktober", "november", "december" };
        static readonly string[] BreviSl = { "jan", "feb", "mar", "apr", "maj", "jun", "jul", "avg", "sep", "okt", "nov", "dec" };
        public static string[] Mesi => Lingua.It ? MesiIt : Lingua.Sl ? MesiSl : MesiEn;
        public static string[] MesiBrevi => Lingua.It ? BreviIt : Lingua.Sl ? BreviSl : BreviEn;

        public static string N(long v)
        {
            string s = Math.Abs(v).ToString(CultureInfo.InvariantCulture);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (i > 0 && (s.Length - i) % 3 == 0) sb.Append(Lingua.Virgola ? '.' : ',');
                sb.Append(s[i]);
            }
            return (v < 0 ? "-" : "") + sb.ToString();
        }

        public static string D1(double v) { string r = v.ToString("0.0", CultureInfo.InvariantCulture); return Lingua.Virgola ? r.Replace('.', ',') : r; }
        public static string Maiusc(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
        public static string Data(DateTime d) => d.Day + (Lingua.Sl ? ". " : " ") + Mesi[d.Month - 1] + " " + d.Year;
        public static string DataBreve(DateTime d) => d.Day + (Lingua.Sl ? ". " : " ") + MesiBrevi[d.Month - 1];
        public static string Ora(DateTime d) => d.ToString("HH:mm", CultureInfo.InvariantCulture) + "z";
        public static string Perc(double p) => (p >= 0 ? "+" : "") + Math.Round(p).ToString(CultureInfo.InvariantCulture) + "%";
    }
}
