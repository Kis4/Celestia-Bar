// Os outros mascotes que dancam com a musica. Desenhos originais, feitos so de formas, sem nenhum arquivo de imagem.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace BarraLateral
{
    public static class Mascotes
    {
        // identificador, nome
        public static readonly string[][] Todos = { new[] { "capivara", "Capivara" }, new[] { "gato", "Gato" }, new[] { "panda", "Panda" }, new[] { "raposa", "Raposa" }, new[] { "coelho", "Coelho" }, new[] { "pinguim", "Pinguim" }, new[] { "sapo", "Sapo" }, new[] { "robo", "Robô" }, new[] { "fantasma", "Fantasma" }, new[] { "polvo", "Polvo" }, new[] { "dino", "Dino" } };
        public static FrameworkElement Novo(string id) { return string.IsNullOrEmpty(id) || id == "capivara" || Array.FindIndex(Todos, delegate(string[] m) { return m[0] == id; }) < 0 ? (FrameworkElement)new Capivara() : new Mascote(id); }
        public static string Nome(string id) { foreach (string[] m in Todos) if (m[0] == id) return m[1]; return Todos[0][1]; }
    }

    public class Mascote : Viewbox, IDanca
    {
        enum Danca { Balanco, Cabeca, Ginga, Salto, Robo, Flutua }
        readonly RotateTransform cabeca = new RotateTransform(0, 100, 104), bracoE = new RotateTransform(0, 58, 122), bracoD = new RotateTransform(0, 142, 122), gira = new RotateTransform(0, 100, 176), rabo = new RotateTransform(0, 146, 160); readonly TranslateTransform pulo = new TranslateTransform(), acena = new TranslateTransform(), notaA = new TranslateTransform(), notaB = new TranslateTransform(); readonly ScaleTransform amassa = new ScaleTransform(1, 1, 100, 176), sombra = new ScaleTransform(1, 1, 100, 177);
        readonly List<UIElement> abertos = new List<UIElement>(), felizes = new List<UIElement>(), notas = new List<UIElement>(); readonly List<RotateTransform> pernas = new List<RotateTransform>(); readonly Danca jeito; readonly Canvas corpo, atras, frente; Shape luz; bool antes = true; double fase, ultimo;

        static Brush C(string c) { SolidColorBrush b = Tema.B(Tema.Cor(c)); b.Freeze(); return b; }
        static Path F(string d, Brush f, Brush s, double t) { Path p = new Path(); p.Data = Geometry.Parse(d); p.Fill = f; p.Stroke = s; p.StrokeThickness = t; p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; p.StrokeLineJoin = PenLineJoin.Round; return p; }
        static Ellipse E(double x, double y, double rx, double ry, Brush f) { Ellipse e = new Ellipse(); e.Width = rx * 2; e.Height = ry * 2; e.Fill = f; Canvas.SetLeft(e, x - rx); Canvas.SetTop(e, y - ry); return e; }
        static Rectangle R(double x, double y, double w, double h, double r, Brush f) { Rectangle q = new Rectangle(); q.Width = w; q.Height = h; q.RadiusX = q.RadiusY = r; q.Fill = f; Canvas.SetLeft(q, x); Canvas.SetTop(q, y); return q; }
        static Canvas G(Transform t) { Canvas c = new Canvas(); c.RenderTransform = t; return c; }
        static void Mais(Canvas c, params UIElement[] l) { foreach (UIElement u in l) c.Children.Add(u); }

        public Mascote(string id)
        {
            Canvas tudo = new Canvas(); tudo.Width = 200; tudo.Height = 184; Ellipse chao = E(100, 177, 54, 6, Tema.B(Color.FromArgb(70, 0, 0, 0))); Canvas cs = G(sombra); Mais(cs, chao); Mais(tudo, cs);
            TransformGroup t = new TransformGroup(); t.Children.Add(amassa); t.Children.Add(gira); t.Children.Add(pulo); corpo = G(t); atras = G(rabo); TransformGroup tc = new TransformGroup(); tc.Children.Add(cabeca); tc.Children.Add(acena); frente = G(tc); Mais(corpo, atras); jeito = Danca.Balanco;
            switch (id)
            {
                case "gato": Gato(); jeito = Danca.Cabeca; break;
                case "panda": Panda(); jeito = Danca.Balanco; break;
                case "raposa": Raposa(); jeito = Danca.Balanco; break;
                case "coelho": Coelho(); jeito = Danca.Salto; break;
                case "pinguim": Pinguim(); jeito = Danca.Ginga; break;
                case "sapo": Sapo(); jeito = Danca.Salto; break;
                case "robo": Robo(); jeito = Danca.Robo; break;
                case "fantasma": Fantasma(); jeito = Danca.Flutua; break;
                case "polvo": Polvo(); jeito = Danca.Flutua; break;
                default: Dino(); jeito = Danca.Cabeca; break;
            }
            foreach (UIElement u in abertos) frente.Children.Add(u); foreach (UIElement u in felizes) frente.Children.Add(u); Mais(corpo, frente); if (id == "coelho") { Canvas menor = G(new ScaleTransform(.84, .84, 100, 176)); Mais(menor, corpo); Mais(tudo, menor); } else Mais(tudo, corpo); // as orelhas precisam caber
            Brush ac = Tema.B(Tema.Ac); Canvas n1 = G(notaA), n2 = G(notaB); Mais(n1, F("M14 60 V40 L28 36 V56", null, ac, 3.4), E(10.5, 60, 4.5, 3.6, ac), E(24.5, 56, 4.5, 3.6, ac)); Mais(n2, F("M184 44 V24 Q186 32 194 33", null, ac, 3.4), E(180.5, 44, 4.5, 3.6, ac)); notas.Add(n1); notas.Add(n2); Mais(tudo, n1, n2);
            Child = tudo; Stretch = Stretch.Uniform; Quadro(0, 0, false);
        }

        // ---------- Partes comuns ----------
        void Olhos(double xe, double xd, double y, double r, Brush cor)
        {
            foreach (double x in new[] { xe, xd }) { abertos.Add(E(x, y, r, r * 1.2, cor)); abertos.Add(E(x + r * .35, y - r * .5, r * .34, r * .34, Brushes.White)); felizes.Add(F(string.Format(System.Globalization.CultureInfo.InvariantCulture, "M{0} {1} Q{2} {3} {4} {1}", x - r * 1.3, y + 2, x, y - r * 1.6, x + r * 1.3), null, cor, 3.6)); }
        }
        // topo: altura do arco; x: distancia do centro ate a concha; y: centro da concha
        void Fones(double topo, double x, double y)
        {
            Brush ac = Tema.B(Tema.Ac), arco = Tema.B(Tema.Mix(Tema.Ac, 70, Tema.Sombra)); double e = 100 - x, d = 100 + x; IFormatProvider i = System.Globalization.CultureInfo.InvariantCulture;
            Mais(frente, F(string.Format(i, "M{0} {1} C{2} {3} {4} {3} {5} {1}", e, y - 6, e - 2, topo - 10, d + 2, d), null, arco, 7), R(e - 10, y - 16, 18, 32, 8, ac), R(d - 8, y - 16, 18, 32, 8, ac));
        }
        void Bracos(Brush c, double larg, double alt) { Canvas e = G(bracoE), d = G(bracoD); Mais(e, R(56 - larg / 2, 114, larg, alt, larg / 2, c)); Mais(d, R(144 - larg / 2, 114, larg, alt, larg / 2, c)); Mais(corpo, e, d); }
        void Faces(double xe, double xd, double y, Brush c) { Mais(frente, E(xe, y, 6, 4, c), E(xd, y, 6, 4, c)); }

        // ---------- Cada um ----------
        void Gato()
        {
            Brush p = C("#8f8aa8"), e = C("#6b6685"), c = C("#f3eef8"), r = C("#f2a3b3"), o = C("#241f33"); Mais(atras, F("M140 164 C176 168 184 136 168 116", null, e, 12)); Mais(corpo, E(78, 172, 16, 8, c), E(122, 172, 16, 8, c), R(52, 94, 96, 80, 38, p), E(100, 146, 28, 26, c)); Bracos(e, 18, 36);
            Mais(frente, F("M54 46 L56 8 L86 28 Z", p, p, 6), F("M146 46 L144 8 L114 28 Z", p, p, 6), F("M61 34 L62 18 L76 28 Z", r, r, 3), F("M139 34 L138 18 L124 28 Z", r, r, 3), R(44, 24, 112, 84, 40, p), F("M92 26 V38 M100 24 V41 M108 26 V38", null, e, 4), E(90, 88, 13, 10, c), E(110, 88, 13, 10, c), F("M96 80 H104 L100 85 Z", r, r, 2.5), F("M93 90 Q97 94 100 89 Q103 94 107 90", null, o, 2.6), F("M68 84 L46 80 M68 90 L46 92 M132 84 L154 80 M132 90 L154 92", null, c, 2)); Olhos(74, 126, 64, 6.5, o); Faces(62, 138, 80, r); Fones(12, 55, 66);
        }
        void Panda()
        {
            Brush b = C("#f6f4ef"), k = C("#2d2b33"), s = C("#dcd8cf"), r = C("#f0a7a7"); Mais(corpo, E(74, 171, 19, 10, k), E(126, 171, 19, 10, k), R(46, 92, 108, 82, 40, b), F("M50 118 Q100 98 150 118 L150 106 Q140 90 100 90 Q60 90 50 106 Z", k, null, 0), E(100, 148, 30, 24, s)); Bracos(k, 22, 40);
            Mais(frente, E(58, 30, 16, 16, k), E(142, 30, 16, 16, k), E(58, 32, 7, 7, C("#4a4752")), E(142, 32, 7, 7, C("#4a4752")), R(42, 22, 116, 88, 43, b)); Path m1 = F("M58 74 C54 54 76 44 84 56 C90 68 74 84 66 82 C61 81 59 78 58 74 Z", k, null, 0), m2 = F("M142 74 C146 54 124 44 116 56 C110 68 126 84 134 82 C139 81 141 78 142 74 Z", k, null, 0); Mais(frente, m1, m2, E(100, 82, 7, 5, k), F("M90 91 Q95 97 100 91 Q105 97 110 91", null, k, 3)); Olhos(73, 127, 65, 5.5, C("#fdfdfd")); foreach (int i in new[] { 1, 4 }) ((Ellipse)abertos[i < 3 ? 1 : 3]).Fill = k; Faces(58, 142, 90, r); Fones(10, 57, 66);
        }
        void Raposa()
        {
            Brush p = C("#e8793f"), e = C("#b9562a"), c = C("#fff1e2"), k = C("#33211c"); Mais(atras, F("M138 166 C182 176 196 132 172 104 C168 128 150 132 138 148 Z", p, p, 6), F("M178 126 C180 116 178 108 172 104 C169 118 164 122 160 126 Z", c, c, 5)); Mais(corpo, E(78, 172, 16, 8, k), E(122, 172, 16, 8, k), R(52, 94, 96, 80, 38, p), F("M72 112 Q100 100 128 112 Q124 160 100 170 Q76 160 72 112 Z", c, null, 0)); Bracos(e, 18, 38);
            Mais(frente, F("M50 48 L46 4 L84 26 Z", p, p, 6), F("M150 48 L154 4 L116 26 Z", p, p, 6), F("M56 36 L54 16 L72 27 Z", k, k, 3), F("M144 36 L146 16 L128 27 Z", k, k, 3), F("M42 58 C42 20 158 20 158 58 C158 84 122 112 100 112 C78 112 42 84 42 58 Z", p, null, 0), F("M42 62 C60 62 84 72 100 92 C116 72 140 62 158 62 C156 86 122 112 100 112 C78 112 44 86 42 62 Z", c, null, 0), E(100, 95, 7, 5.5, k), F("M92 102 Q100 109 108 102", null, k, 2.8)); Olhos(74, 126, 60, 6, k); Fones(12, 55, 62);
        }
        void Coelho()
        {
            Brush p = C("#f2ece6"), e = C("#d9cec4"), r = C("#f4b3bf"), k = C("#3a2e33"); Mais(atras, E(148, 158, 13, 13, e)); Mais(corpo, E(74, 171, 22, 10, e), E(126, 171, 22, 10, e), R(52, 94, 96, 80, 38, p), E(100, 146, 28, 25, C("#fffaf5"))); Bracos(e, 18, 34);
            Mais(frente, F("M70 36 C50 6 54 -30 66 -30 C80 -28 86 6 86 32 Z", p, null, 0), F("M130 36 C150 6 146 -30 134 -30 C120 -28 114 6 114 32 Z", p, null, 0), F("M71 28 C60 4 62 -20 67 -20 C74 -18 78 6 79 28 Z", r, null, 0), F("M129 28 C140 4 138 -20 133 -20 C126 -18 122 6 121 28 Z", r, null, 0), R(46, 26, 108, 82, 40, p), F("M95 80 H105 L100 86 Z", r, r, 2.5), F("M92 92 Q96 95 100 88 Q104 95 108 92", null, k, 2.6), R(95, 94, 10, 9, 2, Brushes.White), F("M100 95 V102", null, e, 1.4)); Olhos(74, 126, 66, 6.5, k); Faces(62, 138, 82, r); Fones(14, 53, 66);
        }
        void Pinguim()
        {
            Brush p = C("#2f3e5c"), b = C("#f4f7fb"), o = C("#f6a63c"), k = C("#18202f"), r = C("#f3a9a0"); Mais(corpo, E(78, 173, 19, 7, o), E(122, 173, 19, 7, o), F("M46 122 C46 82 154 82 154 122 C158 158 136 174 100 174 C64 174 42 158 46 122 Z", p, null, 0), F("M66 128 C66 100 134 100 134 128 C136 156 122 170 100 170 C78 170 64 156 66 128 Z", b, null, 0)); Bracos(p, 20, 44);
            Mais(frente, R(46, 20, 108, 90, 46, p), F("M100 48 C92 34 58 38 58 66 C58 92 80 104 100 104 C120 104 142 92 142 66 C142 38 108 34 100 48 Z", b, null, 0), F("M88 76 Q100 70 112 76 Q106 88 100 89 Q94 88 88 76 Z", o, C("#d98420"), 1.5)); Olhos(78, 122, 64, 6, k); Faces(68, 132, 80, r); Fones(8, 54, 64);
        }
        void Sapo()
        {
            Brush p = C("#6fb04f"), e = C("#4c8736"), c = C("#dcefb4"), k = C("#1f2c18"), r = C("#f0a08a"); Mais(corpo, F("M40 172 C36 150 60 146 72 160 L76 174 Z", e, null, 0), F("M160 172 C164 150 140 146 128 160 L124 174 Z", e, null, 0), R(50, 98, 100, 76, 38, p), E(100, 146, 32, 26, c)); Bracos(e, 16, 38);
            Mais(frente, E(66, 34, 20, 20, p), E(134, 34, 20, 20, p), E(66, 34, 14, 14, C("#f8faf0")), E(134, 34, 14, 14, C("#f8faf0")), F("M36 76 C36 34 164 34 164 76 C164 102 132 110 100 110 C68 110 36 102 36 76 Z", p, null, 0), F("M54 80 Q100 108 146 80", null, k, 3.6), E(94, 66, 2, 2, e), E(106, 66, 2, 2, e)); foreach (double x in new[] { 66.0, 134.0 }) { abertos.Add(E(x, 35, 7, 8, k)); abertos.Add(E(x + 2.5, 31, 2.4, 2.4, Brushes.White)); felizes.Add(F(x == 66 ? "M56 38 Q66 24 76 38" : "M124 38 Q134 24 144 38", null, k, 3.8)); } Faces(52, 148, 84, r); Fones(6, 66, 66);
        }
        void Robo()
        {
            Brush p = C("#aab6c6"), e = C("#7c899b"), t = C("#1b2432"), ac = Tema.B(Tema.Ac), b = C("#d5dde8"); Mais(corpo, R(64, 160, 24, 14, 5, e), R(112, 160, 24, 14, 5, e), R(54, 106, 92, 58, 16, p), R(70, 118, 60, 32, 8, t)); for (int i = 0; i < 5; i++) { ScaleTransform s = new ScaleTransform(1, .3, 0, 145); Canvas q = G(s); Mais(q, R(76 + i * 10.4, 123, 7, 22, 2, ac)); Mais(corpo, q); barras.Add(s); }
            Canvas be = G(bracoE), bd = G(bracoD); Mais(be, R(42, 112, 14, 34, 6, e), E(49, 150, 9, 9, p)); Mais(bd, R(144, 112, 14, 34, 6, e), E(151, 150, 9, 9, p)); Mais(corpo, be, bd); luz = E(100, 8, 7, 7, ac);
            Mais(frente, R(97, 10, 6, 18, 2, e), luz, R(90, 98, 20, 12, 3, e), R(46, 26, 108, 76, 20, p), R(56, 36, 88, 56, 14, t), R(52, 30, 60, 5, 2.5, b), F("M84 80 H116", null, ac, 4)); foreach (double x in new[] { 78.0, 122.0 }) { abertos.Add(R(x - 7, 52, 14, 16, 5, ac)); felizes.Add(F(x == 78 ? "M69 65 L78 54 L87 65" : "M113 65 L122 54 L131 65", null, ac, 5)); } Fones(14, 54, 64);
        }
        readonly List<ScaleTransform> barras = new List<ScaleTransform>();
        void Fantasma()
        {
            Brush p = C("#eef0ff"), e = C("#cfd3f5"), k = C("#2a2747"), r = C("#f5b0cf"); Mais(corpo, F("M48 84 C48 10 152 10 152 84 V160 Q143 172 134 160 Q126 150 117 162 Q108 174 100 162 Q91 150 83 162 Q74 172 66 160 Q57 150 48 162 Z", p, null, 0), F("M134 40 C148 56 152 70 152 84 V160 Q143 172 134 160 Z", e, null, 0)); Bracos(e, 20, 30); Mais(frente, E(100, 90, 7, 9, k), E(100, 94, 4, 4, r)); Olhos(78, 122, 70, 7.5, k); Faces(64, 136, 86, r); Fones(16, 53, 74);
        }
        void Polvo()
        {
            Brush p = C("#b06ad8"), e = C("#8a48b4"), c = C("#e3bdf5"), k = C("#2c1738"), r = C("#ff9fc4"); double[] xs = { 52, 76, 100, 124, 148 }; for (int i = 0; i < 5; i++) { RotateTransform q = new RotateTransform(0, 100 + (xs[i] - 100) * .6, 118); Canvas g = G(q); double x = xs[i], a = 100 + (x - 100) * .6; IFormatProvider n = System.Globalization.CultureInfo.InvariantCulture; Mais(g, F(string.Format(n, "M{0} 112 C{0} 136 {1} 142 {1} 166", a, x), null, i % 2 == 0 ? p : e, 17), E(x, 164, 3.2, 3.2, c), E(x + (a - x) * .1, 152, 2.8, 2.8, c)); Mais(corpo, g); pernas.Add(q); }
            Mais(frente, F("M44 74 C44 8 156 8 156 74 C156 112 134 128 100 128 C66 128 44 112 44 74 Z", p, null, 0), E(76, 32, 9, 6, c), E(92, 25, 4, 3, c), F("M90 94 Q100 104 110 94", null, k, 3.4)); Olhos(76, 124, 76, 7.5, k); Faces(60, 140, 92, r); Fones(8, 57, 76);
        }
        void Dino()
        {
            Brush p = C("#4fb59a"), e = C("#338a73"), c = C("#d8f3d0"), o = C("#f6b352"), k = C("#12312a"), r = C("#f3a28c"); Mais(atras, F("M136 172 C168 174 186 158 190 134 C172 146 158 142 142 132 Z", p, p, 6), F("M160 142 L170 130 L172 144 M176 138 L187 128 L186 142", o, o, 3)); Mais(corpo, E(76, 172, 19, 9, e), E(124, 172, 19, 9, e), R(50, 94, 100, 80, 40, p), E(100, 146, 30, 27, c), F("M80 138 H120 M78 150 H122 M84 162 H116", null, C("#b9dfb2"), 2.6)); Bracos(e, 15, 28);
            Mais(frente, F("M66 26 L74 4 L88 20 L100 -4 L112 20 L126 4 L134 26 Z", o, o, 5), F("M44 62 C44 14 156 14 156 62 C162 92 140 110 100 110 C60 110 38 92 44 62 Z", p, null, 0), F("M50 82 C62 74 138 74 150 82 C150 100 130 108 100 108 C70 108 50 100 50 82 Z", c, null, 0), E(92, 78, 2.4, 2, e), E(108, 78, 2.4, 2, e), F("M76 90 Q100 103 124 90", null, k, 3.2), F("M84 94 L88 101 L92 96 Z M108 96 L112 101 L116 94 Z", Brushes.White, Brushes.White, 1.5)); Olhos(72, 128, 56, 6.5, k); Faces(58, 142, 74, r); Fones(8, 57, 58);
        }

        // ---------- Danca ----------
        static void Ver(List<UIElement> l, bool v) { foreach (UIElement u in l) u.Visibility = v ? Visibility.Visible : Visibility.Hidden; }
        static double Degrau(double v, double n) { return Math.Round(v * n) / n; }
        public void Quadro(double t, double som, bool tocando)
        {
            if (tocando != antes) { antes = tocando; Ver(felizes, tocando); Ver(abertos, !tocando); Ver(notas, tocando); }
            if (!tocando) { cabeca.Angle = bracoE.Angle = bracoD.Angle = gira.Angle = rabo.Angle = 0; pulo.X = pulo.Y = acena.X = acena.Y = 0; amassa.ScaleX = amassa.ScaleY = sombra.ScaleX = 1; foreach (RotateTransform p in pernas) p.Angle = 0; foreach (ScaleTransform b1 in barras) b1.ScaleY = .3; ultimo = 0; return; }
            double dt = ultimo > 0 ? Math.Min(.1, t - ultimo) : 0; ultimo = t; fase += dt * 6.6; double f = .35 + .65 * Math.Min(1, som * 1.6), s = Math.Sin(fase), b = Math.Abs(s), meia = Math.Sin(fase / 2); rabo.Angle = Math.Sin(fase * .8) * 14 * f; acena.X = acena.Y = gira.Angle = 0;
            switch (jeito)
            {
                case Danca.Cabeca: cabeca.Angle = meia * 8 * f; acena.Y = b * 9 * f; amassa.ScaleY = 1 - b * .06 * f; amassa.ScaleX = 1 + b * .035 * f; pulo.X = meia * 4; pulo.Y = 0; bracoE.Angle = 20 + b * 46 * f; bracoD.Angle = -20 - b * 46 * f; break;
                case Danca.Ginga: gira.Angle = s * 9 * f; pulo.X = s * 7 * f; pulo.Y = -(1 - b) * 5 * f; cabeca.Angle = -s * 7 * f; bracoE.Angle = 30 + (1 - b) * 40 * f; bracoD.Angle = -30 - (1 - b) * 40 * f; amassa.ScaleX = amassa.ScaleY = 1; break;
                case Danca.Salto: pulo.Y = -b * 22 * f; pulo.X = meia * 7 * f; amassa.ScaleY = 1 - (1 - b) * .13 * f; amassa.ScaleX = 1 + (1 - b) * .09 * f; cabeca.Angle = meia * 7 * f; bracoE.Angle = 15 + b * 80 * f; bracoD.Angle = -15 - b * 80 * f; break;
                case Danca.Robo: double m = Degrau(s, 2); cabeca.Angle = Degrau(meia, 2) * 12 * f; pulo.X = m * 6 * f; pulo.Y = -Degrau(b, 2) * 6 * f; bracoE.Angle = 45 + m * 70 * f; bracoD.Angle = -45 + m * 70 * f; amassa.ScaleX = amassa.ScaleY = 1; if (luz != null) luz.Opacity = .35 + .65 * b; for (int i = 0; i < barras.Count; i++) barras[i].ScaleY = .15 + .85 * f * Math.Abs(Math.Sin(fase * (.7 + i * .23) + i * 1.7)); break;
                case Danca.Flutua: pulo.Y = -8 + Math.Sin(fase * .5) * 9 * f; pulo.X = Math.Sin(fase * .33) * 9 * f; gira.Angle = meia * 5 * f; cabeca.Angle = s * 6 * f; bracoE.Angle = 50 + s * 45 * f; bracoD.Angle = -50 + s * 45 * f; amassa.ScaleX = 1 + s * .025 * f; amassa.ScaleY = 1 - s * .025 * f; for (int i = 0; i < pernas.Count; i++) pernas[i].Angle = Math.Sin(fase + i * 1.25) * 15 * f; break;
                default: cabeca.Angle = s * 11 * f; pulo.X = s * 5 * f; pulo.Y = -b * 13 * f; amassa.ScaleY = 1 - (1 - b) * .07 * f; amassa.ScaleX = 1 + (1 - b) * .05 * f; bracoE.Angle = 28 + s * 58 * f; bracoD.Angle = -28 + s * 58 * f; break;
            }
            sombra.ScaleX = 1 + pulo.Y * .012; double q1 = (t * .55) % 1, q2 = (t * .55 + .5) % 1; notaA.Y = -q1 * 34; notaA.X = Math.Sin(q1 * 9) * 5; notas[0].Opacity = Math.Sin(q1 * Math.PI); notaB.Y = -q2 * 30 + 8; notaB.X = Math.Sin(q2 * 9) * 5; notas[1].Opacity = Math.Sin(q2 * Math.PI);
        }
    }
}
