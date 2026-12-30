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
        public static string[] NomiSchede => Lingua.It ? new[] { "Mesi e anni", "Mappa di calore", "Bande e locatori", "DX Marathon", "Strumenti ADIF" } : Lingua.Sl ? new[] { "Meseci in leta", "Toplotni zemljevid", "Pasovi in lokatorji", "DX Marathon", "Orodja ADIF" } : new[] { "Months and years", "Heat map", "Bands and grids", "DX Marathon", "ADIF tools" };   // locatori, non "quadrati" (IU5HIU Simona)
        public static readonly string[] NomiFile = { "mesi-e-anni", "mappa-di-calore", "bande-e-quadrati", "dx-marathon", "strumenti-adif" };
        StrumentiView strumenti;
        int scheda, versioneVista = -1;
        bool riempio;
        List<int> anniCombo = new List<int>();
        List<string> bandeCombo = new List<string>();

        public StatsWindow(Archivio a)
        {
            A = a;
            Title = "YA-HISTO " + AppPaths.Versione + Lingua.L(" - statistiche", " - statistics");
            Icon = MainWindow.Icona();
            Width = A.Imp.GetD("stat_w", 900); Height = A.Imp.GetD("stat_h", 680); MinWidth = 720; MinHeight = 480;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            scheda = (int)A.Imp.GetD("stat_scheda", 0);
            if (scheda < 0 || scheda > 4) scheda = 0;

            cbAnno = new ComboBox { MinWidth = 110, FontSize = 12, CornerRadius = new CornerRadius(14), Background = Pal.Bianco, Foreground = Pal.Testo, BorderBrush = Pal.Bianco };
            cbAnno.Classes.Add("hd");
            cbBanda = new ComboBox { MinWidth = 130, FontSize = 12, CornerRadius = new CornerRadius(14), Background = Pal.Bianco, Foreground = Pal.Testo, BorderBrush = Pal.Bianco };
            cbBanda.Classes.Add("hd");
            var bCsv = Pal.Pillola(Lingua.L("Esporta CSV", "Export CSV"));
            bCsv.Click += async (s, e) => await EsportaCsv();
            cbAnno.SelectionChanged += (s, e) => { if (!riempio) Ricostruisci(); };
            cbBanda.SelectionChanged += (s, e) => { if (!riempio) Ricostruisci(); };
            var destra = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            destra.Children.Add(Pal.T(Lingua.L("Anno", "Year"), 11, null, Pal.NotteTesto)); destra.Children.Add(cbAnno);
            destra.Children.Add(Pal.T(Lingua.L("Banda", "Band"), 11, null, Pal.NotteTesto)); destra.Children.Add(cbBanda);
            destra.Children.Add(bCsv);

            var testa = Pal.Testata(Lingua.L("Statistiche", "Statistics"), "", destra);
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
            if (scheda == 4) return;   // gli strumenti ADIF non si ricostruiscono a ogni QSO nuovo: si perderebbero le scelte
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
                    var voci = new List<string> { Lingua.L("Tutti", "All") }; voci.AddRange(anni.Select(x => x.ToString()));
                    cbAnno.ItemsSource = voci;
                    int now = A.Adesso().Year;
                    int vuoi = primaVolta ? (anni.Contains(now) ? now : 0) : annoPrima;
                    int idx = vuoi == 0 ? 0 : anni.IndexOf(vuoi) + 1;
                    cbAnno.SelectedIndex = idx < 0 ? 0 : idx;
                }
                if (!bande.SequenceEqual(bandeCombo))
                {
                    bandeCombo = bande;
                    var voci = new List<string> { Lingua.L("Tutte", "All") }; voci.AddRange(bande.Select(Bande.Vista));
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
            sottotitolo1.Text = Lingua.L("Statistiche", "Statistics");
            sottotitolo2.Text = Fmt.N(A.Tutti.Count) + " QSO" + (anni.Count > 0 ? " · " + anni.Min() + (anni.Count > 1 ? "–" + anni.Max() : "") : "");
            int nf = A.Sorgenti.Count;
            statoSx.Text = Fmt.N(A.Tutti.Count) + Lingua.L(" QSO da ", " QSOs from ") + nf + Lingua.L(" file ADIF · aggiornato alle ", " ADIF file(s) · updated at ") + DateTime.Now.ToString("HH:mm:ss");
            statoDx.Text = A.StatoCty;
            Control c;
            try
            {
                switch (scheda)
                {
                    case 1: c = MappaDiCalore(); break;
                    case 2: c = BandeQuadrati(); break;
                    case 3: c = DxMarathon(); break;
                    case 4: c = (strumenti ??= new StrumentiView(A, this)).Vista; break;
                    default: c = MesiAnni(); break;
                }
            }
            catch (Exception ex) { c = Pal.T(Lingua.L("Errore nel calcolo: ", "Calculation error: ") + ex.Message, 13, null, Pal.Rosso); }
            contenuto.Content = c;
        }

        static TextBlock Titolo(string s) => new TextBlock { Text = s, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, Margin = new Thickness(0, 0, 0, 6) };

        Control Vuoto() => Pal.Scheda(Pal.T(A.Sorgenti.Count == 0 ? Lingua.L("Nessun file ADIF scelto: apri Impostazioni nella finestra principale.", "No ADIF file chosen: open Settings in the main window.") : Lingua.L("Nessun QSO nei file scelti.", "No QSOs in the chosen files."), 13, null, Pal.Grigio), new Thickness(16));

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
            // dati dell'anno in corso tra parentesi: possono ancora cambiare (idea di IU5HIU Simona)
            Func<string, bool, string> P = (v, provv) => provv ? "(" + v + ")" : v;
            string inCorso = Lingua.L(" · anno in corso", " · year in progress");
            bool medProvv = bm == now.Month - 1 && anni.Contains(now.Year);
            var cMedia = new Misura(Lingua.L("Mese migliore in media", "Best month on average")).Imposta(P(Fmt.Maiusc(Fmt.Mesi[bm]), medProvv), Fmt.N((long)Math.Round(medie[bm])) + Lingua.L(" QSO/anno (", " QSOs/year (") + periodoMedia + ")" + (medProvv ? Lingua.L(" · mese in corso", " · month in progress") : ""));
            var ist = new Istogramma { Media = medie, LegendaMedia = Lingua.L("media ", "average ") + periodoMedia };
            if (y > 0)
            {
                int[] v; if (!pm.TryGetValue(y, out v)) v = new int[12];
                int[] p; pm.TryGetValue(y - 1, out p);
                int best = Statistiche.IndiceMassimo(v);
                var rec = Statistiche.GiornoRecord(l.Where(q => q.Utc.Year == y));
                var pr = Statistiche.Progressivo(l, y, now);
                var cProg = new Misura(Lingua.L("Progressivo ", "Year to date ") + y);
                if (pr.prec > 0) cProg.Imposta(Fmt.Perc((pr.anno - pr.prec) * 100.0 / pr.prec), Lingua.L("sul " + (y - 1) + " alla stessa data", "vs " + (y - 1) + " at the same date", "glede na " + (y - 1) + " do istega dne"), pr.anno >= pr.prec ? Pal.Verde : Pal.Rosso);
                else cProg.Imposta(Fmt.N(pr.anno), Lingua.L("nessun QSO nel ", "no QSOs in ") + (y - 1));
                s.Children.Add(Pal.Colonne(4, 8,
                    new Misura(Lingua.L("Mese migliore ", "Best month ") + y).Imposta(v[best] > 0 ? P(Fmt.Maiusc(Fmt.Mesi[best]), y == now.Year) : "—", Fmt.N(v[best]) + Lingua.L(" QSO", " QSOs") + (y == now.Year ? inCorso : "")),
                    cMedia,
                    new Misura(Lingua.L("Giorno record ", "Record day ") + y).Imposta(P(Fmt.N(rec.n), y == now.Year && rec.n > 0), rec.n > 0 ? Fmt.Data(rec.giorno) + (y == now.Year ? inCorso : "") : ""),
                    cProg));
                ist.A = v; ist.B = p; ist.Evidenzia = best; ist.Etichette = Fmt.MesiBrevi;
                ist.LegendaA = y.ToString(); ist.LegendaB = (y - 1).ToString();
                s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("QSO per mese", "QSOs per month") + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), ist } }, new Thickness(12, 10)));
            }
            else
            {
                var tot = anni.Select(a => pm[a].Sum()).ToArray();
                int ba = Statistiche.IndiceMassimo(tot);
                var rec = Statistiche.GiornoRecord(l);
                s.Children.Add(Pal.Colonne(4, 8,
                    new Misura(Lingua.L("Anno migliore", "Best year")).Imposta(P(anni[ba].ToString(), anni[ba] == now.Year), Fmt.N(tot[ba]) + Lingua.L(" QSO", " QSOs") + (anni[ba] == now.Year ? inCorso : "")),
                    cMedia,
                    new Misura(Lingua.L("Giorno record", "Record day")).Imposta(Fmt.N(rec.n), rec.n > 0 ? Fmt.Data(rec.giorno) : ""),
                    new Misura(Lingua.L("Totale", "Total")).Imposta(Fmt.N(l.Count), anni.Count + (anni.Count == 1 ? Lingua.L(" anno", " year") : Lingua.L(" anni", " years")))));
                ist.A = tot; ist.Media = null; ist.Evidenzia = ba; ist.Etichette = anni.Select(a => a.ToString()).ToArray(); ist.LegendaA = Lingua.L("QSO per anno", "QSOs per year");
                s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("QSO per anno", "QSOs per year") + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), ist } }, new Thickness(12, 10)));
            }
            // tabella degli anni con il progressivo
            var righe = new List<string[]>();
            long cum = 0;
            foreach (int a in anni)
            {
                int[] v = pm[a]; int b = Statistiche.IndiceMassimo(v); int t = v.Sum(); cum += t;
                righe.Add(new[] { a == now.Year ? a + Lingua.L(" (in corso)", " (in progress)") : a.ToString(), Fmt.N(t), P(Fmt.Maiusc(Fmt.Mesi[b]), a == now.Year), Fmt.N(v[b]), Fmt.N((long)Math.Round(t / (a == now.Year ? (double)now.Month : 12.0))), Fmt.N(cum) });
            }
            righe.Reverse();
            s.Children.Add(Pal.Tabella(new[] { Lingua.L("Anno", "Year"), Lingua.L("QSO", "QSOs"), Lingua.L("Mese migliore", "Best month"), Lingua.L("QSO nel mese", "QSOs in month"), Lingua.L("Media al mese", "Monthly average"), Lingua.L("Progressivo", "Cumulative") }, righe, 1));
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
            mc.AnnoInCorso = A.Adesso().Year;
            mc.Imposta(anni, anni.Select(a => pm[a]).ToArray());
            var leg = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 8, 0, 0) };
            leg.Children.Add(Pal.T(Lingua.L("poco", "few"), 11, null, Pal.Grigio));
            leg.Children.Add(new Border
            {
                Width = 120, Height = 8, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Color.Parse("#E6EDF5"), 0), new GradientStop(Color.Parse("#1D6FE0"), 0.5), new GradientStop(Color.Parse("#0C2F6B"), 1) }
                }
            });
            leg.Children.Add(Pal.T(Lingua.L("tanto ·", "many ·"), 11, null, Pal.Grigio));
            leg.Children.Add(new Border { Width = 12, Height = 12, BorderBrush = Pal.Arancio, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(3) });
            leg.Children.Add(Pal.T(Lingua.L("mese migliore dell'anno (tratteggiato: anno in corso)", "best month of the year (dashed: year in progress)"), 11, null, Pal.Grigio));
            return Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("QSO per mese e anno", "QSOs per month and year") + (BandaScelta != "" ? " · " + Bande.Vista(BandaScelta) : "")), mc, leg } }, new Thickness(12, 10));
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
                    new Avalonia.Controls.Documents.Run(Lingua.L(" locatori", " grids")) { FontSize = 12, FontWeight = FontWeight.Normal, Foreground = Pal.Grigio }
                };
                m.Nota.Text = Fmt.N(r.Qso) + Lingua.L(" QSO", " QSOs") + (r.MediaKm >= 0 ? Lingua.L(" · media ", " · avg ") + Fmt.N((long)Math.Round(r.MediaKm)) + " km" : "") + (r.MediaDxKm >= 0 ? " · DX " + Fmt.N((long)Math.Round(r.MediaDxKm)) + " km" : "");
                m.BorderThickness = new Thickness(1, 3, 1, 1); m.BorderBrush = MainWindow.ColoreBanda(r.Banda);
                carte.Add(m);
            }
            while (carte.Count < 3) carte.Add(new Border());
            s.Children.Add(Pal.Colonne(3, 8, carte.ToArray()));
            int annoNuovi = y > 0 ? y : A.Adesso().Year;
            var tab = righe.Select(r => new[]
            {
                Bande.Vista(r.Banda), Fmt.N(r.Qso), Fmt.N(r.Quadrati), Fmt.N(r.NuoviAnno), Fmt.N(r.Campi), r.UltimoNuovo,
                r.MediaKm >= 0 ? Fmt.N((long)Math.Round(r.MediaKm)) + " km" : "—",
                r.MediaDxKm >= 0 ? Fmt.N((long)Math.Round(r.MediaDxKm)) + " km" : "—",
                r.OdxKm >= 0 ? Fmt.N((long)Math.Round(r.OdxKm)) + " km" : "—", r.OdxCall
            }).ToList();
            var sugg = righe.Select(r => new[] { null, null, null, null, null, null,
                r.MedianaKm >= 0 ? Lingua.L("mediana ", "median ") + Fmt.N((long)Math.Round(r.MedianaKm)) + Lingua.L(" km su ", " km over ") + Fmt.N(r.ConDistanza) + Lingua.L(" QSO con locatore valido", " QSOs with a valid locator") : null,
                r.SogliaDxKm >= 0 ? Fmt.N(r.DxN) + Lingua.L(" QSO oltre ", " QSOs beyond ") + Fmt.N((long)Math.Round(r.SogliaDxKm)) + Lingua.L(" km (media + 2/3)", " km (average + 2/3)") + (r.DxN < Statistiche.MinimoDx ? Lingua.L(": troppo pochi per una media", ": too few for an average") : "") : null, null, null }).ToList();
            var tutteD = righe.SelectMany(r => r.Distanze).ToList();
            tab.Add(new[] { Lingua.L("Totale", "Total"), Fmt.N(righe.Sum(r => r.Qso)), "", "", "", "", tutteD.Count > 0 ? Fmt.N((long)Math.Round(tutteD.Average())) + " km" : "", "", "", "" });
            s.Children.Add(Pal.Tabella(new[] { Lingua.L("Banda", "Band"), Lingua.L("QSO", "QSOs"), Lingua.L("Locatori (JN70)", "Grids (JN70)"), Lingua.L("Nuovi ", "New ") + annoNuovi, Lingua.L("Campi (JN)", "Fields (JN)"), Lingua.L("Ultimo nuovo", "Last new"), Lingua.L("Dist. media", "Avg dist."), Lingua.L("Media DX", "DX avg"), "ODX", Lingua.L("ODX con", "ODX with") }, tab, 1, sugg,
                new[] { 0.85, 0.85, 1.3, 1.0, 1.05, 1.5, 1.0, 1.0, 1.0, 1.05 }));
            string nota = Lingua.L((y > 0 ? "Periodo: " + y : "Periodo: tutti gli anni") + ". Locatori a 4 caratteri del corrispondente (JN70); campi = le prime due lettere (JN); distanze dal tuo locatore " +
                (A.MioLocatore != "" ? A.MioLocatore : "(scrivilo in Impostazioni)") + ".",
                (y > 0 ? "Period: " + y : "Period: all years") + ". 4-character grids of the other station (JN70); fields = the first two letters (JN); distances from your locator " +
                (A.MioLocatore != "" ? A.MioLocatore : "(enter it in Settings)") + ".",
                (y > 0 ? "Obdobje: " + y : "Obdobje: vsa leta") + ". Lokatorji sogovornika s 4 znaki (JN70); polja = prvi dve črki (JN); razdalje od tvojega lokatorja " +
                (A.MioLocatore != "" ? A.MioLocatore : "(vpiši ga v Nastavitve)") + ".");
            s.Children.Add(Pal.T(nota, 11, null, Pal.Grigio));
            // locatori scartati perche' incompatibili con il nominativo (idea di IU5HIU Simona)
            var sc = Statistiche.Scartati(A.Tutti, y);
            if (sc.Count > 0)
            {
                var elenco = Pal.Tabella(new[] { Lingua.L("Data", "Date"), Lingua.L("Nominativo", "Callsign"), Lingua.L("Banda", "Band"), Lingua.L("Locatore nel log", "Locator in log"), Lingua.L("Paese", "Country"), Lingua.L("Distanza dal paese", "Distance from country") },
                    sc.Take(500).Select(q => new[] { Fmt.Data(q.Utc), q.Call, Bande.Vista(q.Band), q.Grid, q.Paese != null ? q.Paese.Nome : "", q.DistanzaPaese >= 0 ? Fmt.N((long)Math.Round(q.DistanzaPaese / 100.0) * 100) + " km" : "" }).ToList(), 2, null, new[] { 1.2, 1.0, 0.7, 1.1, 1.5, 1.1 });
                elenco.IsVisible = false;
                var mostra = new Button { Content = Lingua.L("mostra", "show"), FontSize = 12, Padding = new Thickness(4, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Foreground = Pal.BluScuro, Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand) };
                mostra.Click += (o, e) => { elenco.IsVisible = !elenco.IsVisible; mostra.Content = elenco.IsVisible ? Lingua.L("nascondi", "hide") : Lingua.L("mostra", "show"); };
                var riga = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
                riga.Children.Add(Pal.T("▲ " + sc.Count + Lingua.L(sc.Count == 1 ? " locatore scartato perché incompatibile con il nominativo (non conta per locatori e ODX)" : " locatori scartati perché incompatibili con il nominativo (non contano per locatori e ODX)",
                    sc.Count == 1 ? " locator discarded as incompatible with the callsign (not used for grids and ODX)" : " locators discarded as incompatible with the callsign (not used for grids and ODX)",
                    sc.Count == 1 ? " lokator zavrnjen, ker se ne ujema s klicnim znakom (ne šteje za kvadrate in ODX)" : " zavrnjenih lokatorjev, ker se ne ujemajo s klicnim znakom (ne štejejo za kvadrate in ODX)"), 12, null, Pal.Arancio));
                riga.Children.Add(mostra);
                s.Children.Add(riga);
                s.Children.Add(elenco);
            }
            else if (A.Cty == null)
                s.Children.Add(Pal.T(Lingua.L("Senza cty.dat i locatori non si controllano.", "Without cty.dat locators are not checked."), 11, null, Pal.Grigio));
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
                var b = Pal.Pillola(Lingua.L("Scarica cty.dat", "Download cty.dat"), true);
                var esito = Pal.T("", 12, null, Pal.Grigio);
                b.Click += async (o, e) =>
                {
                    esito.Text = Lingua.L("scaricamento in corso…", "downloading…");
                    string err = await Cty.Scarica();
                    if (err != null) { esito.Text = Lingua.L("non riuscito: ", "failed: ") + err; return; }
                    A.CaricaCty(); Ricostruisci();
                };
                var sp = new StackPanel { Spacing = 8 };
                sp.Children.Add(Pal.T(Lingua.L("Per paesi e zone serve cty.dat di AD1C (country-files.com). Non l'ho trovato né nella cartella data né in quella di WSJT-X.", "Countries and zones need AD1C's cty.dat (country-files.com). It wasn't found in the data folder or in the WSJT-X folder."), 13));
                var r = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 }; r.Children.Add(b); r.Children.Add(esito);
                sp.Children.Add(r);
                s.Children.Add(Pal.Scheda(sp, new Thickness(14)));
                return s;
            }
            var m = Statistiche.CalcolaMarathon(A.Tutti, y, now);
            var p = Statistiche.CalcolaMarathon(A.Tutti, y - 1, now);
            int meseCorr = y == now.Year ? now.Month - 1 : 11;
            s.Children.Add(Pal.Colonne(3, 8,
                new Misura(Lingua.L("Paesi", "Countries")).Imposta(m.Paesi.Count.ToString(), m.NuoviPaesiMese[meseCorr] > 0 ? "+" + m.NuoviPaesiMese[meseCorr] + Lingua.L(" a ", " in ") + Fmt.Mesi[meseCorr] : Lingua.L("nessuno nuovo a ", "none new in ") + Fmt.Mesi[meseCorr]),
                new Misura(Lingua.L("Zone CQ", "CQ zones")).Imposta(m.Zone.Count.ToString(), Lingua.L("di 40", "of 40")),
                new Misura(Lingua.L("Punteggio ", "Score ") + y).Accesa().Imposta((m.Punteggio).ToString(), (y - 1) + ": " + p.Punteggio)));
            int max = Math.Max(10, (int)Disegno.ScalaBella(Math.Max(m.Punteggio, p.Punteggio) * 1.1));
            var barre = new BarreMarathon { Valori = m.Progressivo, Fino = m.MesiValidi, Massimo = max };
            s.Children.Add(Pal.Scheda(new StackPanel { Children = { Titolo(Lingua.L("Punteggio progressivo nel " + y + " (paesi + zone, tutte le bande)", y + " score month by month (countries + zones, all bands)", "Točke po mesecih v letu " + y + " (države + cone, vsi pasovi)")), barre } }, new Thickness(12, 10)));
            if (m.ZoneStimate > 0)
                s.Children.Add(Pal.T("▲ " + m.ZoneStimate + Lingua.L((m.ZoneStimate == 1 ? " zona ricavata" : " zone ricavate") + " dal locatore (paesi su più zone: W, VE, VK, UA9, BY): da verificare", (m.ZoneStimate == 1 ? " zone" : " zones") + " estimated from the locator (multi-zone countries: W, VE, VK, UA9, BY): please check", " con, ocenjenih iz lokatorja (države z več conami: W, VE, VK, UA9, BY): preveri"), 12, null, Pal.Arancio));
            if (m.Sconosciuti > 0)
                s.Children.Add(Pal.T("▲ " + m.Sconosciuti + Lingua.L(" nominativi non trovati in cty.dat (non contati)", " callsigns not found in cty.dat (not counted)"), 12, null, Pal.Arancio));
            var fatte = new HashSet<int>(m.Zone.Select(z => z.zona));
            var mancano = Enumerable.Range(1, 40).Where(z => !fatte.Contains(z)).ToList();
            s.Children.Add(Pal.Scheda(new StackPanel
            {
                Children =
                {
                    Titolo(Lingua.L("Zone CQ", "CQ zones")),
                    Pal.T(Lingua.L("Fatte: ", "Worked: ") + (fatte.Count > 0 ? string.Join(" ", fatte.OrderBy(z => z)) : "—"), 12),
                    new TextBlock { Text = Lingua.L("Mancano: ", "Missing: ") + (mancano.Count > 0 ? string.Join(" ", mancano) : Lingua.L("nessuna", "none")), FontSize = 12, Foreground = Pal.Grigio, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) }
                }
            }, new Thickness(12, 10)));
            var righe = m.Paesi.Select(x => new[]
            {
                x.paese.Nome, x.paese.Prefisso, x.primo.Zona > 0 ? x.primo.Zona + (x.primo.ZonaStimata ? "*" : "") : "—",
                Fmt.DataBreve(x.primo.Utc), x.primo.Call, Bande.Vista(x.primo.Band)
            }).ToList();
            if (righe.Count > 0)
            {
                s.Children.Add(Titolo(Lingua.L("Paesi del " + y + " in ordine di arrivo (* = zona stimata)", y + " countries in order worked (* = estimated zone)", "Države leta " + y + " po vrstnem redu (* = ocenjena cona)")));
                s.Children.Add(Pal.Tabella(new[] { Lingua.L("Paese", "Country"), Lingua.L("Prefisso", "Prefix"), Lingua.L("Zona", "Zone"), Lingua.L("Primo QSO", "First QSO"), Lingua.L("Nominativo", "Callsign"), Lingua.L("Banda", "Band") }, righe, 2, null, new[] { 2.2, 0.9, 0.7, 1.0, 1.2, 0.8 }));
            }
            s.Children.Add(new TextBlock
            {
                Text = Lingua.L("Elenco dei paesi da cty.dat: entità DXCC più quelle segnate con * (IG9, IT9, GM/s, JW/b, TA1, 4U1V), che il DX Marathon conta a parte. " +
                       "Controlla sempre le regole in vigore del CQ DX Marathon prima di inviare il punteggio.",
                       "Country list from cty.dat: DXCC entities plus those marked with * (IG9, IT9, GM/s, JW/b, TA1, 4U1V), which the DX Marathon counts separately. " +
                       "Always check the current CQ DX Marathon rules before submitting a score."),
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
                    Title = Lingua.L("Esporta le statistiche", "Export statistics"),
                    SuggestedFileName = Lingua.L("YA-HISTO-statistiche-", "YA-HISTO-statistics-") + A.Adesso().ToString("yyyyMMdd") + ".csv",
                    DefaultExtension = "csv",
                    FileTypeChoices = new[] { new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } } }
                });
                if (f == null) return;
                string testo = Csv();
                using (var st = await f.OpenWriteAsync())
                using (var w = new StreamWriter(st, new UTF8Encoding(true)))
                    await w.WriteAsync(testo);
                statoSx.Text = Lingua.L("Esportato: ", "Exported: ") + f.Name;
            }
            catch (Exception ex) { statoSx.Text = Lingua.L("Esportazione non riuscita: ", "Export failed: ") + ex.Message; }
        }

        public string Csv()
        {
            var sb = new StringBuilder();
            var l = Filtrati();
            var pm = Statistiche.PerMese(l);
            sb.AppendLine(Lingua.L("QSO per mese", "QSOs per month") + (BandaScelta != "" ? " (" + Bande.Vista(BandaScelta) + ")" : ""));
            sb.AppendLine(Lingua.L("Anno;", "Year;") + string.Join(";", Fmt.MesiBrevi) + Lingua.L(";Totale", ";Total"));
            foreach (int a in pm.Keys.OrderBy(x => x)) sb.AppendLine(a + ";" + string.Join(";", pm[a]) + ";" + pm[a].Sum());
            sb.AppendLine();
            int y = AnnoScelto;
            sb.AppendLine(Lingua.L("Bande e locatori (", "Bands and grids (") + (y > 0 ? y.ToString() : Lingua.L("tutti gli anni", "all years")) + ")");
            sb.AppendLine(Lingua.L("Banda;QSO;Locatori;Nuovi;Campi;Ultimo nuovo;Distanza media km;Distanza mediana km;Media DX km;QSO DX;Soglia DX km;ODX km;Nominativo ODX", "Band;QSOs;Grids;New;Fields;Last new;Average distance km;Median distance km;DX average km;DX QSOs;DX threshold km;ODX km;ODX callsign"));
            foreach (var r in Statistiche.Bande(A.Tutti, y, A.MioLocatore))
                sb.AppendLine(Bande.Vista(r.Banda) + ";" + r.Qso + ";" + r.Quadrati + ";" + r.NuoviAnno + ";" + r.Campi + ";" + r.UltimoNuovo + ";" + (r.MediaKm >= 0 ? Math.Round(r.MediaKm).ToString() : "") + ";" + (r.MedianaKm >= 0 ? Math.Round(r.MedianaKm).ToString() : "") + ";" + (r.MediaDxKm >= 0 ? Math.Round(r.MediaDxKm).ToString() : "") + ";" + r.DxN + ";" + (r.SogliaDxKm >= 0 ? Math.Round(r.SogliaDxKm).ToString() : "") + ";" + (r.OdxKm >= 0 ? Math.Round(r.OdxKm).ToString() : "") + ";" + r.OdxCall);
            if (A.Cty != null)
            {
                int ym = y > 0 ? y : A.Adesso().Year;
                var m = Statistiche.CalcolaMarathon(A.Tutti, ym, A.Adesso());
                sb.AppendLine();
                sb.AppendLine("DX Marathon " + ym + Lingua.L(";paesi ", ";countries ") + m.Paesi.Count + Lingua.L(";zone ", ";zones ") + m.Zone.Count + Lingua.L(";punteggio ", ";score ") + m.Punteggio);
                sb.AppendLine(Lingua.L("Paese;Prefisso;Zona;Primo QSO;Nominativo;Banda", "Country;Prefix;Zone;First QSO;Callsign;Band"));
                foreach (var x in m.Paesi) sb.AppendLine(x.paese.Nome + ";" + x.paese.Prefisso + ";" + x.primo.Zona + (x.primo.ZonaStimata ? Lingua.L(" (stimata)", " (estimated)") : "") + ";" + x.primo.Utc.ToString("yyyy-MM-dd HH:mm") + ";" + x.primo.Call + ";" + Bande.Vista(x.primo.Band));
            }
            return sb.ToString();
        }
    }
}
