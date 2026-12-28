// Aparencia: cores, curvas de animacao, icones e controles desenhados a mao.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.Windows.Shapes.Path;

namespace BarraLateral
{
    // Curva de Bezier cubica, a mesma ideia do "bezier=" do Hyprland.
    public class Bezier : EasingFunctionBase
    {
        readonly double x1, y1, x2, y2;
        public Bezier(double a, double b, double c, double d) { x1 = a; y1 = b; x2 = c; y2 = d; EasingMode = EasingMode.EaseIn; }
        protected override Freezable CreateInstanceCore() { return new Bezier(x1, y1, x2, y2); }
        static double P(double a, double b, double t) { double u = 1 - t; return 3 * u * u * t * a + 3 * u * t * t * b + t * t * t; }
        public double Valor(double x) { return EaseInCore(x); }
        protected override double EaseInCore(double x)
        {
            if (x <= 0) return 0; if (x >= 1) return 1;
            double lo = 0, hi = 1, t = x;
            for (int i = 0; i < 24; i++) { double v = P(x1, x2, t); if (Math.Abs(v - x) < 1e-5) break; if (v < x) lo = t; else hi = t; t = (lo + hi) / 2; }
            return P(y1, y2, t);
        }
    }

    // Passa do ponto duas vezes e assenta, como uma mola
    public class Mola : EasingFunctionBase
    {
        public Mola() { EasingMode = EasingMode.EaseIn; }
        protected override Freezable CreateInstanceCore() { return new Mola(); }
        protected override double EaseInCore(double x) { return x <= 0 ? 0 : x >= 1 ? 1 : 1 - Math.Exp(-7.2 * x) * Math.Cos(9.4 * x) * (1 - x * x * x); }
    }

    // Chega e quica no lugar, cada vez mais baixo
    public class Quique : EasingFunctionBase
    {
        public Quique() { EasingMode = EasingMode.EaseIn; }
        protected override Freezable CreateInstanceCore() { return new Quique(); }
        protected override double EaseInCore(double x) { if (x <= 0) return 0; if (x >= 1) return 1; const double n = 7.5625, d = 2.75; if (x < 1 / d) return n * x * x; if (x < 2 / d) { x -= 1.5 / d; return n * x * x + .75; } if (x < 2.5 / d) { x -= 2.25 / d; return n * x * x + .9375; } x -= 2.625 / d; return n * x * x + .984375; }
    }

    // Todas as cores de um tema
    public class Paleta { public Color Fundo, Pilula, Alto, Tinta, Fraca, Apagada, Ac, On, Perigo, Sombra; }

    public static class Tema
    {
        public static Config C;
        public static Color Fundo, Pilula, Alto, Tinta, Fraca, Apagada, Ac, On, Sombra, Perigo, Relogio;
        public static bool Claro;
        public static readonly string[][] Cores = {
            new[]{"#ffb4a8","#3b1210","Pêssego"}, new[]{"#ff8a5c","#3a1303","Laranja"}, new[]{"#ffd166","#3a2700","Dourado"},
            new[]{"#ff7fa8","#430b20","Rosa"}, new[]{"#c9b1ff","#24104f","Lavanda"}, new[]{"#a9c7ff","#0d2550","Azul"}, new[]{"#8fdcc2","#06301f","Menta"} };
        public static readonly string[] Nomes = { "Do papel de parede", "Cor do Windows", "Pôr do sol", "Meia-noite", "Floresta", "Sakura", "Lavanda", "Âmbar", "Grafite", "Oceano", "Cereja", "Areia", "Rosé", "Neon", "Aurora", "Crepúsculo", "Cobre", "Preto puro", "Minhas cores", "Nórdico", "Drácula", "Vinho", "Esmeralda", "Cyberpunk", "Algodão-doce", "Café", "Gelo", "Vulcão", "Matrix", "Noite rosa", "Galáxia", "Oliva", "Pavão", "Tangerina", "Chiclete", "Uva", "Safira", "Turquesa", "Limão", "Tropical", "Vaporwave", "Halloween", "Natal", "Outono", "Tempestade", "Pantera", "Ouro negro", "Ártico escuro", "Roxo elétrico" };
        public const int MINHAS = 18;
        // matiz, forca da cor, matiz do destaque (-1: o mesmo), 1 se o fundo e preto de verdade
        static readonly double[][] Receitas = { null, null, new double[] { 8, 1, -1, 0 }, new double[] { 220, 1, -1, 0 }, new double[] { 145, 1, -1, 0 }, new double[] { 340, 1, -1, 0 }, new double[] { 265, 1, -1, 0 }, new double[] { 40, 1, -1, 0 }, new double[] { 0, 0, -1, 0 },
            new double[] { 196, 1, -1, 0 }, new double[] { 352, 1.15, -1, 0 }, new double[] { 42, .42, -1, 0 }, new double[] { 332, .45, -1, 0 }, new double[] { 278, 1.25, 168, 0 }, new double[] { 222, 1, 156, 0 }, new double[] { 262, .85, 24, 0 }, new double[] { 20, .75, 190, 0 }, new double[] { 215, .5, -1, 1 }, null,
            new double[] { 213, 0.62, 193, 0 }, new double[] { 252, 0.72, 326, 0 }, new double[] { 338, 0.8, 38, 0 }, new double[] { 160, 1.1, -1, 0 }, new double[] { 286, 1.1, 54, 0 }, new double[] { 318, 0.7, 200, 0 }, new double[] { 26, 0.55, -1, 0 }, new double[] { 204, 0.45, -1, 0 }, new double[] { 6, 0.55, 28, 0 }, new double[] { 130, 0.7, 130, 1 }, new double[] { 330, 0.6, 330, 1 }, new double[] { 240, 0.95, 300, 0 }, new double[] { 78, 0.6, -1, 0 }, new double[] { 184, 1, 46, 0 },
            new double[] { 24, 1.1, -1, 0 }, new double[] { 325, 1.05, -1, 0 }, new double[] { 282, 0.9, -1, 0 }, new double[] { 228, 1.15, 205, 0 }, new double[] { 174, 0.95, -1, 0 }, new double[] { 92, 0.9, 60, 0 }, new double[] { 300, 0.75, 18, 0 }, new double[] { 268, 0.95, 186, 0 }, new double[] { 272, 0.55, 28, 0 }, new double[] { 150, 0.75, 356, 0 }, new double[] { 18, 0.6, 44, 0 }, new double[] { 216, 0.35, 46, 0 }, new double[] { 0, 0, 350, 1 }, new double[] { 45, 0.5, 45, 1 }, new double[] { 200, 0.5, 200, 1 }, new double[] { 275, 0.6, 275, 1 } };
        public static readonly string[] NomesCurva = { "Hyprland clássica", "Suave, sem salto", "Elástica", "Minha curva", "Mola", "Rápida e seca", "Calma", "Quique", "Fluida", "Dramática" };
        public static FontFamily Fonte = Familia(null);
        static FontFamily Familia(string minha)
        {
            if (!string.IsNullOrEmpty(minha)) try { return new FontFamily(minha + ", Segoe UI"); } catch (Exception) { }
            try { return new FontFamily(new Uri(System.IO.Path.Combine(Registro.Pasta, "fontes") + "\\"), "./#Rubik, Segoe UI"); }
            catch (Exception) { return new FontFamily("Segoe UI"); }
        }
        public static Color Cor(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        public static SolidColorBrush B(Color c) { return new SolidColorBrush(c); }
        public static Color Mix(Color a, int p, string outra) { return Mix(a, p, Cor(outra)); }
        public static Color Mix(Color a, int p, Color b)
        {
            return Color.FromRgb((byte)((a.R * p + b.R * (100 - p)) / 100), (byte)((a.G * p + b.G * (100 - p)) / 100), (byte)((a.B * p + b.B * (100 - p)) / 100));
        }
        public static Color Hsl(double h, double s, double l)
        {
            h = ((h % 360) + 360) % 360; s = Math.Max(0, Math.Min(1, s));
            double c = (1 - Math.Abs(2 * l - 1)) * s, x = c * (1 - Math.Abs(h / 60 % 2 - 1)), m = l - c / 2, r = 0, g = 0, b = 0;
            if (h < 60) { r = c; g = x; } else if (h < 120) { r = x; g = c; } else if (h < 180) { g = c; b = x; } else if (h < 240) { g = x; b = c; } else if (h < 300) { r = x; b = c; } else { r = c; b = x; }
            return Color.FromRgb((byte)Math.Round((r + m) * 255), (byte)Math.Round((g + m) * 255), (byte)Math.Round((b + m) * 255));
        }
        public static Color DeHsv(double h, double s, double v) { double l = v * (1 - s / 2), q = l <= 0 || l >= 1 ? 0 : (v - l) / Math.Min(l, 1 - l); return Hsl(h, q, l); }
        public static void Hsv(Color k, out double h, out double s, out double v)
        {
            double r = k.R / 255.0, g = k.G / 255.0, b = k.B / 255.0, M = Math.Max(r, Math.Max(g, b)), m = Math.Min(r, Math.Min(g, b)), d = M - m;
            v = M; s = M <= 0 ? 0 : d / M; h = d <= 0 ? 0 : M == r ? 60 * ((g - b) / d) : M == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4); if (h < 0) h += 360;
        }

