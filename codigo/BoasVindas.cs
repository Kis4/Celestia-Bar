// A apresentacao que abre uma unica vez, logo depois da instalacao: escolher um visual, tres ajustes simples e tres cenas curtas.
// As cenas usam fotos de verdade do programa (recursos\boasvindas); so o mouse, as teclas e a entrada das janelas sao animados aqui.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace BarraLateral
{
    public class BoasVindas : Window
    {
        const double LW = 864, LH = 486, K = LW / 1920; // a cena e uma tela de 1920 x 1080 em miniatura
        static readonly string PASTA = System.IO.Path.Combine(System.IO.Path.Combine(Registro.Pasta, "recursos"), "boasvindas"); static BoasVindas unica;
        static readonly string[][] PASSOS =
        {
            new[] { "Boas-vindas! Escolha um visual", "Clique em um deles e veja a sua tela mudar na hora." },
            new[] { "Deixe do seu jeito", "Só o básico por enquanto. Tudo pode ser mudado depois." },
            new[] { "O painel rápido", "Leve o mouse até o alto da tela e deslize para o meio. O painel desce sozinho." },
            new[] { "Seus programas", "Clique no primeiro ícone da barra para ver a lista. Para procurar qualquer coisa, aperte Ctrl + Espaço." },
            new[] { "Quer mudar mais coisas?", "Clique na barra com o botão direito do mouse. Na área de trabalho também dá: botão direito e “Configurações da barra”." }
        };
        const int ULTIMO = 4;
        static readonly string[] VISUAIS = { "Do papel de parede", "Meia-noite", "Pôr do sol", "Sakura", "Floresta", "Lavanda", "Oceano", "Neon" };
        readonly Barra barra; readonly Dictionary<string, BitmapSource> fotos = new Dictionary<string, BitmapSource>(); Border palco; TextBlock titulo, texto; StackPanel pontos; Grid pe; int passo, trocou; bool saiu;
        public int Passo { get { return passo; } } public FrameworkElement Palco { get { return palco; } }
        public static bool Tem { get { return File.Exists(System.IO.Path.Combine(PASTA, "mesa.jpg")); } }
        public static void Abrir(Barra b) { if (!Tem || TelaLogin.Fechada) return; if (unica != null) { unica.Activate(); return; } unica = new BoasVindas(b); unica.Show(); unica.Activate(); }

        BoasVindas(Barra b)
        {
            barra = b; Title = "Boas-vindas à Celestia Bar"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = true; SizeToContent = SizeToContent.WidthAndHeight; WindowStartupLocation = WindowStartupLocation.CenterScreen; UseLayoutRounding = true;
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) try { DragMove(); } catch (InvalidOperationException) { } };
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape || e.SystemKey == Key.F4) { e.Handled = true; Sair(); } else if ((e.Key == Key.Right && passo < ULTIMO) || e.Key == Key.Enter && passo > 1 && !e.IsRepeat) { e.Handled = true; Ir(passo + 1); } else if (e.Key == Key.Left) { e.Handled = true; Ir(passo - 1); } };
            Closed += delegate { palco.Child = null; fotos.Clear(); if (unica == this) unica = null; Fluidez.Reservar(); if (saiu) Central.Abrir(barra); }; Vestir();
        }
        // Fechar a apresentacao, em qualquer tela, leva ao programa de configuracoes
        // Um clique logo depois de trocar de tela era para a tela anterior: nao fecha nada
        void Fechar() { if (unchecked(Environment.TickCount - trocou) > 700) Sair(); }
        void Sair() { if (saiu) return; saiu = true; Close(); }
        // Monta tudo de novo com as cores de agora: a janela acompanha o visual escolhido
        void Vestir()
        {
            FontFamily = Tema.Fonte; Foreground = Tema.B(Tema.Tinta); if (palco != null) palco.Child = null; palco = new Border(); StackPanel t = new StackPanel(); t.Width = LW; palco.Width = LW; palco.Height = LH; palco.CornerRadius = new CornerRadius(16); palco.Clip = new RectangleGeometry(new Rect(0, 0, LW, LH), 16, 16); t.Children.Add(palco);
            titulo = Ui.Texto("", 25, Tema.Tinta, true); titulo.Margin = new Thickness(4, 20, 4, 0); t.Children.Add(titulo); texto = Ui.Texto("", 15.5, Tema.Fraca, false); texto.Margin = new Thickness(4, 6, 4, 0); texto.MinHeight = 44; t.Children.Add(texto);
            pe = new Grid(); pe.Margin = new Thickness(0, 14, 0, 0); pe.Height = 40; pontos = new StackPanel(); pontos.Orientation = Orientation.Horizontal; pontos.HorizontalAlignment = HorizontalAlignment.Center; pontos.VerticalAlignment = VerticalAlignment.Center; t.Children.Add(pe);
            Border c = new Border(); c.CornerRadius = new CornerRadius(24); c.Background = Tema.B(Tema.Fundo); c.BorderBrush = Tema.B(Tema.Alto); c.BorderThickness = new Thickness(1); c.Padding = new Thickness(20); c.Child = t; Content = c; Ir(passo);
        }
        static Botao Bt(string s, bool forte, Action a) { Botao b = Ui.Ficha(s, forte, a); b.Height = 38; b.Padding = new Thickness(20, 0, 20, 0); b.Margin = new Thickness(0); return b; }
        public void Ir(int n)
        {
            if (n < 0) return; if (n > ULTIMO) { Fechar(); return; } bool outro = n != passo; passo = n; if (outro) trocou = Environment.TickCount; titulo.Text = PASSOS[n][0]; texto.Text = PASSOS[n][1];
            pontos.Children.Clear(); for (int i = 0; i <= ULTIMO; i++) { int k = i; Border p = new Border(); p.Height = 8; p.Width = i == n ? 24 : 8; p.CornerRadius = new CornerRadius(4); p.Background = Tema.B(i == n ? Tema.Ac : Tema.Alto); Border q = new Border(); q.Background = Brushes.Transparent; q.Padding = new Thickness(4, 10, 4, 10); q.Child = p; q.Cursor = Cursors.Hand; q.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Ir(k); }; pontos.Children.Add(q); }
            pe.Children.Clear(); Botao volta = Bt("Voltar", false, delegate { Ir(passo - 1); }), pula = Bt("Pular", false, Fechar); volta.HorizontalAlignment = HorizontalAlignment.Left; StackPanel dir = new StackPanel(); dir.Orientation = Orientation.Horizontal; dir.HorizontalAlignment = HorizontalAlignment.Right; Botao vai = Bt(n == ULTIMO ? "Concluir" : "Próximo", true, delegate { Ir(passo + 1); }); if (n < ULTIMO) { pula.Margin = new Thickness(0, 0, 10, 0); dir.Children.Add(pula); } dir.Children.Add(vai); if (n > 0) pe.Children.Add(volta); pe.Children.Add(pontos); pe.Children.Add(dir); // "Voltar" fica sempre no mesmo lugar, longe do que fecha
            try { palco.Child = n == 0 ? Visuais() : n == 1 ? Basico() : Cena(n); } catch (Exception e) { Registro.Erro("boas-vindas", e); palco.Child = null; } if (outro) palco.BeginAnimation(OpacityProperty, new DoubleAnimation(.25, 1, TimeSpan.FromMilliseconds(260)));
        }
        // A escolha vale para a barra inteira na mesma hora
        void Mudou(Action a) { a(); Dispatcher.BeginInvoke(new Action(delegate { if (!saiu) { Vestir(); Activate(); } })); }

        // ---------- Escolher um visual ----------
        UIElement Visuais()
        {
            StackPanel t = new StackPanel(); t.VerticalAlignment = VerticalAlignment.Center; WrapPanel w = new WrapPanel(); w.HorizontalAlignment = HorizontalAlignment.Center; w.Width = 4 * 214; t.Children.Add(w);
            foreach (string nome in VISUAIS)
            {
                int k = Array.IndexOf(Tema.Nomes, nome); if (k < 0) continue; bool sel = Tema.C.Tema == k; StackPanel q = new StackPanel(); q.Children.Add(Mesinha(Tema.Amostra(k), sel)); TextBlock l = Ui.Texto(k == 0 ? "Cores do meu fundo" : nome, 14.5, sel ? Tema.Ac : Tema.Tinta, sel); l.HorizontalAlignment = HorizontalAlignment.Center; l.Margin = new Thickness(0, 8, 0, 0); q.Children.Add(l);
                Botao b = new Botao(q, null, delegate { Mudou(delegate { Tema.C.Tema = k; Tema.C.Destaque = -1; barra.Retemar(); }); }); b.Width = 206; b.Height = 176; b.Padding = new Thickness(6); b.Margin = new Thickness(4); b.CornerRadius = new CornerRadius(18); w.Children.Add(b);
            }
            StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.HorizontalAlignment = HorizontalAlignment.Center; f.Margin = new Thickness(0, 18, 0, 0); string[] m = { "Escuro", "Claro", "Igual ao Windows" };
            for (int i = 0; i < m.Length; i++) { int k = i; Botao b = Bt(m[i], Tema.C.Modo == i, delegate { Mudou(delegate { Tema.C.Modo = k; barra.Retemar(); }); }); b.Margin = new Thickness(5, 0, 5, 0); f.Children.Add(b); } t.Children.Add(f); return t;
        }
        // Uma area de trabalho em miniatura, com as cores do tema
        static UIElement Mesinha(Paleta p, bool sel)
        {
            Grid g = new Grid(); g.Width = 190; g.Height = 118; Border f = new Border(); f.CornerRadius = new CornerRadius(14); LinearGradientBrush l = new LinearGradientBrush(); l.StartPoint = new Point(0, 0); l.EndPoint = new Point(1, 1); l.GradientStops.Add(new GradientStop(Meio(p.Ac, p.Fundo, .15), 0)); l.GradientStops.Add(new GradientStop(Meio(p.Ac, p.Fundo, .6), .55)); l.GradientStops.Add(new GradientStop(Meio(p.Ac, p.Fundo, .88), 1)); f.Background = l; f.BorderThickness = new Thickness(sel ? 3 : 1); f.BorderBrush = Tema.B(sel ? Tema.Ac : Tema.Alto); g.Children.Add(f);
            Border painel = Peca(p.Fundo, 84, 46, 9); painel.HorizontalAlignment = HorizontalAlignment.Center; painel.VerticalAlignment = VerticalAlignment.Top; painel.Margin = new Thickness(0, 3, 0, 0); Canvas c = new Canvas(); Canto(c, Peca(p.Pilula, 30, 32, 6), 7, 7); Canto(c, Peca(p.Ac, 12, 12, 6), 16, 17); Canto(c, Peca(p.Tinta, 34, 5, 2.5), 43, 11); Canto(c, Peca(p.Fraca, 24, 4, 2), 43, 21); Canto(c, Peca(p.Ac, 28, 6, 3), 43, 31); painel.Child = c; g.Children.Add(painel);
            Border b = Peca(p.Fundo, 176, 18, 9); b.VerticalAlignment = VerticalAlignment.Bottom; b.Margin = new Thickness(0, 0, 0, 7); c = new Canvas(); Canto(c, Peca(p.Ac, 10, 10, 5), 5, 4); for (int i = 0; i < 4; i++) Canto(c, Peca(i == 0 ? p.Tinta : p.Fraca, 8, 8, 3), 92 + i * 13, 5); Canto(c, Peca(p.Pilula, 24, 10, 5), 147, 4); b.Child = c; g.Children.Add(b); return g;
        }
        static Color Meio(Color a, Color b, double k) { return Color.FromRgb((byte)(a.R + (b.R - a.R) * k), (byte)(a.G + (b.G - a.G) * k), (byte)(a.B + (b.B - a.B) * k)); }
        static Border Peca(Color c, double w, double h, double r) { Border b = new Border(); b.Width = w; b.Height = h; b.CornerRadius = new CornerRadius(r); b.Background = Tema.B(c); return b; }
        static void Canto(Canvas c, UIElement e, double x, double y) { Canvas.SetLeft(e, x); Canvas.SetTop(e, y); c.Children.Add(e); }

        // ---------- Os ajustes simples ----------
        UIElement Basico()
        {
            Config c = Tema.C; StackPanel t = new StackPanel(); t.VerticalAlignment = VerticalAlignment.Center;
            int[] lados = { 3, 1, 0, 2 }; Linha(t, "Onde fica a barra", new[] { "Embaixo", "Em cima", "Na esquerda", "Na direita" }, Array.IndexOf(lados, c.Lado), delegate(int i) { barra.Mover(lados[i]); });
            // modo e linha das bordas, como nos estilos prontos das configuracoes
            int borda = !c.Moldura ? 3 : !c.MolduraLinha ? -1 : c.MolduraLinhaTipo == 0 ? 0 : c.MolduraLinhaTipo == 2 ? 1 : c.MolduraLinhaTipo == 3 ? 2 : -1; Linha(t, "Bordas da tela", new[] { "Simples", "Degradê", "Arco-íris", "Sem bordas" }, borda, delegate(int i) { c.Moldura = i != 3; if (i != 3) { c.MolduraLinha = true; c.MolduraLinhaTipo = i == 0 ? 0 : i + 1; } c.Salvar(); barra.Encostar(); });
            bool tem = c.WidgetsLigados && c.Widgets.Exists(delegate(WidgetConf w) { return w.Tipo == "hora"; }); Linha(t, "Relógio na área de trabalho", new[] { "Mostrar", "Não mostrar" }, tem ? 0 : 1, delegate(int i) { if (i == 0 == tem) return; if (i == 0) Widgets.Novo("hora"); else foreach (WidgetConf w in c.Widgets.FindAll(delegate(WidgetConf x) { return x.Tipo == "hora"; })) Widgets.Tirar(w); });
            TextBlock l = Ui.Texto("Quem dança com a sua música", 16, Tema.Tinta, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.Margin = new Thickness(0, 4, 0, 8); t.Children.Add(l); StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.HorizontalAlignment = HorizontalAlignment.Center; string atual = string.IsNullOrEmpty(c.Mascote) ? "capivara" : c.Mascote;
            foreach (string z in new[] { "capivara", "gato", "raposa", "panda", "pinguim", "robo" })
            {
                string id = z; bool sel = atual == id && string.IsNullOrEmpty(c.Boneco); FrameworkElement m = Mascotes.Novo(id); m.Width = 86; m.Height = 80; Border q = new Border(); q.CornerRadius = new CornerRadius(16); q.Padding = new Thickness(10, 8, 10, 6); q.BorderThickness = new Thickness(2); q.BorderBrush = Tema.B(sel ? Tema.Ac : Tema.Pilula); q.Background = Tema.B(Tema.Pilula); q.Child = m;
                Botao b = new Botao(q, null, delegate { Mudou(delegate { c.Mascote = id; c.Boneco = null; c.Salvar(); barra.AjustarTopo(true); }); }); b.Padding = new Thickness(0); b.Margin = new Thickness(5, 0, 5, 0); b.CornerRadius = new CornerRadius(16); b.ToolTip = Mascotes.Nome(id); f.Children.Add(b);
            }
            t.Children.Add(f); return t;
        }
        void Linha(Panel t, string nome, string[] ops, int qual, Action<int> muda)
        {
            TextBlock l = Ui.Texto(nome, 16, Tema.Tinta, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.Margin = new Thickness(0, 0, 0, 8); t.Children.Add(l); StackPanel f = new StackPanel(); f.Orientation = Orientation.Horizontal; f.HorizontalAlignment = HorizontalAlignment.Center; f.Margin = new Thickness(0, 0, 0, 18);
            for (int i = 0; i < ops.Length; i++) { int k = i; Botao b = Bt(ops[i], i == qual, delegate { Mudou(delegate { muda(k); }); }); b.Margin = new Thickness(5, 0, 5, 0); f.Children.Add(b); } t.Children.Add(f);
        }

        // ---------- As cenas ----------
        BitmapSource Foto(string n)
        {
            BitmapSource b; if (fotos.TryGetValue(n, out b)) return b; BitmapImage i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.UriSource = new Uri(System.IO.Path.Combine(PASTA, n)); i.EndInit(); i.Freeze(); fotos[n] = i; return i;
        }
        // Lugar em pontos da tela de 1920 x 1080
        Image Por(Canvas c, string n, double x, double y, double w, double h) { Image i = new Image(); i.Source = Foto(n); i.Stretch = Stretch.Fill; i.Width = w * K; i.Height = h * K; Canvas.SetLeft(i, x * K); Canvas.SetTop(i, y * K); RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); c.Children.Add(i); return i; }
        // Pares de tempo e valor; a cena recomeca sozinha
        const double RITMO = 1.3; // quanto as cenas correm
        static void Move(IAnimatable o, DependencyProperty p, double dura, params double[] tv)
        {
            DoubleAnimationUsingKeyFrames a = new DoubleAnimationUsingKeyFrames(); a.Duration = TimeSpan.FromSeconds(dura / RITMO); a.RepeatBehavior = RepeatBehavior.Forever; CubicEase e = new CubicEase(); e.EasingMode = EasingMode.EaseInOut; for (int i = 0; i < tv.Length; i += 2) a.KeyFrames.Add(new EasingDoubleKeyFrame(tv[i + 1], KeyTime.FromTimeSpan(TimeSpan.FromSeconds(tv[i] / RITMO)), e)); Timeline.SetDesiredFrameRate(a, 40); o.BeginAnimation(p, a);
        }
        static TranslateTransform Anda(UIElement e) { TranslateTransform t = new TranslateTransform(); e.RenderTransform = t; return t; }
        static readonly Geometry SETA = Geometry.Parse("M0,0 L0,19 L4.6,14.8 L7.6,21.6 L10.6,20.3 L7.7,13.7 L13.6,13.4 Z");
        // O mouse passa pelos pontos: tempo, x, y
        static void Mouse1(Canvas c, double dura, params double[] txy)
        {
            System.Windows.Shapes.Path p = new System.Windows.Shapes.Path(); p.Data = SETA; p.Fill = Brushes.White; p.Stroke = Brushes.Black; p.StrokeThickness = 1.3; p.StrokeLineJoin = PenLineJoin.Round; TranslateTransform t = Anda(p); c.Children.Add(p); int n = txy.Length / 3; double[] x = new double[n * 2], y = new double[n * 2]; for (int i = 0; i < n; i++) { x[i * 2] = y[i * 2] = txy[i * 3]; x[i * 2 + 1] = txy[i * 3 + 1] * K; y[i * 2 + 1] = txy[i * 3 + 2] * K; } Move(t, TranslateTransform.XProperty, dura, x); Move(t, TranslateTransform.YProperty, dura, y);
        }
        static void Clique(Canvas c, double dura, double quando, double x, double y)
        {
            Ellipse e = new Ellipse(); e.Width = e.Height = 40; e.Stroke = Brushes.White; e.StrokeThickness = 3; e.Opacity = 0; Canvas.SetLeft(e, x * K - 20); Canvas.SetTop(e, y * K - 20); ScaleTransform s = new ScaleTransform(.2, .2, 20, 20); e.RenderTransform = s; c.Children.Add(e);
            Move(e, OpacityProperty, dura, 0, 0, quando, 0, quando + .06, .9, quando + .5, 0, dura, 0); foreach (DependencyProperty p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Move(s, p, dura, 0, .2, quando, .2, quando + .5, 1.1, dura, 1.1);
        }
        static Border Tecla(Canvas c, string s, double x, double y, double dura, double quando)
        {
            Border b = new Border(); b.CornerRadius = new CornerRadius(9); b.Background = new SolidColorBrush(Color.FromArgb(235, 246, 247, 252)); b.BorderBrush = new SolidColorBrush(Color.FromRgb(176, 182, 200)); b.BorderThickness = new Thickness(1, 1, 1, 4); b.Padding = new Thickness(16, 7, 16, 7); TextBlock t = new TextBlock(); t.Text = s; t.FontSize = 17; t.FontWeight = FontWeights.SemiBold; t.Foreground = new SolidColorBrush(Color.FromRgb(28, 32, 48)); b.Child = t; Canvas.SetLeft(b, x * K); Canvas.SetTop(b, y * K); c.Children.Add(b);
            TranslateTransform d = Anda(b); Move(d, TranslateTransform.YProperty, dura, 0, 0, quando, 0, quando + .1, 4, quando + .35, 0, dura, 0); Move(b, OpacityProperty, dura, 0, 0, quando - .9, 0, quando - .6, 1, quando + 1, 1, quando + 1.3, 0, dura, 0); return b;
        }
        static void Surge(UIElement e, double dura, double de, double ate, double dy) { TranslateTransform t = Anda(e); Move(e, OpacityProperty, dura, 0, 0, de, 0, de + .25, 1, ate, 1, ate + .25, 0, dura, 0); Move(t, TranslateTransform.YProperty, dura, 0, dy, de, dy, de + .35, 0, ate, 0, ate + .25, dy, dura, dy); }

        UIElement Cena(int n)
        {
            Canvas c = new Canvas(); c.Width = LW; c.Height = LH; c.ClipToBounds = true; Por(c, "mesa.jpg", 0, 0, 1920, 1080);
            if (n == 2)
            {
                const double D = 6.4; Image t = Por(c, "topo.png", 516, 3, 888, 474); TranslateTransform v = Anda(t); double h = -480 * K; Move(v, TranslateTransform.YProperty, D, 0, h, 1.95, h, 2.5, 0, 5.1, 0, 5.6, h, D, h);
                Border luz = new Border(); luz.Height = 4; luz.CornerRadius = new CornerRadius(2); luz.Background = new LinearGradientBrush(Color.FromArgb(0, 255, 255, 255), Colors.White, 0); Canvas.SetLeft(luz, 420 * K); Canvas.SetTop(luz, 0); c.Children.Add(luz); Move(luz, WidthProperty, D, 0, 0, .9, 0, 1.95, 540 * K, D, 540 * K); Move(luz, OpacityProperty, D, 0, 0, .9, 1, 2.0, 1, 2.4, 0, D, 0);
                Mouse1(c, D, 0, 300, 420, .9, 420, 4, 1.95, 960, 4, 2.7, 960, 4, 3.6, 1010, 250, 4.7, 1010, 250, 5.4, 760, 760, D, 300, 420);
            }
            else if (n == 3)
            {
                const double D = 9; Image m = Por(c, "menu.png", 3, 397, 344, 616); c.Children.Remove(m); Canvas.SetLeft(m, 0); Canvas.SetTop(m, 0); Canvas f = new Canvas(); f.Clip = new RectangleGeometry(new Rect(0, 0, 344 * K, 616 * K)); f.Children.Add(m); Canvas.SetLeft(f, 3 * K); Canvas.SetTop(f, 397 * K); c.Children.Add(f); TranslateTransform v = Anda(m); double h = 620 * K;
                Move(v, TranslateTransform.YProperty, D, 0, h, 1.2, h, 1.7, 0, 3.6, 0, 4, h, D, h); Clique(c, D, 1.1, 34, 1046); Mouse1(c, D, 0, 700, 700, 1.0, 34, 1046, 1.5, 34, 1046, 2.4, 150, 640, 3.4, 150, 640, 4.4, 1300, 900, 8.2, 1300, 900, D, 700, 700);
                Image b = Por(c, "busca.png", 576, 182, 768, 554); Surge(b, D, 5.6, 8.2, 24 * K); Tecla(c, "Ctrl", 740, 850, D, 5.3); Tecla(c, "Espaço", 890, 850, D, 5.3);
            }
            else
            {
                const double D = 7; Image b = Por(c, "direito.png", 698, 298, 288, 450); Surge(b, D, 1.2, 3.0, 16 * K); Image q = Por(c, "config.png", 430, 90, 1060, 820); Surge(q, D, 3.1, 6.3, 20 * K); Clique(c, D, 1.1, 700, 300); Clique(c, D, 2.9, ALVO_X, ALVO_Y); Mouse1(c, D, 0, 1300, 760, 1.0, 700, 300, 1.7, 700, 300, 2.7, ALVO_X, ALVO_Y, 3.6, ALVO_X, ALVO_Y, 4.6, 1560, 940, 6.2, 1560, 940, D, 1300, 760);
            }
            return c;
        }
        const double ALVO_X = 800, ALVO_Y = 588; // "Configuracoes da barra", dentro da foto do menu
    }
}
