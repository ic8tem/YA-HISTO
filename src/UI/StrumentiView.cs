// YA-HISTO - scheda "Strumenti ADIF" (bozzetto approvato da IC8TEM il 30/12/2026): file da unire, colonne da tenere o togliere
// con il loro ordine, profili pronti, colonne da aggiungere, salvataggio sempre in un file nuovo (o con copia di sicurezza).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace YaHisto.UI
{
    public sealed class StrumentiView
    {
        readonly Archivio A;
        readonly Window finestra;
        public readonly Control Vista;

        readonly List<string> file = new List<string>();
        readonly Dictionary<string, List<RecordAdif>> letti = new Dictionary<string, List<RecordAdif>>();
        List<RecordAdif> uniti = new List<RecordAdif>();
        int doppioni;
        List<(string nome, int quanti, string esempio)> colonne = new List<(string, int, string)>();
        List<string> ordine = new List<string>();
        readonly HashSet<string> tenute = new HashSet<string>();
        string profilo = "";

        readonly StackPanel elencoFile, tabella, pillole;
        readonly TextBlock unione, conteggio, descrProfilo, esito, barra;
        readonly CheckBox ancheModo, soloDoveManca;
        readonly ComboBox tipoNuova;
        readonly TextBox campoNuovo, valoreNuovo;

        public StrumentiView(Archivio a, Window w)
        {
            A = a; finestra = w;
            // colonna sinistra: file e unione
            elencoFile = new StackPanel { Spacing = 4 };
            var bAgg = Pal.Pillola(Lingua.L("Aggiungi…", "Add…", "Dodaj…"));
            var bLog = Pal.Pillola(Lingua.L("Log sotto controllo", "Watched logs", "Spremljani dnevniki"));
            var bTogli = Pal.Pillola(Lingua.L("Svuota", "Clear", "Počisti"));
            bAgg.Click += async (s, e) => await AggiungiFile();
            bLog.Click += (s, e) => { foreach (var x in A.Sorgenti) if (!file.Contains(x.Percorso)) file.Add(x.Percorso); Ricarica(); };
            bTogli.Click += (s, e) => { file.Clear(); letti.Clear(); Ricarica(); };
            var rb = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            foreach (var b in new[] { bAgg, bLog, bTogli }) { b.Margin = new Thickness(0, 0, 4, 4); rb.Children.Add(b); }
            var cFile = Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("1 · File da leggere", "1 · Files to read", "1 · Datoteke za branje")), elencoFile, rb } }, new Thickness(10, 8));

            ancheModo = new CheckBox { Content = Lingua.L("anche stesso modo", "same mode too", "tudi isti način"), FontSize = 11 };
            ancheModo.IsCheckedChanged += (s, e) => Unisci();
            unione = new TextBlock { FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
            var cUnione = Pal.Scheda(new StackPanel
            {
                Children =
                {
                    Titolo(Lingua.L("Unione", "Merge", "Združevanje")),
                    new TextBlock { Text = Lingua.L("Doppione = stesso nominativo, minuto e banda", "Duplicate = same callsign, minute and band", "Dvojnik = isti klicni znak, minuta in pas"), FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap },
                    ancheModo, unione
                }
            }, new Thickness(10, 8));
            var sx = new StackPanel { Spacing = 10, Children = { cFile, cUnione } };

            // centro: colonne
            conteggio = new TextBlock { FontSize = 11, Foreground = Pal.Grigio, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
            var testaCol = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            testaCol.Children.Add(new TextBlock { Text = Lingua.L("2 · Colonne", "2 · Columns", "2 · Stolpci"), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo });
            testaCol.Children.Add(conteggio);
            tabella = new StackPanel();
            var legenda = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 6, 0, 0) };
            legenda.Children.Add(Etichetta("WSJT-X", Pal.Verde));
            legenda.Children.Add(Pal.T(Lingua.L("letta da WSJT-X, JTDX o NBMODES", "read by WSJT-X, JTDX or NBMODES", "bere WSJT-X, JTDX ali NBMODES"), 11, null, Pal.Grigio));
            legenda.Children.Add(Etichetta("APP", Pal.Viola));
            legenda.Children.Add(Pal.T(Lingua.L("di un solo programma (Log4OM...)", "of a single program (Log4OM...)", "samo enega programa (Log4OM...)"), 11, null, Pal.Grigio));
            var cCol = Pal.Scheda(new StackPanel { Children = { testaCol, tabella, legenda } }, new Thickness(10, 8));

            // destra: profili, nuova colonna, salvataggio
            pillole = new StackPanel { Orientation = Orientation.Vertical, Spacing = 4 };
            foreach (var p in AdifStrumenti.Profili)
            {
                var pp = p;
                var b = Pal.Pillola(NomeProfilo(p.Nome));
                b.Tag = p.Nome; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Center;
                b.Click += (s, e) => ApplicaProfilo(pp);
                pillole.Children.Add(b);
            }
            descrProfilo = new TextBlock { FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0), Text = Lingua.L("Scegli un profilo o spunta le colonne a mano.", "Pick a profile or tick the columns by hand.", "Izberi profil ali stolpce označi ročno.") };
            var cProf = Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("3 · Profili", "3 · Profiles", "3 · Profili")), pillole, descrProfilo } }, new Thickness(10, 8));

            tipoNuova = new ComboBox { FontSize = 11, HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = new[] { Lingua.L("Valore fisso", "Fixed value", "Stalna vrednost"), Lingua.L("BAND dalla frequenza", "BAND from frequency", "BAND iz frekvence"),
                                      Lingua.L("COUNTRY da cty.dat", "COUNTRY from cty.dat", "COUNTRY iz cty.dat"), Lingua.L("CQZ da cty.dat", "CQZ from cty.dat", "CQZ iz cty.dat") }, SelectedIndex = 0 };
            campoNuovo = new TextBox { FontSize = 11, Text = "MY_GRIDSQUARE", Watermark = Lingua.L("campo", "field", "polje") };
            valoreNuovo = new TextBox { FontSize = 11, Text = A.MioLocatore != "" ? A.MioLocatore : "", Watermark = Lingua.L("valore", "value", "vrednost") };
            tipoNuova.SelectionChanged += (s, e) =>
            {
                int k = tipoNuova.SelectedIndex;
                valoreNuovo.IsEnabled = k == 0;
                if (k == 1) campoNuovo.Text = "BAND"; else if (k == 2) campoNuovo.Text = "COUNTRY"; else if (k == 3) campoNuovo.Text = "CQZ";
            };
            soloDoveManca = new CheckBox { Content = Lingua.L("solo dove manca", "only where missing", "samo kjer manjka"), IsChecked = true, FontSize = 11 };
            var bNuova = Pal.Pillola(Lingua.L("Aggiungi", "Add", "Dodaj"));
            bNuova.HorizontalAlignment = HorizontalAlignment.Stretch; bNuova.HorizontalContentAlignment = HorizontalAlignment.Center;
            bNuova.Click += (s, e) => NuovaColonna();
            var cNuova = Pal.Scheda(new StackPanel { Spacing = 5, Children = { Titolo(Lingua.L("4 · Aggiungi colonna", "4 · Add column", "4 · Dodaj stolpec")), tipoNuova, campoNuovo, valoreNuovo, soloDoveManca, bNuova } }, new Thickness(10, 8));

            var bSalva = Pal.Pillola(Lingua.L("Salva come…", "Save as…", "Shrani kot…"), true);
            bSalva.HorizontalAlignment = HorizontalAlignment.Stretch; bSalva.HorizontalContentAlignment = HorizontalAlignment.Center;
            bSalva.Click += async (s, e) => await Salva();
            esito = new TextBlock { FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0),
                Text = Lingua.L("Gli originali non si toccano. Se scegli un file che esiste, prima se ne fa una copia (.bak).", "Originals are never touched. If you pick an existing file, a copy (.bak) is made first.", "Izvirniki ostanejo nedotaknjeni. Če izbereš obstoječo datoteko, se najprej naredi kopija (.bak).") };
            var cSalva = Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("5 · Salva", "5 · Save", "5 · Shrani")), bSalva, esito } }, new Thickness(10, 8));
            var dx = new StackPanel { Spacing = 10, Children = { cProf, cNuova, cSalva } };

            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("210,*,200") };
            g.Children.Add(sx);
            cCol.Margin = new Thickness(10, 0); Grid.SetColumn(cCol, 1); g.Children.Add(cCol);
            Grid.SetColumn(dx, 2); g.Children.Add(dx);
            barra = new TextBlock { FontSize = 11, Foreground = Pal.Grigio, Margin = new Thickness(0, 8, 0, 0) };
            Vista = new StackPanel { Children = { g, barra } };

            foreach (var x in A.Sorgenti) file.Add(x.Percorso);
            Ricarica();
        }

        static TextBlock Titolo(string s) => new TextBlock { Text = s, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, Margin = new Thickness(0, 0, 0, 6) };

        static Border Etichetta(string s, IBrush c) => new Border
        {
            BorderBrush = c, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(5, 0), Margin = new Thickness(4, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock { Text = s, FontSize = 10, Foreground = c }
        };

        static string NomeProfilo(string n)
        {
            switch (n)
            {
                case "minimo": return Lingua.L("Minimo WSJT-X/JTDX", "Minimum WSJT-X/JTDX", "Najmanj WSJT-X/JTDX");
                case "wsjtx": return Lingua.L("Come lo scrive WSJT-X", "As WSJT-X writes it", "Kot ga piše WSJT-X");
                case "log4om": return Lingua.L("Togli Log4OM", "Strip Log4OM", "Odstrani Log4OM");
                default: return Lingua.L("Tieni tutto", "Keep everything", "Obdrži vse");
            }
        }

        // ------------------------------------------------------------------ dati
        void Ricarica()
        {
            foreach (string f in file.ToList())
            {
                if (letti.ContainsKey(f)) continue;
                try { letti[f] = File.Exists(f) ? AdifStrumenti.Leggi(f) : new List<RecordAdif>(); }
                catch (Exception ex) { letti[f] = new List<RecordAdif>(); esito.Text = Path.GetFileName(f) + ": " + ex.Message; }
            }
            foreach (string k in letti.Keys.ToList()) if (!file.Contains(k)) letti.Remove(k);
            elencoFile.Children.Clear();
            foreach (string f in file)
            {
                var sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = "● " + Path.GetFileName(f), FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = File.Exists(f) ? Pal.Testo : Pal.Rosso, TextTrimming = TextTrimming.CharacterEllipsis });
                sp.Children.Add(new TextBlock { Text = Fmt.N(letti[f].Count) + " QSO", FontSize = 11, Foreground = Pal.Grigio });
                ToolTip.SetTip(sp, f);
                elencoFile.Children.Add(sp);
            }
            if (file.Count == 0) elencoFile.Children.Add(Pal.T(Lingua.L("Nessun file: aggiungine uno.", "No files: add one.", "Ni datotek: dodaj eno."), 11, null, Pal.Grigio));
            Unisci();
        }

        void Unisci()
        {
            uniti = AdifStrumenti.Unisci(file.Where(letti.ContainsKey).Select(f => letti[f]), ancheModo.IsChecked == true, out doppioni);
            int tot = file.Where(letti.ContainsKey).Sum(f => letti[f].Count);
            unione.Inlines = new Avalonia.Controls.Documents.InlineCollection
            {
                new Avalonia.Controls.Documents.Run(Fmt.N(tot)) { FontWeight = FontWeight.SemiBold },
                new Avalonia.Controls.Documents.Run(Lingua.L(" QSO letti\n", " QSOs read\n", " prebranih zvez\n")),
                new Avalonia.Controls.Documents.Run(Fmt.N(doppioni)) { FontWeight = FontWeight.SemiBold, Foreground = Pal.Arancio },
                new Avalonia.Controls.Documents.Run(Lingua.L(" doppioni scartati\n", " duplicates dropped\n", " izpuščenih dvojnikov\n")),
                new Avalonia.Controls.Documents.Run(Fmt.N(uniti.Count)) { FontWeight = FontWeight.SemiBold, Foreground = Pal.Verde },
                new Avalonia.Controls.Documents.Run(Lingua.L(" nel file finale", " in the final file", " v končni datoteki")),
            };
            var prima = new HashSet<string>(colonne.Select(c => c.nome));
            colonne = AdifStrumenti.Colonne(uniti);
            foreach (var c in colonne) if (!prima.Contains(c.nome)) { if (!ordine.Contains(c.nome)) ordine.Add(c.nome); tenute.Add(c.nome); }
            ordine = ordine.Where(o => colonne.Any(c => c.nome == o)).ToList();
            Disegna();
        }

        void ApplicaProfilo(Profilo p)
        {
            var presenti = ordine.ToList();
            var tieni = AdifStrumenti.Applica(p, presenti);
            tenute.Clear(); foreach (var t in tieni) tenute.Add(t);
            if (p.Tieni != null) ordine = tieni.Concat(presenti.Where(x => !tieni.Contains(x))).ToList();
            profilo = p.Nome; descrProfilo.Text = p.Descrizione;
            Disegna();
        }

        void Disegna()
        {
            foreach (var c in pillole.Children.OfType<Button>()) { if ((string)c.Tag == profilo) { if (!c.Classes.Contains("on")) c.Classes.Add("on"); } else c.Classes.Remove("on"); }
            tabella.Children.Clear();
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("28,1.6*,1.1*,1.4*,52") };
            string[] testa = { "", Lingua.L("Campo", "Field", "Polje"), "QSO", Lingua.L("Esempio", "Example", "Primer"), Lingua.L("Ordine", "Order", "Vrstni red") };
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int c = 0; c < testa.Length; c++) Cella(g, 0, c, new TextBlock { Text = testa[c], FontSize = 11, Foreground = Pal.Testa2, FontWeight = FontWeight.Medium }, Pal.TestaTab);
            var info = colonne.ToDictionary(c => c.nome);
            int n = uniti.Count;
            for (int r = 0; r < ordine.Count; r++)
            {
                string nome = ordine[r];
                var ci = info[nome];
                bool on = tenute.Contains(nome);
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                IBrush fondo = on ? Pal.Bianco : Pal.B("#F7F8FA"), testo = on ? Pal.Testo : Pal.B("#A0A8B4");
                var cb = new CheckBox { IsChecked = on, MinHeight = 0, Padding = new Thickness(0), Margin = new Thickness(0) };
                cb.IsCheckedChanged += (s, e) => { if (cb.IsChecked == true) tenute.Add(nome); else tenute.Remove(nome); profilo = ""; Disegna(); };
                Cella(g, r + 1, 0, cb, fondo);
                var nm = new StackPanel { Orientation = Orientation.Horizontal };
                nm.Children.Add(new TextBlock { Text = nome, FontSize = 11.5, FontWeight = FontWeight.SemiBold, Foreground = testo, TextDecorations = on ? null : TextDecorations.Strikethrough });
                if (AdifStrumenti.LettiWsjtx.Contains(nome)) nm.Children.Add(Etichetta("WSJT-X", Pal.Verde));
                else if (nome.StartsWith("APP_")) nm.Children.Add(Etichetta("APP", Pal.Viola));
                Cella(g, r + 1, 1, nm, fondo);
                double perc = n > 0 ? 100.0 * ci.quanti / n : 0;
                var pc = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
                pc.Children.Add(new Border { Width = 50, Height = 6, CornerRadius = new CornerRadius(3), Background = Pal.B("#E6EDF5"), VerticalAlignment = VerticalAlignment.Center,
                    Child = new Border { Width = Math.Max(1, 50 * perc / 100), HorizontalAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(3), Background = on ? Pal.Blu : Pal.BluChiaro } });
                pc.Children.Add(new TextBlock { Text = Math.Round(perc) + "%", FontSize = 11, Foreground = testo });
                Cella(g, r + 1, 2, pc, fondo);
                Cella(g, r + 1, 3, new TextBlock { Text = ci.esempio, FontSize = 11, FontFamily = new FontFamily("monospace"), Foreground = testo, TextTrimming = TextTrimming.CharacterEllipsis }, fondo);
                int rr = r;
                var su = new Button { Content = "↑", FontSize = 11, Padding = new Thickness(5, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Pal.BluScuro };
                var giu = new Button { Content = "↓", FontSize = 11, Padding = new Thickness(5, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Pal.BluScuro };
                su.Click += (s, e) => { if (rr > 0) { (ordine[rr - 1], ordine[rr]) = (ordine[rr], ordine[rr - 1]); Disegna(); } };
                giu.Click += (s, e) => { if (rr < ordine.Count - 1) { (ordine[rr + 1], ordine[rr]) = (ordine[rr], ordine[rr + 1]); Disegna(); } };
                Cella(g, r + 1, 4, new StackPanel { Orientation = Orientation.Horizontal, Children = { su, giu } }, fondo);
            }
            tabella.Children.Add(g);
            int k = ordine.Count(tenute.Contains);
            conteggio.Text = k + Lingua.L(" di ", " of ", " od ") + ordine.Count + Lingua.L(" tenute", " kept", " obdržanih");
            barra.Text = Lingua.L("Anteprima: ", "Preview: ", "Predogled: ") + Fmt.N(uniti.Count) + " QSO · " + k + Lingua.L(" colonne", " columns", " stolpcev");
            if (ordine.Count == 0) tabella.Children.Add(Pal.T(Lingua.L("Nessun campo: aggiungi un file ADIF.", "No fields: add an ADIF file.", "Ni polj: dodaj datoteko ADIF."), 11, null, Pal.Grigio));
        }

        static void Cella(Grid g, int r, int c, Control x, IBrush fondo)
        {
            x.VerticalAlignment = VerticalAlignment.Center;
            var b = new Border { Background = fondo, BorderBrush = Pal.Griglia, BorderThickness = new Thickness(c == 0 ? 1 : 0, r == 0 ? 1 : 0, 1, 1), Padding = new Thickness(5, 2), Child = x };
            Grid.SetRow(b, r); Grid.SetColumn(b, c); g.Children.Add(b);
        }

        // ------------------------------------------------------------------ azioni
        async Task AggiungiFile()
        {
            var r = await finestra.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "ADIF", AllowMultiple = true,
                FileTypeFilter = new[] { new FilePickerFileType("ADIF") { Patterns = new[] { "*.adi", "*.adif", "*.ADI", "*.ADIF" } }, FilePickerFileTypes.All }
            });
            foreach (var f in r) { string p = f.TryGetLocalPath(); if (p != null && !file.Contains(p)) file.Add(p); }
            Ricarica();
        }

        void NuovaColonna()
        {
            string campo = (campoNuovo.Text ?? "").Trim().ToUpperInvariant();
            if (campo == "" || campo.Contains(" ") || campo.Contains("<") || campo.Contains(">") || campo.Contains(":")) { esito.Text = Lingua.L("Nome del campo non valido.", "Invalid field name.", "Neveljavno ime polja."); return; }
            string valore = tipoNuova.SelectedIndex == 1 ? "=banda" : tipoNuova.SelectedIndex == 2 ? "=paese" : tipoNuova.SelectedIndex == 3 ? "=zona" : (valoreNuovo.Text ?? "");
            if (tipoNuova.SelectedIndex == 0 && valore.Trim() == "") { esito.Text = Lingua.L("Scrivi il valore.", "Enter the value.", "Vpiši vrednost."); return; }
            if (tipoNuova.SelectedIndex >= 2 && A.Cty == null) { esito.Text = Lingua.L("Serve cty.dat (Impostazioni).", "cty.dat is needed (Settings).", "Potreben je cty.dat (Nastavitve)."); return; }
            int n = AdifStrumenti.AggiungiColonna(uniti, campo, valore, soloDoveManca.IsChecked == true, A.Cty);
            if (!ordine.Contains(campo)) ordine.Add(campo);
            tenute.Add(campo);
            colonne = AdifStrumenti.Colonne(uniti);
            if (!colonne.Any(c => c.nome == campo)) ordine.Remove(campo);
            esito.Text = campo + Lingua.L(": scritto in ", ": written in ", ": zapisano v ") + Fmt.N(n) + " QSO";
            Disegna();
        }

        async Task Salva()
        {
            var col = ordine.Where(tenute.Contains).ToList();
            if (uniti.Count == 0 || col.Count == 0) { esito.Text = Lingua.L("Niente da salvare.", "Nothing to save.", "Ni česa shraniti."); return; }
            var f = await finestra.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = Lingua.L("Salva il file ADIF", "Save ADIF file", "Shrani datoteko ADIF"),
                SuggestedFileName = "YA-HISTO-" + DateTime.Now.ToString("yyyyMMdd") + ".adi", DefaultExtension = "adi",
                FileTypeChoices = new[] { new FilePickerFileType("ADIF") { Patterns = new[] { "*.adi" } } }
            });
            string p = f?.TryGetLocalPath();
            if (p == null) return;
            if (AdifStrumenti.SembraLogWsjtx(p) && File.Exists(p))
            {
                bool ok = await Conferma(Lingua.L("Stai per sostituire " + Path.GetFileName(p) + ".\nChiudi prima WSJT-X, JTDX, MSHV o NBMODES: se è aperto potrebbe riscriverlo.\nDel file attuale si fa comunque una copia .bak.",
                    "You are about to replace " + Path.GetFileName(p) + ".\nClose WSJT-X, JTDX, MSHV or NBMODES first: if open it may rewrite it.\nA .bak copy of the current file is made anyway.",
                    "Zamenjal boš " + Path.GetFileName(p) + ".\nNajprej zapri WSJT-X, JTDX, MSHV ali NBMODES: če je odprt, ga lahko prepiše.\nKopija .bak trenutne datoteke se naredi v vsakem primeru."));
                if (!ok) return;
            }
            try
            {
                string copia = AdifStrumenti.Scrivi(p, uniti, col);
                esito.Text = Lingua.L("Salvato: ", "Saved: ", "Shranjeno: ") + Path.GetFileName(p) + " · " + Fmt.N(uniti.Count) + " QSO · " + col.Count + Lingua.L(" colonne", " columns", " stolpcev") +
                             (copia != null ? Lingua.L("\nCopia del file precedente: ", "\nCopy of the previous file: ", "\nKopija prejšnje datoteke: ") + Path.GetFileName(copia) : "");
                if (file.Contains(p)) { letti.Remove(p); Ricarica(); }
            }
            catch (Exception ex) { esito.Text = Lingua.L("Non salvato: ", "Not saved: ", "Ni shranjeno: ") + ex.Message; }
        }

        Task<bool> Conferma(string testo)
        {
            var tcs = new TaskCompletionSource<bool>();
            var w = new Window { Title = "YA-HISTO", Width = 460, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, Background = Pal.Fondo, FontFamily = Pal.Inter, Icon = MainWindow.Icona() };
            var si = Pal.Pillola(Lingua.L("Sostituisci", "Replace", "Zamenjaj"), true);
            var no = Pal.Pillola(Lingua.L("Annulla", "Cancel", "Prekliči"));
            bool r = false;
            si.Click += (s, e) => { r = true; w.Close(); };
            no.Click += (s, e) => w.Close();
            w.Closed += (s, e) => tcs.TrySetResult(r);
            var bt = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Children = { no, si } };
            w.Content = new StackPanel { Margin = new Thickness(16), Spacing = 14, Children = { new TextBlock { Text = testo, TextWrapping = TextWrapping.Wrap, FontSize = 13, Foreground = Pal.Testo }, bt } };
            w.ShowDialog(finestra);
            return tcs.Task;
        }
    }
}
