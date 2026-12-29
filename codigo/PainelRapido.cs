// Painel rapido: aparece quando o mouse encosta na borda escolhida e some quando ele sai.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace BarraLateral
{
    // Faixa invisivel de 2 pixels na borda da tela. O Windows avisa quando o mouse passa: nao ha verificacao constante.
    public class Gatilho
    {
        delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WNDCLASS { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icone, cursor, fundo; public string menu, nome; }
        [StructLayout(LayoutKind.Explicit, Size = 40)] struct RATO { [FieldOffset(0)] public uint tipo; [FieldOffset(20)] public uint flags; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WNDCLASS c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte alfa, uint f);
        [DllImport("user32.dll", EntryPoint = "SendInput")] static extern uint Enviar(uint n, RATO[] p, int t);
        [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr i, IntPtr n);
        [DllImport("user32.dll")] static extern int GetMessageTime(); [DllImport("user32.dll")] static extern uint GetMessagePos();
        int entrou, menor, maior; bool usado; public bool Deitado = true; // arrasto pela borda
        bool visto; static WndProc guarda; static Gatilho eu; IntPtr h; readonly Action abrir; readonly DispatcherTimer espera = new DispatcherTimer(), volta = new DispatcherTimer(); RECT r;
        public Action Perto; public static Action Moveu; public Gatilho(Action a) { abrir = a; eu = this; espera.Tick += delegate { espera.Stop(); POINT p; NatJ.GetCursorPos(out p); if (p.X >= r.Left - 1 && p.X <= r.Right && p.Y >= r.Top - 1 && p.Y <= r.Bottom) abrir(); }; volta.Interval = TimeSpan.FromMilliseconds(500); volta.Tick += delegate { volta.Stop(); if (visto) ShowWindow(h, 8); }; }
        static IntPtr Proc(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            if (m == 0x200 && Moveu != null) Moveu(); if (m == 0x200 && eu.Perto != null) eu.Perto();
            if (m == 0x200 && Tema.C.TopoArrasto) { eu.Seguir(); return IntPtr.Zero; }
            if (m == 0x200 && !eu.espera.IsEnabled) { eu.espera.Interval = TimeSpan.FromMilliseconds(Math.Max(30, Tema.C.TopoEspera)); eu.espera.Start(); }
            else if (m == 0x21) return new IntPtr(3);
            else if (m == 0x201 || m == 0x204) { eu.espera.Stop(); ShowWindow(h, 0); eu.volta.Start(); RATO[] c = new RATO[1]; c[0].tipo = 0; c[0].flags = m == 0x201 ? 2u : 8u; Enviar(1, c, 40); return IntPtr.Zero; } // o clique vai para a janela de baixo
            return DefWindowProc(h, m, w, l);
        }
        // Abre quando o mouse vem deslizando pela borda, da esquerda ou da direita, e chega ao centro. So encostar no centro nao abre.
        void Seguir()
        {
            uint onde = GetMessagePos(); int v = Deitado ? (short)(onde & 0xFFFF) : (short)(onde >> 16), agora = GetMessageTime(), tam = Deitado ? r.Right - r.Left : r.Bottom - r.Top, meio = Deitado ? (r.Left + r.Right) / 2 : (r.Top + r.Bottom) / 2, dist = (int)(tam * Aj.N("topo.arrasto") / 100 / 2);
            if (unchecked(agora - entrou) > 450) { menor = maior = v; usado = false; } entrou = agora; menor = Math.Min(menor, v); maior = Math.Max(maior, v); if (usado) return;
            if (meio - menor >= dist && v >= meio - tam / 100 || maior - meio >= dist && v <= meio + tam / 100) { usado = true; abrir(); }
        }
        public void Por(RECT onde, bool ver)
        {
            r = onde; visto = ver; if (!ver) { espera.Stop(); volta.Stop(); if (h != IntPtr.Zero) ShowWindow(h, 0); return; }
            if (h == IntPtr.Zero) { if (guarda == null) { guarda = Proc; WNDCLASS c = new WNDCLASS(); c.proc = guarda; c.nome = "BarraLateralGatilho"; c.cursor = LoadCursor(IntPtr.Zero, new IntPtr(32512)); RegisterClass(ref c); } h = CreateWindowEx(0x80000 | 0x80 | 0x08000000 | 0x8, "BarraLateralGatilho", "", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); SetLayeredWindowAttributes(h, 0, 1, 2); }
            Nat.SetWindowPos(h, new IntPtr(-1), r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, 0x10 | 0x40);
        }
        public void Fechar() { if (h != IntPtr.Zero) DestroyWindow(h); h = IntPtr.Zero; }
    }

    public class Topo : Window
    {
        const double W = 860, H = 474; static readonly string[] ABAS = { "Painel", "Mídia", "Desempenho", "Clima", "Notícias" }, ICO = { "dash", "music", "pulso", "nuvem", "jornal" };
        readonly Barra barra; readonly double dpi; readonly IntPtr hwnd; readonly Border casca = new Border(); readonly Grid tudo = new Grid(); System.Windows.Shapes.Path e1, e2; readonly Cortina cortina; int px, py; readonly Gatilho gatilho; readonly DispatcherTimer seg = new DispatcherTimer(), fecha = new DispatcherTimer(); readonly Maquina pc = new Maquina(); readonly Medida medida = new Medida(); Musica musica = new Musica();
        bool aberto, montado; static int aba; Grid miolo; Border linha; readonly List<Botao> bAbas = new List<Botao>(); readonly List<IDanca> dancas = new List<IDanca>(); Action<Musica> aoMusica; Action aoSegundo, aoClima, aoNoticia; EventHandler quadro; double somVivo; Paleta cores; int fundo; static bool enfeitado;
        // Tudo o que cria ou pinta algo do painel passa por aqui, para sair com as cores dele
        void Vestido(Action a) { Tema.Vestir(cores, a); }

        public Topo(Barra b, double d)
        {
            barra = b; dpi = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; Content = tudo; tudo.Children.Add(casca); cortina = new Cortina(casca); cortina.Passo = delegate(double k) { if (e1 != null) { double v = k * (Tema.C.BordaTopo >= 2 ? W : H) * Esc; Encaixe.Crescer(e1, v); Encaixe.Crescer(e2, v); } }; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; UseLayoutRounding = true; Title = "Painel rápido"; Width = W; Height = H; Left = 0; Top = 0; FontFamily = Tema.Fonte;
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); Nat.Estilo(hwnd, Nat.TOOLWINDOW | Nat.NOACTIVATE); HwndSource.FromHwnd(hwnd).AddHook(Msg); cortina.Ligar("painel rapido", this, hwnd, false, delegate { return miolo; }); gatilho = new Gatilho(delegate { Abrir(); }); gatilho.Perto = Perto;
            seg.Interval = TimeSpan.FromSeconds(1); seg.Tick += delegate { if (aoSegundo != null) { pc.Ler(); Vestido(aoSegundo); } }; fecha.Interval = TimeSpan.FromMilliseconds(380); fecha.Tick += delegate { if (Fixo) { POINT p; NatJ.GetCursorPos(out p); bool clicou = NatJ.GetAsyncKeyState(1) != 0 | NatJ.GetAsyncKeyState(2) != 0; if (clicou && !Dentro() && !barra.Embaixo(p)) Fechar(); return; } fecha.Stop(); if (!Dentro()) Fechar(); }; Sair = delegate { Dispatcher.BeginInvoke(new Action(Fechar)); }; MouseLeave += delegate { if (Fixo) return; fecha.Stop(); fecha.Start(); }; MouseEnter += delegate { Soltar(); fecha.Stop(); };
        }
        IntPtr Msg(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x21) { ok = true; return new IntPtr(3); } return IntPtr.Zero; }
        public bool Aberto { get { return aberto; } }
        int Px(double v) { return (int)Math.Round(v * dpi); }
        static double Esc { get { return Aj.N("topo.escala") / 100; } }

        // ---------- Posicao ----------
        void Onde(out int x, out int y, out RECT faixa)
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); RECT a = mi.rcWork, t = mi.rcMonitor; int w = Px(W * Esc), h = Px(H * Esc), e = Tema.C.Moldura ? Math.Max(2, Px(Aj.N("borda.esp"))) : 2; double p = Math.Max(0, Math.Min(100, Tema.C.TopoPos)) / 100.0;
            if (Tema.C.BordaTopo >= 2) { y = a.Top + (int)((a.Bottom - a.Top - h) * p); bool esq = Tema.C.BordaTopo == 2; x = esq ? a.Left : a.Right - w; int m = h / 5; if (Tema.C.TopoArrasto) m = -Math.Min(y - a.Top, a.Bottom - y - h); gatilho.Deitado = false; faixa.Left = esq ? t.Left : t.Right - e; faixa.Right = faixa.Left + e; faixa.Top = y + m; faixa.Bottom = y + h - m; }
            else { bool cima = Tema.C.BordaTopo == 0; x = a.Left + (int)((a.Right - a.Left - w) * p); y = cima ? a.Top : a.Bottom - h; int m = w / 5; if (Tema.C.TopoArrasto) m = -Math.Min(x - a.Left, a.Right - x - w); gatilho.Deitado = true; faixa.Left = x + m; faixa.Right = x + w - m; faixa.Top = cima ? t.Top : t.Bottom - e; faixa.Bottom = faixa.Top + e; }
        }
        public void Ajustar(bool telaCheia) { int x, y; RECT f; Onde(out x, out y, out f); gatilho.Por(f, Tema.C.TopoLigado && !telaCheia); if (telaCheia || !Tema.C.TopoLigado) Fechar(); }
        bool Dentro() { POINT p; NatJ.GetCursorPos(out p); int g = Px(10); int m = Tema.C.Moldura ? Px(Aj.N("borda.esp") + Aj.N("borda.alt")) : g; return p.X >= px - m && p.X <= px + Px(W * Esc) + m && p.Y >= py - m && p.Y <= py + Px(H * Esc) + m; }

        // Fechado, so e remontado quando o mouse chega na borda dele, um instante antes de abrir
        public void Retemar() { montado = false; if (aberto) { Montar(); casca.Background = Base; if (e1 != null) e1.Fill = e2.Fill = casca.Background; } else Esvaziar(); }
        Brush Base { get { return Tema.B(Tema.Vidrar(cores != null ? cores.Fundo : Tema.Fundo, Tema.C.OpacPaineis)); } }
        public void Esvaziar() { if (aberto || IsVisible) return; montado = false; casca.Child = null; miolo = null; dancas.Clear(); bAbas.Clear(); aoMusica = null; aoSegundo = aoClima = aoNoticia = null; }
        void Perto() { if (!montado && !aberto) Montar(); }
        public void Aquecer() { if (aberto || IsVisible) return; if (!montado) Montar(); cortina.Dy = -H * 3; cortina.Por(0); Left = -4000; Show(); Hide(); }
        // Aberto pela tecla ou pelo botao, ele fica ate a pessoa clicar fora, apertar Esc, ou entrar com o mouse e sair
        public static volatile bool Fixo; public static Action Sair;
        void Soltar() { if (!Fixo) return; Fixo = false; fecha.Interval = TimeSpan.FromMilliseconds(380); }
        public void Abrir() { Abrir(false); }
        public void Abrir(bool fica)
        {
            if (aberto && !NatJ.IsIconic(hwnd) || TelaLogin.Fechada) return; Fluidez.Erguer(hwnd); Fixo = fica; if (fica) { NatJ.GetAsyncKeyState(1); NatJ.GetAsyncKeyState(2); } fecha.Interval = TimeSpan.FromMilliseconds(fica ? 60 : 380); Medidor.Pediu("painel rapido"); aberto = true; Medidor.Paineis++; if (!montado) Montar(); int x, y; RECT f; Onde(out x, out y, out f); px = x; py = y; double w = W * Esc, h = H * Esc, r = 24 * Esc, sob = 40; int b = Tema.C.BordaTopo; bool esq = Tema.C.BordaTopo == 2;
            double er = Encaixe.R; Width = b >= 2 ? w : w + er * 2; Height = b >= 2 ? h + er * 2 : h; Left = x / dpi - (b >= 2 ? 0 : er); Top = y / dpi - (b >= 2 ? er : 0); casca.Background = Base; casca.CornerRadius = b == 0 ? new CornerRadius(0, 0, r, r) : b == 1 ? new CornerRadius(r, r, 0, 0) : esq ? new CornerRadius(0, r, r, 0) : new CornerRadius(r, 0, 0, r);
            casca.Margin = b == 0 ? new Thickness(er, -sob, er, 0) : b == 1 ? new Thickness(er, 0, er, -sob) : esq ? new Thickness(-sob, er, 0, er) : new Thickness(0, er, -sob, er);
            if (e1 != null) { tudo.Children.Remove(e1); tudo.Children.Remove(e2); } if (b >= 2) { e1 = Encaixe.Novo(!esq, true); e2 = Encaixe.Novo(!esq, false); e1.HorizontalAlignment = e2.HorizontalAlignment = esq ? HorizontalAlignment.Left : HorizontalAlignment.Right; e2.VerticalAlignment = VerticalAlignment.Bottom; } else { e1 = Encaixe.Novo(true, b == 1); e2 = Encaixe.Novo(false, b == 1); e2.HorizontalAlignment = HorizontalAlignment.Right; e1.VerticalAlignment = e2.VerticalAlignment = b == 1 ? VerticalAlignment.Bottom : VerticalAlignment.Top; } e1.Fill = e2.Fill = casca.Background; tudo.Children.Add(e1); tudo.Children.Add(e2);
             casca.Padding = b == 0 ? new Thickness(0, sob, 0, 0) : b == 1 ? new Thickness(0, 0, 0, sob) : esq ? new Thickness(sob, 0, 0, 0) : new Thickness(0, 0, sob, 0);
            cortina.Dx = b >= 2 ? (esq ? -w - 4 : w + 4) : 0; cortina.Dy = b == 0 ? -h - 4 : b == 1 ? h + 4 : 0; if (!IsVisible) { cortina.Por(0); Show(); } Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); barra.NaFrente();
            Midia.Ouvir(this, delegate(Musica m) { Dispatcher.BeginInvoke(new Action(delegate { musica = m; if (aberto && aoMusica != null) Vestido(delegate { aoMusica(m); }); Dancar(); })); }, false);
            if (aoSegundo != null) { pc.Ler(); Vestido(aoSegundo); } seg.Start(); Pedir(); cortina.Ir(1, Tema.Ms * Aj.N("mov.painel") / 100, Tema.Curva, delegate { Dancar(); if (Fixo && Dentro()) Soltar(); if (!Dentro()) fecha.Start(); }); if (Tema.C.AnimCascata && !cortina.Voa && miolo.Children.Count > 0) Anim.Cascata(miolo.Children[0] as Panel, 0);
        }
        void Pedir()
        {
            Clima.Atualizar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (aoClima != null) Vestido(aoClima); })); });
            if (aoNoticia != null) Noticias.Atualizar(delegate { Dispatcher.BeginInvoke(new Action(delegate { if (aoNoticia != null) Vestido(aoNoticia); })); });
        }
        public void Fechar()
        {
            fecha.Stop(); Soltar(); if (!aberto) return; aberto = false; seg.Stop(); Midia.Parar(this); Parar(); medida.Fechar(); cortina.Ir(0, Tema.Ms * Aj.N("mov.fechar") / 100, Tema.Suave, Hide);
        }
        public void Encerrar() { gatilho.Fechar(); seg.Stop(); Midia.Parar(this); Parar(); Close(); }

        // ---------- Danca: so roda com o painel aberto e musica tocando ----------
        void Dancar()
        {
            if (!aberto || dancas.Count == 0 || !musica.Tocando) { if (quadro != null) Parar(); return; } if (quadro != null) return; System.Diagnostics.Stopwatch t = System.Diagnostics.Stopwatch.StartNew(); double visto = -1;
            quadro = delegate(object s, EventArgs e) { double q = t.Elapsed.TotalSeconds; if (q - visto < .040) return; visto = q; double v = medida.Ler(); somVivo += (v - somVivo) * .45; foreach (IDanca d in dancas) d.Quadro(q, somVivo, true); }; CompositionTarget.Rendering += quadro;
        }
        void Parar() { if (quadro != null) CompositionTarget.Rendering -= quadro; quadro = null; foreach (IDanca d in dancas) { d.Quadro(0, 0, false); } }

        // ---------- Conteudo ----------
        static Border Cartao(UIElement c, double p) { Border b = new Border(); b.CornerRadius = new CornerRadius(20); b.Background = Tema.B(Tema.Vidrar(Tema.Pilula, enfeitado ? 74 : 100)); b.Padding = new Thickness(p); b.Child = c; return b; }
        static T Em<T>(Grid g, T e, int l, int c) where T : UIElement { Grid.SetRow(e, l); Grid.SetColumn(e, c); g.Children.Add(e); return e; }
        static Grid Grade(double[] cols, double[] lins) { Grid g = new Grid(); foreach (double c in cols) g.ColumnDefinitions.Add(new ColumnDefinition { Width = c < 0 ? new GridLength(-c, GridUnitType.Star) : new GridLength(c) }); foreach (double l in lins) g.RowDefinitions.Add(new RowDefinition { Height = l < 0 ? new GridLength(-l, GridUnitType.Star) : new GridLength(l) }); return g; }
        static TextBlock Cent(string s, double t, Color c, bool f) { TextBlock b = Ui.Texto(s, t, c, f); b.TextAlignment = TextAlignment.Center; b.HorizontalAlignment = HorizontalAlignment.Center; b.TextWrapping = TextWrapping.NoWrap; b.TextTrimming = TextTrimming.CharacterEllipsis; return b; }
        internal static FrameworkElement Tr(string n, double t, Color c) { Border b = new Border(); TextElement.SetForeground(b, Tema.B(c)); b.Child = Icones.Traco(n, t); b.HorizontalAlignment = HorizontalAlignment.Center; b.VerticalAlignment = VerticalAlignment.Center; return b; }

        void Montar() { cores = TemasDoPainel.Cores; fundo = TemasDoPainel.Fundo; Vestido(Fazer); }
        // O desenho de fundo some perto da borda da tela, para emendar com os cantinhos do encaixe
        UIElement ComFundo(UIElement g)
        {
            Brush b = TemasDoPainel.Pintar(fundo, W, H); if (b == null) return g; Grid q = new Grid(); Border e = new Border(); e.Background = b; e.IsHitTestVisible = false; e.Width = W * Esc; e.Height = H * Esc; e.HorizontalAlignment = HorizontalAlignment.Left; e.VerticalAlignment = VerticalAlignment.Top; int l = Tema.C.BordaTopo; double r = 24 * Esc; e.CornerRadius = l == 0 ? new CornerRadius(0, 0, r, r) : l == 1 ? new CornerRadius(r, r, 0, 0) : l == 2 ? new CornerRadius(0, r, r, 0) : new CornerRadius(r, 0, 0, r);
            LinearGradientBrush m = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, l >= 2 ? 0 : 90); m.GradientStops[1].Offset = .1; if (l == 1 || l == 3) { m.GradientStops[0].Offset = 1; m.GradientStops[1].Offset = .9; } e.OpacityMask = m; e.Opacity = Math.Max(30, Tema.C.OpacPaineis) / 100.0; q.Children.Add(e); q.Children.Add(g); return q;
        }
        void Fazer()
        {
            enfeitado = fundo > 0; montado = true; FontFamily = Tema.Fonte; bAbas.Clear(); Grid g = Grade(new double[] { -1 }, new double[] { 62, -1 }); g.Margin = new Thickness(16, 6, 16, 16); g.Width = W - 32; g.Height = H - 22;
            Grid cab = Grade(new double[] { -1, -1, -1, -1, -1 }, new double[] { -1 }); double lc = (W - 32) / 5;
            for (int i = 0; i < 5; i++) { int k = i; StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Icones.Traco(ICO[i], 19)); TextBlock t = Ui.Rotulo(ABAS[i], 14); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 4, 0, 0); s.Children.Add(t); Botao b = new Botao(s, null, delegate { Trocar(k); }); b.Margin = new Thickness(6, 2, 6, 6); bAbas.Add(b); Em(cab, b, 0, i); }
            Border fio = new Border(); fio.Height = 1; fio.Background = Tema.B(Tema.Alto); fio.VerticalAlignment = VerticalAlignment.Bottom; Grid.SetColumnSpan(fio, 5); cab.Children.Add(fio);
            linha = new Border(); linha.Width = 74; linha.Height = 3; linha.CornerRadius = new CornerRadius(1.5); linha.Background = Tema.B(Tema.Ac); linha.HorizontalAlignment = HorizontalAlignment.Left; linha.VerticalAlignment = VerticalAlignment.Bottom; Grid.SetColumnSpan(linha, 5); linha.RenderTransform = new TranslateTransform(lc * aba + (lc - 74) / 2, 0); cab.Children.Add(linha);
            Em(g, cab, 0, 0); miolo = new Grid(); miolo.Margin = new Thickness(0, 12, 0, 0); miolo.ClipToBounds = true; Em(g, miolo, 1, 0); g.LayoutTransform = new ScaleTransform(Esc, Esc); g.HorizontalAlignment = HorizontalAlignment.Left; g.VerticalAlignment = VerticalAlignment.Top; g.Margin = new Thickness(16 * Esc, 6 * Esc, 0, 0); casca.Child = ComFundo(g); Conteudo(0);
        }
        void Trocar(int k) { Vestido(delegate { TrocarAba(k); }); }
        void TrocarAba(int k) { if (k == aba) return; int de = aba; aba = k; double lc = (W - 32) / 5; Anim.Para((TranslateTransform)linha.RenderTransform, TranslateTransform.XProperty, lc * k + (lc - 74) / 2, .6, false, null); Conteudo(k > de ? 1 : -1); if (aoSegundo != null) { pc.Ler(); aoSegundo(); } if (aoMusica != null) aoMusica(musica); Pedir(); Dancar(); }
        void Conteudo(int lado)
        {
            Parar(); dancas.Clear(); aoMusica = null; aoSegundo = aoClima = aoNoticia = null; for (int i = 0; i < 5; i++) bAbas[i].Tom(i == aba ? Tema.Ac : Tema.Fraca);
            FrameworkElement c = aba == 0 ? AbaPainel() : aba == 1 ? AbaMidia() : aba == 2 ? AbaPc() : aba == 3 ? AbaClima() : AbaNoticias(); miolo.Children.Clear(); miolo.Children.Add(c);
            if (lado != 0) { TranslateTransform t = new TranslateTransform(lado * 40, 0); c.RenderTransform = t; c.Opacity = 0; Anim.Para(t, TranslateTransform.XProperty, 0, .6, true, null); Anim.Para(c, OpacityProperty, 1, .5, true, null); }
            if (aoMusica != null) aoMusica(musica); if (aoClima != null) aoClima(); if (aoNoticia != null) aoNoticia();
        }

        UIElement Boneco()
        {
            if (!string.IsNullOrEmpty(Tema.C.Boneco)) try { BonecoImagem b = new BonecoImagem(Tema.C.Boneco); dancas.Add(b); return b; } catch (Exception e) { Registro.Erro("boneco", e); }
            FrameworkElement c = Mascotes.Novo(Tema.C.Mascote); dancas.Add((IDanca)c); return c;
        }
        StackPanel Controles(double t, out Botao meio)
        {
            StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; s.HorizontalAlignment = HorizontalAlignment.Center;
            Botao a = new Botao(Icones.Traco("antes", t * .46), "Anterior", delegate { Mandar("TrySkipPreviousAsync"); }), p = new Botao(null, null, delegate { Mandar("TryTogglePlayPauseAsync"); }), d = new Botao(Icones.Traco("depois", t * .46), "Próxima", delegate { Mandar("TrySkipNextAsync"); });
            foreach (Botao b in new[] { a, p, d }) { b.Height = t; b.Width = t; b.CornerRadius = new CornerRadius(t / 2); b.Margin = new Thickness(3, 0, 3, 0); b.Fundo(Tema.Alto); s.Children.Add(b); } p.Width = t * 1.5; p.Ativo = true; meio = p; return s;
        }
        void Mandar(string c) { Midia.Comando(c); }
        internal static Border Capa(double t, double r, out Border alvo) { Border b = new Border(); b.Width = b.Height = t; b.CornerRadius = new CornerRadius(r); b.Background = Tema.B(Tema.Alto); b.Child = Tr("music", t * .34, Tema.Fraca); alvo = b; return b; }
        internal static void PorCapa(Border b, BitmapSource s) { if (b.Tag == (object)s) return; b.Tag = s; if (s == null) { b.Background = Tema.B(Tema.Alto); b.Child.Visibility = Visibility.Visible; } else { ImageBrush i = new ImageBrush(s); i.Stretch = Stretch.UniformToFill; b.Background = i; b.Child.Visibility = Visibility.Hidden; } }
        static string Vazio { get { return "Nada tocando"; } }

        FrameworkElement AbaPainel()
        {
            Grid g = Grade(new double[] { 252, 252, 96, -1 }, new double[] { 104, -1 }); FrameworkElement[] tudo = new FrameworkElement[6];
            // clima
            Grid cl = Grade(new double[] { 76, -1 }, new double[] { -1 }); Border ci = new Border(); TextBlock ct = Ui.Texto("", 28, Tema.Ac, true), cn = Ui.Texto("", 14, Tema.Tinta, false); StackPanel cs = new StackPanel(); cs.VerticalAlignment = VerticalAlignment.Center; cs.Children.Add(ct); cs.Children.Add(cn); Em(cl, ci, 0, 0); Em(cl, cs, 0, 1);
            aoClima = delegate { OmTudo a = Clima.Atual; if (a == null || a.current == null) { ci.Child = Tr("nuvem", 40, Tema.Fraca); ct.Text = ""; cn.Text = Clima.TemCidade ? (Clima.Erro != null ? "Sem resposta. Veja a aba Clima." : "Buscando o clima...") : "Escolha sua cidade nas configurações"; return; } ci.Child = Tr(Clima.Icone(a.current.weather_code, a.current.is_day == 1), 44, Tema.Ac); ct.Text = Math.Round(a.current.temperature_2m) + "°C"; cn.Text = Clima.Nome(a.current.weather_code); };
            Botao bc = new Botao(Cartao(cl, 14), null, delegate { if (Clima.TemCidade) Trocar(3); else { Fechar(); Central.AbrirEm(barra, Central.CONTEUDO); } }); bc.CornerRadius = new CornerRadius(20); tudo[0] = Em(g, bc, 0, 0);
            // usuario
            Grid us = Grade(new double[] { 72, -1 }, new double[] { -1 }); Border av = new Border(); av.Width = av.Height = 58; av.CornerRadius = new CornerRadius(29); av.Background = Tema.B(Tema.Ac); av.HorizontalAlignment = HorizontalAlignment.Left; string nome = Environment.UserName; TextBlock ini = Cent(nome.Length > 0 ? nome.Substring(0, 1).ToUpper() : "?", 26, Tema.On, true); ini.VerticalAlignment = VerticalAlignment.Center; av.Child = ini;
            StackPanel u2 = new StackPanel(); u2.VerticalAlignment = VerticalAlignment.Center; TextBlock un = Ui.Texto(nome, 18, Tema.Tinta, true), ul = Ui.Texto(Maquina.Ligado(), 14, Tema.Fraca, false); un.TextWrapping = TextWrapping.NoWrap; un.TextTrimming = TextTrimming.CharacterEllipsis; u2.Children.Add(un); u2.Children.Add(ul); Em(us, av, 0, 0); Em(us, u2, 0, 1); tudo[1] = Em(g, Cartao(us, 16), 0, 1); Grid.SetColumnSpan(tudo[1], 2);
            // relogio e calendario
            Grid rc = Grade(new double[] { 92, -1 }, new double[] { -1 }); StackPanel re = new StackPanel(); re.VerticalAlignment = VerticalAlignment.Center; TextBlock h = Cent("", 36, Tema.Tinta, true), m = Cent("", 36, Tema.Tinta, true), pt = Cent("•••", 16, Tema.Ac, true); re.Children.Add(h); re.Children.Add(pt); re.Children.Add(m); Border b1 = Cartao(re, 4); b1.Margin = new Thickness(0, 0, 12, 0); Em(rc, b1, 0, 0); Border b2 = Cartao(null, 14); b2.Child = Calendario(b2, new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)); Em(rc, b2, 0, 1); tudo[2] = Em(g, rc, 1, 0); Grid.SetColumnSpan(rc, 2);
            // aneis
            StackPanel an = new StackPanel(); an.VerticalAlignment = VerticalAlignment.Center; Anel[] aneis = new Anel[3]; string[] ics = { "cpu", "ram", "disco" }; Grid[] gs = new Grid[3];
            for (int i = 0; i < 3; i++) { Grid q = new Grid(); q.Width = q.Height = 66; q.Margin = new Thickness(0, 6, 0, 6); q.Background = Brushes.Transparent; aneis[i] = new Anel(6); q.Children.Add(aneis[i]); q.Children.Add(Tr(ics[i], 24, Tema.Tinta)); an.Children.Add(q); gs[i] = q; } tudo[3] = Em(g, Cartao(an, 4), 1, 2);
            // musica
            Grid mu = Grade(new double[] { -1 }, new double[] { 104, 26, 22, 48, -1 }); Border capa; Em(mu, Capa(96, 48, out capa), 0, 0); TextBlock mt = Em(mu, Cent("", 16, Tema.Tinta, true), 1, 0), ma = Em(mu, Cent("", 14, Tema.Fraca, false), 2, 0); Botao play; Em(mu, Controles(38, out play), 3, 0); FrameworkElement bo = (FrameworkElement)Boneco(); bo.Margin = new Thickness(0, 10, 0, 0); Em(mu, bo, 4, 0); tudo[4] = Em(g, Cartao(mu, 14), 0, 3); Grid.SetRowSpan(tudo[4], 2);
            aoMusica = delegate(Musica x) { mt.Text = x.Tem ? x.Titulo : Vazio; ma.Text = x.Tem ? x.Artista : ""; PorCapa(capa, x.Capa); PorPlay(play, x.Tocando); };
            aoSegundo = delegate { DateTime n = DateTime.Now; h.Text = n.ToString("HH"); m.Text = n.ToString("mm"); ul.Text = Maquina.Ligado(); double[] v = { pc.Cpu, pc.Mem, pc.Disco }; string[] nm = { "Processador", "Memória", "Disco " + pc.Unidade }; for (int i = 0; i < 3; i++) { Anim.Para(aneis[i], Anel.ValorProperty, v[i], .8, true, null); gs[i].ToolTip = nm[i] + ": " + Math.Round(v[i] * 100) + "%"; } };
            foreach (FrameworkElement f in tudo) if (f != null) f.Margin = new Thickness(0, Grid.GetRow(f) == 1 ? 12 : 0, Grid.GetColumn(f) == 3 || Grid.GetColumn(f) == 1 && f == tudo[1] ? (f == tudo[1] ? 12 : 0) : 12, 0); return g;
        }
        static void PorPlay(Botao b, bool tocando) { string k = tocando ? "pausa" : "tocar"; if (b.Tag as string == k) return; b.Tag = k; b.Child = Icones.Traco(k, 18); }

        public static UIElement Calendario(Border casa, DateTime m) { return Calendario(casa, m, Tema.Tinta, Tema.Ac, Tema.On); }
        public static UIElement Calendario(Border casa, DateTime m, Color tinta, Color ac, Color on)
        { bool sobre = tinta != Tema.Tinta; Color fr = sobre ? Tema.Mix(tinta, 78, Tema.Ac) : Tema.Fraca, ap = sobre ? Tema.Mix(tinta, 50, Tema.Ac) : Tema.Apagada; // em cima da cor de destaque o cinza sumiria
            Paleta v = Tema.Vestida; CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR"); DateTime hoje = DateTime.Today; DockPanel d = new DockPanel(); Grid c = Grade(new double[] { 34, -1, 34 }, new double[] { 34 }); DockPanel.SetDock(c, Dock.Top);
            Botao a = Ui.Mini("up", null, delegate { Tema.Vestir(v, delegate { casa.Child = Calendario(casa, m.AddMonths(-1), tinta, ac, on); }); }), p = Ui.Mini("up", null, delegate { Tema.Vestir(v, delegate { casa.Child = Calendario(casa, m.AddMonths(1), tinta, ac, on); }); }); ((FrameworkElement)a.Child).LayoutTransform = new RotateTransform(-90); ((FrameworkElement)p.Child).LayoutTransform = new RotateTransform(90); a.Tom(tinta); p.Tom(tinta); Em(c, a, 0, 0); Em(c, p, 0, 2); string n = m.ToString("MMMM 'de' yyyy", pt); TextBlock t = Cent(char.ToUpper(n[0]) + n.Substring(1), 16, ac, true); t.VerticalAlignment = VerticalAlignment.Center; Em(c, t, 0, 1); d.Children.Add(c);
            UniformGrid g = new UniformGrid(); g.Columns = 7; g.Rows = 7; foreach (string s in new[] { "dom", "seg", "ter", "qua", "qui", "sex", "sáb" }) { TextBlock q = Cent(s, 13, fr, false); q.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(q); } DateTime ini = m.AddDays(-(int)m.DayOfWeek);
            for (int i = 0; i < 42; i++) { DateTime x = ini.AddDays(i); bool h = x == hoje, fora = x.Month != m.Month; Border b = new Border(); b.Width = b.Height = 28; b.CornerRadius = new CornerRadius(14); if (h) b.Background = Tema.B(ac); TextBlock q = Cent(x.Day.ToString(), 14, h ? on : fora ? ap : tinta, h); q.VerticalAlignment = VerticalAlignment.Center; b.Child = q; g.Children.Add(b); } d.Children.Add(g); return d;
        }

        FrameworkElement AbaMidia()
        {
            Grid g = Grade(new double[] { 290, -1, 236 }, new double[] { -1 }); Grid disco = new Grid(); disco.Width = disco.Height = 270; AnelSom som = new AnelSom(); dancas.Add(som); disco.Children.Add(som); Border capa; Border cb = Capa(178, 89, out capa); cb.HorizontalAlignment = HorizontalAlignment.Center; cb.VerticalAlignment = VerticalAlignment.Center; disco.Children.Add(cb); Em(g, disco, 0, 0);
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Margin = new Thickness(6, 0, 6, 0); TextBlock t = Cent("", 22, Tema.Ac, true), al = Cent("", 14, Tema.Fraca, false), ar = Cent("", 16, Tema.Tinta, false); t.TextWrapping = TextWrapping.Wrap; t.MaxHeight = 56; s.Children.Add(t); al.Margin = new Thickness(0, 4, 0, 2); s.Children.Add(al); s.Children.Add(ar); Botao play; StackPanel co = Controles(46, out play); co.Margin = new Thickness(0, 18, 0, 14); s.Children.Add(co);
            Grid barraP = new Grid(); barraP.Height = 6; Border f = new Border(), ch = new Border(); f.CornerRadius = ch.CornerRadius = new CornerRadius(3); f.Background = Tema.B(Tema.Alto); ch.Background = Tema.B(Tema.Ac); ch.HorizontalAlignment = HorizontalAlignment.Left; ch.Width = 0; barraP.Children.Add(f); barraP.Children.Add(ch); s.Children.Add(barraP); Grid tp = Grade(new double[] { -1, -1 }, new double[] { -1 }); tp.Margin = new Thickness(0, 6, 0, 10); TextBlock t1 = Ui.Texto("", 13, Tema.Fraca, false), t2 = Ui.Texto("", 13, Tema.Fraca, false); t2.TextAlignment = TextAlignment.Right; Em(tp, t1, 0, 0); Em(tp, t2, 0, 1); s.Children.Add(tp);
            Grid vo = Grade(new double[] { 34, -1 }, new double[] { -1 }); Em(vo, Tr("vol", 18, Tema.Fraca), 0, 0); Regua rv = new Regua(barra.Est.Vol, delegate(double v) { barra.MudarVolume(v); }); Em(vo, rv, 0, 1); s.Children.Add(vo); Em(g, Cartao(s, 20), 0, 1);
            FrameworkElement bo = (FrameworkElement)Boneco(); bo.Margin = new Thickness(22, 40, 12, 40); Em(g, bo, 0, 2);
            aoMusica = delegate(Musica x)
            {
                t.Text = x.Tem ? x.Titulo : Vazio; al.Text = x.Tem ? (x.Album == "" ? x.Fonte : x.Fonte == "" ? x.Album : x.Album + "  ·  " + x.Fonte) : "Abra uma música no Spotify, no navegador ou em outro programa"; al.TextWrapping = x.Tem ? TextWrapping.NoWrap : TextWrapping.Wrap; ar.Text = x.Artista; PorCapa(capa, x.Capa); PorPlay(play, x.Tocando); bool d = x.Dur > 1; tp.Visibility = barraP.Visibility = d ? Visibility.Visible : Visibility.Hidden; if (!d) return;
                double pos = Math.Max(0, Math.Min(x.Dur, x.Pos + (x.Tocando ? (DateTime.Now - x.Lida).TotalSeconds : 0))); ch.Width = barraP.ActualWidth * pos / x.Dur; t1.Text = Tempo(pos); t2.Text = Tempo(x.Dur); if (!rv.Arrastando) rv.Valor = barra.Est.Vol;
            }; return g;
        }
        static string Tempo(double s) { TimeSpan t = TimeSpan.FromSeconds(s); return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss"); }

        FrameworkElement AbaPc()
        {
            Grid g = Grade(new double[] { -1, -1, -1 }, new double[] { 210, -1 }); Anel[] an = new Anel[3]; TextBlock[] pc1 = new TextBlock[3], pc2 = new TextBlock[3]; string[] nomes = { "Processador", "Memória", "Disco" };
            for (int i = 0; i < 3; i++) { StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; Grid q = new Grid(); q.Width = q.Height = 118; an[i] = new Anel(10); q.Children.Add(an[i]); pc1[i] = Cent("", 24, Tema.Tinta, true); pc1[i].VerticalAlignment = VerticalAlignment.Center; q.Children.Add(pc1[i]); s.Children.Add(q); TextBlock t = Cent(nomes[i], 16, Tema.Tinta, true); t.Margin = new Thickness(0, 10, 0, 0); s.Children.Add(t); pc2[i] = Cent("", 14, Tema.Fraca, false); s.Children.Add(pc2[i]); Border b = Cartao(s, 12); b.Margin = new Thickness(0, 0, i < 2 ? 12 : 0, 12); Em(g, b, 0, i); }
            Grid h = Grade(new double[] { -1, 190 }, new double[] { 26, -1 }); Em(h, Ui.Texto("Processador no último minuto", 14, Tema.Fraca, false), 0, 0); Polyline l = new Polyline(); l.Stroke = Tema.B(Tema.Ac); l.StrokeThickness = 2.5; l.StrokeLineJoin = PenLineJoin.Round; Canvas cv = new Canvas(); cv.Margin = new Thickness(0, 4, 20, 0); cv.Children.Add(l); Em(h, cv, 1, 0); StackPanel r = new StackPanel(); r.VerticalAlignment = VerticalAlignment.Center; r.Children.Add(Ui.Texto("Internet", 16, Tema.Tinta, true)); TextBlock d1 = Ui.Texto("", 14, Tema.Fraca, false), d2 = Ui.Texto("", 14, Tema.Fraca, false), d3 = Ui.Texto("", 14, Tema.Fraca, false); d1.Margin = new Thickness(0, 6, 0, 2); d3.Margin = new Thickness(0, 8, 0, 0); r.Children.Add(d1); r.Children.Add(d2); r.Children.Add(d3); Em(h, r, 0, 1); Grid.SetRowSpan(r, 2); Border bh = Cartao(h, 18); Em(g, bh, 1, 0); Grid.SetColumnSpan(bh, 3);
            aoSegundo = delegate
            {
                double[] v = { pc.Cpu, pc.Mem, pc.Disco }; for (int i = 0; i < 3; i++) { Anim.Para(an[i], Anel.ValorProperty, v[i], .8, true, null); pc1[i].Text = Math.Round(v[i] * 100) + "%"; } pc2[0].Text = Environment.ProcessorCount + " núcleos"; pc2[1].Text = pc.MemGb.ToString("0.0") + " de " + pc.MemTotal.ToString("0") + " GB"; pc2[2].Text = pc.DiscoLivre.ToString("0") + " GB livres em " + pc.Unidade; d1.Text = "Baixando " + Maquina.Taxa(pc.Desce); d2.Text = "Enviando " + Maquina.Taxa(pc.Sobe); d3.Text = "PC " + Maquina.Ligado();
                PointCollection p = new PointCollection(); double w = cv.ActualWidth, a = cv.ActualHeight; if (w > 10) { for (int i = 0; i < pc.Hist.Count; i++) p.Add(new Point(w * (60 - pc.Hist.Count + i) / 59.0, a - 2 - pc.Hist[i] * (a - 4))); l.Points = p; }
            }; return g;
        }

        FrameworkElement AbaClima()
        {
            Grid g = new Grid(); aoClima = delegate
            {
                g.Children.Clear(); OmTudo a = Clima.Atual; if (a == null || a.current == null) { g.Children.Add(Aviso("nuvem", Clima.TemCidade ? Clima.Erro ?? "Buscando o clima..." : "Escolha sua cidade para ver o clima aqui.", Clima.TemCidade ? null : "Escolher cidade", Central.CONTEUDO)); return; }
                Grid q = Grade(new double[] { -1 }, new double[] { 190, -1 }); Grid c = Grade(new double[] { 150, -1, 230 }, new double[] { -1 }); Em(c, Tr(Clima.Icone(a.current.weather_code, a.current.is_day == 1), 96, Tema.Ac), 0, 0); StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(Ui.Texto(Math.Round(a.current.temperature_2m) + "°C", 54, Tema.Tinta, true)); s.Children.Add(Ui.Texto(Clima.Nome(a.current.weather_code), 18, Tema.Tinta, false)); s.Children.Add(Ui.Texto(Tema.C.CidadeNome, 14, Tema.Fraca, false)); Em(c, s, 0, 1);
                StackPanel d = new StackPanel(); d.VerticalAlignment = VerticalAlignment.Center; foreach (string x in new[] { "Sensação de " + Math.Round(a.current.apparent_temperature) + "°C", "Umidade de " + Math.Round(a.current.relative_humidity_2m) + "%", "Vento de " + Math.Round(a.current.wind_speed_10m) + " km/h" }) { TextBlock t = Ui.Texto(x, 15, Tema.Tinta, false); t.Margin = new Thickness(0, 4, 0, 4); d.Children.Add(t); } d.Children.Add(Ui.Texto("Dados: Open-Meteo.com", 13, Tema.Apagada, false)); Em(c, d, 0, 2); Border b = Cartao(c, 14); b.Margin = new Thickness(0, 0, 0, 12); Em(q, b, 0, 0);
                UniformGrid u = new UniformGrid(); u.Rows = 1; CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR"); if (a.daily != null && a.daily.time != null) for (int i = 0; i < a.daily.time.Length && i < 6; i++)
                    {
                        DateTime dia; DateTime.TryParse(a.daily.time[i], CultureInfo.InvariantCulture, DateTimeStyles.None, out dia); int cod = Um(a.daily.weather_code, i); StackPanel z = new StackPanel(); z.VerticalAlignment = VerticalAlignment.Center; z.Children.Add(Cent(i == 0 ? "hoje" : dia.ToString("ddd", pt).Replace(".", ""), 14, i == 0 ? Tema.Ac : Tema.Fraca, true)); FrameworkElement ic = Tr(Clima.Icone(cod, true), 32, Tema.Ac); ic.Margin = new Thickness(0, 8, 0, 8); ic.ToolTip = Clima.Nome(cod); z.Children.Add(ic); z.Children.Add(Cent(Num(a.daily.temperature_2m_max, i) + "°  " + Num(a.daily.temperature_2m_min, i) + "°", 15, Tema.Tinta, true)); z.Children.Add(Cent("chuva " + Num(a.daily.precipitation_probability_max, i) + "%", 13, Tema.Fraca, false)); Border e = Cartao(z, 6); e.Margin = new Thickness(0, 0, i < 5 ? 10 : 0, 0); u.Children.Add(e);
                    } Em(q, u, 1, 0); g.Children.Add(q);
            }; return g;
        }
        static int Um(int?[] v, int i) { return v != null && i < v.Length && v[i].HasValue ? v[i].Value : 0; }
        static string Num(double?[] v, int i) { return v != null && i < v.Length && v[i].HasValue ? Math.Round(v[i].Value).ToString() : "–"; }
        FrameworkElement Aviso(string ic, string t, string botao, int pag)
        {
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(Tr(ic, 56, Tema.Fraca)); TextBlock x = Cent(t, 16, Tema.Tinta, false); x.TextWrapping = TextWrapping.Wrap; x.MaxWidth = 560; x.Margin = new Thickness(0, 14, 0, 14); s.Children.Add(x); if (botao != null) { Botao b = Ui.Ficha(botao, true, delegate { Fechar(); Central.AbrirEm(barra, pag); }); b.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(b); } return s;
        }

        static readonly string[] TONS = { "#ff8a5c", "#ffd166", "#8fdcc2", "#a9c7ff", "#c9b1ff", "#ff7fa8", "#7fd6ff", "#b8e08a" };
        static Color Tom(string s) { int h = 7; foreach (char c in s ?? "") h = h * 31 + c; return Tema.Cor(TONS[(h & 0x7fffffff) % TONS.Length]); }
        // Icone do jornal; enquanto nao chega (ou se nao houver), a inicial dele
        FrameworkElement Selo(Noticia n, double t)
        {
            Border b = new Border(); b.Width = b.Height = t; b.CornerRadius = new CornerRadius(t * .3); Color c = Tom(n.Fonte); b.Background = Tema.B(Tema.Mix(c, 26, Tema.Fundo)); b.VerticalAlignment = VerticalAlignment.Center; TextBlock l = Ui.Texto(string.IsNullOrEmpty(n.Fonte) ? "?" : n.Fonte.Substring(0, 1).ToUpper(), t * .55, c, true); l.HorizontalAlignment = HorizontalAlignment.Center; l.VerticalAlignment = VerticalAlignment.Center; b.Child = l;
            Figura.Pedir(Figura.DoSite(n.Site), 64, delegate(BitmapSource s) { Dispatcher.BeginInvoke(new Action(delegate { Image i = new Image(); i.Source = s; i.Width = i.Height = t * .68; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); b.Background = Brushes.White; b.Child = i; })); }); return b;
        }
        FrameworkElement Assinatura(Noticia n, Color c, double t)
        {
            StackPanel s = new StackPanel(); s.Orientation = Orientation.Horizontal; FrameworkElement q = Selo(n, t); q.Margin = new Thickness(0, 0, 8, 0); s.Children.Add(q); TextBlock f = Ui.Texto(n.Fonte, 13, c, true); f.VerticalAlignment = VerticalAlignment.Center; f.MaxWidth = 150; f.TextWrapping = TextWrapping.NoWrap; f.TextTrimming = TextTrimming.CharacterEllipsis; s.Children.Add(f);
            if (n.Quando != DateTime.MinValue) { TextBlock h = Ui.Texto("  ·  " + Noticias.Ha(n.Quando), 13, Color.FromArgb(190, c.R, c.G, c.B), false); h.VerticalAlignment = VerticalAlignment.Center; s.Children.Add(h); } return s;
        }
        Botao Cartaz(Noticia n, bool grande)
        {
            Grid g = new Grid(); g.ClipToBounds = true; Border img = new Border(); img.CornerRadius = new CornerRadius(18); g.Children.Add(img); Border veu = new Border(); veu.CornerRadius = new CornerRadius(18); veu.Visibility = Visibility.Collapsed; veu.Background = new LinearGradientBrush(Color.FromArgb(30, 0, 0, 0), Color.FromArgb(225, 0, 0, 0), 90); g.Children.Add(veu); Color tom = Tom(n.Fonte);
            if (grande) img.Background = new LinearGradientBrush(Tema.Mix(Tema.Ac, 34, Tema.Pilula), Tema.Pilula, 55); Border barrinha = new Border(); barrinha.Width = 3; barrinha.CornerRadius = new CornerRadius(1.5); barrinha.Background = Tema.B(tom); barrinha.HorizontalAlignment = HorizontalAlignment.Left; barrinha.Margin = new Thickness(0, 18, 0, 18); if (!grande) g.Children.Add(barrinha);
            DockPanel d = new DockPanel(); d.Margin = grande ? new Thickness(20, 18, 20, 16) : new Thickness(16, 12, 14, 12); FrameworkElement pe = Assinatura(n, grande ? Tema.Ac : Tema.Fraca, grande ? 26 : 22); DockPanel.SetDock(pe, Dock.Bottom); d.Children.Add(pe); TextBlock t = Ui.Texto(n.Titulo, grande ? 21 : 14.5, Tema.Tinta, grande); t.TextTrimming = TextTrimming.CharacterEllipsis; t.LineHeight = grande ? 27 : 19; t.MaxHeight = grande ? 108 : 38; t.VerticalAlignment = grande ? VerticalAlignment.Bottom : VerticalAlignment.Top; if (grande) t.Margin = new Thickness(0, 0, 0, 12); d.Children.Add(t); g.Children.Add(d);
            FrameworkElement seta = Tr("seta", 16, Tema.Ac); seta.HorizontalAlignment = HorizontalAlignment.Right; seta.VerticalAlignment = VerticalAlignment.Bottom; seta.Margin = new Thickness(0, 0, 16, 16); seta.Opacity = 0; TranslateTransform ts = new TranslateTransform(-8, 0); seta.RenderTransform = ts; g.Children.Add(seta);
            Botao b = new Botao(g, null, delegate { if (n.Link.StartsWith("https://") || n.Link.StartsWith("http://")) { Fechar(); Apps.Uri(n.Link); } }); b.CornerRadius = new CornerRadius(18); b.Fundo(Tema.Pilula); b.MouseEnter += delegate { Anim.Para(seta, OpacityProperty, 1, .3, true, null); Anim.Para(ts, TranslateTransform.XProperty, 0, .4, true, null); Anim.Para(b.Mov, TranslateTransform.YProperty, -2, .3, true, null); }; b.MouseLeave += delegate { Anim.Para(seta, OpacityProperty, 0, .25, true, null); Anim.Para(ts, TranslateTransform.XProperty, -8, .3, true, null); Anim.Para(b.Mov, TranslateTransform.YProperty, 0, .3, true, null); };
            if (grande || n.Img != null) Figura.Pedir(n.Img, grande ? 640 : 220, delegate(BitmapSource s) { Dispatcher.BeginInvoke(new Action(delegate { ImageBrush br = new ImageBrush(s); br.Stretch = Stretch.UniformToFill; if (grande) { img.Background = br; veu.Visibility = Visibility.Visible; t.Foreground = Brushes.White; } else { Border m = new Border(); m.Width = 76; m.CornerRadius = new CornerRadius(12); m.Margin = new Thickness(12, 0, 0, 0); m.Background = br; DockPanel.SetDock(m, Dock.Right); d.Children.Insert(0, m); } })); }); return b;
        }
        FrameworkElement AbaNoticias()
        {
            Grid raiz = Grade(new double[] { -1 }, new double[] { Tema.C.NoticiasFonte == 0 ? 42 : 0, -1 }), g = new Grid(); Grid.SetRow(g, 1); raiz.Children.Add(g);
            if (Tema.C.NoticiasFonte == 0) { StackPanel fs = new StackPanel(); fs.Orientation = Orientation.Horizontal; List<Botao> bs = new List<Botao>(); for (int i = 0; i < Noticias.Temas.Length; i++) { int k = i; Botao b = Ui.Ficha(Noticias.Temas[i][0], i == Tema.C.NoticiasTema, delegate { if (Tema.C.NoticiasTema == k) return; Tema.C.NoticiasTema = k; Tema.C.Salvar(); for (int j = 0; j < bs.Count; j++) bs[j].Ativo = j == k; Pedir(); }); TextBlock tb = (TextBlock)b.Child; tb.FontSize = 13.5; tb.Margin = new Thickness(12, 0, 12, 0); b.Height = 30; b.CornerRadius = new CornerRadius(15); b.Margin = new Thickness(0, 0, 6, 0); b.VerticalAlignment = VerticalAlignment.Top; b.Fundo(Tema.Pilula); bs.Add(b); fs.Children.Add(b); } raiz.Children.Add(fs); }
            List<Noticia> mostrada = null; aoNoticia = delegate
            {
                List<Noticia> l = Noticias.Lista; if (l != null && l == mostrada) return; mostrada = l; g.Children.Clear(); if (l == null || l.Count == 0) { g.Children.Add(Aviso("jornal", Noticias.Erro ?? "Buscando notícias...", Noticias.Erro != null ? "Escolher a fonte" : null, Central.CONTEUDO)); return; }
                StackPanel s = new StackPanel(); Grid topo = Grade(new double[] { -1.25, -1 }, new double[] { 104, 104 }); Botao h = Cartaz(l[0], true); h.Margin = new Thickness(0, 0, 10, 10); Grid.SetRowSpan(h, 2); topo.Children.Add(h); for (int i = 1; i < 3 && i < l.Count; i++) { Botao b = Cartaz(l[i], false); b.Margin = new Thickness(0, 0, 0, 10); Em(topo, b, i - 1, 1); } s.Children.Add(topo);
                System.Windows.Controls.Primitives.UniformGrid u = new System.Windows.Controls.Primitives.UniformGrid(); u.Columns = 2; for (int i = 3; i < l.Count; i++) { Botao b = Cartaz(l[i], false); b.Height = 94; b.Margin = new Thickness(i % 2 == 1 ? 0 : 5, 0, i % 2 == 1 ? 5 : 0, 10); u.Children.Add(b); } s.Children.Add(u); s.Margin = new Thickness(0, 2, 0, 18);
                ScrollViewer r = new ScrollViewer(); r.VerticalScrollBarVisibility = ScrollBarVisibility.Hidden; r.Focusable = false; r.Content = s; LinearGradientBrush fim = new LinearGradientBrush(); fim.StartPoint = new Point(0, 0); fim.EndPoint = new Point(0, 1); fim.GradientStops.Add(new GradientStop(Colors.Black, 0)); fim.GradientStops.Add(new GradientStop(Colors.Black, .88)); fim.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 1)); r.OpacityMask = fim; r.ScrollChanged += delegate { double v = r.ScrollableHeight - r.VerticalOffset < 2 ? 1 : .88; if (fim.GradientStops[1].Offset != v) fim.GradientStops[1].Offset = v; }; g.Children.Add(r); Anim.Cascata(topo, 0); Anim.Cascata(u, 0);
            }; return raiz;
        }
    }
}
