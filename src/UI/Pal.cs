// YA-HISTO - colori e mattoncini dell'interfaccia nello stile di YA-NEC (bozzetto approvato da IC8TEM il 14/12/2026):
// testata blu notte, pulsanti a pillola, schede-misura con etichetta piccola e valore grande, carattere Inter.
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace YaHisto.UI
{
    public static class Pal
    {
        public static readonly IBrush Notte = B("#1B2A3D"), Notte2 = B("#24384F"), NotteBordo = B("#3B5372"), NotteTesto = B("#C9D6E6"),
            Blu = B("#1D6FE0"), BluScuro = B("#1D5FB0"), BluChiaro = B("#B9C9DE"), Testo = B("#1F2A3A"), Grigio = B("#6A7686"),
            Fondo = B("#F3F5F8"), Bordo = B("#D9E1EB"), Griglia = B("#D4D4D4"), TestaTab = B("#EEF2F7"), Testa2 = B("#4A6787"),
            Verde = B("#21A04A"), VerdeLuce = B("#4ADE80"), Arancio = B("#E08A00"), Rosso = B("#D0342C"), Viola = B("#8E44AD"),
            Bianco = Brushes.White;

        public static readonly FontFamily Inter = new FontFamily("fonts:Inter#Inter");

        public static IBrush B(string hex) => new SolidColorBrush(Color.Parse(hex));

        public static TextBlock T(string testo, double size = 13, FontWeight? w = null, IBrush fg = null)
        {
            return new TextBlock { Text = testo, FontSize = size, FontWeight = w ?? FontWeight.Normal, Foreground = fg ?? Testo, VerticalAlignment = VerticalAlignment.Center };
        }

        public static Border Scheda(Control figlio, Thickness? pad = null)
        {
            return new Border { Background = Bianco, BorderBrush = Bordo, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = pad ?? new Thickness(10, 7), Child = figlio };
        }

        public static Button Pillola(string testo, bool accesa = false)
        {
            var b = new Button { Content = testo };
            b.Classes.Add("pill");
            if (accesa) b.Classes.Add("on");
            return b;
        }

        /// <summary>Testata blu notte con il nome del programma, due righe di sottotitolo e un contenuto a destra.</summary>
        public static Border Testata(string riga1, string riga2, Control destra)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*") };
            var nome = new TextBlock { Text = "YA-HISTO", FontSize = 20, FontWeight = FontWeight.Bold, Foreground = Bianco, VerticalAlignment = VerticalAlignment.Center };
            var sotto = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            sotto.Children.Add(new TextBlock { Text = riga1, FontSize = 11, Foreground = NotteTesto });
            sotto.Children.Add(new TextBlock { Text = riga2, FontSize = 11, Foreground = NotteTesto });
            g.Children.Add(nome); Grid.SetColumn(sotto, 1); g.Children.Add(sotto);
            if (destra != null) { destra.HorizontalAlignment = HorizontalAlignment.Right; destra.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(destra, 2); g.Children.Add(destra); }
            return new Border { Background = Notte, Padding = new Thickness(14, 10), Child = g };
        }

        public static Grid Colonne(int n, double gap, params Control[] figli)
        {
            var g = new Grid();
            for (int i = 0; i < n; i++)
            {
                if (i > 0) g.ColumnDefinitions.Add(new ColumnDefinition(gap, GridUnitType.Pixel));
                g.ColumnDefinitions.Add(new ColumnDefinition(1, GridUnitType.Star));
            }
            int righe = (figli.Length + n - 1) / n;
            for (int r = 0; r < righe; r++)
            {
                if (r > 0) g.RowDefinitions.Add(new RowDefinition(gap, GridUnitType.Pixel));
                g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }
            for (int i = 0; i < figli.Length; i++)
            {
                Grid.SetColumn(figli[i], (i % n) * 2);
                Grid.SetRow(figli[i], (i / n) * 2);
                g.Children.Add(figli[i]);
            }
            return g;
        }

        /// <summary>Tabella in stile Excel come in YA-NEC: griglia #D4D4D4, intestazione azzurrina.</summary>
        public static Grid Tabella(string[] testa, System.Collections.Generic.IList<string[]> righe, int colonneSinistra = 1, System.Collections.Generic.IList<string[]> suggerimenti = null, double[] pesi = null)
        {
            var g = new Grid();
            for (int c = 0; c < testa.Length; c++) g.ColumnDefinitions.Add(new ColumnDefinition(pesi != null && c < pesi.Length ? pesi[c] : (c == 0 ? 1.3 : 1), GridUnitType.Star));
            for (int r = 0; r <= righe.Count; r++) g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (int r = 0; r <= righe.Count; r++)
                for (int c = 0; c < testa.Length; c++)
                {
                    string s = r == 0 ? testa[c] : (c < righe[r - 1].Length ? righe[r - 1][c] : "");
                    var t = new TextBlock
                    {
                        Text = s, FontSize = 12, Foreground = r == 0 ? Testa2 : Testo, FontWeight = r == 0 ? FontWeight.Medium : FontWeight.Normal,
                        TextAlignment = c < colonneSinistra ? TextAlignment.Left : TextAlignment.Right, TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    var b = new Border
                    {
                        Background = r == 0 ? TestaTab : Bianco, BorderBrush = Griglia, Padding = new Thickness(7, 4),
                        BorderThickness = new Thickness(c == 0 ? 1 : 0, r == 0 ? 1 : 0, 1, 1), Child = t
                    };
                    // testo intero al passaggio del mouse, se la cella lo taglia (segnalato da IU5HIU Simona)
                    var tt = t;
                    b.PointerEntered += (o, e) => { if (ToolTip.GetTip(b) == null && tt.Text != null && tt.DesiredSize.Width >= b.Bounds.Width - b.Padding.Left - b.Padding.Right - 1) ToolTip.SetTip(b, tt.Text); };
                    if (r > 0 && suggerimenti != null && r - 1 < suggerimenti.Count && suggerimenti[r - 1] != null && c < suggerimenti[r - 1].Length && !string.IsNullOrEmpty(suggerimenti[r - 1][c]))
                        ToolTip.SetTip(b, suggerimenti[r - 1][c]);
                    Grid.SetRow(b, r); Grid.SetColumn(b, c); g.Children.Add(b);
                }
            return g;
        }
    }

    /// <summary>Scheda-misura: etichetta piccola, valore grande, riga di nota.</summary>
    public sealed class Misura : Border
    {
        public readonly TextBlock Etichetta, Valore, Nota;
        public Misura(string etichetta, double size = 22)
        {
            Background = Pal.Bianco; BorderBrush = Pal.Bordo; BorderThickness = new Thickness(1); CornerRadius = new CornerRadius(8); Padding = new Thickness(10, 7);
            Etichetta = new TextBlock { Text = etichetta, FontSize = 11, Foreground = Pal.Grigio, TextTrimming = TextTrimming.CharacterEllipsis };
            Valore = new TextBlock { Text = "—", FontSize = size, FontWeight = FontWeight.SemiBold, Foreground = Pal.Testo, TextTrimming = TextTrimming.CharacterEllipsis };
            Nota = new TextBlock { Text = "", FontSize = 11, Foreground = Pal.Grigio, TextTrimming = TextTrimming.CharacterEllipsis };
            var s = new StackPanel();
            s.Children.Add(Etichetta); s.Children.Add(Valore); s.Children.Add(Nota);
            Child = s;
        }

        public Misura Imposta(string valore, string nota = null, IBrush colore = null)
        {
            Valore.Text = valore;
            if (nota != null) Nota.Text = nota;
            if (colore != null) Valore.Foreground = colore;
            return this;
        }

        /// <summary>Versione piena blu per il dato principale (punteggio del Marathon).</summary>
        public Misura Accesa()
        {
            Background = Pal.Blu; BorderBrush = Pal.Blu;
            Etichetta.Foreground = Pal.B("#DCE8FB"); Nota.Foreground = Pal.B("#DCE8FB"); Valore.Foreground = Pal.Bianco;
            return this;
        }
    }
}
