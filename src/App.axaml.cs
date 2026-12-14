// YA-HISTO - applicazione: impostazioni, file ADIF, cty.dat e finestra principale (o le schermate di prova).
using System;
using System.IO;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using YaHisto.UI;

namespace YaHisto
{
    public partial class App : Application
    {
        public static string CartellaSchermate;

        public override void Initialize() => AvaloniaXamlLoader.Load(this);

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
            {
                if (CartellaSchermate != null) { Schermate.Avvia(d, CartellaSchermate); base.OnFrameworkInitializationCompleted(); return; }
                var imp = Impostazioni.Carica();
                if (!Program.LinguaDaRiga) Lingua.Imposta(imp.Get("lingua", "auto"));
                Giornata.Ora = Math.Max(0, Math.Min(23, (int)imp.GetD("inizio_giornata", 7)));
                var a = new Archivio(imp);
                Archivio.Corrente = a;
                var file = imp.FileAdif;
                if (imp.Get("file_adif", null) == null)
                {
                    // primo avvio: i log di WSJT-X (e JTDX) trovati su questo computer
                    file = Archivio.CercaFileNoti();
                    imp.FileAdif = file;
                }
                a.ImpostaFile(file);
                a.CaricaCty();
                var w = new MainWindow(a);
                d.MainWindow = w;
                if (a.Cty == null)
                {
                    // senza cty.dat si prova a scaricarlo una volta, senza disturbare
                    System.Threading.Tasks.Task.Run(async () =>
                    {
                        string err = await Cty.Scarica();
                        if (err == null) Avalonia.Threading.Dispatcher.UIThread.Post(() => { a.CaricaCty(); w.Aggiorna(); });
                    });
                }
            }
            base.OnFrameworkInitializationCompleted();
        }
    }
}
