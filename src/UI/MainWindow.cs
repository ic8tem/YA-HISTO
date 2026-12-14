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

        public MainWindow(Archivio a)
        {
            A = a;
            Title = "YA-HISTO " + AppPaths.Versione;
            Icon = Icona();
            Width = 300; SizeToContent = SizeToContent.Height; CanResize = false;
            Background = Pal.Fondo; FontFamily = Pal.Inter;
            Topmost = A.Imp.GetBool("sempre_davanti");
            double x = A.Imp.GetD("x", double.NaN), y = A.Imp.GetD("y", double.NaN);
            if (!double.IsNaN(x) && !double.IsNaN(y)) { WindowStartupLocation = WindowStartupLocation.Manual; Position = new PixelPoint((int)x, (int)y); }
            else WindowStartupLocation = WindowStartupLocation.CenterScreen;

            live = new TextBlock { Text = "● live", FontSize = 11, Foreground = Pal.VerdeLuce };
            var dock = new DockPanel();
            var testa = Pal.Testata(Lingua.L("Statistiche ADIF", "ADIF statistics"), "by Costantino IC8TEM", live);
            DockPanel.SetDock(testa, Dock.Top); dock.Children.Add(testa);

            stato = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            var barra = new Border { Background = Pal.Notte, Padding = new Thickness(12, 4), Child = stato };
            DockPanel.SetDock(barra, Dock.Bottom); dock.Children.Add(barra);

            var corpo = new StackPanel { Margin = new Thickness(10), Spacing = 8 };
            // QSO di oggi e andamento
            oggiN = new TextBlock { Text = "0", FontSize = 40, FontWeight = FontWeight.SemiBold, Foreground = Pal.BluScuro };
            oggiNota = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio };
            var so = new StackPanel();
            oggiEt = new TextBlock { FontSize = 11, Foreground = Pal.Grigio };
            RicostruisciEtichette();
            so.Children.Add(oggiEt);
            so.Children.Add(oggiN); so.Children.Add(oggiNota);
            andamento = new Andamento { VerticalAlignment = VerticalAlignment.Center };
            ToolTip.SetTip(andamento, Lingua.L("QSO per ora nelle ultime 12 ore", "QSOs per hour in the last 12 hours"));
            var go = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            go.Children.Add(so); Grid.SetColumn(andamento, 1); go.Children.Add(andamento);
            corpo.Children.Add(Pal.Scheda(go));

            rate = new Misura("Rate 60 min"); media = new Misura(Lingua.L("Media ore operate", "Avg on-air hours")); mese = new Misura(Lingua.L("Mese", "Month")); anno = new Misura(Lingua.L("Anno", "Year"));
            ToolTip.SetTip(rate, Lingua.L("QSO negli ultimi 60 minuti", "QSOs in the last 60 minutes"));
            ToolTip.SetTip(media, Lingua.L("QSO di oggi diviso il tempo in aria (le pause oltre 20 minuti non contano)", "Today's QSOs divided by on-air time (breaks over 20 minutes don't count)"));
            corpo.Children.Add(Pal.Colonne(2, 8, rate, media, mese, anno));

            // ultimo QSO
            ultBanda = new TextBlock { Text = "—", FontSize = 11, FontWeight = FontWeight.SemiBold, Foreground = Pal.Bianco };
            ultBandaBordo = new Border { Background = Pal.Blu, CornerRadius = new CornerRadius(10), Padding = new Thickness(8, 2), Child = ultBanda, VerticalAlignment = VerticalAlignment.Center };
            ultCall = new TextBlock { Text = "", FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, Margin = new Thickness(8, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            ultInfo = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            ultOra = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            var gu = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto") };
            gu.Children.Add(ultBandaBordo);
            Grid.SetColumn(ultCall, 1); gu.Children.Add(ultCall);
            Grid.SetColumn(ultInfo, 2); gu.Children.Add(ultInfo);
            Grid.SetColumn(ultOra, 3); gu.Children.Add(ultOra);
            corpo.Children.Add(Pal.Scheda(gu));

            var bStat = Pal.Pillola(Lingua.L("Statistiche", "Statistics"), true); bStat.HorizontalAlignment = HorizontalAlignment.Stretch; bStat.HorizontalContentAlignment = HorizontalAlignment.Center;
            var bImp = Pal.Pillola(Lingua.L("Impostazioni", "Settings"));
            bStat.Click += (s, e) => ApriStatistiche();
            bImp.Click += (s, e) => new SettingsWindow(A, this).ShowDialog(this);
            var gb = new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,Auto") };
            gb.Children.Add(bStat); Grid.SetColumn(bImp, 2); gb.Children.Add(bImp);
            corpo.Children.Add(gb);

            dock.Children.Add(corpo);
            Content = dock;

            timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (s, e) => Ciclo();
            Opened += (s, e) => { Ciclo(); timer.Start(); };
            Closing += (s, e) =>
            {
                try { A.Imp.Set("x", Position.X); A.Imp.Set("y", Position.Y); } catch { }
                timer.Stop();
                stats?.Close();
            };
        }

        public void RicostruisciEtichette()
        {
            oggiEt.Text = Lingua.L("QSO oggi (dalle " + Giornata.Dalle + ")", "QSOs today (since " + Giornata.Dalle + ")");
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
            oggiNota.Text = o.UltimaOra > 0 ? "+" + o.UltimaOra + Lingua.L(" nell'ultima ora", " in the last hour") : (o.Qso > 0 ? Lingua.L("nessuno nell'ultima ora", "none in the last hour") : Lingua.L("in attesa del primo QSO", "waiting for the first QSO"));
            andamento.Valori = o.Ore12; andamento.InvalidateVisual();
            rate.Imposta(o.UltimaOra.ToString(), Lingua.L("picco oggi ", "today's peak ") + o.Picco60, o.UltimaOra > 0 ? Pal.Verde : Pal.Testo);
            int min = (int)Math.Round(o.MinutiInAria);
            media.Imposta(o.Qso > 0 ? Fmt.D1(o.Media) : "—", o.Qso > 0 ? (min / 60) + " h " + (min % 60).ToString("00") + Lingua.L(" min in aria", " min on air") : Lingua.L("nessun QSO oggi", "no QSOs today"));
            mese.Etichetta.Text = o.NomeMese;
            string conf = o.MesePrecStessiGiorni > 0 ? Fmt.Perc((o.Mese - o.MesePrecStessiGiorni) * 100.0 / o.MesePrecStessiGiorni) + Lingua.L(" su ", " vs ") + o.NomeMesePrec : o.NomeMesePrec + ": " + Fmt.N(o.MesePrecTotale);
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
                if (u.Grid != "") parti.Add(Locatore.Quadrato(u.Grid));
                if (u.Mode != "") parti.Add(u.Mode);
                double km = Locatore.DistanzaKm(u.MyGrid != "" ? u.MyGrid : A.MioLocatore, u.Grid);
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
            live.Foreground = ok ? Pal.VerdeLuce : Pal.B("#F87171");
        }
    }
}
