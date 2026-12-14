// YA-HISTO - finestra delle statistiche: Mesi e anni, Mappa di calore, Bande e quadrati, DX Marathon.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace YaHisto.UI
{
    public sealed class StatsWindow : Window
    {
        readonly Archivio A;
        readonly ComboBox cbAnno, cbBanda;
        readonly ContentControl contenuto;
        readonly ScrollViewer scorri;
        readonly TextBlock statoSx, statoDx, sottotitolo1, sottotitolo2;
        readonly List<Button> schede = new List<Button>();
        public static readonly string[] NomiSchede = { "Mesi e anni", "Mappa di calore", "Bande e quadrati", "DX Marathon" };
        int scheda, versioneVista = -1;
        bool riempio;
        List<int> anniCombo = new List<int>();
        List<string> bandeCombo = new List<string>();

        public StatsWindow(Archivio a)
        {
            A = a;
            Title = "YA-HISTO " + AppPaths.Versione + " - statistiche";
            Icon = MainWindow.Icona();
            Width = A.Imp.GetD("stat_w", 900); Height = A.Imp.GetD("stat_h", 680); MinWidth = 720; MinHeight = 480;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            scheda = (int)A.Imp.GetD("stat_scheda", 0);
            if (scheda < 0 || scheda > 3) scheda = 0;

            cbAnno = new ComboBox { MinWidth = 110, FontSize = 12, CornerRadius = new CornerRadius(14), Background = Pal.Bianco, Foreground = Pal.Testo, BorderBrush = Pal.Bianco };
            cbBanda = new ComboBox { MinWidth = 130, FontSize = 12, CornerRadius = new CornerRadius(14), Background = Pal.Bianco, Foreground = Pal.Testo, BorderBrush = Pal.Bianco };
            var bCsv = Pal.Pillola("Esporta CSV");
            bCsv.Click += async (s, e) => await EsportaCsv();
            cbAnno.SelectionChanged += (s, e) => { if (!riempio) Ricostruisci(); };
            cbBanda.SelectionChanged += (s, e) => { if (!riempio) Ricostruisci(); };
            var destra = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            destra.Children.Add(Pal.T("Anno", 11, null, Pal.NotteTesto)); destra.Children.Add(cbAnno);
            destra.Children.Add(Pal.T("Banda", 11, null, Pal.NotteTesto)); destra.Children.Add(cbBanda);
            destra.Children.Add(bCsv);

            var testa = Pal.Testata("Statistiche", "", destra);
            var sotto = (StackPanel)((Grid)testa.Child).Children[1];
            sottotitolo1 = (TextBlock)sotto.Children[0]; sottotitolo2 = (TextBlock)sotto.Children[1];

            var barraSchede = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            for (int i = 0; i < NomiSchede.Length; i++)
            {
                int k = i;
                var b = new Button { Content = NomiSchede[i] };
                b.Classes.Add("tab");
                b.Click += (s, e) => { scheda = k; A.Imp.Set("stat_scheda", k); Ricostruisci(); };
                schede.Add(b); barraSchede.Children.Add(b);
            }
            var tb = new Border { Background = Pal.Notte, Padding = new Thickness(10, 0, 10, 6), Child = barraSchede };

            statoSx = new TextBlock { FontSize = 11, Foreground = Pal.B("#E6EDF5") };
            statoDx = new TextBlock { FontSize = 11, Foreground = Pal.B("#E6EDF5"), HorizontalAlignment = HorizontalAlignment.Right };
            var gs = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            gs.Children.Add(statoSx); Grid.SetColumn(statoDx, 1); gs.Children.Add(statoDx);
            var barra = new Border { Background = Pal.Notte, Padding = new Thickness(12, 4), Child = gs };

            contenuto = new ContentControl { Margin = new Thickness(12) };
            scorri = new ScrollViewer { Content = contenuto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

            var dock = new DockPanel();
            DockPanel.SetDock(testa, Dock.Top); dock.Children.Add(testa);
            DockPanel.SetDock(tb, Dock.Top); dock.Children.Add(tb);
            DockPanel.SetDock(barra, Dock.Bottom); dock.Children.Add(barra);
            dock.Children.Add(scorri);
            Content = dock;

            Closing += (s, e) => { try { A.Imp.Set("stat_w", Width); A.Imp.Set("stat_h", Height); } catch { } };
            RiempiFiltri(true);
            Ricostruisci();
        }

        public int Scheda { get => scheda; set { scheda = value; Ricostruisci(); } }

        public void AggiornaSeCambiato()
        {
            if (A.Versione == versioneVista) return;
            RiempiFiltri(false);
            Ricostruisci();
        }

        void RiempiFiltri(bool primaVolta)
        {
            riempio = true;
            try
            {
                int annoPrima = AnnoScelto; string bandaPrima = BandaScelta;
                var anni = Statistiche.Anni(A.Tutti); anni.Reverse();
                var bande = A.Tutti.Select(q => q.Band).Distinct().OrderBy(b => Bande.Ordine(b)).ThenBy(b => b).ToList();
                if (!anni.SequenceEqual(anniCombo))
                {
                    anniCombo = anni;
                    var voci = new List<string> { "Tutti" }; voci.AddRange(anni.Select(x => x.ToString()));
                    cbAnno.ItemsSource = voci;
                    int now = A.Adesso().Year;
                    int vuoi = primaVolta ? (anni.Contains(now) ? now : 0) : annoPrima;
                    int idx = vuoi == 0 ? 0 : anni.IndexOf(vuoi) + 1;
                    cbAnno.SelectedIndex = idx < 0 ? 0 : idx;
                }
                if (!bande.SequenceEqual(bandeCombo))
                {
                    bandeCombo = bande;
                    var voci = new List<string> { "Tutte" }; voci.AddRange(bande.Select(Bande.Vista));
                    cbBanda.ItemsSource = voci;
                    int idx = bandaPrima == "" ? 0 : bande.IndexOf(bandaPrima) + 1;
                    cbBanda.SelectedIndex = idx < 0 ? 0 : idx;
                }
            }
            finally { riempio = false; }
        }

        int AnnoScelto => cbAnno.SelectedIndex > 0 && cbAnno.SelectedIndex - 1 < anniCombo.Count ? anniCombo[cbAnno.SelectedIndex - 1] : 0;
        string BandaScelta => cbBanda.SelectedIndex > 0 && cbBanda.SelectedIndex - 1 < bandeCombo.Count ? bandeCombo[cbBanda.SelectedIndex - 1] : "";

        List<Qso> Filtrati()
        {
            string b = BandaScelta;
            return b == "" ? A.Tutti : A.Tutti.Where(q => q.Band == b).ToList();
        }

        public void Ricostruisci()
        {
            versioneVista = A.Versione;
            for (int i = 0; i < schede.Count; i++) { if (i == scheda) { if (!schede[i].Classes.Contains("on")) schede[i].Classes.Add("on"); } else schede[i].Classes.Remove("on"); }
            var anni = anniCombo;
            sottotitolo1.Text = "Statistiche";
            sottotitolo2.Text = Fmt.N(A.Tutti.Count) + " QSO" + (anni.Count > 0 ? " · " + anni.Min() + (anni.Count > 1 ? "–" + anni.Max() : "") : "");
            int nf = A.Sorgenti.Count;
            statoSx.Text = Fmt.N(A.Tutti.Count) + " QSO da " + nf + " file ADIF · aggiornato alle " + DateTime.Now.ToString("HH:mm:ss");
            statoDx.Text = A.StatoCty;
            Control c;
            try
            {
                switch (scheda)
                {
                    case 1: c = MappaDiCalore(); break;
                    case 2: c = BandeQuadrati(); break;
                    case 3: c = DxMarathon(); break;
                    default: c = MesiAnni(); break;
                }
            }
            catch (Exception ex) { c = Pal.T("Errore nel calcolo: " + ex.Message, 13, null, Pal.Rosso); }
            contenuto.Content = c;
        }

        static TextBlock Titolo(string s) => new TextBlock { Text = s, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, Margin = new Thickness(0, 0, 0, 6) };

        Control Vuoto() => Pal.Scheda(Pal.T(A.Sorgenti.Count == 0 ? "Nessun file ADIF scelto: apri Impostazioni nella finestra principale." : "Nessun QSO nei file scelti.", 13, null, Pal.Grigio), new Thickness(16));

        // ------------------------------------------------------------------ Mesi e anni
        Control MesiAnni()
        {
            var l = Filtrati();
            if (l.Count == 0) return Vuoto();
            var now = A.Adesso();
            var pm = Statistiche.PerMese(l);
            var medie = Statistiche.MediaMesi(pm, now);
            int bm = Statistiche.IndiceMassimo(medie);
            var anni = pm.Keys.OrderBy(x => x).ToList();
            var s = new StackPanel { Spacing = 10 };
            int y = AnnoScelto;
            string periodoMedia = anni.First() == anni.Last() ? anni.First().ToString() : anni.First() + "–" + anni.Last();
            var cMedia = new Misura("Mese migliore in media").Imposta(Fmt.Maiusc(Fmt.Mesi[bm]), Fmt.N((long)Math.Round(medie[bm])) + " QSO/anno (" + periodoMedia + ")");
            var ist = new Istogramma { Media = medie, LegendaMedia = "media " + periodoMedia };
            if (y > 0)
            {
                int[] v; if (!pm.TryGetValue(y, out v)) v = new int[12];
                int[] p; pm.TryGetValue(y - 1, out p);
                int best = Statistiche.IndiceMassimo(v);
                var rec = Statistiche.GiornoRecord(l.Where(q => q.Utc.Year == y));
                var pr = Statistiche.Progressivo(l, y, now);
                var cProg = new Misura("Progressivo " + y);
                if (pr.prec > 0) cProg.Imposta(Fmt.Perc((pr.anno - pr.prec) * 100.0 / pr.prec), "sul " + (y - 1) + " alla stessa data", pr.anno >= pr.prec ? Pal.Verde : Pal.Rosso);
                else cProg.Imposta(Fmt.N(pr.anno), "nessun QSO nel " + (y - 1));
                s.Children.Add(Pal.Colonne(4, 8,
                    new Misura("Mese migliore " + y).Imposta(v[best] > 0 ? Fmt.Maiusc(Fmt.Mesi[best]) : "—", Fmt.N(v[best]) + " QSO"),
                    cMedia,
                    new Misura("Giorno record " + y).Imposta(Fmt.N(rec.n), rec.n > 0 ? Fmt.Data(rec.giorno) : ""),
                    cProg));
                ist.A = v; ist.B = p; ist.Evidenzia = best; ist.Etichette = Fmt.MesiBrevi;
                ist.LegendaA = y.ToString(); ist.LegendaB = (y - 1).ToString();
                s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo("QSO per mese" + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), ist } }, new Thickness(12, 10)));
            }
            else
            {
                var tot = anni.Select(a => pm[a].Sum()).ToArray();
                int ba = Statistiche.IndiceMassimo(tot);
                var rec = Statistiche.GiornoRecord(l);
                s.Children.Add(Pal.Colonne(4, 8,
                    new Misura("Anno migliore").Imposta(anni[ba].ToString(), Fmt.N(tot[ba]) + " QSO"),
                    cMedia,
                    new Misura("Giorno record").Imposta(Fmt.N(rec.n), rec.n > 0 ? Fmt.Data(rec.giorno) : ""),
                    new Misura("Totale").Imposta(Fmt.N(l.Count), anni.Count + (anni.Count == 1 ? " anno" : " anni"))));
                ist.A = tot; ist.Media = null; ist.Evidenzia = ba; ist.Etichette = anni.Select(a => a.ToString()).ToArray(); ist.LegendaA = "QSO per anno";
                s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo("QSO per anno" + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), ist } }, new Thickness(12, 10)));
            }
            // tabella degli anni con il progressivo
            var righe = new List<string[]>();
            long cum = 0;
            foreach (int a in anni)
            {
                int[] v = pm[a]; int b = Statistiche.IndiceMassimo(v); int t = v.Sum(); cum += t;
                righe.Add(new[] { a.ToString(), Fmt.N(t), Fmt.Maiusc(Fmt.Mesi[b]), Fmt.N(v[b]), Fmt.N((long)Math.Round(t / (a == now.Year ? (double)now.Month : 12.0))), Fmt.N(cum) });
            }
            righe.Reverse();
            s.Children.Add(Pal.Tabella(new[] { "Anno", "QSO", "Mese migliore", "QSO nel mese", "Media al mese", "Progressivo" }, righe, 1));
            return s;
        }

        // ------------------------------------------------------------------ Mappa di calore
        Control MappaDiCalore()
        {
            var l = Filtrati();
            if (l.Count == 0) return Vuoto();
            var pm = Statistiche.PerMese(l);
            var anni = pm.Keys.OrderBy(x => x).ToArray();
            var mc = new MappaCalore();
            mc.Imposta(anni, anni.Select(a => pm[a]).ToArray());
            var leg = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
            leg.Children.Add(Pal.T("poco", 11, null, Pal.Grigio));
            leg.Children.Add(new Border
            {
                Width = 120, Height = 8, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#E6EDF5"), 0), new GradientStop(Color.Parse("#1D6FE0"), 0.5), new GradientStop(Color.Parse("#0C2F6B"), 1) }
                }
            });
            leg.Children.Add(Pal.T("tanto ·", 11, null, Pal.Grigio));
            leg.Children.Add(new Border { Width = 12, Height = 12, BorderBrush = Pal.Arancio, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3) });
            leg.Children.Add(Pal.T("mese migliore dell'anno", 11, null, Pal.Grigio));
            return Pal.Scheda(new StackPanel { Children = { Titolo("QSO per mese e anno" + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), mc, leg } }, new Thickness(12, 10));
        }

        // ------------------------------------------------------------------ Bande e quadrati
        Control BandeQuadrati()
        {
            if (A.Tutti.Count == 0) return Vuoto();
            int y = AnnoScelto;
            var righe = Statistiche.Bande(A.Tutti, y, A.MioLocatore);
            var s = new StackPanel { Spacing = 10 };
            var top = righe.OrderByDescending(r => r.Qso).Take(3).ToList();
            var carte = new List<Control>();
            foreach (var r in top)
            {
                var m = new Misura(Bande.Vista(r.Banda));
                m.Valore.Text = null;
                m.Valore.Inlines = new Avalonia.Controls.Documents.InlineCollection
                {
                    new Avalonia.Controls.Documents.Run(Fmt.N(r.Quadrati)),
                    new Avalonia.Controls.Documents.Run(" quadrati") { FontSize = 12, FontWeight = FontWeight.Normal, Foreground = Pal.Grigio }
                };
                m.Nota.Text = Fmt.N(r.Qso) + " QSO" + (r.OdxKm >= 0 ? " · ODX " + Fmt.N((long)Math.Round(r.OdxKm)) + " km" : "");
                m.BorderThickness = new Thickness(1, 3, 1, 1); m.BorderBrush = MainWindow.ColoreBanda(r.Banda);
                carte.Add(m);
            }
            while (carte.Count < 3) carte.Add(new Border());
            s.Children.Add(Pal.Colonne(3, 8, carte.ToArray()));
            int annoNuovi = y > 0 ? y : A.Adesso().Year;
            var tab = righe.Select(r => new[]
            {
                Bande.Vista(r.Banda), Fmt.N(r.Qso), Fmt.N(r.Quadrati), Fmt.N(r.NuoviAnno), Fmt.N(r.Campi), r.UltimoNuovo,
                r.OdxKm >= 0 ? Fmt.N((long)Math.Round(r.OdxKm)) + " km" : "—", r.OdxCall
            }).ToList();
            tab.Add(new[] { "Totale", Fmt.N(righe.Sum(r => r.Qso)), "", "", "", "", "", "" });
            s.Children.Add(Pal.Tabella(new[] { "Banda", "QSO", "Quadrati", "Nuovi " + annoNuovi, "Campi", "Ultimo nuovo", "ODX", "ODX con" }, tab, 1));
            string nota = (y > 0 ? "Periodo: " + y : "Periodo: tutti gli anni") + ". Quadrati a 4 caratteri dal locatore del corrispondente; distanze dal tuo locatore " +
                (A.MioLocatore != "" ? A.MioLocatore : "(scrivilo in Impostazioni)") + ".";
            s.Children.Add(Pal.T(nota, 11, null, Pal.Grigio));
            return s;
        }

        // ------------------------------------------------------------------ DX Marathon
        Control DxMarathon()
        {
            var now = A.Adesso();
            int y = AnnoScelto > 0 ? AnnoScelto : now.Year;
            var s = new StackPanel { Spacing = 10 };
            if (A.Cty == null)
            {
                var b = Pal.Pillola("Scarica cty.dat", true);
                var esito = Pal.T("", 12, null, Pal.Grigio);
                b.Click += async (o, e) =>
                {
                    esito.Text = "scaricamento in corso…";
                    string err = await Cty.Scarica();
                    if (err != null) { esito.Text = "non riuscito: " + err; return; }
                    A.CaricaCty(); Ricostruisci();
                };
                var sp = new StackPanel { Spacing = 8 };
                sp.Children.Add(Pal.T("Per paesi e zone serve cty.dat di AD1C (country-files.com). Non l'ho trovato né nella cartella data né in quella di WSJT-X.", 13));
                var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 }; r.Children.Add(b); r.Children.Add(esito);
                sp.Children.Add(r);
                s.Children.Add(Pal.Scheda(sp, new Thickness(14)));
                return s;
            }
            var m = Statistiche.CalcolaMarathon(A.Tutti, y, now);
            var p = Statistiche.CalcolaMarathon(A.Tutti, y - 1, now);
            int meseCorr = y == now.Year ? now.Month - 1 : 11;
            s.Children.Add(Pal.Colonne(3, 8,
                new Misura("Paesi").Imposta(m.Paesi.Count.ToString(), m.NuoviPaesiMese[meseCorr] > 0 ? "+" + m.NuoviPaesiMese[meseCorr] + " a " + Fmt.Mesi[meseCorr] : "nessuno nuovo a " + Fmt.Mesi[meseCorr]),
                new Misura("Zone CQ").Imposta(m.Zone.Count.ToString(), "di 40"),
                new Misura("Punteggio " + y).Accesa().Imposta((m.Punteggio).ToString(), (y - 1) + ": " + p.Punteggio)));
            int max = Math.Max(10, (int)Disegno.ScalaBella(Math.Max(m.Punteggio, p.Punteggio) * 1.1));
            var barre = new BarreMarathon { Valori = m.Progressivo, Fino = m.MesiValidi, Massimo = max };
            s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo("Punteggio progressivo nel " + y + " (paesi + zone, tutte le bande)"), barre } }, new Thickness(12, 10)));
            if (m.ZoneStimate > 0)
                s.Children.Add(Pal.T("▲ " + m.ZoneStimate + (m.ZoneStimate == 1 ? " zona ricavata" : " zone ricavate") + " dal locatore (paesi su più zone: W, VE, VK, UA9, BY): da verificare", 12, null, Pal.Arancio));
            if (m.Sconosciuti > 0)
                s.Children.Add(Pal.T("▲ " + m.Sconosciuti + " nominativi non trovati in cty.dat (non contati)", 12, null, Pal.Arancio));
            var fatte = new HashSet<int>(m.Zone.Select(z => z.zona));
            var mancano = Enumerable.Range(1, 40).Where(z => !fatte.Contains(z)).ToList();
            s.Children.Add(Pal.Scheda(new StackPanel
            {
                Children =
                {
                    Titolo("Zone CQ"),
                    Pal.T("Fatte: " + (fatte.Count > 0 ? string.Join(" ", fatte.OrderBy(z => z)) : "—"), 12),
                    new TextBlock { Text = "Mancano: " + (mancano.Count > 0 ? string.Join(" ", mancano) : "nessuna"), FontSize = 12, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) }
                }
            }, new Thickness(12, 10)));
            var righe = m.Paesi.Select(x => new[]
            {
                x.paese.Nome, x.paese.Prefisso, x.primo.Zona > 0 ? x.primo.Zona + (x.primo.ZonaStimata ? "*" : "") : "—",
                Fmt.DataBreve(x.primo.Utc), x.primo.Call, Bande.Vista(x.primo.Band)
            }).ToList();
            if (righe.Count > 0)
            {
                s.Children.Add(Titolo("Paesi del " + y + " in ordine di arrivo (* = zona stimata)"));
                s.Children.Add(Pal.Tabella(new[] { "Paese", "Prefisso", "Zona", "Primo QSO", "Nominativo", "Banda" }, righe, 2));
            }
            s.Children.Add(new TextBlock
            {
                Text = "Elenco dei paesi da cty.dat: entità DXCC più quelle segnate con * (IG9, IT9, GM/s, JW/b, TA1, 4U1V), che il DX Marathon conta a parte. " +
                       "Controlla sempre le regole in vigore del CQ DX Marathon prima di inviare il punteggio.",
                FontSize = 11, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap
            });
            return s;
        }

        // ------------------------------------------------------------------ CSV
        async System.Threading.Tasks.Task EsportaCsv()
        {
            try
            {
                var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = "Esporta le statistiche",
                    SuggestedFileName = "YA-HISTO-statistiche-" + A.Adesso().ToString("yyyyMMdd") + ".csv",
                    DefaultExtension = "csv",
                    FileTypeChoices = new[] { new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } } }
                });
                if (f == null) return;
                string testo = Csv();
                using (var st = await f.OpenWriteAsync())
                using (var w = new StreamWriter(st, new UTF8Encoding(true)))
                    await w.WriteAsync(testo);
                statoSx.Text = "Esportato: " + f.Name;
            }
            catch (Exception ex) { statoSx.Text = "Esportazione non riuscita: " + ex.Message; }
        }

        public string Csv()
        {
            var sb = new StringBuilder();
            var l = Filtrati();
            var pm = Statistiche.PerMese(l);
            sb.AppendLine("QSO per mese" + (BandaScelta != "" ? " (" + Bande.Vista(BandaScelta) + ")" : ""));
            sb.AppendLine("Anno;" + string.Join(";", Fmt.MesiBrevi) + ";Totale");
            foreach (int a in pm.Keys.OrderBy(x => x)) sb.AppendLine(a + ";" + string.Join(";", pm[a]) + ";" + pm[a].Sum());
            sb.AppendLine();
            int y = AnnoScelto;
            sb.AppendLine("Bande e quadrati (" + (y > 0 ? y.ToString() : "tutti gli anni") + ")");
            sb.AppendLine("Banda;QSO;Quadrati;Nuovi;Campi;Ultimo nuovo;ODX km;Nominativo ODX");
            foreach (var r in Statistiche.Bande(A.Tutti, y, A.MioLocatore))
                sb.AppendLine(Bande.Vista(r.Banda) + ";" + r.Qso + ";" + r.Quadrati + ";" + r.NuoviAnno + ";" + r.Campi + ";" + r.UltimoNuovo + ";" + (r.OdxKm >= 0 ? Math.Round(r.OdxKm).ToString() : "") + ";" + r.OdxCall);
            if (A.Cty != null)
            {
                int ym = y > 0 ? y : A.Adesso().Year;
                var m = Statistiche.CalcolaMarathon(A.Tutti, ym, A.Adesso());
                sb.AppendLine();
                sb.AppendLine("DX Marathon " + ym + ";paesi " + m.Paesi.Count + ";zone " + m.Zone.Count + ";punteggio " + m.Punteggio);
                sb.AppendLine("Paese;Prefisso;Zona;Primo QSO;Nominativo;Banda");
                foreach (var x in m.Paesi) sb.AppendLine(x.paese.Nome + ";" + x.paese.Prefisso + ";" + x.primo.Zona + (x.primo.ZonaStimata ? " (stimata)" : "") + ";" + x.primo.Utc.ToString("yyyy-MM-dd HH:mm") + ";" + x.primo.Call + ";" + Bande.Vista(x.primo.Band));
            }
            return sb.ToString();
        }
    }
}
