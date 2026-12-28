// Temas so do painel rapido: um jogo de cores (os mesmos do tema geral) e um desenho de fundo. Sem escolha, ele segue o tema geral.
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BarraLateral
{
    public static class TemasDoPainel
    {
        public static readonly string[] Fundos = { "Liso", "Degradê", "Aurora", "Estrelas", "Grade neon", "Ondas", "Pontinhos", "Listras", "Vidro", "Montanhas", "Bolhas", "Circuito" };
        // nome, tema das cores, fundo
        public static readonly string[][] Prontos = {
            new[] { "Aurora boreal", "Aurora", "2" }, new[] { "Noite estrelada", "Meia-noite", "3" }, new[] { "Neon retrô", "Vaporwave", "4" }, new[] { "Fundo do mar", "Oceano", "5" }, new[] { "Chiclete", "Chiclete", "6" }, new[] { "Fliperama", "Cyberpunk", "4" },
            new[] { "Vidro gelado", "Gelo", "8" }, new[] { "Serra ao entardecer", "Pôr do sol", "9" }, new[] { "Refrigerante", "Limão", "10" }, new[] { "Placa-mãe", "Matrix", "11" }, new[] { "Cinema", "Preto puro", "1" }, new[] { "Café da tarde", "Café", "7" },
            new[] { "Cerejeira", "Sakura", "10" }, new[] { "Floresta na névoa", "Floresta", "9" }, new[] { "Luxo", "Ouro negro", "1" }, new[] { "Noite de festa", "Roxo elétrico", "2" } };

        public static int Tema1(string nome) { return Math.Max(0, Array.IndexOf(Tema.Nomes, nome)); }
        public static int Fundo { get { return Math.Max(0, Math.Min(Fundos.Length - 1, Tema.C.TopoFundo)); } }
        // Nulo: as mesmas cores do resto da barra
        public static Paleta Cores { get { int t = Tema.C.TopoTema - 1; return t < 0 || t >= Tema.Nomes.Length ? null : Tema.Amostra(t); } }
        public static bool Padrao { get { return Tema.C.TopoTema <= 0 && Tema.C.TopoFundo <= 0; } }

        static Color A(Color c, int a) { return Color.FromArgb((byte)a, c.R, c.G, c.B); }
        static Brush Mancha(Color c, int a) { RadialGradientBrush r = new RadialGradientBrush(A(c, a), A(c, 0)); return r; }
        static void Luz(DrawingContext d, Color c, int a, double x, double y, double rx, double ry) { d.DrawEllipse(Mancha(c, a), null, new Point(x, y), rx, ry); }
        // Outra cor que combina com o destaque, para os fundos de duas cores
        static Color Par(Color c, double gira) { double h, s, v; Tema.Hsv(c, out h, out s, out v); return Tema.DeHsv((h + gira) % 360, s, v); }

        // O desenho de fundo, ja com as cores que valem agora. Fica parado: nao gasta processador
        public static Brush Pintar(int qual, double w, double h)
        {
            if (qual <= 0) return null; Color ac = Tema.Ac, par = Par(ac, 60), outro = Par(ac, 300); Random r = new Random(7 + qual); bool claro = Tema.Claro; double f = claro ? .75 : 1; DrawingVisual v = new DrawingVisual(); v.Clip = new RectangleGeometry(new Rect(0, 0, w, h)); DrawingGroup g = new DrawingGroup(); g.ClipGeometry = new RectangleGeometry(new Rect(0, 0, w, h));
            using (DrawingContext d = g.Open())
            {
                d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, w, h));
                switch (qual)
                {
                    case 1: LinearGradientBrush l = new LinearGradientBrush(A(ac, 0), A(ac, (int)(95 * f)), 35); d.DrawRectangle(l, null, new Rect(0, 0, w, h)); break;
                    case 2: Luz(d, ac, (int)(120 * f), w * .18, h * .1, w * .42, h * .55); Luz(d, par, (int)(105 * f), w * .62, h * .3, w * .4, h * .5); Luz(d, outro, (int)(110 * f), w * .92, h * .85, w * .4, h * .6); Luz(d, ac, (int)(70 * f), w * .3, h, w * .45, h * .4); break;
                    case 3: Luz(d, ac, (int)(60 * f), w * .75, h * .2, w * .5, h * .6); for (int i = 0; i < 230; i++) { double t = .8 + r.NextDouble() * r.NextDouble() * 2.2; d.DrawEllipse(new SolidColorBrush(A(i % 5 == 0 ? ac : Tema.Tinta, 110 + r.Next(145))), null, new Point(r.NextDouble() * w, r.NextDouble() * h), t, t); } break;
                    case 4: Neon(d, w, h, ac, par, f); break;
                    case 5: for (int i = 0; i < 5; i++) Onda(d, w, h, h * (.3 + i * .16), 26 - i * 2, w / (1.2 + i * .35), i * 1.3, A(i % 2 == 0 ? ac : par, (int)((26 + i * 9) * f))); break;
                    case 6: Brush p = new SolidColorBrush(A(ac, (int)(75 * f))); for (double y = 11; y < h; y += 20) for (double x = 11; x < w; x += 20) d.DrawEllipse(p, null, new Point(x, y), 1.8, 1.8); break;
                    case 7: Pen li = new Pen(new SolidColorBrush(A(ac, (int)(34 * f))), 13); for (double x = -h; x < w + h; x += 34) d.DrawLine(li, new Point(x, h + 10), new Point(x + h + 20, -10)); break;
                    case 8: Luz(d, Colors.White, claro ? 160 : 34, w * .12, 0, w * .5, h * .7); Luz(d, ac, (int)(80 * f), w * .9, h, w * .55, h * .8); d.DrawRectangle(new LinearGradientBrush(A(Colors.White, claro ? 110 : 22), A(Colors.White, 0), 60), null, new Rect(0, 0, w, h)); break;
                    case 9: Luz(d, ac, (int)(130 * f), w * .74, h * .3, h * .5, h * .5); d.DrawEllipse(new SolidColorBrush(A(ac, (int)(170 * f))), null, new Point(w * .74, h * .3), h * .085, h * .085); for (int i = 0; i < 4; i++) Serra(d, w, h, h * (.38 + i * .15), 70 - i * 8, r, A(Tema.Mix(ac, 58 - i * 13, Tema.Fundo), 215)); break;
                    case 10: for (int i = 0; i < 46; i++) { double t = 5 + r.NextDouble() * r.NextDouble() * 46; Color c = i % 3 == 0 ? par : ac; d.DrawEllipse(new SolidColorBrush(A(c, (int)(26 * f))), new Pen(new SolidColorBrush(A(c, (int)(80 * f))), 1.2), new Point(r.NextDouble() * w, r.NextDouble() * h), t, t); } break;
                    default: Trilhas(d, w, h, r, new Pen(new SolidColorBrush(A(ac, (int)(80 * f))), 1.6), new SolidColorBrush(A(ac, (int)(150 * f)))); break;
                }
            }
            g.Freeze(); DrawingBrush b = new DrawingBrush(g); b.Stretch = Stretch.Fill; b.ViewboxUnits = BrushMappingMode.Absolute; b.Viewbox = new Rect(0, 0, w, h); b.Freeze(); return b;
        }
        static void Neon(DrawingContext d, double w, double h, Color ac, Color par, double f)
        {
            double hor = h * .46; Luz(d, par, (int)(150 * f), w * .5, hor, w * .45, h * .42); LinearGradientBrush sol = new LinearGradientBrush(A(ac, (int)(210 * f)), A(par, (int)(130 * f)), 90); StreamGeometry m = new StreamGeometry(); double r = h * .24; using (StreamGeometryContext c = m.Open()) { c.BeginFigure(new Point(w * .5 - r, hor), true, true); c.ArcTo(new Point(w * .5 + r, hor), new Size(r, r), 0, true, SweepDirection.Clockwise, false, false); } m.Freeze(); d.DrawGeometry(sol, null, m);
            Pen p = new Pen(new SolidColorBrush(A(ac, (int)(110 * f))), 1.3); for (int i = -14; i <= 14; i++) d.DrawLine(p, new Point(w * .5 + i * w * .035, hor), new Point(w * .5 + i * w * .17, h)); double y = hor; for (int i = 0; y < h; i++) { d.DrawLine(p, new Point(0, y), new Point(w, y)); y += 5 + i * i * 1.25 + i * 3; }
        }
        static void Onda(DrawingContext d, double w, double h, double y, double alt, double comp, double fase, Color c) { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext s = g.Open()) { s.BeginFigure(new Point(0, h), true, true); for (double x = 0; x <= w + 8; x += 8) s.LineTo(new Point(x, y + Math.Sin(x / comp * Math.PI * 2 + fase) * alt), false, true); s.LineTo(new Point(w + 8, h), false, false); } g.Freeze(); d.DrawGeometry(new SolidColorBrush(c), null, g); }
        static void Serra(DrawingContext d, double w, double h, double y, double alt, Random r, Color c) { StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext s = g.Open()) { s.BeginFigure(new Point(0, h), true, true); double x = 0; bool pico = r.Next(2) == 0; while (x < w + 90) { s.LineTo(new Point(x, y + (pico ? -alt * (.45 + r.NextDouble() * .55) : alt * .3 * r.NextDouble())), false, true); pico = !pico; x += 45 + r.NextDouble() * 65; } s.LineTo(new Point(x, h), false, false); } g.Freeze(); d.DrawGeometry(new SolidColorBrush(c), null, g); }
        static void Trilhas(DrawingContext d, double w, double h, Random r, Pen p, Brush b)
        {
            for (int i = 0; i < 44; i++) { double x = Math.Round(r.NextDouble() * w / 18) * 18, y = Math.Round(r.NextDouble() * h / 18) * 18; Point a = new Point(x, y); d.DrawEllipse(b, null, a, 3, 3); for (int k = 0, n = 2 + r.Next(3); k < n; k++) { double t = 18 * (1 + r.Next(4)) * (r.Next(2) == 0 ? 1 : -1); int j = r.Next(3); Point q = j == 0 ? new Point(a.X + t, a.Y) : j == 1 ? new Point(a.X, a.Y + t) : new Point(a.X + t, a.Y + Math.Abs(t)); d.DrawLine(p, a, q); a = q; } d.DrawEllipse(null, p, a, 3, 3); }
        }

        // Miniatura do painel, para escolher nas configuracoes
        public static FrameworkElement Mini(int tema, int fundo, double w, double h)
        {
            Grid g = new Grid(); g.Width = w; g.Height = h; Tema.Vestir(tema <= 0 ? null : Tema.Amostra(tema - 1), delegate
            {
                Border f = new Border(); f.CornerRadius = new CornerRadius(10); f.Background = Tema.B(Tema.Fundo); g.Children.Add(f); Brush b = Pintar(fundo, 860, 474); if (b != null) { Border e = new Border(); e.CornerRadius = f.CornerRadius; e.Background = b; g.Children.Add(e); }
                int[][] q = { new[] { 8, 20, 34, 16 }, new[] { 46, 20, 30, 16 }, new[] { 8, 40, 68, 24 }, new[] { 80, 20, 38, 44 } }; double z = w / 126, y1 = h / 72; foreach (int[] k in q) { Border c = new Border(); c.CornerRadius = new CornerRadius(4); c.Background = Tema.B(Tema.Vidrar(Tema.Pilula, fundo > 0 ? 70 : 100)); c.HorizontalAlignment = HorizontalAlignment.Left; c.VerticalAlignment = VerticalAlignment.Top; c.Margin = new Thickness(k[0] * z, k[1] * y1, 0, 0); c.Width = k[2] * z; c.Height = k[3] * y1; g.Children.Add(c); }
                for (int i = 0; i < 4; i++) { Border c = new Border(); c.Height = 3; c.Width = 16 * z; c.CornerRadius = new CornerRadius(1.5); c.Background = Tema.B(i == 0 ? Tema.Ac : Tema.Apagada); c.HorizontalAlignment = HorizontalAlignment.Left; c.VerticalAlignment = VerticalAlignment.Top; c.Margin = new Thickness((14 + i * 27) * z, 10 * y1, 0, 0); g.Children.Add(c); }
                Border o = new Border(); o.Width = o.Height = 16 * y1; o.CornerRadius = new CornerRadius(8 * y1); o.Background = Tema.B(Tema.Ac); o.HorizontalAlignment = HorizontalAlignment.Left; o.VerticalAlignment = VerticalAlignment.Top; o.Margin = new Thickness(91 * z, 27 * y1, 0, 0); g.Children.Add(o);
            }); return g;
        }
    }
}
