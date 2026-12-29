// Os cartoes das notificacoes: os temas, a pilha no canto da tela e a pagina deles nas configuracoes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace BarraLateral
{
    // Um tema: cores, contorno, cantos, letra e formato
    public class Traje
    {
        public Brush Fundo, Borda; public double Grossura = 1; public CornerRadius Raio = new CornerRadius(18); public Color Tinta, Fraca, Ac, NoAc, Botao; public string Fonte; public int Forma; // 0 normal, 1 capsula, 2 com barra de titulo, 3 faixa do lado, 4 linha de terminal
        public static readonly string[] Nomes = { "Igual à barra", "Vidro", "Cápsula", "Neon", "Faixa colorida", "Degradê", "Aurora", "Pôr do sol", "Oceano", "Noite", "Claro", "Papel de recado", "Terminal", "Janela antiga", "Quadrinhos", "Rosa doce", "Ouro", "Contorno" };
        static Color K(string s) { return Tema.Cor(s); }
        static Brush Dg(double ang, params string[] c) { LinearGradientBrush b = new LinearGradientBrush(); double r = ang * Math.PI / 180; b.StartPoint = new Point(.5 - Math.Cos(r) / 2, .5 - Math.Sin(r) / 2); b.EndPoint = new Point(.5 + Math.Cos(r) / 2, .5 + Math.Sin(r) / 2); for (int i = 0; i < c.Length; i++) b.GradientStops.Add(new GradientStop(K(c[i]), i / (double)(c.Length - 1))); return b; }
        Traje De(Brush f, string tinta, string fraca, string ac, string noAc) { Fundo = f; Tinta = K(tinta); Fraca = K(fraca); Ac = K(ac); NoAc = K(noAc); Botao = Color.FromArgb(38, Tinta.R, Tinta.G, Tinta.B); return this; }
        public static Traje Novo(int t)
        {
            Traje j = new Traje(); j.Fundo = Tema.B(Tema.Fundo); j.Tinta = Tema.Tinta; j.Fraca = Tema.Fraca; j.Ac = Tema.Ac; j.NoAc = Tema.On; j.Botao = Tema.Alto; j.Borda = Tema.B(Tema.Alto);
            switch (t)
            {
                case 1: j.De(Dg(60, "#2b3346", "#1a1f2c"), "#ffffff", "#c9d2e6", "#9cc2ff", "#10203a"); j.Borda = new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)); j.Raio = new CornerRadius(22); break;
                case 2: j.Forma = 1; j.Raio = new CornerRadius(34); break;
                case 3: j.De(Tema.B(K("#0a0b14")), "#f4f6ff", "#9aa3c7", "#00f0ff", "#00181a"); j.Borda = Dg(20, "#00f0ff", "#ff2bd6"); j.Grossura = 2; j.Raio = new CornerRadius(14); break;
                case 4: j.Forma = 3; j.Raio = new CornerRadius(12); break;
                case 5: j.De(Dg(35, "#5b3df5", "#b43cf0", "#f0508c"), "#ffffff", "#f0dcff", "#ffffff", "#7a2fe0"); j.Borda = null; break;
                case 6: j.De(Dg(25, "#0b3b4a", "#12695f", "#3c4fa8"), "#f0fffb", "#bfe6df", "#7dffd6", "#06322a"); j.Borda = null; j.Raio = new CornerRadius(24); break;
                case 7: j.De(Dg(90, "#7a2348", "#c8473f", "#f08a3c"), "#fff8f0", "#ffdcc4", "#ffd98a", "#5c1e10"); j.Borda = null; break;
                case 8: j.De(Dg(90, "#0a2a5e", "#0f5f94"), "#f2faff", "#b4d8f0", "#6fe0ff", "#062a40"); j.Borda = Tema.B(K("#2f86bd")); break;
                case 9: j.De(Tema.B(K("#0b0d12")), "#f2f4f8", "#8f97a8", "#8ea6ff", "#0b0d12"); j.Borda = Tema.B(K("#20242e")); break;
                case 10: j.De(Tema.B(K("#ffffff")), "#1a1d24", "#5c6370", "#2f6fed", "#ffffff"); j.Borda = Tema.B(K("#dfe3ea")); break;
                case 11: j.De(Dg(90, "#fff3a8", "#ffe678"), "#3a3212", "#6e6230", "#b07a00", "#fffbe6"); j.Borda = null; j.Raio = new CornerRadius(2, 2, 22, 2); j.Fonte = "Segoe Print"; break;
                case 12: j.De(Tema.B(K("#07100a")), "#7dff9a", "#4ea865", "#7dff9a", "#07100a"); j.Borda = Tema.B(K("#1f5a30")); j.Raio = new CornerRadius(4); j.Fonte = "Consolas"; j.Forma = 4; break;
                case 13: j.De(Tema.B(K("#c6c6c6")), "#000000", "#333333", "#0a246a", "#ffffff"); j.Borda = Tema.B(K("#5a5a5a")); j.Raio = new CornerRadius(0); j.Fonte = "Tahoma"; j.Forma = 2; j.Botao = K("#dcdcdc"); break;
                case 14: j.De(Tema.B(K("#fffdf5")), "#111111", "#444444", "#ff3b30", "#ffffff"); j.Borda = Tema.B(K("#111111")); j.Grossura = 3; j.Raio = new CornerRadius(20, 20, 20, 3); j.Fonte = "Comic Sans MS"; break;
                case 15: j.De(Dg(45, "#ffe3ee", "#ffc6dd"), "#5a1f3a", "#8f4a6b", "#e0508c", "#ffffff"); j.Borda = Tema.B(K("#ffffff")); j.Grossura = 2; j.Raio = new CornerRadius(26); break;
                case 16: j.De(Dg(35, "#1a1509", "#2e2410"), "#fff4d6", "#cdb98a", "#e8bf5a", "#241a04"); j.Borda = Dg(20, "#f3d98c", "#94702a", "#f3d98c"); j.Grossura = 1.5; j.Raio = new CornerRadius(10); break;
                case 17: j.Borda = Tema.B(Tema.Ac); j.Grossura = 2; j.Raio = new CornerRadius(16); break;
            }
            return j;
        }
        Brush Com(Brush b, int opac) { if (b == null) return null; Brush c = b.Clone(); c.Opacity = Math.Max(.01, opac / 100.0); c.Freeze(); return c; }
        static Dictionary<string, FontFamily> fontes = new Dictionary<string, FontFamily>();
        FontFamily Letra { get { if (Fonte == null) return Tema.Fonte; FontFamily f; if (!fontes.TryGetValue(Fonte, out f)) fontes[Fonte] = f = new FontFamily(Fonte + ", Segoe UI"); return f; } }

        // O cartao inteiro. "linha" recebe a risca do tempo, ou null
        public Border Cartao(Aviso a, AvisoConf c, Action fechar, Action<string, bool> usar, out FrameworkElement linha)
        {
            Border b = new Border(); b.Width = 372; b.MinHeight = 64; b.CornerRadius = Raio; b.Background = Com(Fundo, c.Opac); b.BorderBrush = Com(Borda, Math.Max(c.Opac, 35)); b.BorderThickness = new Thickness(Borda == null ? 0 : Grossura); b.Cursor = Cursors.Hand; b.SnapsToDevicePixels = true; TextBlock.SetForeground(b, Tema.B(Tinta)); System.Windows.Documents.TextElement.SetFontFamily(b, Letra);
            Grid tudo = new Grid(); b.Child = tudo; DockPanel d = new DockPanel(); d.Margin = Forma == 1 ? new Thickness(14, 11, 20, 12) : Forma == 3 ? new Thickness(20, 12, 14, 14) : new Thickness(15, 12, 14, 14); linha = null;
            if (Forma == 3) { Border f = new Border(); f.Width = 6; f.HorizontalAlignment = HorizontalAlignment.Left; f.Background = Tema.B(Ac); f.CornerRadius = new CornerRadius(Raio.TopLeft, 0, 0, Raio.BottomLeft); tudo.Children.Add(f); }
            Border x = Xis(fechar); if (Forma == 2)
            {
                StackPanel pe = new StackPanel(); DockPanel cab = new DockPanel(); cab.Background = Com(Dg(0, "#0a246a", "#a6caf0"), Math.Max(60, c.Opac)); cab.Margin = new Thickness(2, 2, 2, 0); DockPanel.SetDock(x, Dock.Right); x.Background = Tema.B(K("#c6c6c6")); ((TextBlock)x.Child).Foreground = Brushes.Black; x.CornerRadius = new CornerRadius(0); x.Width = x.Height = 18; x.Margin = new Thickness(2); cab.Children.Add(x); TextBlock n = T(a.Nome ?? "", 13, Colors.White, true); n.Margin = new Thickness(7, 2, 0, 3); n.TextWrapping = TextWrapping.NoWrap; cab.Children.Add(n); pe.Children.Add(cab); pe.Children.Add(d); tudo.Children.Add(pe);
            }
            else tudo.Children.Add(d);
            Border ic = new Border(); double lado = Forma == 4 ? 20 : Forma == 1 ? 44 : 38; ic.Width = ic.Height = lado; ic.Margin = new Thickness(0, 2, 13, 0); ic.VerticalAlignment = Forma == 1 ? VerticalAlignment.Center : VerticalAlignment.Top; ic.CornerRadius = new CornerRadius(Forma == 1 ? 22 : Raio.TopLeft == 0 ? 0 : 10); DockPanel.SetDock(ic, Dock.Left); d.Children.Add(ic); Icone(ic, a, !c.SemImagem);
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; if (Forma != 2) { DockPanel alto = new DockPanel(); DockPanel.SetDock(x, Dock.Right); alto.Children.Add(x); TextBlock n = T((Forma == 4 ? "> " : "") + (a.Nome ?? "") + (c.SemHora ? "" : "  ·  " + a.Hora.ToString("HH:mm")), 12.5, Fraca, false); n.TextWrapping = TextWrapping.NoWrap; n.VerticalAlignment = VerticalAlignment.Center; alto.Children.Add(n); s.Children.Add(alto); }
            TextBlock t = T(a.Titulo ?? "", 15.5, Tinta, true); t.MaxHeight = 44; t.Margin = new Thickness(0, 1, 0, 0); s.Children.Add(t); if (!string.IsNullOrEmpty(a.Texto)) { TextBlock m = T(a.Texto, 14, Fraca, false); m.MaxHeight = 78; m.Margin = new Thickness(0, 2, 0, 0); s.Children.Add(m); }
            if (a.Botoes.Count > 0) { WrapPanel w = new WrapPanel(); w.Margin = new Thickness(0, 9, 0, 0); foreach (string[] q in a.Botoes) { string[] z = q; Border bt = new Border(); bt.CornerRadius = new CornerRadius(Raio.TopLeft == 0 ? 0 : Math.Min(11, Raio.TopLeft)); bt.Background = Tema.B(Botao); bt.Padding = new Thickness(13, 6, 13, 7); bt.Margin = new Thickness(0, 0, 7, 0); bt.Child = T(z[0], 13.5, Tinta, true); bt.MouseEnter += delegate { bt.Background = Tema.B(Ac); ((TextBlock)bt.Child).Foreground = Tema.B(NoAc); }; bt.MouseLeave += delegate { bt.Background = Tema.B(Botao); ((TextBlock)bt.Child).Foreground = Tema.B(Tinta); }; bt.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; usar(z[1], z[2] == "1"); }; w.Children.Add(bt); } s.Children.Add(w); }
            d.Children.Add(s); if (!c.SemLinha) { Border l = new Border(); l.Height = 3; l.CornerRadius = new CornerRadius(1.5); l.Background = Tema.B(Ac); l.VerticalAlignment = VerticalAlignment.Bottom; l.HorizontalAlignment = HorizontalAlignment.Stretch; double r = Math.Max(4, Math.Max(Raio.BottomLeft, Raio.BottomRight)); l.Margin = new Thickness(r, 0, r, 3); l.RenderTransform = new ScaleTransform(1, 1); l.RenderTransformOrigin = new Point(0, .5); tudo.Children.Add(l); linha = l; }
            b.MouseLeftButtonUp += delegate { usar(a.Abrir, a.Endereco); }; b.MouseDown += delegate(object o, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Middle) fechar(); }; return b;
        }
        static TextBlock T(string s, double t, Color c, bool forte) { TextBlock b = Ui.Texto(s, t, c, forte); b.TextTrimming = TextTrimming.CharacterEllipsis; return b; }
        Border Xis(Action a) { Border b = new Border(); b.Width = b.Height = 22; b.CornerRadius = new CornerRadius(11); b.Background = Brushes.Transparent; TextBlock t = T("✕", 11, Fraca, false); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; b.Child = t; b.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { e.Handled = true; a(); }; System.Windows.Automation.AutomationProperties.SetName(b, "Dispensar"); return b; }
        void Icone(Border b, Aviso a, bool imagem)
        {
            Action<BitmapSource, bool> por = delegate(BitmapSource s, bool foto) { if (foto) { ImageBrush i = new ImageBrush(s); i.Stretch = Stretch.UniformToFill; b.Background = i; b.Child = null; } else { Image g = new Image(); g.Source = s; g.Stretch = Stretch.Uniform; g.Margin = new Thickness(2); b.Child = g; } };
            if (a.Id == 0) { b.Child = Icones.Logo(Tema.C.Logo, b.Width - 6); return; } if (imagem && a.Imagem != null) try { BitmapImage m = new BitmapImage(); m.BeginInit(); m.CacheOption = BitmapCacheOption.OnLoad; m.DecodePixelWidth = 96; m.UriSource = new Uri(a.Imagem); m.EndInit(); m.Freeze(); por(m, true); return; } catch (Exception) { }
            FrameworkElement v = Icones.Traco("sino", b.Width - 12); b.Child = v; if (!string.IsNullOrEmpty(a.App)) Apps.Icone(a.App, false, null, delegate(BitmapSource s) { b.Dispatcher.BeginInvoke(new Action(delegate { por(s, false); })); });
        }
    }

    // A janela que segura os cartoes. So existe enquanto ha algum
    public class Pilha : Window
    {
        class Item { public Aviso A; public Border B; public FrameworkElement Fora, Linha; public DispatcherTimer Fim; public bool Saindo; public double Falta; public DateTime Desde; }
        readonly List<Item> itens = new List<Item>(); readonly StackPanel lista = new StackPanel(); IntPtr hwnd; bool fechada;
        public Pilha()
        {
            Title = "Notificações da barra"; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; UseLayoutRounding = true; SizeToContent = SizeToContent.WidthAndHeight; WindowStartupLocation = WindowStartupLocation.Manual; Left = Top = -4000; Content = lista; hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); Nat.Estilo(hwnd, Nat.TOOLWINDOW | Nat.NOACTIVATE);
            SizeChanged += delegate { Lugar(); }; Closed += delegate { fechada = true; foreach (Item i in itens) i.Fim.Stop(); itens.Clear(); };
        }
        static AvisoConf C { get { return Tema.C.Avisos; } } static bool Embaixo { get { return C.Canto >= 3; } }
        void Lugar() { Rect a = SystemParameters.WorkArea; int c = C.Canto % 3; double w = ActualWidth, h = ActualHeight; Left = c == 0 ? a.Left : c == 1 ? a.Left + (a.Width - w) / 2 : a.Right - w; Top = Embaixo ? a.Bottom - h : a.Top; }
        public void Limpar() { foreach (Item i in new List<Item>(itens)) { i.Fim.Stop(); lista.Children.Remove(i.Fora); } itens.Clear(); }
        public void Por(Aviso a)
        {
            if (fechada) return; double k = C.Tamanho / 100.0; Item i = new Item(); i.A = a; FrameworkElement linha; i.B = Traje.Novo(C.Tema).Cartao(a, C, delegate { Avisos.Tirar(a.Id); Sair(i); }, delegate(string arg, bool e) { Sair(i); Avisos.Atender1(a, arg, e); }, out linha); i.Linha = linha; Grid f = new Grid(); f.LayoutTransform = new ScaleTransform(k, k); f.Margin = new Thickness(14, 6, 14, 6); f.Children.Add(i.B); i.Fora = f; itens.Add(i);
            if (Embaixo) lista.Children.Add(f); else lista.Children.Insert(0, f); int vivos = itens.FindAll(delegate(Item x) { return !x.Saindo; }).Count; foreach (Item x in new List<Item>(itens)) { if (vivos <= C.Maximo) break; if (!x.Saindo) { Sair(x); vivos--; } }
            i.Fim = new DispatcherTimer(); i.Fim.Tick += delegate { Sair(i); }; i.Falta = C.Segundos + Math.Min(4, ((a.Texto ?? "").Length + (a.Titulo ?? "").Length) / 60.0); i.B.MouseEnter += delegate { Pausar(i, true); }; i.B.MouseLeave += delegate { Pausar(i, false); };
            if (!IsVisible) Show(); Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Lugar(); Entrar(i.B); Pausar(i, false);
        }
        // Com o mouse em cima, o tempo para
        void Pausar(Item i, bool sim)
        {
            if (i.Saindo) return; ScaleTransform s = i.Linha == null ? null : (ScaleTransform)i.Linha.RenderTransform; if (sim) { i.Fim.Stop(); i.Falta = Math.Max(1.5, i.Falta - (DateTime.Now - i.Desde).TotalSeconds); if (s != null) { double v = s.ScaleX; s.BeginAnimation(ScaleTransform.ScaleXProperty, null); s.ScaleX = v; } return; }
            i.Desde = DateTime.Now; i.Fim.Interval = TimeSpan.FromSeconds(i.Falta); i.Fim.Start(); if (s != null) { DoubleAnimation d = new DoubleAnimation(0, TimeSpan.FromSeconds(i.Falta)); Timeline.SetDesiredFrameRate(d, 12); s.BeginAnimation(ScaleTransform.ScaleXProperty, d); }
        }
        void Entrar(Border b)
        {
            int m = C.Entrada; if (m == 3 || Tema.Ms < 1) return; TranslateTransform t = new TranslateTransform(); ScaleTransform z = new ScaleTransform(1, 1); TransformGroup g = new TransformGroup(); g.Children.Add(z); g.Children.Add(t); b.RenderTransform = g; b.RenderTransformOrigin = new Point(.5, .5); b.Opacity = 0; Anim.Para(b, OpacityProperty, 1, .5, true, null);
            if (m == 0) { int c = C.Canto % 3; if (c == 1) { t.Y = Embaixo ? 60 : -60; Anim.Para(t, TranslateTransform.YProperty, 0, .8, false, null); } else { t.X = c == 0 ? -120 : 120; Anim.Para(t, TranslateTransform.XProperty, 0, .8, false, null); } } else if (m == 2) { z.ScaleX = z.ScaleY = .7; Anim.Para(z, ScaleTransform.ScaleXProperty, 1, .8, false, null); Anim.Para(z, ScaleTransform.ScaleYProperty, 1, .8, false, null); }
        }
        void Sair(Item i) { if (i.Saindo) return; i.Saindo = true; if (i.Fim != null) i.Fim.Stop(); i.B.IsHitTestVisible = false; Anim.Para(i.B, OpacityProperty, 0, .4, true, delegate { lista.Children.Remove(i.Fora); itens.Remove(i); if (itens.Count == 0 && !fechada) { Hide(); Left = Top = -4000; } }); }
    }

    public partial class Central
    {
        public const int NOTIFICACOES = 30;
        void PaginaNotificacoes()
        {
            AvisoConf c = Tema.C.Avisos; StackPanel s = Cartao("Notificações"); Chave(s, "Mostrar as notificações no visual da barra", c.Ligado, delegate(bool v) { c.Ligado = v; Tema.C.Salvar(); Avisos.Mudar(); Montar(true); });
            if (!Entrada.Edicao10) { Aviso(s, "Funciona no Windows 10 e no 11."); return; } if (!c.Ligado) { Aviso(s, "Desligado. As notificações aparecem como sempre, no visual do Windows."); return; }
            if (Avisos.Problema != null) { Aviso(s, Avisos.Problema); Acao(s, "gear", "Abrir essa parte do Windows", delegate { Apps.Uri("ms-settings:privacy-notifications"); }); Acao(s, "redo", "Tentar de novo", delegate { Avisos.Mudar(); Montar(true); }); }
            Acao(s, "sino", "Ver um exemplo", Avisos.Teste); Nota(s, "O quadrinho do Windows sai do canto e o da barra aparece no lugar. As notificações continuam guardadas na central do Windows, e o modo Não incomodar dele continua valendo.");
            Action muda = delegate { Tema.C.Salvar(); Avisos.Teste(); Montar(true); };
            s = Cartao("Visual"); WrapPanel w = new WrapPanel(); s.Children.Add(w); for (int i = 0; i < Traje.Nomes.Length; i++) { int k = i; Traje j = Traje.Novo(i); StackPanel q = new StackPanel(); Border m = new Border(); m.Width = 118; m.Height = 46; m.CornerRadius = new CornerRadius(Math.Min(16, j.Raio.TopLeft), Math.Min(16, j.Raio.TopRight), Math.Min(16, j.Raio.BottomRight), Math.Min(16, j.Raio.BottomLeft)); m.Background = j.Fundo; m.BorderBrush = j.Borda; m.BorderThickness = new Thickness(j.Borda == null ? 0 : j.Grossura); StackPanel r = new StackPanel(); r.Margin = new Thickness(12, 11, 12, 0); foreach (double x in new[] { 52.0, 78 }) { Border l = new Border(); l.Height = 6; l.Width = x; l.CornerRadius = new CornerRadius(3); l.HorizontalAlignment = HorizontalAlignment.Left; l.Margin = new Thickness(0, 0, 0, 6); l.Background = Tema.B(x < 60 ? j.Ac : j.Tinta); r.Children.Add(l); } m.Child = r; q.Children.Add(m); TextBlock n = Ui.Rotulo(Traje.Nomes[i], 13); n.HorizontalAlignment = HorizontalAlignment.Center; n.Margin = new Thickness(0, 6, 0, 0); q.Children.Add(n); q.VerticalAlignment = VerticalAlignment.Center; q.HorizontalAlignment = HorizontalAlignment.Center; Botao b = new Botao(q, null, delegate { c.Tema = k; muda(); }); b.Width = 138; b.Height = 88; b.Margin = new Thickness(0, 0, 6, 6); b.CornerRadius = new CornerRadius(14); if (c.Tema == i) b.Fundo(Tema.Alto); w.Children.Add(b); }
            Medida(s, "Opacidade", 20, 100, 1, c.Opac, "%", delegate(double v) { c.Opac = (int)v; }, Avisos.Teste); Medida(s, "Tamanho", 70, 150, 5, c.Tamanho, "%", delegate(double v) { c.Tamanho = (int)v; }, Avisos.Teste);
            Chave(s, "Mostrar a hora", !c.SemHora, delegate(bool v) { c.SemHora = !v; Tema.C.Salvar(); }); Chave(s, "Mostrar fotos e imagens", !c.SemImagem, delegate(bool v) { c.SemImagem = !v; Tema.C.Salvar(); }); Chave(s, "Risquinho do tempo que falta", !c.SemLinha, delegate(bool v) { c.SemLinha = !v; Tema.C.Salvar(); });
            s = Cartao("Lugar e tempo"); Opcoes(s, new[] { "Em cima, à esquerda", "Em cima, no meio", "Em cima, à direita", "Embaixo, à esquerda", "Embaixo, no meio", "Embaixo, à direita" }, c.Canto, delegate(int i) { c.Canto = i; muda(); });
            Medida(s, "Tempo na tela", 2, 30, 1, c.Segundos, " segundos", delegate(double v) { c.Segundos = (int)v; }, null); Medida(s, "Quantas ao mesmo tempo", 1, 6, 1, c.Maximo, "", delegate(double v) { c.Maximo = (int)v; }, null); Titulo(s, "Como ela entra"); Opcoes(s, new[] { "Deslizando", "Surgindo", "Crescendo", "Sem animação" }, c.Entrada, delegate(int i) { c.Entrada = i; muda(); });
            s = Cartao("Som"); Chave(s, "Sem som", c.Mudo, delegate(bool v) { c.Mudo = v; Tema.C.Salvar(); if (v) SonsDeAviso.Parar(); Montar(true); });
            if (!c.Mudo)
            {
                Action ouvir = delegate { SonsDeAviso.Tocar(c.Som, c.SomMeu, c.Volume); }; Medida(s, "Volume", 0, 100, 1, c.Volume, "%", delegate(double v) { c.Volume = (int)v; }, ouvir); Opcoes(s, SonsDeAviso.Nomes, Array.IndexOf(SonsDeAviso.Ids, c.Som), delegate(int i) { c.Som = SonsDeAviso.Ids[i]; Tema.C.Salvar(); ouvir(); Montar(true); });
                Acao(s, "music", c.Som == SonsDeAviso.MEU ? "Som meu: " + Path.GetFileName(c.SomMeu ?? "") : "Usar um som meu (.wav)", delegate { OpenFileDialog d = new OpenFileDialog(); d.Title = "Som das notificações"; d.Filter = "Som (*.wav)|*.wav"; if (d.ShowDialog(this) != true) return; byte[] b = null; try { if (new FileInfo(d.FileName).Length <= 12000000) b = SonsDeAviso.Ler(File.ReadAllBytes(d.FileName), 1); } catch (Exception) { } if (b == null) { MessageBox.Show(this, "Não consegui usar esse arquivo. Escolha um .wav comum, de até 12 MB.", "Som das notificações"); return; } c.Som = SonsDeAviso.MEU; c.SomMeu = d.FileName; Tema.C.Salvar(); ouvir(); Montar(true); }); Nota(s, "O som do Windows fica calado enquanto isto estiver ligado, para não tocarem dois juntos, e volta como estava se você desligar. \"Do Windows\" toca o som escolhido no Windows, no volume daqui. Um aplicativo que toca o próprio som, como o Discord, continua tocando o dele.");
            }
            s = Cartao("Respostas e chamadas"); Chave(s, "Deixar com o Windows as que pedem resposta", !c.Responder, delegate(bool v) { c.Responder = !v; Tema.C.Salvar(); }); Nota(s, "Alarmes, chamadas e mensagens com campo para escrever precisam do quadrinho do Windows para funcionar por inteiro. Desligando, elas aparecem no visual da barra, mas sem o campo de resposta.");
            if (c.Apps.Count > 0) { s = Cartao("Por aplicativo"); Aviso(s, "Clique para trocar entre normal, sem som e no visual do Windows."); string[] modos = { "Normal", "Sem som", "Do Windows" }; foreach (AppAviso x in c.Apps) { AppAviso a = x; DockPanel d = new DockPanel(); d.Margin = new Thickness(12, 0, 12, 0); TextBlock m = Ui.Rotulo(modos[Math.Max(0, Math.Min(2, a.Modo))], 14); DockPanel.SetDock(m, Dock.Right); d.Children.Add(m); d.Children.Add(Ui.Rotulo(a.Nome ?? a.Id, 15)); Botao b = new Botao(d, null, null); b.Clique = delegate { a.Modo = (a.Modo + 1) % 3; m.Text = modos[a.Modo]; Tema.C.Salvar(); }; b.Height = 38; s.Children.Add(b); } }
        }
    }
}
