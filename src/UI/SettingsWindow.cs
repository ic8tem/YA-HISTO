// YA-HISTO - impostazioni: file ADIF da tenere sotto controllo, locatore, finestra sempre davanti, cty.dat.
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace YaHisto.UI
{
    public sealed class SettingsWindow : Window
    {
        readonly Archivio A;
        readonly MainWindow principale;
        readonly ListBox lista;
        readonly List<string> file;
        readonly TextBox loc;
        readonly CheckBox davanti, orizz;
        readonly TextBlock ctyStato;
        readonly ComboBox inizio, lingua;

        public SettingsWindow(Archivio a, MainWindow p)
        {
            A = a; principale = p;
            Title = Lingua.L("YA-HISTO - impostazioni", "YA-HISTO - settings");
            Icon = MainWindow.Icona();
            Width = 640; SizeToContent = SizeToContent.Height; CanResize = false;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            file = A.Sorgenti.Select(s => s.Percorso).ToList();

            var corpo = new StackPanel { Margin = new Thickness(14), Spacing = 10 };

            // file ADIF
            lista = new ListBox { Height = 130, FontSize = 12 };
            Riempi();
            var bAgg = Pal.Pillola(Lingua.L("Aggiungi file…", "Add file…"));
            var bCerca = Pal.Pillola(Lingua.L("Cerca WSJT-X", "Find WSJT-X"));
            var bTogli = Pal.Pillola(Lingua.L("Togli", "Remove"));
            bAgg.Click += async (s, e) =>
            {
                var r = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = "File ADIF", AllowMultiple = true,
                    FileTypeFilter = new[] { new FilePickerFileType("ADIF") { Patterns = new[] { "*.adi", "*.adif", "*.ADI", "*.ADIF" } }, FilePickerFileTypes.All }
                });
                foreach (var f in r) { string pth = f.TryGetLocalPath(); if (pth != null && !file.Contains(pth)) file.Add(pth); }
                Riempi();
            };
            bCerca.Click += (s, e) => { foreach (string pth in Archivio.CercaFileNoti()) if (!file.Contains(pth)) file.Add(pth); Riempi(); };
            bTogli.Click += (s, e) => { int i = lista.SelectedIndex; if (i >= 0 && i < file.Count) { file.RemoveAt(i); Riempi(); } };
            var rb = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 6, 0, 0) };
            rb.Children.Add(bAgg); rb.Children.Add(bCerca); rb.Children.Add(bTogli);
            corpo.Children.Add(Pal.Scheda(new StackPanel
            {
                Children =
                {
                    Pal.T(Lingua.L("File ADIF sotto controllo", "ADIF files being watched"), 12, FontWeight.SemiBold),
                    new TextBlock { Text = Lingua.L("Il programma legge solo i QSO aggiunti in coda. Più file insieme: i QSO uguali (nominativo, minuto, banda) contano una volta.", "Only QSOs appended at the end are read. Several files together: identical QSOs (callsign, minute, band) count once."), FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) },
                    lista, rb
                }
            }, new Thickness(12, 10)));

            // stazione e finestra
            loc = new TextBox { Text = A.Imp.Get("locatore"), Width = 110, Watermark = "JN70CN", FontSize = 12 };
            davanti = new CheckBox { Content = Lingua.L("Finestrina sempre davanti alle altre", "Keep the small window on top"), IsChecked = A.Imp.GetBool("sempre_davanti"), FontSize = 12 };
            inizio = new ComboBox { FontSize = 12, Width = 90, ItemsSource = Enumerable.Range(0, 24).Select(h => h.ToString("00") + ":00").ToList(), SelectedIndex = Giornata.Ora };
            lingua = new ComboBox { FontSize = 12, Width = 130, ItemsSource = new[] { Lingua.L("automatica", "automatic"), "Italiano", "English", "Slovenščina" } };
            string lg = A.Imp.Get("lingua", "auto");
            lingua.SelectedIndex = lg == "it" ? 1 : lg == "en" ? 2 : lg == "sl" ? 3 : 0;
            var rg = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            rg.Children.Add(Pal.T(Lingua.L("La giornata comincia alle", "Work day starts at"), 12)); rg.Children.Add(inizio);
            rg.Children.Add(Pal.T(Lingua.L("(ora locale)", "(local time)"), 11, null, Pal.Grigio));
            rg.Children.Add(Pal.T(Lingua.L("Lingua", "Language"), 12)); rg.Children.Add(lingua);
            ToolTip.SetTip(inizio, Lingua.L("Per chi opera fino a notte: con 07:00 i QSO dalle 7 di mattina alle 6:59 del giorno dopo sono nella stessa giornata.", "For late operators: with 07:00, QSOs from 7 in the morning to 6:59 the next day belong to the same day."));
            orizz = new CheckBox { Content = Lingua.L("Finestrina orizzontale (striscia)", "Horizontal strip instead of the small window"), IsChecked = A.Imp.GetBool("orizzontale"), FontSize = 12 };
            var rl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            rl.Children.Add(Pal.T(Lingua.L("Mio locatore", "My locator"), 12)); rl.Children.Add(loc);
            rl.Children.Add(Pal.T(Lingua.L("(vuoto = MY_GRIDSQUARE dei QSO)", "(empty = MY_GRIDSQUARE of the QSOs)"), 11, null, Pal.Grigio));
            corpo.Children.Add(Pal.Scheda(new StackPanel { Spacing = 6, Children = { Pal.T(Lingua.L("Stazione, giornata e lingua", "Station, work day and language"), 12, FontWeight.SemiBold), rl, rg, davanti, orizz } }, new Thickness(12, 10)));

            // cty.dat
            ctyStato = new TextBlock { FontSize = 12, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap };
            StatoCty();
            var bCty = Pal.Pillola(Lingua.L("Scarica cty.dat aggiornato", "Download latest cty.dat"));
            bCty.Click += async (s, e) =>
            {
                ctyStato.Text = Lingua.L("scaricamento in corso…", "downloading…");
                string err = await Cty.Scarica();
                if (err != null) { ctyStato.Text = Lingua.L("Non riuscito: ", "Failed: ") + err; return; }
                A.CaricaCty(); StatoCty();
            };
            corpo.Children.Add(Pal.Scheda(new StackPanel { Spacing = 6, Children = { Pal.T(Lingua.L("Paesi e zone (cty.dat di AD1C)", "Countries and zones (AD1C cty.dat)"), 12, FontWeight.SemiBold), ctyStato, bCty } }, new Thickness(12, 10)));

            var bOk = Pal.Pillola(Lingua.L("Salva", "Save"), true); bOk.MinWidth = 90; bOk.HorizontalContentAlignment = HorizontalAlignment.Center;
            var bAnn = Pal.Pillola(Lingua.L("Annulla", "Cancel"));
            bOk.Click += (s, e) => Salva();
            bAnn.Click += (s, e) => Close();
            var rf = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
            rf.Children.Add(bAnn); rf.Children.Add(bOk);
            corpo.Children.Add(rf);

            var dock = new DockPanel();
            var testa = Pal.Testata(Lingua.L("Impostazioni", "Settings"), Lingua.L("versione ", "version ") + AppPaths.Versione, null);
            DockPanel.SetDock(testa, Dock.Top); dock.Children.Add(testa);
            dock.Children.Add(corpo);
            Content = dock;
        }

        void Riempi()
        {
            lista.ItemsSource = null;
            lista.ItemsSource = file.Select(f => f).ToList();
        }

        void StatoCty()
        {
            ctyStato.Text = A.Cty != null ? A.Cty.Percorso + " (" + Fmt.Data(A.Cty.Data) + ", " + A.Cty.Entita.Count + Lingua.L(" entità)", " entities)") : Lingua.L("cty.dat non trovato: senza, il DX Marathon non si calcola.", "cty.dat not found: without it the DX Marathon can't be computed.");
        }

        void Salva()
        {
            string g = Locatore.Pulisci(loc.Text);
            A.Imp.Set("locatore", g);
            bool d = davanti.IsChecked == true;
            A.Imp.Set("sempre_davanti", d);
            principale.Topmost = d;
            if (inizio.SelectedIndex >= 0) { Giornata.Ora = inizio.SelectedIndex; A.Imp.Set("inizio_giornata", Giornata.Ora); }
            string lg = lingua.SelectedIndex == 1 ? "it" : lingua.SelectedIndex == 2 ? "en" : lingua.SelectedIndex == 3 ? "sl" : "auto";
            bool cambiaLingua = lg != A.Imp.Get("lingua", "auto");
            bool o = orizz.IsChecked == true;
            bool cambiaForma = o != A.Imp.GetBool("orizzontale");
            A.Imp.Set("orizzontale", o);
            A.Imp.Set("lingua", lg);
            var prima = A.Sorgenti.Select(s => s.Percorso).ToList();
            if (!prima.SequenceEqual(file))
            {
                A.Imp.FileAdif = file;
                A.ImpostaFile(file);
            }
            else A.Versione++;
            Close();
            if (cambiaLingua || cambiaForma)
            {
                // nuova lingua: si ricostruisce la finestrina (la finestra statistiche si chiude)
                Lingua.Imposta(lg);
                principale.Ricrea();
            }
            else { principale.RicostruisciEtichette(); principale.Ciclo(); }
        }
    }
}
