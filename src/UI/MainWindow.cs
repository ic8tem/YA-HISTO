// YA-HISTO - finestrina principale: QSO di oggi con l'andamento delle ultime 12 ore, rate, mese, anno, ultimo QSO.
// Ogni 2 secondi controlla i file ADIF e legge solo la parte nuova.
using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace YaHisto.UI
{
    public sealed class MainWindow : Window
    {
        readonly Archivio A;
        readonly TextBlock oggiEt;
        readonly TextBlock oggiN, oggiNota, live, ultCall, ultInfo, ultOra, ultBanda;
        readonly Border ultBandaBordo;
        readonly Andamento andamento;
        readonly Misura rate, media, mese, anno;
        readonly StackPanel stato;
        readonly DispatcherTimer timer;
        int versioneVista = -1;
        StatsWindow stats;

        public static WindowIcon Icona()
        {
            try { return new WindowIcon(AssetLoader.Open(new Uri("avares://YA-HISTO/assets/ya-histo-256.png"))); } catch { return null; }
        }

        public readonly bool Orizzontale;
        Grid fila;
        Control[] pezzi;

        /// <summary>La striscia non deve uscire dallo schermo (su Linux col ridimensionamento al 125-150% 1130 punti non bastano: segnalato da IU5HIU Simona).</summary>
        void AdattaAlloSchermo()
        {
            try
            {
                var sc = Screens.ScreenFromVisual(this) ?? Screens.Primary;
                if (sc == null) return;
                double scala = sc.Scaling > 0 ? sc.Scaling : 1;
                double max = sc.WorkingArea.Width / scala - 16;
                if (Width > max) Width = Math.Max(MinWidth, max);
                double alto = Bounds.Height > 0 ? Bounds.Height : 112;
                MinHeight = MaxHeight = alto;
                int x = Position.X, y = Position.Y;
                int dx = (int)(Width * scala);
                if (x + dx > sc.WorkingArea.Right) x = Math.Max(sc.WorkingArea.X, sc.WorkingArea.Right - dx);
                if (x < sc.WorkingArea.X) x = sc.WorkingArea.X;
                if (y < sc.WorkingArea.Y || y > sc.WorkingArea.Bottom - 40) y = sc.WorkingArea.Y;
                Position = new PixelPoint(x, y);
                Disponi(Width);
            }
            catch { }
        }

        void Disponi(double w)
        {
            if (fila == null || pezzi == null) return;
            // larghezze: oggi 228, rate 104, media 128, mese 122, anno 128, ultimo QSO il resto (almeno ~170), pulsanti 112
            bool conMedia = w >= 1080, conAnno = w >= 950;
            Mostra(2, conMedia, 128);
            Mostra(4, conAnno, 128);
            double resto = w - 150 - 16 - 228 - 104 - 122 - 112 - (conMedia ? 128 : 0) - (conAnno ? 128 : 0) - 8 * 6;
            double w0 = resto < 170 ? Math.Max(180, 228 - (170 - resto)) : 228;
            fila.ColumnDefinitions[0].Width = new GridLength(w0);
            andamento.IsVisible = w0 >= 215;   // scheda stretta: il grafico coprirebbe il testo
        }

        void Mostra(int col, bool si, double larghezza)
        {
            pezzi[col].IsVisible = si;
            fila.ColumnDefinitions[col].Width = new GridLength(si ? larghezza : 0);
        }
        string kx => Orizzontale ? "xo" : "x";
        string ky => Orizzontale ? "yo" : "y";

        Button PulsanteLink(string testo, string url)
        {
            var b = Pal.Pillola(testo);
            b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Center;
            b.Padding = new Thickness(2, 3); b.FontSize = Orizzontale ? 10 : 11;
            ToolTip.SetTip(b, url);
            b.Click += async (s, e) => { try { await Launcher.LaunchUriAsync(new Uri(url)); } catch { } };
            return b;
        }

        public MainWindow(Archivio a, bool? orizzontale = null)
        {
            A = a;
            Orizzontale = orizzontale ?? A.Imp.GetBool("orizzontale");
            Title = "YA-HISTO " + AppPaths.Versione;
            Icon = Icona();
            Width = Orizzontale ? Math.Max(640, A.Imp.GetD("wo", 1130)) : 300; SizeToContent = SizeToContent.Height; CanResize = Orizzontale; if (Orizzontale) MinWidth = 640;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            Topmost = A.Imp.GetBool("sempre_davanti");
            double x = A.Imp.GetD(kx, double.NaN), y = A.Imp.GetD(ky, double.NaN);
            if (!double.IsNaN(x) && !double.IsNaN(y)) { WindowStartupLocation = WindowStartupLocation.Manual; Position = new PixelPoint((int)x, (int)y); }
            else WindowStartupLocation = WindowStartupLocation.CenterScreen;

            live = new TextBlock { Text = "● live", FontSize = 11, Foreground = Pal.VerdeLuce, VerticalAlignment = VerticalAlignment.Center };
            // pillola verticale/orizzontale (idea di IU5HIU Simona, 14/12/2026)
            var giro = new Button { Content = Orizzontale ? "⇅" : "⇆", FontSize = 12, Padding = new Thickness(9, 1), BorderThickness = new Thickness(1), BorderBrush = Pal.NotteBordo, VerticalAlignment = VerticalAlignment.Center };
            giro.Classes.Add("tab");
            ToolTip.SetTip(giro, Orizzontale ? Lingua.L("Finestrina verticale", "Vertical window") : Lingua.L("Finestrina orizzontale", "Horizontal strip"));
            giro.Click += (s, e) => { A.Imp.Set("orizzontale", !Orizzontale); Ricrea(); };
            stato = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };

            // QSO di oggi e andamento
            oggiN = new TextBlock { Text = "0", FontSize = Orizzontale ? 34 : 40, FontWeight = FontWeight.SemiBold, Foreground = Pal.BluScuro };
            oggiNota = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio };
            var so = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            oggiEt = new TextBlock { FontSize = 11, Foreground = Pal.Grigio };
            RicostruisciEtichette();
            so.Children.Add(oggiEt);
            so.Children.Add(oggiN); so.Children.Add(oggiNota);
            andamento = new Andamento { VerticalAlignment = VerticalAlignment.Center };
            if (Orizzontale) { andamento.Width = 80; andamento.Height = 44; andamento.Margin = new Thickness(8, 0, 0, 0); }
            ToolTip.SetTip(andamento, Lingua.L("QSO per ora nelle ultime 12 ore", "QSOs per hour in the last 12 hours"));
            var go = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            go.Children.Add(so); Grid.SetColumn(andamento, 1); go.Children.Add(andamento);
            var schedaOggi = Pal.Scheda(go);

            rate = new Misura("Rate 60 min"); media = new Misura(Orizzontale ? Lingua.L("Media ore op.", "Avg on-air") : Lingua.L("Media ore operate", "Avg on-air hours")); mese = new Misura(Lingua.L("Mese", "Month")); anno = new Misura(Lingua.L("Anno", "Year"));
            ToolTip.SetTip(rate, Lingua.L("QSO negli ultimi 60 minuti", "QSOs in the last 60 minutes"));
            ToolTip.SetTip(media, Lingua.L("QSO di oggi diviso il tempo in aria (le pause oltre 20 minuti non contano)", "Today's QSOs divided by on-air time (breaks over 20 minutes don't count)"));

            // ultimo QSO
            ultBanda = new TextBlock { Text = "—", FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = Pal.Bianco };
            ultBandaBordo = new Border { Background = Pal.Blu, CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 2), Child = ultBanda, VerticalAlignment = VerticalAlignment.Center };
            ultCall = new TextBlock { Text = "", FontSize = Orizzontale ? 14 : 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, Margin = new Thickness(8, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            ultInfo = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            ultOra = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Orizzontale ? 0 : 6, 0, 0, 0) };

            var bStat = Pal.Pillola(Lingua.L("Statistiche", "Statistics"), true); bStat.HorizontalAlignment = HorizontalAlignment.Stretch; bStat.HorizontalContentAlignment = HorizontalAlignment.Center;
            var bImp = Pal.Pillola(Lingua.L("Impostazioni", "Settings"));
            bStat.Click += (s, e) => ApriStatistiche();
            bImp.Click += (s, e) => new SettingsWindow(A, this).ShowDialog(this);

            // pulsanti GitHub e Ko-fi, sotto Statistiche e Impostazioni
            var link = Pal.Colonne(2, 6, PulsanteLink("GitHub", "https://github.com/ic8tem/YA-HISTO"), PulsanteLink("♥ Ko-fi", "https://ko-fi.com/ic8tem"));

            if (!Orizzontale)
            {
                var dock = new DockPanel();
                var destra = new StackPanel { Spacing = 3 };
                live.HorizontalAlignment = HorizontalAlignment.Right; giro.HorizontalAlignment = HorizontalAlignment.Right; giro.Padding = new Thickness(7, 0);
                destra.Children.Add(live); destra.Children.Add(giro);
                var testa = Pal.Testata(Lingua.L("Statistiche ADIF", "ADIF statistics"), "by Costantino IC8TEM", destra);
                DockPanel.SetDock(testa, Dock.Top); dock.Children.Add(testa);
                var barra = new Border { Background = Pal.Notte, Padding = new Thickness(12, 4), Child = stato };
                DockPanel.SetDock(barra, Dock.Bottom); dock.Children.Add(barra);
                var corpo = new StackPanel { Margin = new Thickness(10), Spacing = 8 };
                corpo.Children.Add(schedaOggi);
                corpo.Children.Add(Pal.Colonne(2, 8, rate, media, mese, anno));
                var gu = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto") };
                gu.Children.Add(ultBandaBordo);
                Grid.SetColumn(ultCall, 1); gu.Children.Add(ultCall);
                Grid.SetColumn(ultInfo, 2); gu.Children.Add(ultInfo);
                Grid.SetColumn(ultOra, 3); gu.Children.Add(ultOra);
                corpo.Children.Add(Pal.Scheda(gu));
                var gb = new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,Auto") };
                gb.Children.Add(bStat); Grid.SetColumn(bImp, 2); gb.Children.Add(bImp);
                corpo.Children.Add(gb);
                corpo.Children.Add(link);
                dock.Children.Add(corpo);
                Content = dock;
            }
            else
            {
                // striscia: blocco blu notte a sinistra, poi le schede in fila
                var nome = new StackPanel();
                nome.Children.Add(new TextBlock { Text = "YA-HISTO", FontSize = 19, FontWeight = FontWeight.Bold, Foreground = Pal.Bianco });
                nome.Children.Add(new TextBlock { Text = "by Costantino IC8TEM", FontSize = 10, Foreground = Pal.NotteTesto });
                var sotto = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
                sotto.Children.Add(live); Grid.SetColumn(giro, 1); sotto.Children.Add(giro);
                var dn = new DockPanel();
                DockPanel.SetDock(nome, Dock.Top); dn.Children.Add(nome);
                DockPanel.SetDock(sotto, Dock.Bottom); dn.Children.Add(sotto);
                dn.Children.Add(new Border());
                var blocco = new Border { Background = Pal.Notte, Width = 150, Padding = new Thickness(14, 10, 10, 10), Child = dn };

                var su = new StackPanel { Orientation = Orientation.Horizontal };
                su.Children.Add(new TextBlock { Text = Lingua.L("Ultimo QSO · ", "Last QSO · "), FontSize = 11, Foreground = Pal.Grigio });
                su.Children.Add(ultOra);
                var r2 = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 3) };
                r2.Children.Add(ultBandaBordo); r2.Children.Add(ultCall);
                var su3 = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                su3.Children.Add(su); su3.Children.Add(r2); su3.Children.Add(ultInfo);
                var schedaUlt = Pal.Scheda(su3);

                var bottoni = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
                bImp.HorizontalAlignment = HorizontalAlignment.Stretch; bImp.HorizontalContentAlignment = HorizontalAlignment.Center;
                bottoni.Children.Add(bStat); bottoni.Children.Add(bImp); bottoni.Children.Add(link);

                fila = new Grid { ColumnDefinitions = new ColumnDefinitions("228,104,128,122,128,*,112"), Margin = new Thickness(8) };
                pezzi = new Control[] { schedaOggi, rate, media, mese, anno, schedaUlt, bottoni };
                for (int i = 0; i < pezzi.Length; i++)
                {
                    pezzi[i].Margin = new Thickness(0, 0, i < pezzi.Length - 1 ? 8 : 0, 0);
                    Grid.SetColumn(pezzi[i], i); fila.Children.Add(pezzi[i]);
                }
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
                g.Children.Add(blocco); Grid.SetColumn(fila, 1); g.Children.Add(fila);
                Content = g;
            }

            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (s, e) => Ciclo();
            Opened += (s, e) =>
            {
                if (Orizzontale) AdattaAlloSchermo();
                Ciclo(); timer.Start();
            };
            if (Orizzontale)
            {
                // si allarga o si stringe solo in larghezza; le schede meno importanti spariscono se manca spazio
                SizeChanged += (s, e) => { if (e.WidthChanged) Disponi(e.NewSize.Width); };
            }
            Closing += (s, e) =>
            {
                try { A.Imp.Set(kx, Position.X); A.Imp.Set(ky, Position.Y); if (Orizzontale) A.Imp.Set("wo", Width); } catch { }
                timer.Stop();
                stats?.Close();
            };
        }

        public void RicostruisciEtichette()
        {
            oggiEt.Text = Orizzontale ? Lingua.L("Oggi (dalle " + Giornata.Dalle + ")", "Today (since " + Giornata.Dalle + ")", "Danes (od " + Giornata.Dalle + ")") : Lingua.L("QSO oggi (dalle " + Giornata.Dalle + ")", "QSOs today (since " + Giornata.Dalle + ")", "Zveze danes (od " + Giornata.Dalle + ")");
            versioneVista = -1;
        }

        /// <summary>Dopo il cambio di lingua: nuova finestrina al posto di questa.</summary>
        public void Ricrea()
        {
            var nw = new MainWindow(A);
            if (Avalonia.Application.Current?.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime d) d.MainWindow = nw;
            nw.Show();
            Close();
        }

        public void ApriStatistiche()
        {
            if (stats == null || !stats.IsVisible)
            {
                stats = new StatsWindow(A);
                stats.Show();
            }
            else stats.Activate();
        }

        public StatsWindow FinestraStatistiche => stats;

        public void Ciclo()
        {
            try { A.Aggiorna(); } catch { }
            Aggiorna();
        }

        DateTime ultimoMinuto;
        public void Aggiorna()
        {
            var now = A.Adesso();
            var minuto = new DateTime(now.Year, now.Month, now.Day, now.Hour, now.Minute, 0);
            if (A.Versione == versioneVista && minuto == ultimoMinuto) { Stato(); return; }
            versioneVista = A.Versione; ultimoMinuto = minuto;
            var o = Statistiche.CalcolaOggi(A.Tutti, now);
            oggiN.Text = Fmt.N(o.Qso);
            oggiNota.Text = Orizzontale
                ? (o.UltimaOra > 0 ? "+" + o.UltimaOra + Lingua.L(" ultima ora", " last hour", " zadnja ura") : (o.Qso > 0 ? Lingua.L("nessuno in 1 h", "none in 1 h", "nič v 1 h") : Lingua.L("in attesa", "waiting", "čakam")))
                : o.UltimaOra > 0 ? "+" + o.UltimaOra + Lingua.L(" nell'ultima ora", " in the last hour") : (o.Qso > 0 ? Lingua.L("nessuno nell'ultima ora", "none in the last hour") : Lingua.L("in attesa del primo QSO", "waiting for the first QSO"));
            andamento.Valori = o.Ore12; andamento.InvalidateVisual();
            rate.Imposta(o.UltimaOra.ToString(), (Orizzontale ? Lingua.L("picco ", "peak ") : Lingua.L("picco oggi ", "today's peak ")) + o.Picco60, o.UltimaOra > 0 ? Pal.Verde : Pal.Testo);
            int min = (int)Math.Round(o.MinutiInAria);
            media.Imposta(o.Qso > 0 ? Fmt.D1(o.Media) : "—", o.Qso > 0 ? (min / 60) + " h " + (min % 60).ToString("00") + Lingua.L(" min in aria", " min on air") : Lingua.L("nessun QSO oggi", "no QSOs today"));
            mese.Etichetta.Text = o.NomeMese;
            string conf = o.MesePrecStessiGiorni > 0 ? Fmt.Perc((o.Mese - o.MesePrecStessiGiorni) * 100.0 / o.MesePrecStessiGiorni) + Lingua.L(" su ", " vs ") + (Orizzontale ? o.NomeMesePrec.Substring(0, Math.Min(3, o.NomeMesePrec.Length)) : o.NomeMesePrec) : o.NomeMesePrec + ": " + Fmt.N(o.MesePrecTotale);
            mese.Imposta(Fmt.N(o.Mese), conf);
            anno.Etichetta.Text = Lingua.L("Anno ", "Year ") + o.AnnoNum;
            anno.Imposta(Fmt.N(o.Anno), o.PrimoAnno > 0 ? Lingua.L("dal ", "since ") + o.PrimoAnno + ": " + Fmt.N(o.Totale) : "");
            var u = A.Ultimo ?? (A.Tutti.Count > 0 ? A.Tutti[A.Tutti.Count - 1] : null);
            if (u != null)
            {
                ultBanda.Text = Bande.Vista(u.Band);
                ultBandaBordo.Background = ColoreBanda(u.Band);
                ultCall.Text = u.Call;
                var parti = new List<string>();
                if (u.Grid != "") parti.Add(Locatore.Quadrato(u.Grid) + (u.GridScartato ? "?" : ""));
                if (u.Mode != "") parti.Add(u.Mode);
                double km = Locatore.DistanzaKm(u.MyGrid != "" ? u.MyGrid : A.MioLocatore, u.GridOk);
                if (km >= 0) parti.Add(Fmt.N((long)Math.Round(km)) + " km");
                ultInfo.Text = string.Join(" · ", parti);
                ultOra.Text = u.Utc >= Giornata.Inizio(now) ? Fmt.Ora(u.Utc) : Fmt.DataBreve(u.Utc);
            }
            else { ultBanda.Text = "—"; ultCall.Text = Lingua.L("nessun QSO", "no QSOs"); ultInfo.Text = ""; ultOra.Text = ""; }
            Stato();
            stats?.AggiornaSeCambiato();
        }

        public static IBrush ColoreBanda(string b)
        {
            switch (b)
            {
                case "2m": return Pal.Blu;
                case "6m": return Pal.Verde;
                case "70cm": return Pal.Viola;
                case "4m": return Pal.B("#0E9AA7");
                case "23cm": return Pal.Rosso;
                default: return Pal.Testa2;
            }
        }

        void Stato()
        {
            stato.Children.Clear();
            bool ok = false;
            foreach (var s in A.Sorgenti)
            {
                ok |= s.Presente;
                var t = new TextBlock { FontSize = 11, Foreground = Pal.B("#E6EDF5") };
                t.Inlines = new Avalonia.Controls.Documents.InlineCollection
                {
                    new Avalonia.Controls.Documents.Run("● ") { Foreground = s.Presente ? Pal.VerdeLuce : Pal.B("#F87171") },
                    new Avalonia.Controls.Documents.Run(s.Nome)
                };
                ToolTip.SetTip(t, s.Percorso + (s.Errore != "" ? "\n" + s.Errore : Lingua.L("\nQSO letti: ", "\nQSOs read: ") + s.Letti));
                stato.Children.Add(t);
            }
            if (A.Sorgenti.Count == 0) stato.Children.Add(new TextBlock { Text = Lingua.L("nessun file ADIF: apri Impostazioni", "no ADIF file: open Settings"), FontSize = 11, Foreground = Pal.B("#FCA5A5") });
            live.Text = ok ? "● live" : Lingua.L("● fermo", "● stopped");
            var righe = new List<string>();
            foreach (var s in A.Sorgenti) righe.Add((s.Presente ? "● " : "✕ ") + s.Percorso + (s.Errore != "" ? " — " + s.Errore : ""));
            ToolTip.SetTip(live, righe.Count > 0 ? string.Join("\n", righe) : Lingua.L("nessun file ADIF: apri Impostazioni", "no ADIF file: open Settings"));
            live.Foreground = ok ? Pal.VerdeLuce : Pal.B("#F87171");
        }
    }
}
