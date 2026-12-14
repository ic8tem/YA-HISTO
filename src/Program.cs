// YA-HISTO - avvio (Windows, Linux, Mac).
//  --version               versione e termina
//  --autotest <cartella>   prova del motore senza finestra (ADIF di prova, lettura a incrementi, statistiche, cty.dat) e termina
//  --schermate <cartella>  immagini delle finestre con dati di prova (per il wiki e per controllare la grafica) e termina
using System;
using Avalonia;
using Avalonia.Media;

namespace YaHisto
{
    internal static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length >= 1 && (args[0] == "--version" || args[0] == "-v")) { Console.WriteLine("YA-HISTO " + AppPaths.Versione); return 0; }
            if (args.Length >= 1 && (args[0] == "--help" || args[0] == "-h"))
            {
                Console.WriteLine("YA-HISTO " + AppPaths.Versione + " - contatore QSO e statistiche ADIF (IC8TEM)\n" +
                    "  --version               versione\n  --autotest <cartella>   prova del motore senza finestra\n  --schermate <cartella>  immagini delle finestre con dati di prova");
                return 0;
            }
            if (args.Length >= 2 && args[0] == "--autotest") return Autotest.Esegui(args[1]);
            Librerie.Prepara();
            if (args.Length >= 2 && args[0] == "--schermate") App.CartellaSchermate = args[1];
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            return Schermate.Esito;
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
                .With(new FontManagerOptions { DefaultFamilyName = "fonts:Inter#Inter" })
                .LogToTrace();
    }
}
