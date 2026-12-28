// Marcas para o icone do menu: Windows, Linux, outros sistemas e desenhos modernos. Tudo e desenho vetorial, em uma tela de 64 por 64.
// A ordem nao pode mudar: a configuracao guarda o numero. Marca nova entra no fim.
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BarraLateral
{
    public static class MarcasDoMenu
    {
        public static readonly string[] Grupos = { "Celestia", "Windows", "Linux", "Outros sistemas", "Modernas" };
        class M { public string Nome; public int Grupo; public Action<Tinteiro> Faz; }
        static readonly List<M> lista = new List<M>();
        public static int Quantas { get { return lista.Count; } }
        public static string Nome(int i) { return lista[Certa(i)].Nome; }
        public static int Grupo(int i) { return lista[Certa(i)].Grupo; }
        static int Certa(int i) { return i < 0 || i >= lista.Count ? 0 : i; }
        static void N(int grupo, string nome, Action<Tinteiro> f) { lista.Add(new M { Nome = nome, Grupo = grupo, Faz = f }); }

        // Tinta do desenho. Com "tom", as cores originais viram claros e escuros de uma cor so, e o relevo continua
        class Tinteiro
        {
            public Canvas C; public Color? Tom;
            // "@" e a cor do texto: clara no tema escuro e escura no claro
            public Color K(string s) { if (s == "@") return Tom ?? Tema.Tinta; Color c = Tema.Cor(s); if (Tom == null) return c; double l = (.299 * c.R + .587 * c.G + .114 * c.B) / 255; return l < .7 ? Tema.Mix(Tom.Value, (int)(28 + l * 100), "#0b0f12") : Tema.Mix(Tom.Value, (int)(100 - (l - .7) * 260), "#ffffff"); }
            Brush B(string s) { if (s == null) return null; string[] p = s.Split('>'); if (p.Length == 1) { SolidColorBrush b = new SolidColorBrush(K(s)); b.Freeze(); return b; } GradientStopCollection g = new GradientStopCollection(); for (int i = 0; i < p.Length; i++) g.Add(new GradientStop(K(p[i]), (double)i / (p.Length - 1))); LinearGradientBrush q = new LinearGradientBrush(g, new Point(0, 0), new Point(1, 1)); q.Freeze(); return q; }
            // cheio: "#cor" ou "#cor>#cor" para degrade
            public Path F(string d, string cor) { Path p = new Path(); p.Data = Geometry.Parse(d); p.Fill = B(cor); C.Children.Add(p); return p; }
            public Path L(string d, string cor, double t) { Path p = F(d, null); p.Stroke = B(cor); p.StrokeThickness = t; p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; p.StrokeLineJoin = PenLineJoin.Round; return p; }
            public Ellipse E(double x, double y, double rx, double ry, string cor) { Ellipse e = new Ellipse(); e.Width = rx * 2; e.Height = ry * 2; e.Fill = B(cor); Canvas.SetLeft(e, x - rx); Canvas.SetTop(e, y - ry); C.Children.Add(e); return e; }
            public Ellipse A(double x, double y, double r, string cor, double t) { Ellipse e = E(x, y, r + t / 2, r + t / 2, null); e.Stroke = B(cor); e.StrokeThickness = t; return e; }
            public Rectangle R(double x, double y, double w, double h, double r, string cor) { Rectangle q = new Rectangle(); q.Width = w; q.Height = h; q.RadiusX = q.RadiusY = r; q.Fill = B(cor); Canvas.SetLeft(q, x); Canvas.SetTop(q, y); C.Children.Add(q); return q; }
            public void Gira(Path p, double graus) { p.RenderTransform = new RotateTransform(graus, 32, 32); }
            public Point Em(double graus, double r) { double a = graus * Math.PI / 180; return new Point(32 + Math.Cos(a) * r, 32 + Math.Sin(a) * r); }
        }
        const string TL = "M17 20 C21 17.5 26 17.5 31 20 L29 32 C24.5 29.5 19.5 29.8 15 32 Z", TR = "M33 21 C38 23.5 43 23.5 48 21 L45.8 33 C41.5 35.2 36 35.4 31 33 Z", BL = "M14.5 34 C19 31.7 24 31.5 28.5 34 L26.5 46 C22 43.7 17 43.7 12.5 46 Z", BR = "M30.5 35 C35.5 37.3 41 37.4 45.5 35 L43.3 47 C38.5 49.3 33.5 49 28.5 47 Z";
        static void Bandeira(Tinteiro t, double escala, double dx, double dy, string borda)
        {
            string[] d = { TL, TR, BL, BR }, c = { "#f8682c", "#8cc63f", "#1ba8ec", "#fdc513" }; for (int i = 0; i < 4; i++) { Path p = t.F(d[i], c[i]); if (borda != null) { p.Stroke = new SolidColorBrush(t.K(borda)); p.StrokeThickness = 2; } TransformGroup g = new TransformGroup(); g.Children.Add(new ScaleTransform(escala, escala, 30.5, 33)); g.Children.Add(new TranslateTransform(dx, dy)); p.RenderTransform = g; }
        }
        static void Quatro(Tinteiro t, double r, params string[] c) { t.R(9, 9, 22, 22, r, c[0]); t.R(33, 9, 22, 22, r, c[1]); t.R(9, 33, 22, 22, r, c[2]); t.R(33, 33, 22, 22, r, c[3]); }

        static MarcasDoMenu()
        {
            N(0, "Vidro", null); N(0, "Cubo", null); N(0, "Janela", null);

            // ---------- Windows ----------
            N(1, "Windows 11", delegate(Tinteiro t) { Quatro(t, 1.5, "#5fd0ff>#22a6f2", "#3fbcf8>#1490df", "#2ba8ee>#0f86d8", "#1b95e4>#0067c0"); });
            N(1, "Windows 10", delegate(Tinteiro t) { t.F("M7 14.8 L29.5 11.7 V31 H7 Z M32 11.3 L57 7.8 V31 H32 Z M7 33.5 H29.5 V52.6 L7 49.4 Z M32 33.5 H57 V56.4 L32 52.9 Z", "#00adef"); });
            N(1, "Windows 7", delegate(Tinteiro t) { t.E(32, 32, 28, 28, "#7fd0f7>#1767b0>#0a2f63"); t.A(32, 32, 26.6, "#bfe6fb", 1.6); Bandeira(t, .98, 1.5, -1, null); });
            N(1, "Windows XP", delegate(Tinteiro t) { Bandeira(t, 1.42, 1.5, -1, null); });
            N(1, "Windows 95", delegate(Tinteiro t) { Bandeira(t, 1.12, 7, -1, "#101010"); for (int i = 0; i < 5; i++) { double y = 17 + i * 6.6, x = 15.5 - i * .9; t.R(x - 2, y, 4.6, 4, 0, i < 3 ? "#f8682c" : "#1ba8ec"); t.R(x - 8, y + 1, 3.4, 3, 0, i < 3 ? "#f8682c" : "#1ba8ec"); } });
            N(1, "Quatro cores", delegate(Tinteiro t) { Quatro(t, 0, "#f25022", "#7fba00", "#00a4ef", "#ffb900"); });
            N(1, "Windows redondo", delegate(Tinteiro t) { t.E(32, 32, 28, 28, "#38b6ff>#0067c0"); t.R(18.5, 18.5, 12.5, 12.5, 2, "#ffffff"); t.R(33, 18.5, 12.5, 12.5, 2, "#ffffff"); t.R(18.5, 33, 12.5, 12.5, 2, "#ffffff"); t.R(33, 33, 12.5, 12.5, 2, "#ffffff"); });
            N(1, "Windows em linha", delegate(Tinteiro t) { foreach (double x in new[] { 10.0, 34 }) foreach (double y in new[] { 10.0, 34 }) t.L("M" + (int)(x + 3) + " " + (int)y + " h14 a3 3 0 0 1 3 3 v14 a3 3 0 0 1 -3 3 h-14 a3 3 0 0 1 -3 -3 v-14 a3 3 0 0 1 3 -3 z", "#4cc2ff", 3.4); });

            // ---------- Linux ----------
            N(2, "Pinguim", delegate(Tinteiro t)
            {
                t.F("M32 5 C22 5 20 13 21 22 C21 29 12 36 12 47 C12 56 22 58 32 58 C42 58 52 56 52 47 C52 36 43 29 43 22 C44 13 42 5 32 5 Z", "#1b1f23"); t.F("M32 26 C25 26 25 33 22 39 C19 46 21 55 32 55 C43 55 45 46 42 39 C39 33 39 26 32 26 Z", "#f7f7f5"); t.E(27.5, 16.5, 3.6, 4.6, "#ffffff"); t.E(36.5, 16.5, 3.6, 4.6, "#ffffff"); t.E(28.4, 17.2, 1.7, 2.2, "#15181b"); t.E(35.6, 17.2, 1.7, 2.2, "#15181b");
                t.F("M32 19.5 C36 19.5 39 22 39 23.5 C39 25.5 35 28.5 32 28.5 C29 28.5 25 25.5 25 23.5 C25 22 28 19.5 32 19.5 Z", "#f9b522"); t.F("M12 48 C16 45 21 50 23 54 C25 59 18 61 14 59 C10 58 7 57 8 54 C9 52 10 50 12 48 Z", "#f9b522"); t.F("M52 48 C48 45 43 50 41 54 C39 59 46 61 50 59 C54 58 57 57 56 54 C55 52 54 50 52 48 Z", "#f9b522");
            });
            N(2, "Ubuntu", delegate(Tinteiro t) { t.E(32, 32, 28, 28, "#e95420"); t.A(32, 32, 13.5, "#ffffff", 5.4); foreach (double g in new[] { 180.0, 60, -60 }) { Point p = t.Em(g, 18.6), q = t.Em(g, 15); t.E(q.X, q.Y, 7.4, 7.4, "#e95420"); t.E(p.X, p.Y, 4.7, 4.7, "#ffffff"); } });
            N(2, "Debian", delegate(Tinteiro t) { t.L("M36 36 C31 37 27 33 28 28 C29 22 36 20 41 23 C48 27 48 38 41 43 C31 50 18 43 16 31 C14 18 25 7 38 8 C46 9 51 13 53 18", "#d70a53", 4.6); t.L("M16 31 C16 44 24 53 34 57", "#d70a53", 3.2); });
            N(2, "Arch", delegate(Tinteiro t) { t.F("M32 6 C29.6 12 28.1 15.9 25.4 21.7 C27 23.5 29.1 25.6 32.5 28 C28.8 26.5 26.3 25 24.4 23.4 C20.8 30.9 15.2 41.6 6 58 C13.3 53.8 18.9 51.2 24.2 50.2 C23.9 49.2 23.8 48.2 23.8 47.1 C24 42 27.6 38.1 32 38.4 C36.4 38.8 39.9 43.2 39.7 48.3 C39.6 49.2 39.5 49.5 39.4 50.2 C44.6 51.2 50.3 53.8 57.5 58 C45 35 38 22 32 6 Z", "#1793d1"); });
            N(2, "Fedora", delegate(Tinteiro t) { t.F("M32 4 A28 28 0 0 1 32 60 H10 A6 6 0 0 1 4 54 V32 A28 28 0 0 1 32 4 Z", "#3c6eb4"); t.L("M42 17.5 C35 15.5 32 20 32 25 V40 C32 46 27 49.500 22 48.500 C15 47 15 36.500 22 35 H40", "#ffffff", 5.2); });
            N(2, "Mint", delegate(Tinteiro t) { t.F("M6 11 H40 A18 18 0 0 1 58 29 V53 H24 A18 18 0 0 1 6 35 Z", "#86be43"); t.L("M16 20 V35 A8 8 0 0 0 24 43 H41 A7 7 0 0 0 48 36 V29 A5.500 5.500 0 0 0 37 29 V34 M37 29 A5.500 5.500 0 0 0 26 29 V34", "#ffffff", 4.6); });
            N(2, "Manjaro", delegate(Tinteiro t) { t.R(9, 9, 13.4, 46, 0, "#35bf5c"); t.R(9, 9, 29.6, 13.4, 0, "#35bf5c"); t.R(25.2, 25.2, 13.4, 29.8, 0, "#35bf5c"); t.R(41.6, 9, 13.4, 46, 0, "#35bf5c"); });
            N(2, "Pop", delegate(Tinteiro t) { t.E(32, 32, 28, 28, "#48b9c7"); t.L("M22 46 L18 21 C26 15 35 19 34 26 C33 32 27 35 21 35", "#ffffff", 5.4); t.L("M44 18 L42 36", "#ffffff", 5.4); t.E(41, 45.5, 3.2, 3.2, "#ffffff"); });
            N(2, "Zorin", delegate(Tinteiro t) { t.F("M19 12 H45 L52 23 H12 Z M12 41 H52 L45 52 H19 Z M52 26 L26 38 H12 L38 26 Z", "#15a6f0"); });
            N(2, "elementary", delegate(Tinteiro t) { t.E(32, 32, 28, 28, "#f4f6f8"); t.A(32, 32, 25, "#3a4248", 3.4); t.L("M15 47 C32 42 45 31 44 21 C43 13 32 13 26 20 C18 29 20 45 32 46 C41 47 49 40 53 33", "#3a4248", 3.6); });
            N(2, "NixOS", delegate(Tinteiro t) { for (int i = 0; i < 6; i++) { string c = i % 2 == 0 ? "#7ebae4" : "#5277c3"; Path p = t.F("M20.200 7.500 H26.700 L43.500 36.500 H37 L31.900 27.700 L26.800 36.500 H20.500 L28.600 22.200 Z", c); TransformGroup g = new TransformGroup(); g.Children.Add(new ScaleTransform(.62, .62, 32, 32)); g.Children.Add(new TranslateTransform(-3.2, -12.6)); g.Children.Add(new RotateTransform(i * 60, 32, 32)); p.RenderTransform = g; } });
            N(2, "EndeavourOS", delegate(Tinteiro t) { t.F("M38 9 C46 18 60 38 59 47 C58 54 48 56 38 55 Z", "#7f7fff"); t.F("M36 9 C25 25 13 41 5 53 C13 55 22 55 32 55 Z", "#ff7f7f"); t.F("M37 9 C28 27 19 41 13 52 C26 54 40 54 48 50 C56 45 47 26 37 9 Z", "#7f3fbf"); });
            N(2, "SteamOS", delegate(Tinteiro t) { t.E(26, 32, 12.5, 12.5, "#c04cfd>#3f8cff"); t.F("M26 6 A26 26 0 0 1 26 58 V47 A15 15 0 0 0 26 17 Z", "@"); });
            N(2, "GNOME", delegate(Tinteiro t) { t.F("M34 25 C46 24 52 31 47 38 C43 43 39 43 39 48 C39 55 33 60 26 58 C18 56 13 47 14 39 C15 30 24 26 34 25 Z", "#4a86cf"); Path a = t.F("M46 4 C54 4 55 13 50 18 C46 22 40 21 40 15 C40 9 42 4 46 4 Z", "#4a86cf"); a.Tag = null; t.E(32, 13.5, 4.6, 6.4, "#4a86cf"); t.E(22.4, 18, 3.9, 5.4, "#4a86cf"); t.E(14.4, 25, 3.2, 4.5, "#4a86cf"); });
            N(2, "Terminal", delegate(Tinteiro t) { t.R(5, 10, 54, 44, 9, "#2b3138>#14181c"); t.L("M16 24 L25 32 L16 40", "#4ee07f", 4.6); t.L("M31 41 H45", "#f2f5f7", 4.6); });

            // ---------- Outros sistemas ----------
            N(3, "Maçã", delegate(Tinteiro t) { Path p = t.F("M12.152 6.896c-.948 0-2.415-1.078-3.96-1.04-2.04.027-3.91 1.183-4.961 3.014-2.117 3.675-.546 9.103 1.519 12.09 1.013 1.454 2.208 3.09 3.792 3.039 1.52-.065 2.09-.987 3.935-.987 1.831 0 2.35.987 3.96.948 1.637-.026 2.676-1.48 3.676-2.948 1.156-1.688 1.636-3.325 1.662-3.415-.039-.013-3.182-1.221-3.22-4.857-.026-3.04 2.48-4.494 2.597-4.559-1.429-2.09-3.623-2.324-4.39-2.376-2-.156-3.675 1.09-4.61 1.09zM15.53 3.83c.843-1.012 1.4-2.427 1.245-3.83-1.207.052-2.662.805-3.532 1.818-.78.896-1.454 2.338-1.273 3.714 1.338.104 2.715-.688 3.559-1.701", "@"); TransformGroup g = new TransformGroup(); g.Children.Add(new ScaleTransform(2.3, 2.3)); g.Children.Add(new TranslateTransform(5, 4)); p.RenderTransform = g; });
            N(3, "Android", delegate(Tinteiro t) { t.F("M5 47 A27 25 0 0 1 59 47 Z", "#3ddc84"); t.L("M17 26 L11.500 16.500", "#3ddc84", 3.2); t.L("M47 26 L52.500 16.500", "#3ddc84", 3.2); t.E(20, 37, 2.8, 2.8, "#1d2b24"); t.E(44, 37, 2.8, 2.8, "#1d2b24"); });
            N(3, "Chrome", delegate(Tinteiro t) { string[] c = { "#ea4335", "#fbbc04", "#34a853" }; for (int i = 0; i < 3; i++) t.Gira(t.F("M7.750 18 A28 28 0 0 1 56.250 18 H32 A14 14 0 0 0 19.900 25 Z M7.750 18 L19.900 39 A14 14 0 0 1 32 18 Z", c[i]), i * 120); t.E(32, 32, 13.4, 13.4, "#ffffff"); t.E(32, 32, 10.6, 10.6, "#4285f4"); });

            // ---------- Modernas ----------
            N(4, "Celestia", delegate(Tinteiro t) { Path o = t.L("M6 32 A26 9 0 1 0 58 32 A26 9 0 1 0 6 32", "#8f7bff", 2.6); t.Gira(o, -28); t.F("M32 9 C33.500 24 40 30.500 55 32 C40 33.500 33.500 40 32 55 C30.500 40 24 33.500 9 32 C24 30.500 30.500 24 32 9 Z", "#a8ecff>#6f8cff>#c77dff"); });
            N(4, "Brilhos", delegate(Tinteiro t) { t.F("M27 10 C28.500 25 35 31.500 50 33 C35 34.500 28.500 41 27 56 C25.500 41 19 34.500 4 33 C19 31.500 25.500 25 27 10 Z", "#ffd76a>#ff7eb3>#8f7bff"); t.F("M50 5 C50.700 12 53 14.300 60 15 C53 15.700 50.700 18 50 25 C49.300 18 47 15.700 40 15 C47 14.300 49.300 12 50 5 Z", "#ffd76a>#ff9e7a"); });
            N(4, "Orbe", delegate(Tinteiro t) { t.E(32, 32, 27, 27, "#5ef2d6>#3d7bff>#c04cfd"); Ellipse e = t.E(24, 20, 11, 7, "#ffffff"); e.Opacity = .45; e.RenderTransform = new RotateTransform(-32, 11, 7); });
            N(4, "Planeta", delegate(Tinteiro t) { Path a = t.L("M4 32 A28 8 0 0 1 60 32", "#ffd9a0", 3.6); t.Gira(a, -20); t.E(32, 32, 17.5, 17.5, "#ffb36b>#f0547b>#7a3fd1"); Path b = t.L("M4 32 A28 8 0 0 0 60 32", "#ffd9a0", 3.6); t.Gira(b, -20); });
            N(4, "Lua e estrela", delegate(Tinteiro t) { t.F("M40 7 A26 26 0 1 0 57 42 A21 21 0 0 1 40 7 Z", "#fff0b8>#ffc14d"); t.F("M49 13 C49.700 19 52 21.300 58 22 C52 22.700 49.700 25 49 31 C48.300 25 46 22.700 40 22 C46 21.300 48.300 19 49 13 Z", "#ffe9a6"); });
            N(4, "Infinito", delegate(Tinteiro t) { t.L("M32 32 C26 22 21 19 16 19 A13 13 0 0 0 16 45 C21 45 26 42 32 32 C38 22 43 19 48 19 A13 13 0 0 1 48 45 C43 45 38 42 32 32", "#4cc2ff>#8f7bff>#ff6fb1", 7.5); });
            N(4, "Raio", delegate(Tinteiro t) { t.F("M37 4 L11 36 H29 L25 60 L53 26 H34 Z", "#ffe45c>#ff9d1f"); });
            N(4, "Foguete", delegate(Tinteiro t) { t.F("M19 40 C12 42 10 48 9 56 C17 55 23 53 25 46 Z", "#ffb02e"); t.F("M17 30 L6 36 L16 42 Z M34 47 L28 58 L22 48 Z", "#e2483d"); t.F("M57 7 C41 6 26 17 15 35 L29 49 C47 38 58 23 57 7 Z", "#ffffff>#b9c6d6"); t.E(40, 24, 6.4, 6.4, "#2f7de1"); t.E(40, 24, 3.4, 3.4, "#a8dcff"); });
            N(4, "Átomo", delegate(Tinteiro t) { for (int i = 0; i < 3; i++) t.Gira(t.L("M5 32 A27 10 0 1 0 59 32 A27 10 0 1 0 5 32", "#61dafb", 3), i * 60); t.E(32, 32, 5, 5, "#61dafb"); });
            N(4, "Chama", delegate(Tinteiro t) { t.F("M34 4 C36 16 52 23 52 40 A20 20 0 0 1 12 40 C12 31 17 26 20 19 C23 22 24 25 25 28 C30 22 33 14 34 4 Z", "#ffb52e>#ff5a36>#e0245e"); t.F("M33 31 C35 38 42 40 42 48 A10 10 0 0 1 22 48 C22 43 25 41 27 37 C28 39 29 40 30 41 C32 38 33 35 33 31 Z", "#ffe27a"); });
            N(4, "Folha", delegate(Tinteiro t) { t.F("M56 7 C28 5 8 17 9 38 C10 49 19 55 29 54 C49 52 57 32 56 7 Z", "#9be15d>#1fa45b"); t.L("M8 58 C15 42 27 30 43 21", "#e9ffd9", 3); });
            N(4, "Gota", delegate(Tinteiro t) { t.F("M32 4 C42 18 51 28 51 40 A19 19 0 0 1 13 40 C13 28 22 18 32 4 Z", "#8fe3ff>#1f7cf0"); t.L("M21 41 A11.500 11.500 0 0 0 31 51", "#e8f8ff", 3.4); });
            N(4, "Diamante", delegate(Tinteiro t) { t.F("M17 11 H47 L59 26 L32 56 L5 26 Z", "#5cd4ff"); t.F("M17 11 L22 26 H5 Z M47 11 L42 26 H59 Z", "#a9ebff"); t.F("M22 26 H42 L32 11 Z", "#e3f9ff"); t.F("M22 26 H42 L32 56 Z", "#2fa9ea"); });
            N(4, "Coroa", delegate(Tinteiro t) { t.F("M7 19 L20 31 L32 11 L44 31 L57 19 L52 47 H12 Z", "#ffe27a>#f5a524"); t.R(12, 50, 40, 5.6, 2.8, "#f5a524"); t.E(32, 38, 3.6, 3.6, "#e2486a"); });
            N(4, "Hexágono", delegate(Tinteiro t) { t.L("M32 7 L53.600 19.500 V44.500 L32 57 L10.400 44.500 V19.500 Z", "#4ff0c5>#3d8bff", 5); t.F("M32 20 L42.400 26 V38 L32 44 L21.600 38 V26 Z", "#4ff0c5>#3d8bff"); });
            N(4, "Prisma", delegate(Tinteiro t) { t.L("M4 38 L24 31", "@", 2.6); string[] c = { "#ff5a5a", "#ffb02e", "#ffe45c", "#4ee07f", "#4cc2ff", "#a67bff" }; for (int i = 0; i < 6; i++) t.L("M40 " + (24 + i * 1.6).ToString(System.Globalization.CultureInfo.InvariantCulture) + " L60 " + (22 + i * 5), c[i], 4.2); t.F("M32 9 L54 50 H10 Z", "#2a3138"); t.L("M32 9 L54 50 H10 Z", "@", 3); });
            N(4, "Onda", delegate(Tinteiro t) { t.L("M6 23 C13 13 19 13 26 23 S39 33 46 23 S55 16 58 18", "#6ff0e0", 5); t.L("M6 35 C13 25 19 25 26 35 S39 45 46 35 S55 28 58 30", "#3fb0ff", 5); t.L("M6 47 C13 37 19 37 26 47 S39 57 46 47 S55 40 58 42", "#5b6cff", 5); });
            N(4, "Flor", delegate(Tinteiro t) { for (int i = 0; i < 6; i++) t.Gira(t.F("M32 30 C22 22 24 6 32 5 C40 6 42 22 32 30 Z", i % 2 == 0 ? "#ff8fc4" : "#ffb3d9"), i * 60); t.E(32, 32, 7, 7, "#ffd34d"); });
            N(4, "Nove pontos", delegate(Tinteiro t) { string[] c = { "#ff6b6b", "#ffa94d", "#ffd43b", "#69db7c", "#38d9a9", "#4dabf7", "#748ffc", "#b197fc", "#f783ac" }; for (int i = 0; i < 9; i++) t.E(14 + i % 3 * 18, 14 + i / 3 * 18, 5.8, 5.8, c[i]); });
            N(4, "Três riscos", delegate(Tinteiro t) { t.L("M12 18 H52", "@", 5.6); t.L("M12 32 H40", "@", 5.6); t.L("M12 46 H52", "@", 5.6); });
            N(4, "Ligar", delegate(Tinteiro t) { t.L("M20 16 A22 22 0 1 0 44 16", "#4ff0a5>#22b8cf", 5.6); t.L("M32 7 V30", "#4ff0a5", 5.6); });
            N(4, "Controle", delegate(Tinteiro t) { t.F("M20 17 H44 C53 17 57 27 59 40 C60 49 52 53 47 46 L43 41 H21 L17 46 C12 53 4 49 5 40 C7 27 11 17 20 17 Z", "#8f7bff>#4b3fd1"); t.L("M21 24 V34 M16 29 H26", "#ffffff", 3.8); t.E(41, 32, 2.8, 2.8, "#ffd34d"); t.E(47, 26, 2.8, 2.8, "#ff6fb1"); });
            N(4, "Coração pixel", delegate(Tinteiro t) { string[] m = { ".11.11.", "1311111", "1111112", "1111112", ".11112.", "..112..", "...2..." }; for (int y = 0; y < 7; y++) for (int x = 0; x < 7; x++) if (m[y][x] != '.') t.R(4 + x * 8, 6 + y * 8, 8.4, 8.4, 0, m[y][x] == '1' ? "#ff4d6d" : m[y][x] == '2' ? "#c9184a" : "#ffffff"); });
            N(4, "Gatinho", delegate(Tinteiro t) { t.F("M10 8 L24 17 H40 L54 8 C57 20 58 30 56 38 C53 51 43 57 32 57 C21 57 11 51 8 38 C6 30 7 20 10 8 Z", "#3b3f52>#1f2230"); t.E(22, 35, 5, 6, "#ffe45c"); t.E(42, 35, 5, 6, "#ffe45c"); t.E(22, 35, 1.7, 5, "#15171f"); t.E(42, 35, 1.7, 5, "#15171f"); t.F("M29 43 H35 L32 46.500 Z", "#ff9fb8"); });
            N(4, "Fantasma", delegate(Tinteiro t) { t.F("M10 58 V30 A22 22 0 0 1 54 30 V58 L46.700 51 L39.300 58 L32 51 L24.700 58 L17.300 51 Z", "#ffffff>#c9d3ff"); t.E(24, 29, 4, 5.4, "#2a2f45"); t.E(40, 29, 4, 5.4, "#2a2f45"); });
            N(4, "Alvo", delegate(Tinteiro t) { t.A(32, 32, 24, "#ff5a5f", 5); t.A(32, 32, 14, "#ff5a5f", 5); t.E(32, 32, 5.4, 5.4, "#ff5a5f"); });
            N(4, "Montanha", delegate(Tinteiro t) { t.E(46, 17, 7, 7, "#ffd34d"); t.F("M24 16 L46 54 H2 Z", "#5b7cfa>#3340a8"); t.F("M44 28 L62 54 H26 Z", "#8aa2ff"); t.F("M24 16 L31.500 29 L26 27 L22 31 L17 28 Z", "#ffffff"); });
            N(4, "Bolhas", delegate(Tinteiro t) { t.E(24, 38, 19, 19, "#7ee8fa>#5b8cff"); Ellipse e = t.E(43, 22, 14, 14, "#ffa6e0>#b26bff"); e.Opacity = .88; t.E(50, 47, 6.5, 6.5, "#ffe08a"); });
        }

        // Cor: 0 as originais, 1 a do tema, 2 a que a pessoa escolheu
        static Color? Tom() { return Tema.C.LogoCor == 1 ? Tema.Ac : Tema.C.LogoCor == 2 ? Aj.CorDe("Logo") ?? Tema.Ac : (Color?)null; }
        public static bool Propria(int i) { i = Certa(i); return lista[i].Faz == null; }
        // A marca com a cor e o fundo escolhidos. "guarda" congela o desenho em uma imagem, para girar sem custo
        public static FrameworkElement Desenho(int i, double t, bool guarda)
        {
            i = Certa(i); Canvas c; if (lista[i].Faz == null) { c = new Canvas(); c.Width = c.Height = 64; Icones.Nativa(c, i, Tema.C.LogoCor == 2 ? Aj.CorDe("Logo") ?? Tema.Ac : Tema.Ac); }
            else { c = new Canvas(); c.Width = c.Height = 64; lista[i].Faz(new Tinteiro { C = c, Tom = Tom() }); }
            int f = Tema.C.LogoFundo; if (f > 0) { Canvas fora = new Canvas(); fora.Width = fora.Height = 64; Shape s = f == 1 || f == 3 ? (Shape)new Ellipse() : new Rectangle { RadiusX = 17, RadiusY = 17 }; s.Width = s.Height = 62; Canvas.SetLeft(s, 1); Canvas.SetTop(s, 1); Color k = Aj.CorDe("LogoFundo") ?? (f < 3 ? Tema.Alto : Tema.Ac); if (f < 3) s.Fill = Tema.B(k); else { s.Stroke = Tema.B(k); s.StrokeThickness = 3.4; } c.RenderTransform = new ScaleTransform(.64, .64, 32, 32); fora.Children.Add(s); fora.Children.Add(c); c = fora; }
            Viewbox b = new Viewbox(); b.Width = b.Height = t; b.Child = c; if (guarda) b.CacheMode = new BitmapCache(Icones.Escala); return b;
        }

        // ---------- O que o icone faz quando o mouse passa ----------
        public static readonly string[] Gestos = { "Inclinar", "Dar uma volta", "Pular", "Crescer", "Balançar", "Nada" };
        public static void Gesto(FrameworkElement e, UIElement casa)
        {
            RotateTransform g = new RotateTransform(0); ScaleTransform s = new ScaleTransform(1, 1); TranslateTransform p = new TranslateTransform(); TransformGroup t = new TransformGroup(); t.Children.Add(s); t.Children.Add(g); t.Children.Add(p); e.RenderTransform = t; e.RenderTransformOrigin = new Point(.5, .5); int q = Tema.C.LogoGesto;
            casa.MouseEnter += delegate { if (q == 0) Anim.Para(g, RotateTransform.AngleProperty, -12, 1, false, null); else if (q == 1) Anim.Para(g, RotateTransform.AngleProperty, 360, 1.6, false, null); else if (q == 2) Anim.Para(p, TranslateTransform.YProperty, -5, .7, false, null); else if (q == 3) { Anim.Para(s, ScaleTransform.ScaleXProperty, 1.13, .8, false, null); Anim.Para(s, ScaleTransform.ScaleYProperty, 1.13, .8, false, null); } else if (q == 4) Anim.Para(g, RotateTransform.AngleProperty, -14, .45, false, delegate { Anim.Para(g, RotateTransform.AngleProperty, 14, .6, false, delegate { Anim.Para(g, RotateTransform.AngleProperty, 0, .6, false, null); }); }); };
            casa.MouseLeave += delegate { if (q == 0 || q == 1) Anim.Para(g, RotateTransform.AngleProperty, 0, 1, false, null); else if (q == 2) Anim.Para(p, TranslateTransform.YProperty, 0, .8, false, null); else if (q == 3) { Anim.Para(s, ScaleTransform.ScaleXProperty, 1, .8, false, null); Anim.Para(s, ScaleTransform.ScaleYProperty, 1, .8, false, null); } };
        }
    }
}