        static bool NoClaro { get { return C.Modo == 1 || (C.Modo == 2 && Sistema.WindowsClaro()); } }
        static void Receita(int t, out double h, out double f, out double h2, out bool preto)
        {
            h2 = -1; preto = false; double v;
            if (t == 0) DaImagem(FundoTela.CaminhoAtual(), out h, out f);
            else if (t == 1) { Hsv(Sistema.CorDoWindows(), out h, out f, out v); f = f < .12 ? 0 : Math.Max(.6, f); }
            else if (t == MINHAS) { Color a, b; double x; if (!Aj.Cor(C.MinhaCor, out a)) a = Cor("#7aa2ff"); Hsv(a, out h, out f, out v); f = f < .06 ? 0 : Math.Min(1.2, .25 + f); if (Aj.Cor(C.MinhaCor2, out b)) { Hsv(b, out h2, out x, out v); } }
            else { double[] r = Receitas[t]; h = r[0]; f = r[1]; h2 = r[2]; preto = r[3] > 0; }
        }
        // As cores de um tema, sem aplicar (usado nas amostras das configuracoes)
        public static Paleta Amostra(int t) { double h, f, h2; bool p; Receita(t, out h, out f, out h2, out p); return Gerar(h, f, h2, p, NoClaro); }
        static Paleta Gerar(double h, double f, double h2, bool preto, bool claro)
        {
            Paleta p = new Paleta(); double a = h2 < 0 ? h : h2, fa = h2 < 0 ? f : Math.Max(f, .8);
            if (!claro)
            {
                p.Fundo = preto ? Colors.Black : Hsl(h, .31 * f, .063); p.Pilula = Hsl(h, .26 * f, preto ? .075 : .115); p.Alto = Hsl(h, .25 * f, preto ? .14 : .175); p.Tinta = Hsl(h, .62 * f, .9); p.Fraca = Hsl(h, .2 * f, .65); p.Apagada = Hsl(h, .14 * f, .46);
                p.Ac = Hsl(a, fa, .82 - (h2 < 0 ? 0 : .08)); p.On = Hsl(a, .6 * fa, .14); p.Perigo = Cor("#ff8d8d");
            }
            else
            {
                p.Fundo = preto ? Colors.White : Hsl(h, .5 * f, .955); p.Pilula = Hsl(h, .42 * f, .905); p.Alto = Hsl(h, .4 * f, .845); p.Tinta = Hsl(h, .4 * f, .14); p.Fraca = Hsl(h, .2 * f, .36); p.Apagada = Hsl(h, .14 * f, .52);
                p.Ac = Hsl(a, .62 * fa, h2 < 0 ? .43 : .36); p.On = Colors.White; p.Perigo = Cor("#c22f2f");
            }
            return p;
        }

        // Todas as cores saem de um matiz e de uma forca, entao qualquer tema fica harmonico.
        public static void Aplicar()
        {
            double h, f, h2; bool preto; int t = Math.Max(0, Math.Min(Nomes.Length - 1, C.Tema)); Receita(t, out h, out f, out h2, out preto); Claro = NoClaro;
            Paleta p = Gerar(h, f, h2, preto, Claro); Fundo = p.Fundo; Pilula = p.Pilula; Alto = p.Alto; Tinta = p.Tinta; Fraca = p.Fraca; Apagada = p.Apagada; Ac = p.Ac; On = p.On; Perigo = p.Perigo;
            if (C.Destaque >= 0 && C.Destaque < Cores.Length)
            {
                Ac = Cor(Cores[C.Destaque][0]); On = Cor(Cores[C.Destaque][1]); double v; Hsv(Ac, out h, out f, out v);
                if (Claro) { Ac = Hsl(h, .6, .43); On = Colors.White; }
            }
            Sombra = Hsl(h, .5 * (f > 0 ? 1 : 0), .24);
            Trocar("Fundo", ref Fundo); Trocar("Pilula", ref Pilula); Trocar("Alto", ref Alto); Trocar("Tinta", ref Tinta); Trocar("Fraca", ref Fraca); Trocar("Apagada", ref Apagada); Trocar("Ac", ref Ac); Trocar("On", ref On); Trocar("Perigo", ref Perigo); Relogio = Claro ? Mix(Ac, 35, "#ffffff") : Mix(Ac, 92, "#ffffff"); Trocar("Relogio", ref Relogio);
            if (fonteDe != C.Fonte) { fonteDe = C.Fonte; Fonte = Familia(C.Fonte); }
            try { Personalizado.AoAplicarTema(); } catch (Exception e) { Registro.Erro("Personalizado.cs", e); }
        }
        static string fonteDe;
        // Usa outras cores so durante "a" (o painel rapido pode ter um tema dele). Nulo: as de sempre
        public static Paleta Vestida; // as cores emprestadas que valem agora
        public static void Vestir(Paleta p, Action a)
        {
            if (p == null || p == Vestida) { a(); return; } Paleta v = Vestida, o = new Paleta { Fundo = Fundo, Pilula = Pilula, Alto = Alto, Tinta = Tinta, Fraca = Fraca, Apagada = Apagada, Ac = Ac, On = On, Perigo = Perigo, Sombra = Sombra };
            if (p.Sombra.A == 0) p.Sombra = Mix(p.Ac, 30, Colors.Black); try { Vestida = p; Por(p); a(); } finally { Vestida = v; Por(o); }
        }
        static void Por(Paleta p) { Fundo = p.Fundo; Pilula = p.Pilula; Alto = p.Alto; Tinta = p.Tinta; Fraca = p.Fraca; Apagada = p.Apagada; Ac = p.Ac; On = p.On; Perigo = p.Perigo; Sombra = p.Sombra; }
        // Le as cores da imagem no fio de quem chama, para a tela so buscar o resultado pronto
        public static void Adiantar() { double h, f; if (C.Tema == 0) DaImagem(FundoTela.CaminhoAtual(), out h, out f); }
        static void Trocar(string k, ref Color c) { Color? n = Aj.CorDe(k); if (n != null) c = n.Value; }
        // Muda so quando alguma cor muda de verdade
        public static string Assinatura { get { return "" + Fundo + Pilula + Alto + Tinta + Fraca + Apagada + Ac + On + Perigo + Relogio + Claro; } }
        public static Color Vidrar(Color c, int opac) { return Color.FromArgb((byte)(Math.Max(0, Math.Min(100, opac)) * 255 / 100), c.R, c.G, c.B); }

