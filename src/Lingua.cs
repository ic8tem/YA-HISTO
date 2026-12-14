// YA-HISTO - italiano e inglese (idea di IU5HIU Simona). Lingua automatica dal sistema, oppure scelta nelle impostazioni
// (chiave "lingua": auto, it, en) o con --lingua it|en dalla riga di comando.
using System.Globalization;

namespace YaHisto
{
    public static class Lingua
    {
        public static bool It = true;

        public static void Imposta(string scelta)
        {
            scelta = (scelta ?? "").Trim().ToLowerInvariant();
            if (scelta == "it") It = true;
            else if (scelta == "en") It = false;
            else
            {
                string s = "";
                try { s = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName; } catch { }
                It = s == "it";
            }
        }

        public static string L(string it, string en) => It ? it : en;
    }
}
