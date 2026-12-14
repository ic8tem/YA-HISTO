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
        readonly CheckBox davanti;
        readonly TextBlock ctyStato;

        public SettingsWindow(Archivio a, MainWindow p)
        {
            A = a; principale = p;
            Title = "YA-HISTO - impostazioni";
            Icon = MainWindow.Icona();
            Width = 560; SizeToContent = SizeToContent.Height; CanResize = false;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            file = A.Sorgenti.Select(s => s.Percorso).ToList();

            var corpo = new StackPanel { Margin = new Thickness(14), Spacing = 10 };

            // file ADIF
            lista = new ListBox { Height = 130, FontSize = 12 };
            Riempi();
            var bAgg = Pal.Pillola("Aggiungi file…");
            var bCerca = Pal.Pillola("Cerca WSJT-X");
            var bTogli = Pal.Pillola("Togli");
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
                    Pal.T("File ADIF sotto controllo", 12, FontWeight.SemiBold),
                    new TextBlock { Text = "Il programma legge solo i QSO aggiunti in coda. Più file insieme: i QSO uguali (nominativo, minuto, banda) contano una volta.", FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 6) },
                    lista, rb
                }
            }, new Thickness(12, 10)));

            // stazione e finestra
            loc = new TextBox { Text = A.Imp.Get("locatore"), Width = 110, Watermark = "JN70CN", FontSize = 12 };
            davanti = new CheckBox { Content = "Finestrina sempre davanti alle altre", IsChecked = A.Imp.GetBool("sempre_davanti"), FontSize = 12 };
            var rl = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            rl.Children.Add(Pal.T("Mio locatore", 12)); rl.Children.Add(loc);
            rl.Children.Add(Pal.T("(vuoto = MY_GRIDSQUARE dei QSO)", 11, null, Pal.Grigio));
            corpo.Children.Add(Pal.Scheda(new StackPanel { Spacing = 6, Children = { Pal.T("Stazione e finestra", 12, FontWeight.SemiBold), rl, davanti } }, new Thickness(12, 10)));

            // cty.dat
            ctyStato = new TextBlock { FontSize = 12, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap };
            StatoCty();
            var bCty = Pal.Pillola("Scarica cty.dat aggiornato");
            bCty.Click += async (s, e) =>
            {
                ctyStato.Text = "scaricamento in corso…";
                string err = await Cty.Scarica();
                if (err != null) { ctyStato.Text = "Non riuscito: " + err; return; }
                A.CaricaCty(); StatoCty();
            };
            corpo.Children.Add(Pal.Scheda(new StackPanel { Spacing = 6, Children = { Pal.T("Paesi e zone (cty.dat di AD1C)", 12, FontWeight.SemiBold), ctyStato, bCty } }, new Thickness(12, 10)));

            var bOk = Pal.Pillola("Salva", true); bOk.MinWidth = 90; bOk.HorizontalContentAlignment = HorizontalAlignment.Center;
            var bAnn = Pal.Pillola("Annulla");
            bOk.Click += (s, e) => Salva();
            bAnn.Click += (s, e) => Close();
            var rf = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
            rf.Children.Add(bAnn); rf.Children.Add(bOk);
            corpo.Children.Add(rf);

            var dock = new DockPanel();
            var testa = Pal.Testata("Impostazioni", "versione " + AppPaths.Versione, null);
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
            ctyStato.Text = A.Cty != null ? A.Cty.Percorso + " (" + Fmt.Data(A.Cty.Data) + ", " + A.Cty.Entita.Count + " entità)" : "cty.dat non trovato: senza, il DX Marathon non si calcola.";
        }

        void Salva()
        {
            string g = Locatore.Pulisci(loc.Text);
            A.Imp.Set("locatore", g);
            bool d = davanti.IsChecked == true;
            A.Imp.Set("sempre_davanti", d);
            principale.Topmost = d;
            var prima = A.Sorgenti.Select(s => s.Percorso).ToList();
            if (!prima.SequenceEqual(file))
            {
                A.Imp.FileAdif = file;
                A.ImpostaFile(file);
            }
            else A.Versione++;
            principale.Ciclo();
            Close();
        }
    }
}