        static string ultimaImg; static double ultH, ultF;
        static void DaImagem(string arq, out double h, out double f)
        {
            h = 8; f = 1;
            try
            {
                if (string.IsNullOrEmpty(arq) || !File.Exists(arq)) return;
                string id = arq + File.GetLastWriteTimeUtc(arq).Ticks; if (id == ultimaImg) { h = ultH; f = ultF; return; }
                BitmapImage bi = new BitmapImage(); bi.BeginInit(); bi.CacheOption = BitmapCacheOption.OnLoad; bi.CreateOptions = BitmapCreateOptions.IgnoreImageCache; bi.DecodePixelWidth = 64; bi.UriSource = new Uri(arq); bi.EndInit();
                FormatConvertedBitmap q = new FormatConvertedBitmap(bi, PixelFormats.Bgr32, null, 0); int w = q.PixelWidth, a = q.PixelHeight; byte[] px = new byte[w * a * 4]; q.CopyPixels(px, w * 4, 0);
                double[] peso = new double[36]; double total = 0;
                for (int i = 0; i < px.Length; i += 4) { double x, s, v; Hsv(Color.FromRgb(px[i + 2], px[i + 1], px[i]), out x, out s, out v); double p = s * s * v; peso[(int)(x / 10) % 36] += p; total += p; }
                int m = 0; double maior = -1;
                for (int i = 0; i < 36; i++) { double p = peso[(i + 35) % 36] + peso[i] * 1.5 + peso[(i + 1) % 36]; if (p > maior) { maior = p; m = i; } }
                double soma = 0, desl = 0; for (int d = -1; d <= 1; d++) { double p = peso[(m + d + 36) % 36]; soma += p; desl += p * d; }
                h = m * 10 + 5 + (soma > 0 ? desl / soma * 10 : 0); f = total / (w * a) < .012 ? 0 : 1; ultimaImg = id; ultH = h; ultF = f;
            }
            catch (Exception e) { Registro.Erro("cores da imagem", e); }
        }

        public static IEasingFunction Curva
        {
            get
            {
                if (C.Curva == 1) return Suave;
                if (C.Curva == 2) return new Bezier(.34, 1.45, .5, 1);
                if (C.Curva == 4) return new Mola(); if (C.Curva == 5) return new Bezier(.1, 1, .1, 1); if (C.Curva == 6) return new Bezier(.45, .05, .2, 1);
                if (C.Curva == 7) return new Quique(); if (C.Curva == 8) return new Bezier(.16, 1, .3, 1); if (C.Curva == 9) return new Bezier(.75, 0, .15, 1);
                if (C.Curva == 3) return new Bezier(C.MinhaCurva[0], C.MinhaCurva[1], C.MinhaCurva[2], C.MinhaCurva[3]);
                return new Bezier(.05, .9, .1, 1.05);
            }
        }
        public static readonly IEasingFunction Suave = Presa(new Bezier(.23, 1, .32, 1)); static IEasingFunction Presa(EasingFunctionBase f) { f.Freeze(); return f; } // congelada: vale para qualquer thread, nao importa qual tocou no tema primeiro
        public static double Escala(Visual v) { PresentationSource p = PresentationSource.FromVisual(v); return p == null ? 1 : p.CompositionTarget.TransformToDevice.M11; }
        public static double Ms { get { return C.Animar ? C.Duracao : 0; } }
    }

