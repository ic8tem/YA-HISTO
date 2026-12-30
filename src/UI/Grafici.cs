// YA-HISTO - grafici disegnati a mano (niente librerie): andamento delle ultime 12 ore, istogramma per mese o per anno,
// mappa di calore mesi x anni, punteggio progressivo del DX Marathon.
using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace YaHisto.UI
{
    static class Disegno
    {
        public static readonly Typeface Normale = new Typeface(Pal.Inter, FontStyle.Normal, FontWeight.Normal);
        public static readonly Typeface Medio = new Typeface(Pal.Inter, FontStyle.Normal, FontWeight.SemiBold);

        public static FormattedText Testo(string s, double size, IBrush fg, bool grassetto = false)
        {
            return new FormattedText(s ?? "", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, grassetto ? Medio : Normale, size, fg);
        }

        public static double ScalaBella(double max)
        {
            if (max <= 0) return 10;
            double p = Math.Pow(10, Math.Floor(Math.Log10(max)));
            foreach (double k in new[] { 1, 2, 2.5, 5, 10 }) if (k * p >= max) return k * p;
            return 10 * p;
        }

        public static Color Mescola(Color a, Color b, double t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
    }

    /// <summary>Linea con area sotto: QSO per ora nelle ultime 12 ore.</summary>
    public sealed class Andamento : Control
    {
        public int[] Valori = new int[12];
        public Andamento() { Width = 120; Height = 50; }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            int n = Valori.Length;
            if (n < 2) return;
            int max = 1, somma = 0; foreach (int v in Valori) { max = Math.Max(max, v); somma += v; }
            if (somma == 0) return;   // nessun QSO nelle ultime 12 ore: niente riga piatta (segnalato da IU5HIU Simona)
            var pts = new Point[n];
            for (int i = 0; i < n; i++) pts[i] = new Point(i * (w - 4) / (n - 1) + 2, h - 3 - Valori[i] * (h - 8) / (double)max);
            var area = new StreamGeometry();
            using (var c = area.Open())
            {
                c.BeginFigure(new Point(pts[0].X, h), true);
                foreach (var p in pts) c.LineTo(p);
                c.LineTo(new Point(pts[n - 1].X, h));
                c.EndFigure(true);
            }
            ctx.DrawGeometry(new SolidColorBrush(Color.Parse("#1D6FE0"), 0.12), null, area);
            var linea = new StreamGeometry();
            using (var c = linea.Open())
            {
                c.BeginFigure(pts[0], false);
                for (int i = 1; i < n; i++) c.LineTo(pts[i]);
                c.EndFigure(false);
            }
            ctx.DrawGeometry(null, new Pen(Pal.Blu, 2, lineJoin: PenLineJoin.Round), linea);
            ctx.DrawEllipse(Pal.Blu, null, pts[n - 1], 3, 3);
        }
    }

    /// <summary>Istogramma: barre A (anno scelto) e B (anno prima), tacca arancio della media di ogni colonna.</summary>
    public sealed class Istogramma : Control
    {
        public int[] A = new int[0], B;
        public double[] Media;
        public string[] Etichette = new string[0];
        public string LegendaA = "", LegendaB = "", LegendaMedia = "media degli anni";
        public int Evidenzia = -1;
        public Istogramma() { Height = 230; }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width, h = Bounds.Height;
            int n = A.Length;
            if (n == 0 || w < 50) return;
            double sx = 40, dx = 8, sy = 26, dy = 22;
            double max = 1;
            for (int i = 0; i < n; i++) { max = Math.Max(max, A[i]); if (B != null && i < B.Length) max = Math.Max(max, B[i]); if (Media != null && i < Media.Length) max = Math.Max(max, Media[i]); }
            max = Disegno.ScalaBella(max * 1.08);
            double ah = h - sy - dy, aw = w - sx - dx;
            var griglia = new Pen(Pal.B("#E6EDF5"), 1);
            for (int k = 0; k <= 4; k++)
            {
                double y = sy + ah - ah * k / 4;
                ctx.DrawLine(k == 0 ? new Pen(Pal.B("#B9C4D4"), 1) : griglia, new Point(sx, y), new Point(sx + aw, y));
                var t = Disegno.Testo(Fmt.N((long)(max * k / 4)), 10, Pal.Grigio);
                ctx.DrawText(t, new Point(sx - 6 - t.Width, y - t.Height / 2));
            }
            double gw = aw / n, bw = B != null ? Math.Min(22, (gw - 8) / 2) : Math.Min(46, gw - 10);
            for (int i = 0; i < n; i++)
            {
                double x0 = sx + i * gw + (gw - (B != null ? bw * 2 + 2 : bw)) / 2;
                if (B != null && i < B.Length && B[i] > 0)
                {
                    double hb = ah * B[i] / max;
                    ctx.DrawRectangle(Pal.BluChiaro, null, new Rect(x0, sy + ah - hb, bw, hb), 3, 3);
                }
                double xa = B != null ? x0 + bw + 2 : x0;
                double ha = ah * A[i] / max;
                if (A[i] > 0)
                {
                    ctx.DrawRectangle(i == Evidenzia ? Pal.B("#0F4FB0") : Pal.Blu, null, new Rect(xa, sy + ah - ha, bw, ha), 3, 3);
                    var v = Disegno.Testo(Fmt.N(A[i]), 10, i == Evidenzia ? Pal.Testo : Pal.Grigio, i == Evidenzia);
                    if (v.Width < gw + 6) ctx.DrawText(v, new Point(xa + bw / 2 - v.Width / 2, sy + ah - ha - v.Height - 1));
                }
                if (Media != null && i < Media.Length && Media[i] > 0)
                {
                    double ym = sy + ah - ah * Media[i] / max;
                    ctx.DrawLine(new Pen(Pal.Arancio, 2, new DashStyle(new double[] { 2, 1.5 }, 0)), new Point(sx + i * gw + 4, ym), new Point(sx + (i + 1) * gw - 4, ym));
                }
                var et = Disegno.Testo(i < Etichette.Length ? Etichette[i] : "", 10, Pal.Grigio);
                ctx.DrawText(et, new Point(sx + i * gw + gw / 2 - et.Width / 2, sy + ah + 5));
            }
            // legenda in alto a destra
            double lx = w - dx;
            if (Media != null) lx = Legenda(ctx, lx, Pal.Arancio, LegendaMedia, true);
            if (B != null) lx = Legenda(ctx, lx, Pal.BluChiaro, LegendaB, false);
            Legenda(ctx, lx, Pal.Blu, LegendaA, false);
        }

        static double Legenda(DrawingContext ctx, double destra, IBrush c, string testo, bool linea)
        {
            var t = Disegno.Testo(testo, 11, Pal.Grigio);
            double x = destra - t.Width;
            ctx.DrawText(t, new Point(x, 4));
            if (linea) ctx.DrawLine(new Pen(c, 2), new Point(x - 16, 11), new Point(x - 5, 11));
            else ctx.DrawRectangle(c, null, new Rect(x - 14, 6, 9, 9), 2, 2);
            return x - 28;
        }
    }

    /// <summary>Mappa di calore: righe = anni, colonne = mesi; bordo arancio sul mese migliore di ogni anno.</summary>
    public sealed class MappaCalore : Control
    {
        public int[] Anni = new int[0];
        public int[][] Valori = new int[0][];
        public int AnnoInCorso;
        const double Riga = 24, Testa = 20, Sx = 44;

        public void Imposta(int[] anni, int[][] v) { Anni = anni; Valori = v; Height = Testa + Riga * anni.Length + 2; InvalidateVisual(); }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width;
            double cw = (w - Sx) / 12;
            int max = 1;
            foreach (var r in Valori) foreach (int x in r) max = Math.Max(max, x);
            Color c0 = Color.Parse("#E6EDF5"), c1 = Color.Parse("#1D6FE0"), c2 = Color.Parse("#0C2F6B");
            for (int m = 0; m < 12; m++)
            {
                var t = Disegno.Testo(Fmt.MesiBrevi[m], 10, Pal.Grigio);
                ctx.DrawText(t, new Point(Sx + m * cw + cw / 2 - t.Width / 2, 3));
            }
            for (int r = 0; r < Anni.Length; r++)
            {
                double y = Testa + r * Riga;
                var ta = Disegno.Testo(Anni[r].ToString(CultureInfo.InvariantCulture), 11, Pal.Testa2);
                ctx.DrawText(ta, new Point(0, y + Riga / 2 - ta.Height / 2));
                int best = Statistiche.IndiceMassimo(Valori[r]);
                for (int m = 0; m < 12; m++)
                {
                    int v = Valori[r][m];
                    double t = v / (double)max;
                    Color c = t < 0.5 ? Disegno.Mescola(c0, c1, t * 2) : Disegno.Mescola(c1, c2, (t - 0.5) * 2);
                    var rect = new Rect(Sx + m * cw + 1, y + 1, cw - 2, Riga - 2);
                    ctx.DrawRectangle(v == 0 ? Pal.B("#F5F6F8") : new SolidColorBrush(c), null, rect, 3, 3);
                    if (v > 0 && m == best) ctx.DrawRectangle(null, Anni[r] == AnnoInCorso ? new Pen(Pal.Arancio, 2, new DashStyle(new double[] { 2, 1.5 }, 0)) : new Pen(Pal.Arancio, 2), rect.Deflate(1), 3, 3);   // tratteggiato: anno in corso
                    if (v > 0)
                    {
                        var tv = Disegno.Testo(Fmt.N(v), 10, t < 0.35 ? Pal.Testa2 : Pal.Bianco);
                        if (tv.Width < cw - 4) ctx.DrawText(tv, new Point(rect.X + rect.Width / 2 - tv.Width / 2, rect.Y + rect.Height / 2 - tv.Height / 2));
                    }
                }
            }
        }
    }

    /// <summary>Barre orizzontali del punteggio progressivo del DX Marathon, una per mese.</summary>
    public sealed class BarreMarathon : Control
    {
        public int[] Valori = new int[12];
        public int Fino = 12, Massimo = 1;
        const double Riga = 20;
        public BarreMarathon() { Height = Riga * 12; }

        public override void Render(DrawingContext ctx)
        {
            double w = Bounds.Width;
            double bx = 40, bw = w - bx - 44;
            for (int i = 0; i < 12; i++)
            {
                double y = i * Riga;
                var t = Disegno.Testo(Fmt.MesiBrevi[i], 11, Pal.Grigio);
                ctx.DrawText(t, new Point(0, y + Riga / 2 - t.Height / 2));
                var fondo = new Rect(bx, y + Riga / 2 - 4, bw, 8);
                ctx.DrawRectangle(Pal.B("#E6EDF5"), null, fondo, 4, 4);
                if (i >= Fino) continue;
                double f = Massimo > 0 ? Valori[i] / (double)Massimo : 0;
                if (f > 0) ctx.DrawRectangle(i == Fino - 1 ? Pal.Verde : Pal.Blu, null, new Rect(bx, fondo.Y, Math.Max(8, bw * f), 8), 4, 4);
                var v = Disegno.Testo(Valori[i].ToString(CultureInfo.InvariantCulture), 12, Pal.Testo, true);
                ctx.DrawText(v, new Point(w - v.Width, y + Riga / 2 - v.Height / 2));
            }
        }
    }
}
