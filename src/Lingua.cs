// YA-HISTO - italiano, inglese (idea di IU5HIU Simona) e sloveno. Lingua automatica dal sistema, oppure scelta nelle impostazioni
// (chiave "lingua": auto, it, en, sl) o con --lingua it|en|sl dalla riga di comando.
using System.Globalization;

namespace YaHisto
{
    public static partial class Lingua
    {
        public static bool It = true;
        public static bool Sl;   // sloveno (con It falso)

        public static void Imposta(string scelta)
        {
            scelta = (scelta ?? "").Trim().ToLowerInvariant();
            Sl = false;
            if (scelta == "it") It = true;
            else if (scelta == "en") It = false;
            else if (scelta == "sl") { It = false; Sl = true; }
            else
            {
                string s = "";
                try { s = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; } catch { }
                It = s == "it"; Sl = s == "sl";
            }
        }

        /// <summary>Testo nella lingua scelta; sl serve solo per le frasi composte, che non sono nell'elenco Sloveno.</summary>
        public static string L(string it, string en, string sl = null)
        {
            if (It) return it;
            if (Sl) { if (sl != null) return sl; string t; if (Sloveno.TryGetValue(it, out t)) return t; }
            return en;
        }

        /// <summary>Numeri con il punto delle migliaia e la virgola dei decimali (italiano e sloveno).</summary>
        public static bool Virgola => It || Sl;
    }
}