    public static class Anim
    {
        // Resposta ao mouse nunca passa de um quarto de segundo, por mais longas que sejam as outras animacoes
        public static double Curto(double f) { return Math.Min(f, 240 / Math.Max(1, Tema.Ms)); }
        public static void Para(UIElement e, DependencyProperty p, double v, double fator, bool suave, Action fim) { Fazer(e, e, p, v, fator, suave, fim); }
        public static void Para(Animatable e, DependencyProperty p, double v, double fator, bool suave, Action fim) { Fazer(e, e, p, v, fator, suave, fim); }
        static void Fazer(DependencyObject o, IAnimatable a, DependencyProperty p, double v, double fator, bool suave, Action fim)
        {
            double ms = Tema.Ms * fator;
            if (ms < 1) { a.BeginAnimation(p, null); o.SetValue(p, v); if (fim != null) fim(); return; }
            DoubleAnimation d = new DoubleAnimation(v, TimeSpan.FromMilliseconds(ms));
            d.EasingFunction = suave ? Tema.Suave : Tema.Curva;
            if (fim != null) d.Completed += delegate { fim(); };
            a.BeginAnimation(p, d);
        }
        public static void Quadros(UIElement e, DependencyProperty p, double meio, double fim)
        {
            if (Tema.Ms < 1) { e.BeginAnimation(p, null); e.SetValue(p, fim); return; }
            DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.Duration = TimeSpan.FromMilliseconds(Tema.Ms);
            d.KeyFrames.Add(new EasingDoubleKeyFrame(meio, KeyTime.FromPercent(.28), Tema.Suave));
            d.KeyFrames.Add(new EasingDoubleKeyFrame(fim, KeyTime.FromPercent(1), Tema.Curva));
            e.BeginAnimation(p, d);
        }
        // Os itens entram um depois do outro. No fim nao sobra animacao nenhuma ligada.
        public static void Cascata(Panel p, double dx) { Cascata(p, dx, false); }
        public static void Cascata(Panel p, double dx, bool emPe)
        {
            if (p == null || Tema.Ms < 1 || !Tema.C.AnimCascata || Fluidez.Pressao) return; double passo = Aj.N("mov.cascata"), ms = Tema.Ms * .55; if (Tema.C.Rapida) { ms = Math.Min(ms, 280); passo = Math.Min(passo, 16); } int n = 0;
            foreach (UIElement u in p.Children)
            {
                FrameworkElement e = u as FrameworkElement; if (e == null || e.Visibility != Visibility.Visible) continue; double atraso = Math.Min(n++, 14) * passo; Botao b = e as Botao; TranslateTransform t = b != null ? b.Mov : e.RenderTransform as TranslateTransform;
                if (t == null || t.IsFrozen) { if (e.RenderTransform != null && e.RenderTransform != Transform.Identity) continue; e.RenderTransform = t = new TranslateTransform(); }
                t.BeginAnimation(emPe ? TranslateTransform.YProperty : TranslateTransform.XProperty, Entrada(dx, 0, atraso, ms, Tema.Curva)); e.BeginAnimation(UIElement.OpacityProperty, Entrada(0, e.Opacity > 0 ? e.Opacity : 1, atraso, ms * .8, Tema.Suave));
            }
        }
        static DoubleAnimationUsingKeyFrames Entrada(double de, double ate, double atraso, double ms, IEasingFunction f)
        {
            DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.Stop; d.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, KeyTime.FromTimeSpan(TimeSpan.Zero))); d.KeyFrames.Add(new DiscreteDoubleKeyFrame(de, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(atraso)))); d.KeyFrames.Add(new EasingDoubleKeyFrame(ate, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(atraso + ms)), f)); return d;
        }
        // Dois saltos pequenos, enquanto o programa abre
        public static void Pular(Botao b)
        {
            if (Tema.Ms < 1 || !Tema.C.AnimPulo) return; if (Tema.C.AnimAbrir == 2) { b.Pulsar(); return; } if (Tema.C.AnimAbrir == 3) { b.Virar(); return; } if (Tema.C.AnimAbrir >= 4) { Tremer(b, Tema.C.AnimAbrir == 5); return; } bool vira = Tema.C.AnimAbrir == 1; DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.Stop; double[] y = { -13, 0, -7, 0 }, t = { 170, 360, 500, 660 }; double k = Math.Max(.5, Tema.Ms / 600);
            for (int i = 0; i < 4; i++) { QuadraticEase q = new QuadraticEase(); q.EasingMode = i % 2 == 0 ? EasingMode.EaseOut : EasingMode.EaseIn; d.KeyFrames.Add(new EasingDoubleKeyFrame(vira ? (i == 0 ? -6 : i == 1 ? 6 : i == 2 ? -3 : 0) : Tema.C.Lado == 1 ? -y[i] : y[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(t[i] * k)), q)); } b.Mov.BeginAnimation(vira ? TranslateTransform.XProperty : TranslateTransform.YProperty, d);
        }
        // Vai e volta varias vezes, cada vez menos: de lado (tremer) ou afastando da borda (saltitar)
        static void Tremer(Botao b, bool saltos)
        {
            DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.Stop; double k = Math.Max(.6, Tema.Ms / 600); double[] v = saltos ? new double[] { 11, 0, 8, 0, 5, 0, 2, 0 } : new double[] { 4, -4, 3.5, -3, 2.5, -2, 1, 0 };
            int l = Tema.C.Lado; for (int i = 0; i < 8; i++) d.KeyFrames.Add(new EasingDoubleKeyFrame(saltos && l >= 2 ? -v[i] : v[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds((i + 1) * (saltos ? 105 : 60) * k)), Tema.Suave)); bool y = saltos == Tema.C.Deitada; b.Mov.BeginAnimation(y ? TranslateTransform.YProperty : TranslateTransform.XProperty, d);
        }
        public static void Tom(SolidColorBrush b, Color c)
        {
            if (Tema.Ms < 1) { b.BeginAnimation(SolidColorBrush.ColorProperty, null); b.Color = c; return; }
            ColorAnimation a = new ColorAnimation(c, TimeSpan.FromMilliseconds(Tema.Ms * Curto(.4))); a.EasingFunction = Tema.Suave;
            b.BeginAnimation(SolidColorBrush.ColorProperty, a);
        }
    }

    public static class Icones
    {
        static readonly Dictionary<string, string> D = new Dictionary<string, string> {
            {"dash", "M4 4 h7 v9 h-7 z M14 4 h6 v5 h-6 z M14 12 h6 v8 h-6 z M4 16 h7 v4 h-7 z"},
            {"pulso", "M3 12 h4 l3 -7 l4 14 l3 -7 h4"},
            {"nuvem", "M7 18 a4.5 4.5 0 0 1 -0.5 -9 a6 6 0 0 1 11.5 1.500 a3.8 3.8 0 0 1 -0.5 7.500 z"},
            {"jornal", "M4 5 h13 v13 a2 2 0 0 0 2 2 h-13 a2 2 0 0 1 -2 -2 z M17 9 h4 v9 a2 2 0 0 1 -4 0 M7 9 h7 M7 13 h7 M7 16 h4"},
            {"sol", "M8 12 a4 4 0 1 0 8 0 a4 4 0 1 0 -8 0 z M12 3 v2 M12 19 v2 M3 12 h2 M19 12 h2 M5.6 5.6 l1.4 1.4 M17 17 l1.4 1.4 M18.4 5.6 l-1.4 1.4 M7 17 l-1.4 1.4"},
            {"solnuvem", "M9 3 v1.500 M3 9 h1.500 M4.8 4.8 l1 1 M13.2 4.8 l-1 1 M6 11 a3.5 3.5 0 1 1 6.500 -2.500 M9.5 20 a3.7 3.7 0 0 1 -0.3 -7.400 a5 5 0 0 1 9.500 1.200 a3.1 3.1 0 0 1 -0.4 6.200 z"},
            {"neblina", "M4 8 h12 M8 12 h12 M4 16 h10 M18 16 h2 M20 8 h0.01"},
            {"chuva", "M7 14 a4.3 4.3 0 0 1 -0.5 -8.500 a5.8 5.8 0 0 1 11 1.500 a3.6 3.6 0 0 1 -0.5 7 z M8 17 l-1 3 M12.5 17 l-1 3 M17 17 l-1 3"},
            {"neve", "M7 14 a4.3 4.3 0 0 1 -0.5 -8.500 a5.8 5.8 0 0 1 11 1.500 a3.6 3.6 0 0 1 -0.5 7 z M8 18 h0.01 M12 17.500 h0.01 M16 18 h0.01 M10 21 h0.01 M14 21 h0.01"},
            {"raio", "M7 14 a4.3 4.3 0 0 1 -0.5 -8.500 a5.8 5.8 0 0 1 11 1.500 a3.6 3.6 0 0 1 -0.5 7 M13 11 l-3 5 h4 l-3 5"},
            {"cpu", "M7 5 h10 a2 2 0 0 1 2 2 v10 a2 2 0 0 1 -2 2 h-10 a2 2 0 0 1 -2 -2 v-10 a2 2 0 0 1 2 -2 z M10 10 h4 v4 h-4 z M9 2 v3 M15 2 v3 M9 19 v3 M15 19 v3 M2 9 h3 M2 15 h3 M19 9 h3 M19 15 h3"},
            {"ram", "M3 7 h18 v9 h-18 z M7 10 v3 M12 10 v3 M17 10 v3 M6 16 v3 M10 16 v3 M14 16 v3 M18 16 v3"},
            {"disco", "M7 3 h10 a2 2 0 0 1 2 2 v14 a2 2 0 0 1 -2 2 h-10 a2 2 0 0 1 -2 -2 v-14 a2 2 0 0 1 2 -2 z M9 10 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z M9 17 h6"},
            {"antes", "M18 6 L9 12 L18 18 z M6 6 v12"},
            {"depois", "M6 6 L15 12 L6 18 z M18 6 v12"},
            {"pausa", "M9 6 v12 M15 6 v12"},
            {"tocar", "M8 5 L19 12 L8 19 z"},
            {"ponto", "M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z"},
            {"vao", "M12 4 v16 M8 8 l4 -4 l4 4 M8 16 l4 4 l4 -4"},
            {"olho", "M2 12 c3 -5 6 -7 10 -7 s7 2 10 7 c-3 5 -6 7 -10 7 s-7 -2 -10 -7 z M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z"},
            {"desk", "M5 4 h14 a2 2 0 0 1 2 2 v8 a2 2 0 0 1 -2 2 h-14 a2 2 0 0 1 -2 -2 v-8 a2 2 0 0 1 2 -2 z M8 20 h8 M12 16 v4"},
            {"gear", "M4 7 h9 M19 7 h1 M4 17 h1 M11 17 h9 M13 7 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z M5 17 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z"},
            {"mos", "M5 4 h5 v16 h-5 a2 2 0 0 1 -2 -2 v-12 a2 2 0 0 1 2 -2 z M14 4 h5 a2 2 0 0 1 2 2 v4 h-7 z M14 14 h7 v4 a2 2 0 0 1 -2 2 h-5 z"},
            {"globe", "M3 12 a9 9 0 1 0 18 0 a9 9 0 1 0 -18 0 z M3 12 h18 M12 3 c3 3 3.5 6 3.5 9 s-0.5 6 -3.5 9 c-3 -3 -3.5 -6 -3.5 -9 S9 6 12 3"},
            {"folder", "M3 7 a2 2 0 0 1 2 -2 h4 l2 3 h8 a2 2 0 0 1 2 2 v7 a2 2 0 0 1 -2 2 H5 a2 2 0 0 1 -2 -2 z"},
            {"term", "M6 4 h12 a3 3 0 0 1 3 3 v10 a3 3 0 0 1 -3 3 h-12 a3 3 0 0 1 -3 -3 v-10 a3 3 0 0 1 3 -3 z M7 9 l3 3 l-3 3 M13 15 h4"},
            {"music", "M4 18 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z M15 16 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z M10 18 V6 l11 -2 v12"},
            {"vol", "M4 9 v6 h4 l5 4 V5 L8 9 z M16.5 9 a4 4 0 0 1 0 6 M19 6.5 a8 8 0 0 1 0 11"},
            {"mute", "M4 9 v6 h4 l5 4 V5 L8 9 z M17 10 l4 4 M21 10 l-4 4"},
            {"mic", "M12 3 h0 a3 3 0 0 1 3 3 v5 a3 3 0 0 1 -3 3 h0 a3 3 0 0 1 -3 -3 v-5 a3 3 0 0 1 3 -3 z M5 11 a7 7 0 0 0 14 0 M12 18 v3"},
            {"wifi", "M3 9.5 a13 13 0 0 1 18 0 M6.5 13 a8 8 0 0 1 11 0 M10 16.5 a3 3 0 0 1 4 0 M12 20 h0.01"},
            {"bt", "M7 7 l10 10 l-5 4 V3 l5 4 L7 17"},
            {"bat", "M9 5 h6 a2 2 0 0 1 2 2 v12 a2 2 0 0 1 -2 2 h-6 a2 2 0 0 1 -2 -2 v-12 a2 2 0 0 1 2 -2 z M10 2 h4 M10 17 h4 M10 13 h4"},
            {"power", "M12 3 v9 M6.5 7 a8 8 0 1 0 11 0"},
            {"cal", "M7 5 h10 a3 3 0 0 1 3 3 v10 a3 3 0 0 1 -3 3 h-10 a3 3 0 0 1 -3 -3 v-10 a3 3 0 0 1 3 -3 z M4 10 h16 M8 3 v4 M16 3 v4"},
            {"lock", "M7 11 h10 a2 2 0 0 1 2 2 v6 a2 2 0 0 1 -2 2 h-10 a2 2 0 0 1 -2 -2 v-6 a2 2 0 0 1 2 -2 z M8 11 V7 a4 4 0 0 1 8 0 v4"},
            {"pessoa", "M8 8 a4 4 0 1 0 8 0 a4 4 0 1 0 -8 0 z M4.5 20 c0 -4 3.2 -6 7.5 -6 s7.5 2 7.5 6 z"},
            {"moon", "M20 14 A8 8 0 1 1 10 4 a7 7 0 0 0 10 10 z"},
            {"redo", "M20 5 v5 h-5 M20 10 a8 8 0 1 0 0 5"},
            {"plus", "M12 5 v14 M5 12 h14"},
            {"menos", "M6 12 h12"},
            {"up", "M6 15 l6 -6 l6 6"},
            {"img", "M8 4 h8 a4 4 0 0 1 4 4 v8 a4 4 0 0 1 -4 4 h-8 a4 4 0 0 1 -4 -4 v-8 a4 4 0 0 1 4 -4 z M5 17 l5 -5 l3 3 l2 -2 l4 4 M15 9 h0.01"},
            {"engrenagem", "M9 12 a3 3 0 1 0 6 0 a3 3 0 1 0 -6 0 z M12 2.5 l1.6 2.7 a7 7 0 0 1 2.4 1 l3.100 -0.6 l1.700 3 l-2 2.300 a7 7 0 0 1 0 2.300 l2 2.300 l-1.700 3 l-3.100 -0.6 a7 7 0 0 1 -2.4 1 l-1.6 2.7 l-1.6 -2.7 a7 7 0 0 1 -2.4 -1 l-3.100 0.6 l-1.700 -3 l2 -2.300 a7 7 0 0 1 0 -2.300 l-2 -2.300 l1.700 -3 l3.100 0.6 a7 7 0 0 1 2.4 -1 z"},
            {"sino", "M6 16 v-5 a6 6 0 0 1 12 0 v5 l2 2 h-16 z M10 21 h4"},
            {"recorte", "M4 18 a2.500 2.500 0 1 0 5 0 a2.500 2.500 0 1 0 -5 0 z M15 18 a2.500 2.500 0 1 0 5 0 a2.500 2.500 0 1 0 -5 0 z M8 16 L16 4 M16 16 L8 4"},
            {"colar", "M9 4 h6 v4 h-6 z M9 6 h-2 a2 2 0 0 0 -2 2 v11 a2 2 0 0 0 2 2 h10 a2 2 0 0 0 2 -2 v-11 a2 2 0 0 0 -2 -2 h-2 M9 13 h6 M9 17 h4"},
            {"copiar", "M10 9 h8 a2 2 0 0 1 2 2 v8 a2 2 0 0 1 -2 2 h-8 a2 2 0 0 1 -2 -2 v-8 a2 2 0 0 1 2 -2 z M5 15 h-1 v-10 a2 2 0 0 1 2 -2 h9 v2"},
            {"lixo", "M4 7 h16 M9 7 v-3 h6 v3 M6 7 l1 13 h10 l1 -13 M10 11 v5 M14 11 v5"},
            {"rosto", "M3 12 a9 9 0 1 0 18 0 a9 9 0 1 0 -18 0 z M9 10 h0.01 M15 10 h0.01 M8 14 a4.500 4.500 0 0 0 8 0"},
            {"caneca", "M5 9 h11 v7 a4 4 0 0 1 -4 4 h-3 a4 4 0 0 1 -4 -4 z M16 11 h2 a2.500 2.500 0 0 1 0 5 h-2 M8 3 v2 M12 3 v2"},
            {"calc", "M7 3 h10 a2 2 0 0 1 2 2 v14 a2 2 0 0 1 -2 2 h-10 a2 2 0 0 1 -2 -2 v-14 a2 2 0 0 1 2 -2 z M9 7 h6 M9 12 h0.01 M12 12 h0.01 M15 12 h0.01 M9 16 h0.01 M12 16 h0.01 M15 16 h0.01"},
            {"pincel", "M4 20 l1 -4 L16 5 l3 3 L8 19 z M14 7 l3 3"},
            {"mais", "M4.500 12 a0.500 0.500 0 1 0 1 0 a0.500 0.500 0 1 0 -1 0 z M11.500 12 a0.500 0.500 0 1 0 1 0 a0.500 0.500 0 1 0 -1 0 z M18.500 12 a0.500 0.500 0 1 0 1 0 a0.500 0.500 0 1 0 -1 0 z"},
            {"certo", "M5 13 l4 4 L19 7"},
            {"estrela", "M12 3.500 l2.600 5.400 l5.900 0.8 l-4.300 4.100 l1 5.900 l-5.200 -2.800 l-5.200 2.800 l1 -5.900 l-4.300 -4.100 l5.900 -0.8 z"},
            {"baixar", "M12 4 v11 M7 11 l5 5 l5 -5 M5 20 h14"},
            {"volta", "M15 6 l-6 6 l6 6"},
            {"vai", "M9 6 l6 6 l-6 6"},
            {"quadro", "M7 6 h10 a1 1 0 0 1 1 1 v10 a1 1 0 0 1 -1 1 h-10 a1 1 0 0 1 -1 -1 v-10 a1 1 0 0 1 1 -1 z"},
            {"lista", "M9 6 h11 M9 12 h11 M9 18 h11 M4 6 h0.01 M4 12 h0.01 M4 18 h0.01"},
            {"ordem", "M4 7 h16 M7 12 h10 M10 17 h4"},
            {"pastanova", "M3 7 a2 2 0 0 1 2 -2 h4 l2 3 h8 a2 2 0 0 1 2 2 v7 a2 2 0 0 1 -2 2 H5 a2 2 0 0 1 -2 -2 z M12 11 v5 M9.500 13.500 h5"},
            {"janela", "M6 5 h12 a2.500 2.500 0 0 1 2.500 2.500 v9 a2.500 2.500 0 0 1 -2.500 2.500 h-12 a2.500 2.500 0 0 1 -2.500 -2.500 v-9 a2.500 2.500 0 0 1 2.500 -2.500 z M3.500 9.500 h17"},
            {"lupa", "M4 10.500 a6.500 6.500 0 1 0 13 0 a6.500 6.500 0 1 0 -13 0 z M15.500 15.500 L20 20"},
            {"seta", "M5 12 h14 M13 6 l6 6 l-6 6"},
            {"x", "M6 6 l12 12 M18 6 L6 18"},
        };
        // O traco herda a cor do texto do controle onde o icone esta.
        public static IEnumerable<string> Nomes { get { return D.Keys; } }
        public static bool Tem(string n) { return n != null && D.ContainsKey(n); }
        static readonly Dictionary<string, Geometry> prontos = new Dictionary<string, Geometry>();
        public static FrameworkElement Traco(string nome, double t)
        {
            if (!Tem(nome)) nome = "ponto"; Geometry g; if (!prontos.TryGetValue(nome, out g)) { g = Geometry.Parse(D[nome]); if (g.CanFreeze) g.Freeze(); prontos[nome] = g; }
            Path p = new Path(); p.Data = g; p.StrokeThickness = 2;
            p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; p.StrokeLineJoin = PenLineJoin.Round;
            Binding b = new Binding(); b.Path = new PropertyPath(TextElement.ForegroundProperty); b.RelativeSource = new RelativeSource(RelativeSourceMode.Self);
            p.SetBinding(Shape.StrokeProperty, b);
            Canvas c = new Canvas(); c.Width = c.Height = 24; c.Children.Add(p);
            Viewbox v = new Viewbox(); v.Width = v.Height = t; v.Child = c; return v;
        }

        // Guardada: a imagem pode estar em um disco lento ou ocupado
        static readonly Dictionary<string, BitmapSource> lidas = new Dictionary<string, BitmapSource>();
        public static BitmapSource Arquivo(string caminho) { BitmapSource b; if (lidas.TryGetValue(caminho, out b)) return b; b = DoDisco(caminho); if (b != null) lidas[caminho] = b; return b; }
        static BitmapSource DoDisco(string caminho)
        {
            try
            {
                using (FileStream f = File.OpenRead(caminho))
                {
                    BitmapDecoder d = BitmapDecoder.Create(f, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    BitmapFrame melhor = d.Frames[0];
                    foreach (BitmapFrame q in d.Frames) if (q.PixelWidth > melhor.PixelWidth) melhor = q;
                    BitmapSource b = melhor;
                    if (b.PixelWidth > 128) { b = new TransformedBitmap(b, new ScaleTransform(128.0 / b.PixelWidth, 128.0 / b.PixelWidth)); b = BitmapFrame.Create(b); }
                    b.Freeze(); return b;
                }
            }
            catch (Exception e) { Registro.Erro("imagem " + caminho, e); return null; }
        }

        // Reduz uma vez, com qualidade, para o tamanho exato na tela; depois a animacao so move a imagem pronta
        public static double Escala = 1;
        // Guardada junto da original, e some com ela: a barra se refaz a cada mudanca, e os icones sao os mesmos
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, Dictionary<int, BitmapSource>> menores = new System.Runtime.CompilerServices.ConditionalWeakTable<BitmapSource, Dictionary<int, BitmapSource>>();
        public static BitmapSource Reduzir(BitmapSource b, double t)
        {
            int n = Math.Max(8, (int)Math.Round(t * Escala)); if (b.PixelWidth <= n && b.PixelHeight <= n) return b; if (!b.IsFrozen) return Menor(b, n);
            Dictionary<int, BitmapSource> l = menores.GetOrCreateValue(b); lock (l) { BitmapSource r; if (!l.TryGetValue(n, out r)) { if (l.Count > 6) l.Clear(); l[n] = r = Menor(b, n); } return r; }
        }
        static BitmapSource Menor(BitmapSource b, int n)
        {
            double k = Math.Min((double)n / b.PixelWidth, (double)n / b.PixelHeight), w = b.PixelWidth * k, a = b.PixelHeight * k;
            DrawingVisual v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (DrawingContext d = v.RenderOpen()) d.DrawImage(b, new Rect((n - w) / 2, (n - a) / 2, w, a));
            RenderTargetBitmap r = new RenderTargetBitmap(n, n, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
        public static Image Imagem(BitmapSource b, double t)
        {
            Image i = new Image(); i.Source = Reduzir(b, t); i.Width = i.Height = t; i.Stretch = Stretch.Uniform; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.LowQuality); return i;
        }

        // Icone oficial do programa; enquanto carrega (ou se nao houver), a inicial do nome.
        public static FrameworkElement App(string nome, string id, bool arquivo, string proprio, double t) { return App(nome, id, arquivo, null, proprio, t); }
        public static FrameworkElement App(string nome, string id, bool arquivo, string reserva, string proprio, double t)
        {
            Grid g = new Grid(); g.Width = g.Height = t;
            Border f = new Border(); f.CornerRadius = new CornerRadius(t * .3); f.Background = Tema.B(Tema.Mix(Tema.Ac, 24, Tema.Pilula));
            TextBlock l = Ui.Texto(string.IsNullOrEmpty(nome) ? "?" : nome.Substring(0, 1).ToUpper(), t * .6, Tema.Ac, true);
            l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; f.Child = l; g.Children.Add(f);
            Action<BitmapSource> por = delegate(BitmapSource b) { g.Children.Clear(); g.Children.Add(Imagem(b, t)); };
            BitmapSource meu = string.IsNullOrEmpty(proprio) ? null : Arquivo(proprio);
            if (meu != null) por(meu);
            else Apps.Icone(id, arquivo, reserva, delegate(BitmapSource b)
            {
                if (b == null) return;
                if (g.Dispatcher.CheckAccess()) por(b); else g.Dispatcher.BeginInvoke(new Action(delegate { por(b); }));
            });
            return g;
        }

        static LinearGradientBrush Gr(Color a, Color b) { return new LinearGradientBrush(a, b, 45); }
        static Rectangle Ret(double x, double y, double w, double h, double r, Brush f)
        {
            Rectangle q = new Rectangle(); q.Width = w; q.Height = h; q.RadiusX = q.RadiusY = r; q.Fill = f; Canvas.SetLeft(q, x); Canvas.SetTop(q, y); return q;
        }
        static Path Linha(string d, Brush s, double t) { Path p = new Path(); p.Data = Geometry.Parse(d); p.Stroke = s; p.StrokeThickness = t; p.StrokeStartLineCap = p.StrokeEndLineCap = PenLineCap.Round; p.StrokeLineJoin = PenLineJoin.Round; return p; }

        public static FrameworkElement Logo(int estilo, double t) { return MarcasDoMenu.Desenho(estilo, t, true); }
        // As tres marcas da casa, sempre feitas com uma cor so
        public static void Nativa(Canvas c, int estilo, Color ac)
        {
            if (estilo == 1)
            {
                string[] d = { "M32 11 L51 22 L32 33 L13 22 Z", "M12 27 L29 37 L29 56 L12 46 Z", "M52 27 L35 37 L35 56 L52 46 Z" };
                Color[] k = { Tema.Mix(ac, 50, "#ffffff"), Tema.Mix(ac, 88, Tema.Sombra), Tema.Mix(ac, 48, Tema.Sombra) };
                for (int i = 0; i < 3; i++) { Path p = Linha(d[i], Tema.B(k[i]), 4); p.Fill = Tema.B(k[i]); c.Children.Add(p); }
            }
            else if (estilo == 2)
            {
                c.Children.Add(Ret(8, 12, 48, 46, 15, Tema.B(Tema.Mix(ac, 40, Tema.Sombra))));
                c.Children.Add(Ret(8, 7, 48, 46, 15, Gr(Tema.Mix(ac, 60, "#ffffff"), Tema.Mix(ac, 80, Tema.Sombra))));
                c.Children.Add(Ret(18, 17, 28, 26, 6, Tema.B(Tema.On)));
                c.Children.Add(Linha("M24 24 L31 24 M24 35 L40 35", Tema.B(ac), 4));
            }
            else
            {
                Brush tras = Gr(Tema.Mix(ac, 78, Tema.Sombra), Tema.Mix(ac, 35, Tema.Sombra));
                c.Children.Add(Ret(6, 6, 35, 35, 11, tras));
                c.Children.Add(Linha("M8 18 A10 10 0 0 1 18 8 L29 8", Tema.B(Color.FromArgb(140, 255, 255, 255)), 1.6));
                Canvas v = new Canvas(); v.Width = v.Height = 64; v.Clip = new RectangleGeometry(new Rect(23, 23, 35, 35), 11, 11);
                v.Children.Add(Ret(23, 23, 35, 35, 11, Gr(Tema.Mix(ac, 45, "#ffffff"), Tema.Mix(ac, 92, "#ffffff"))));
                Rectangle borrao = Ret(6, 6, 35, 35, 11, tras); borrao.Opacity = .75; BlurEffect be = new BlurEffect(); be.Radius = 8; borrao.Effect = be; v.Children.Add(borrao);
                c.Children.Add(v);
                Rectangle borda = Ret(23.8, 23.8, 33.4, 33.4, 10, null); borda.Stroke = Tema.B(Color.FromArgb(180, 255, 255, 255)); borda.StrokeThickness = 1.6; c.Children.Add(borda);
            }
        }
    }

    // Botao da barra: fundo que acende e um "aperto" ao clicar.
    public class Botao : Border
    {
        readonly SolidColorBrush fundo, tinta; readonly ScaleTransform esc = new ScaleTransform(1, 1); public readonly TranslateTransform Mov = new TranslateTransform(); double repouso = 1;
        Color normal; bool ativo, dentro; readonly Paleta minha = Tema.Vestida; // nascido no painel com tema proprio, guarda as cores dele
        Color CorAlto { get { return minha != null ? minha.Alto : Tema.Alto; } } Color CorAc { get { return minha != null ? minha.Ac : Tema.Ac; } } Color CorOn { get { return minha != null ? minha.On : Tema.On; } }
        public Action Clique, Direito, Meio; public Color CorFundo = Colors.Transparent;
        public Botao(UIElement conteudo, string dica, Action clique)
        {
            normal = Tema.Tinta; fundo = new SolidColorBrush(Color.FromArgb(0, Tema.Alto.R, Tema.Alto.G, Tema.Alto.B)); tinta = new SolidColorBrush(normal);
            Background = fundo; TextElement.SetForeground(this, tinta); Child = conteudo; Clique = clique; CornerRadius = new CornerRadius(Aj.N("bar.raiobotao"));
            TransformGroup g = new TransformGroup(); g.Children.Add(esc); g.Children.Add(Mov); RenderTransform = g; RenderTransformOrigin = new Point(.5, .5); Cursor = Cursors.Hand;
            if (dica != null) Dica(dica);
            MouseEnter += delegate { dentro = true; Pintar(); };
            MouseLeave += delegate { dentro = false; Pintar(); };
            // Enquanto apertado, o mouse e deste botao: encolher ou subir nao pode fazer o clique cair fora dele
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { apertado = true; Ultimo = this; CaptureMouse(); Escala(.9 * repouso); e.Handled = true; };
            MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { bool era = apertado; apertado = false; if (IsMouseCaptured) ReleaseMouseCapture(); Escala(repouso); e.Handled = true; if (era && Sobre(e)) Clicar(); };
            LostMouseCapture += delegate { if (apertado) { apertado = false; Escala(repouso); } };
            MouseUp += delegate(object s, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Middle && Meio != null) { e.Handled = true; Meio(); } };
            MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { if (Direito != null) { e.Handled = true; Direito(); } };
        }
        public void Dica(string d) { ToolTipService.SetPlacement(this, System.Windows.Controls.Primitives.PlacementMode.Mouse); ToolTip = d; }
        bool apertado; public static Botao Ultimo;
        public void Clicar() { if (Clique != null) Clique(); }
        // Vale o lugar do botao parado, com uma folga, e nao o desenho animado dele
        bool Sobre(MouseEventArgs e) { IInputElement pai = VisualTreeHelper.GetParent(this) as IInputElement; if (pai == null) return false; Point p = e.GetPosition(pai); Vector o = VisualTreeHelper.GetOffset(this); return p.X >= o.X - 8 && p.Y >= o.Y - 8 && p.X <= o.X + ActualWidth + 8 && p.Y <= o.Y + ActualHeight + 8; }
        // Tamanho em que o botao descansa (usado pela lupa)
        public void Repouso(double v) { if (Math.Abs(v - repouso) < .001) return; repouso = v; Escala(v); }
        public void Pulsar() { foreach (DependencyProperty p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) { DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.HoldEnd; double[] v = { .72, 1.22, repouso }; for (int i = 0; i < 3; i++) d.KeyFrames.Add(new EasingDoubleKeyFrame(v[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(130 * (i + 1) * Math.Max(.6, Tema.Ms / 600))), Tema.Suave)); esc.BeginAnimation(p, d); } }
        // Da uma volta em pe, como uma moeda
        public void Virar() { DoubleAnimationUsingKeyFrames d = new DoubleAnimationUsingKeyFrames(); d.FillBehavior = FillBehavior.HoldEnd; double[] v = { 0, -1, 0, repouso }; for (int i = 0; i < 4; i++) d.KeyFrames.Add(new EasingDoubleKeyFrame(v[i], KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(110 * (i + 1) * Math.Max(.6, Tema.Ms / 600))), i == 3 ? Tema.Suave : null)); esc.BeginAnimation(ScaleTransform.ScaleXProperty, d); }
        // Afasta o botao da borda da tela, na direcao de quem olha
        public void Subir(double v) { int l = Tema.C.Lado; bool y = Tema.C.Deitada; if (Mov.HasAnimatedProperties == false && v == 0 && Mov.X == 0 && Mov.Y == 0) return; Anim.Para(Mov, y ? TranslateTransform.YProperty : TranslateTransform.XProperty, l >= 2 ? -v : v, Anim.Curto(.5), false, null); }
        void Escala(double v) { double f = Anim.Curto(.5); Anim.Para(esc, ScaleTransform.ScaleXProperty, v, f, false, null); Anim.Para(esc, ScaleTransform.ScaleYProperty, v, f, false, null); }
        public void Tom(Color c) { normal = c; Pintar(); }
        public bool Ativo { get { return ativo; } set { ativo = value; Pintar(); } }
        public void Fundo(Color c) { CorFundo = c; Pintar(); }
        void Pintar()
        {
            Color vazio = CorFundo.A == 0 ? Color.FromArgb(0, CorAlto.R, CorAlto.G, CorAlto.B) : CorFundo;
            if (!IsLoaded) { fundo.BeginAnimation(SolidColorBrush.ColorProperty, null); tinta.BeginAnimation(SolidColorBrush.ColorProperty, null); fundo.Color = ativo ? CorAc : dentro ? CorAlto : vazio; tinta.Color = ativo ? CorOn : normal; return; } // ainda fora da tela: ja nasce com a cor certa
            Anim.Tom(fundo, ativo ? CorAc : dentro ? CorAlto : vazio); Anim.Tom(tinta, ativo ? CorOn : normal);
        }
    }

    // Controle deslizante de 0 a 1
    public class Regua : Grid
    {
        readonly Border cheio, bola; double v; readonly Action<double> muda; public Action Soltou;
        public Regua(double inicial, Action<double> m)
        {
            muda = m; Height = 36; Background = Brushes.Transparent; Cursor = Cursors.Hand;
            Border trilho = new Border(); trilho.Height = 8; trilho.CornerRadius = new CornerRadius(4); trilho.Background = Tema.B(Tema.Alto); Children.Add(trilho);
            cheio = new Border(); cheio.Height = 8; cheio.CornerRadius = new CornerRadius(4); cheio.Background = Tema.B(Tema.Ac); cheio.HorizontalAlignment = HorizontalAlignment.Left; Children.Add(cheio);
            bola = new Border(); bola.Width = bola.Height = 18; bola.CornerRadius = new CornerRadius(9); bola.Background = Tema.B(Tema.Ac); bola.HorizontalAlignment = HorizontalAlignment.Left; Children.Add(bola);
            v = inicial; SizeChanged += delegate { Por(); };
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { CaptureMouse(); Mover(e); };
            MouseMove += delegate(object s, MouseEventArgs e) { if (IsMouseCaptured) Mover(e); };
            MouseLeftButtonUp += delegate { ReleaseMouseCapture(); };
            // Vale tambem quando o Windows tira o mouse no meio do arrasto: o valor fica salvo do mesmo jeito
            LostMouseCapture += delegate { if (Soltou != null) Soltou(); };
        }
        // Tambem aceita a roda do mouse (so onde a pagina nao rola)
        public void ComRoda() { MouseWheel += delegate(object s, MouseWheelEventArgs e) { e.Handled = true; Valor = v + Math.Sign(e.Delta) * .04; muda(v); }; }
        public bool Arrastando { get { return IsMouseCaptured; } }
        public double Valor { get { return v; } set { v = Math.Max(0, Math.Min(1, value)); Por(); } }
        void Mover(MouseEventArgs e) { Valor = (e.GetPosition(this).X - 9) / Math.Max(1, ActualWidth - 18); muda(v); }
        void Por() { double x = v * Math.Max(0, ActualWidth - 18); cheio.Width = x + 9; bola.Margin = new Thickness(x, 0, 0, 0); }
    }

    public static class Ui
    {
        public static TextBlock Texto(string s, double t, Color c, bool forte)
        {
            TextBlock b = new TextBlock(); b.Text = s; b.FontSize = t; b.Foreground = Tema.B(c); b.FontWeight = forte ? FontWeights.SemiBold : FontWeights.Normal; b.TextWrapping = TextWrapping.Wrap; return b;
        }
        public static TextBlock Titulo(string s, double acima) { TextBlock t = Texto(s, 17, Tema.Tinta, true); t.Margin = new Thickness(0, acima, 0, 10); return t; }
        public static TextBlock Nota(string s) { TextBlock t = Texto(s, 14, Tema.Fraca, false); t.Margin = new Thickness(0, 6, 0, 4); return t; }
        // Texto que acompanha a cor do botao
        public static TextBlock Rotulo(string s, double t)
        {
            TextBlock b = new TextBlock(); b.Text = s; b.FontSize = t; b.VerticalAlignment = VerticalAlignment.Center; b.TextTrimming = TextTrimming.CharacterEllipsis; return b;
        }
        public static Botao Linha(FrameworkElement icone, string texto, Action a)
        {
            DockPanel d = new DockPanel(); d.Margin = new Thickness(12, 0, 12, 0);
            if (icone != null) { icone.Margin = new Thickness(0, 0, 12, 0); icone.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(icone, Dock.Left); d.Children.Add(icone); }
            d.Children.Add(Rotulo(texto, 15));
            Botao b = new Botao(d, null, a); b.Height = Aj.N("painel.linha"); return b;
        }
        public static Botao Mini(string icone, string dica, Action a)
        {
            FrameworkElement i = Icones.Traco(icone, 17); Botao b = new Botao(i, dica, a); b.Width = b.Height = 34; b.Tom(Tema.Fraca); return b;
        }
        public static FrameworkElement Chave(string texto, bool ligada, Action<bool> muda)
        {
            DockPanel d = new DockPanel(); d.Margin = new Thickness(4, 0, 4, 0); d.LastChildFill = true;
            Border t = new Border(); t.Width = 40; t.Height = 22; t.CornerRadius = new CornerRadius(11); t.VerticalAlignment = VerticalAlignment.Center;
            SolidColorBrush f = Tema.B(ligada ? Tema.Ac : Tema.Alto), k = Tema.B(ligada ? Tema.On : Tema.Fraca); t.Background = f;
            Border b = new Border(); b.Width = b.Height = 16; b.CornerRadius = new CornerRadius(8); b.Background = k; b.HorizontalAlignment = HorizontalAlignment.Left; b.Margin = new Thickness(3, 0, 0, 0);
            TranslateTransform x = new TranslateTransform(ligada ? 18 : 0, 0); b.RenderTransform = x; t.Child = b;
            DockPanel.SetDock(t, Dock.Right); d.Children.Add(t); d.Children.Add(Rotulo(texto, 15));
            bool v = ligada;
            Botao r = new Botao(d, null, null); r.Height = 38;
            r.Clique = delegate { v = !v; Anim.Tom(f, v ? Tema.Ac : Tema.Alto); Anim.Tom(k, v ? Tema.On : Tema.Fraca); Anim.Para(x, TranslateTransform.XProperty, v ? 18 : 0, .5, false, null); muda(v); };
            return r;
        }
        public static Botao Ficha(string texto, bool sel, Action a)
        {
            TextBlock t = Rotulo(texto, 15); t.Margin = new Thickness(14, 0, 14, 0); Botao b = new Botao(t, null, a); b.Height = 36; b.Margin = new Thickness(0, 0, 8, 8); b.Fundo(Tema.Alto); b.Ativo = sel; return b;
        }
        public static Border Busca(string dica, out TextBox caixa)
        {
            Border f = new Border(); f.CornerRadius = new CornerRadius(12); f.Background = Tema.B(Tema.Pilula); f.Height = 42; f.Margin = new Thickness(0, 0, 0, 8);
            Grid g = new Grid(); TextBlock d = Texto(dica, 15, Tema.Apagada, false); d.VerticalAlignment = VerticalAlignment.Center; d.Margin = new Thickness(14, 0, 0, 0); d.IsHitTestVisible = false;
            TextBox t = new TextBox(); t.Background = Brushes.Transparent; t.BorderThickness = new Thickness(0); t.Foreground = Tema.B(Tema.Tinta); t.CaretBrush = Tema.B(Tema.Ac); t.SelectionBrush = Tema.B(Tema.Ac); t.FontSize = 15; t.VerticalContentAlignment = VerticalAlignment.Center; t.Margin = new Thickness(11, 0, 11, 0); t.FocusVisualStyle = null;
            t.TextChanged += delegate { d.Visibility = t.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden; };
            g.Children.Add(t); g.Children.Add(d); f.Child = g; caixa = t; return f;
        }
    }
}
