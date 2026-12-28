// Miniaturas ao vivo das janelas. Quem desenha a miniatura e o proprio Windows (DWM), sem custo para a barra.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    public class Previa : Window
    {
        [StructLayout(LayoutKind.Sequential)] struct PROPS { public uint flags; public RECT dst, src; public byte opacidade; public bool visivel, soCliente; }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr orig, out IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out SIZE s);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref PROPS p);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int a, int b, int c, int d, int e, int f);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool redesenhar);

        static double LARG { get { return Aj.N("previa.largura"); } } const double CAB = 38, MAIS = 42, BORDA = 10; readonly Barra barra; readonly double dpi; readonly IntPtr hwnd; readonly Movedor mov; readonly DispatcherTimer abre = new DispatcherTimer(), fecha = new DispatcherTimer();
        class Mini { public IntPtr Id; public RECT R; } readonly List<Mini> minis = new List<Mini>(); ItemApp item, quer; double centro, altCarta; bool aberta, expandida; string mostrando; Border mais; TextBlock contagem; double topo; // faixa no alto, com quantas janelas ha
        public bool Aberta { get { return aberta; } }

        public Previa(Barra b, double d)
        {
            barra = b; dpi = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; UseLayoutRounding = true; Title = "Prévia"; Width = LARG; Height = 200; Left = -4000; Top = 0;
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Nat.Estilo(hwnd, Nat.TOOLWINDOW | Nat.NOACTIVATE); HwndSource.FromHwnd(hwnd).AddHook(Msg); mov = new Movedor("previa", hwnd);
            abre.Tick += delegate { abre.Stop(); if (quer == null || Arrasto.Ativo || apertada != null) return; if (aberta && item != quer && Indo()) { abre.Start(); return; } Mostrar(quer); }; fecha.Interval = TimeSpan.FromMilliseconds(280); fecha.Tick += delegate { fecha.Stop(); if (!IsMouseOver && apertada == null) Fechar(); };
            MouseLeftButtonUp += delegate { Soltou(); }; LostMouseCapture += delegate { apertada = null; if (aberta) { Conferir(); fecha.Start(); } };
            Fecho.Mudou = delegate { Dispatcher.BeginInvoke(new Action(Conferir)); }; MouseEnter += delegate { fecha.Stop(); }; MouseLeave += delegate { fecha.Start(); };
        }
        IntPtr Msg(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x21) { ok = true; return new IntPtr(3); } return IntPtr.Zero; }

        // O clique vale para a janela que estava debaixo do mouse no aperto. Entre apertar e soltar a previa nao muda nem fecha
        Janela apertada; POINT onde; int perto; DispatcherTimer olha; [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
        void Apertou(Janela j)
        {
            apertada = j; NatJ.GetCursorPos(out onde); fecha.Stop(); if (!CaptureMouse()) { apertada = null; Escolher(j); return; }
            // se o aviso de que o botao subiu se perder, a previa nao fica presa esperando
            if (olha == null) { olha = new DispatcherTimer(); olha.Interval = TimeSpan.FromMilliseconds(70); olha.Tick += delegate { if (apertada == null) olha.Stop(); else if (GetAsyncKeyState(1) >= 0 && GetAsyncKeyState(2) >= 0) { olha.Stop(); Soltou(); } }; } olha.Stop(); olha.Start();
        }
        void Soltou()
        {
            Janela j = apertada; if (j == null) return; apertada = null; POINT p; NatJ.GetCursorPos(out p); bool longe = Math.Abs(p.X - onde.X) > Px(40) || Math.Abs(p.Y - onde.Y) > Px(40); ReleaseMouseCapture(); if (!longe) Escolher(j);
        }
        void Escolher(Janela j)
        {
            ItemApp i = item; IntPtr h = j.H; Fechar(); if (!NatJ.IsWindow(h)) { if (i == null || i.J.Count == 0) return; h = i.J[0].H; } // o programa trocou de janela com a previa aberta
            Janelas.Ativar(h);
        }
        // No caminho ate a previa o mouse passa por cima dos icones vizinhos: enquanto ele estiver chegando perto dela, ela nao muda
        int Distancia() { POINT p; NatJ.GetCursorPos(out p); int l = Tema.C.Lado; return l == 0 ? mov.X - p.X : l == 2 ? p.X - mov.X - Px(LARG) : l == 1 ? mov.Y - p.Y : p.Y - mov.Y; }
        bool Indo() { int d = Math.Abs(Distancia()); bool r = perto - d >= Px(3); perto = d; return r; }

        public void Entrou(ItemApp i) { if (!Tema.C.Previas || i.J.Count == 0) { quer = null; if (aberta) fecha.Start(); return; } fecha.Stop(); quer = i; if (aberta) perto = Math.Abs(Distancia()); if (aberta && item == i) { abre.Stop(); return; } abre.Interval = TimeSpan.FromMilliseconds(aberta ? 90 : Aj.N("previa.espera")); abre.Stop(); abre.Start(); }
        public void Saiu() { abre.Stop(); quer = null; if (aberta) { fecha.Stop(); fecha.Start(); } }

        static string Marca(ItemApp i) { string s = i.Chave; foreach (Janela j in i.J) s += "|" + j.H + ":" + Fecho.Estado(j.H); return s; }
        // Uma janela foi fechada ou aberta enquanto a previa estava na tela
        public void Conferir() { if (!aberta || item == null || apertada != null) return; if (item.J.Count == 0 || PresentationSource.FromVisual(item.B) == null) Fechar(); else if (Marca(item) != mostrando) { bool e = expandida; Mostrar(item); if (e && item.J.Count > 1) Expandir(); } }

        void Mostrar(ItemApp i)
        {
            bool estava = aberta; mov.Parar(); Soltar(); item = i; aberta = true; expandida = false; mostrando = Marca(i); Background = Tema.B(Tema.Fundo); FontFamily = Tema.Fonte; Rect a = SystemParameters.WorkArea; int n = i.J.Count; bool cima = Tema.C.PreviaMais == 0 && n > 1; topo = cima ? MAIS : 0; double cabe = a.Height - 40 - topo;
            Width = LARG; altCarta = Math.Min(LARG * .714, cabe / n); if (altCarta < 90) { altCarta = 90; n = (int)(cabe / 90); }
            Canvas c = new Canvas(); for (int k = 0; k < n; k++) c.Children.Add(Carta(i, i.J[k], k));
            if (n > 1)
            {
                mais = new Border(); mais.Width = LARG; mais.Height = MAIS; mais.Background = Tema.B(Tema.Fundo); Canvas.SetTop(mais, cima ? 0 : altCarta); Border f = new Border(); f.Margin = cima ? new Thickness(BORDA, 8, BORDA, 2) : new Thickness(BORDA, 0, BORDA, 10); f.CornerRadius = new CornerRadius(12); f.Background = Tema.B(Tema.Pilula);
                TextBlock t = Ui.Texto("+" + (i.J.Count - 1), 15, Tema.Ac, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; f.Child = contagem = t; mais.Child = f; mais.MouseEnter += delegate { if (apertada == null) Expandir(); }; c.Children.Add(mais);
            }
            Content = c; Height = n * altCarta + topo; if (PresentationSource.FromVisual(i.B) == null) { Fechar(); return; } Point p = i.B.PointToScreen(new Point(i.B.ActualWidth / 2, i.B.ActualHeight / 2)); centro = (Tema.C.Deitada ? p.X : p.Y) / dpi; double alt = altCarta + (n > 1 ? MAIS : 0); Recortar(alt);
            int x, y; Lugar(alt, out x, out y); if (!IsVisible) Show(); barra.NaFrente(); Mini um = minis.Count > 0 ? minis[0] : null;
            if (estava) { mov.Ir(x, y, Agil(.35), Tema.Suave, null, null); if (um != null) Ver(um, 255); return; }
            // nasce inteira dentro da tela, invisivel; so aparece quando o conteudo ja foi desenhado
            int dx, dy; Recuo(26, out dx, out dy); Camuflar(true); mov.Por(x + dx, y + dy); if (um != null) Ver(um, 0); c.Opacity = 0; int meu = ++vez;
            Dispatcher.BeginInvoke(new Action(delegate
            {
                if (meu != vez || !aberta) return; bool nua = true; Anim.Para(c, OpacityProperty, 1, .32, true, null);
                mov.Ir(x, y, Agil(.45), Tema.Suave, delegate(double k) { if (nua) { nua = false; Camuflar(false); } if (um != null) Ver(um, (int)(255 * Math.Min(1, k * 1.5))); }, null);
            }), DispatcherPriority.Loaded);
        }
        int vez;
        // Encostada na barra, no meio do icone, sem sair da tela
        void Lugar(double alt, out int x, out int y)
        {
            Rect a = SystemParameters.WorkArea; int l = Tema.C.Lado;
            if (Tema.C.Deitada) { x = Px(Math.Max(a.Left + 10, Math.Min(a.Right - LARG - 10, centro - LARG / 2))); y = Px(l == 1 ? barra.Top + barra.Height : barra.Top - alt); }
            else { x = Px(l == 2 ? barra.Left - LARG : barra.Left + barra.Width); y = Px(Math.Max(a.Top + 10, Math.Min(a.Bottom - alt - 10, centro - alt / 2))); }
        }
        // De onde a previa vem e para onde ela vai: um pouco para longe da barra
        void Recuo(double v, out int dx, out int dy) { int l = Tema.C.Lado, p = Px(v); dx = l == 0 ? p : l == 2 ? -p : 0; dy = l == 1 ? p : l == 3 ? -p : 0; }
        // No modo rapido a previa acompanha o mouse, por mais longas que sejam as outras animacoes
        static double Agil(double f) { double ms = Tema.Ms * f; return Tema.C.Rapida ? Math.Min(ms, 200) : ms; }
        void Camuflar(bool s) { int v = s ? 1 : 0; try { DwmSetWindowAttribute(hwnd, 13, ref v, 4); } catch (Exception) { } }
        int Px(double v) { return (int)Math.Round(v * dpi); }
        // Arredonda so os cantos que nao encostam na barra
        void Recortar(double alt)
        {
            int r = Px(18), w = Px(LARG), h = Px(alt), l = Tema.C.Destacada ? -1 : Tema.C.Lado;
            SetWindowRgn(hwnd, CreateRoundRectRgn(l == 0 ? -r * 2 : 0, l == 1 ? -r * 2 : 0, l == 2 ? w + r * 2 : w + 1, l == 3 ? h + r * 2 : h + 1, r * 2, r * 2), true);
        }
        void Expandir()
        {
            if (expandida) return; expandida = true; if (topo > 0) contagem.Text = item.J.Count + " janelas"; else mais.Visibility = Visibility.Collapsed; double de = altCarta + MAIS, ate = Height; int x, y; Lugar(ate, out x, out y); Mini[] ms = minis.ToArray(); int meu = vez, fila = 0; double visto = 0;
            mov.Ir(x, y, Agil(.55), Tema.Suave, delegate(double k)
            {
                for (int i = 1; i < ms.Length; i++) Ver(ms[i], (int)(255 * Math.Max(0, Math.Min(1, k * 1.6 - .3)))); visto = k; if (System.Threading.Interlocked.Exchange(ref fila, 1) == 1) return;
                Dispatcher.BeginInvoke(new Action(delegate { System.Threading.Interlocked.Exchange(ref fila, 0); if (meu == vez && aberta) Recortar(de + (ate - de) * visto); }), DispatcherPriority.Send);
            }, delegate { Recortar(ate); });
        }
        static void Ver(Mini m, int op) { if (m.Id == IntPtr.Zero) return; PROPS p = new PROPS(); p.flags = 1 | 4 | 8; p.dst = m.R; p.opacidade = (byte)op; p.visivel = true; DwmUpdateThumbnailProperties(m.Id, ref p); }

        FrameworkElement Carta(ItemApp i, Janela j, int k)
        {
            Grid g = new Grid(); g.Width = LARG; g.Height = altCarta; Canvas.SetTop(g, topo + k * altCarta);
            DockPanel cab = new DockPanel(); cab.VerticalAlignment = VerticalAlignment.Top; cab.Height = CAB; cab.Margin = new Thickness(BORDA + 4, 4, BORDA - 4, 0);
            FrameworkElement ic = i.Pin != null ? Icones.App(i.Pin.Nome, i.Pin.Id, i.Pin.Arquivo, null, i.Pin.Icone, 18) : Icones.App(i.Nome, j.AppId, false, j.Exe, null, 18); ic.Margin = new Thickness(0, 0, 9, 0); DockPanel.SetDock(ic, Dock.Left); cab.Children.Add(ic);
            int fe = Fecho.Estado(j.H); Botao x; if (fe == 2) { TextBlock tf = Ui.Rotulo("Forçar", 13); tf.Margin = new Thickness(10, 0, 10, 0); x = new Botao(tf, "O programa não respondeu. Forçar encerra o programa inteiro na hora, sem salvar.", null); x.Tom(Tema.Fundo); x.Fundo(Tema.Perigo); x.Height = 28; } else { x = Ui.Mini("x", null, null); x.Width = x.Height = 30; if (fe == 1) x.Opacity = .35; }
            // vale desde o aperto: com o PC ocupado, a previa podia se refazer antes de o botao do mouse subir, e o clique se perdia
            bool foi = false; Action fechaEsta = delegate { if (foi) return; foi = true; Fecho.Pedir(j.H, true); }; if (fe == 2) x.Clique = fechaEsta; else x.PreviewMouseLeftButtonDown += delegate(object s, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; fechaEsta(); }; if (fe != 2) x.MouseLeftButtonUp += delegate(object s, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; }; DockPanel.SetDock(x, Dock.Right); cab.Children.Add(x); TextBlock t = Ui.Rotulo(fe == 1 ? "Fechando..." : fe == 2 ? "Não respondeu" : j.Titulo, 14); t.Foreground = Tema.B(Tema.Tinta); cab.Children.Add(t);
            Border fundo = new Border(); fundo.CornerRadius = new CornerRadius(10); fundo.Background = Tema.B(Tema.Pilula); fundo.Margin = new Thickness(BORDA, CAB + 4, BORDA, BORDA); fundo.BorderThickness = new Thickness(2); SolidColorBrush b = Tema.B(Tema.Pilula); fundo.BorderBrush = b;
            g.Background = Brushes.Transparent; g.Cursor = System.Windows.Input.Cursors.Hand; g.MouseEnter += delegate { Anim.Tom(b, Tema.Ac); }; g.MouseLeave += delegate { Anim.Tom(b, Tema.Pilula); };
            g.MouseLeftButtonDown += delegate { if (aberta) Apertou(j); }; g.MouseUp += delegate(object s, System.Windows.Input.MouseButtonEventArgs e) { if (e.ChangedButton == System.Windows.Input.MouseButton.Middle) Fecho.Pedir(j.H, false); };
            Mini m = new Mini(); minis.Add(m); double aw = LARG - BORDA * 2 - 8, ah = altCarta - CAB - 4 - BORDA - 8; SIZE q;
            q.cx = q.cy = 0; int e1 = DwmRegisterThumbnail(hwnd, j.H, out m.Id), e2 = m.Id == IntPtr.Zero ? 0 : DwmQueryThumbnailSourceSize(m.Id, out q); if ((e1 != 0 || e2 != 0) && NatJ.IsWindow(j.H)) Registro.Erro("miniatura", new Exception("codigo " + e1.ToString("x") + " " + e2.ToString("x")));
            // Minimizada, o Windows guarda o ultimo quadro dela. Se nunca apareceu na tela, so existe a tirinha do titulo
            if (m.Id != IntPtr.Zero && q.cx > 0 && q.cy > 0 && !(NatJ.IsIconic(j.H) && q.cy < 60))
            {
                double z = Math.Min(aw / q.cx, ah / q.cy), w = q.cx * z, h = q.cy * z, x0 = BORDA + 4 + (aw - w) / 2, y0 = topo + k * altCarta + CAB + 8 + (ah - h) / 2; m.R.Left = Px(x0); m.R.Top = Px(y0); m.R.Right = Px(x0 + w); m.R.Bottom = Px(y0 + h);
            }
            else // o Windows nao tem imagem dela
            {
                if (m.Id != IntPtr.Zero) DwmUnregisterThumbnail(m.Id); m.Id = IntPtr.Zero; StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; s.HorizontalAlignment = HorizontalAlignment.Center;
                FrameworkElement gr = i.Pin != null ? Icones.App(i.Pin.Nome, i.Pin.Id, i.Pin.Arquivo, null, i.Pin.Icone, 40) : Icones.App(i.Nome, j.AppId, false, j.Exe, null, 40); s.Children.Add(gr); if (ah > 90) { TextBlock n = Ui.Nota(NatJ.IsIconic(j.H) ? "Minimizada" : "Sem prévia"); n.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(n); } fundo.Child = s;
            }
            g.Children.Add(fundo); g.Children.Add(cab); return g;
        }
        void Soltar() { foreach (Mini m in minis) if (m.Id != IntPtr.Zero) DwmUnregisterThumbnail(m.Id); minis.Clear(); }
        public void Fechar()
        {
            abre.Stop(); fecha.Stop(); if (!aberta) return; aberta = false; apertada = null; if (IsMouseCaptured) ReleaseMouseCapture(); vez++; FrameworkElement raiz = Content as FrameworkElement; int dx, dy; Recuo(18, out dx, out dy); Mini[] ms = minis.ToArray(); bool todas = expandida; if (raiz != null) Anim.Para(raiz, OpacityProperty, 0, .2, true, null);
            mov.Ir(mov.X + dx, mov.Y + dy, Agil(.2), Tema.Suave, delegate(double k) { for (int i = 0; i < ms.Length; i++) if (i == 0 || todas) Ver(ms[i], (int)(255 * (1 - k))); }, delegate { Camuflar(true); Soltar(); Hide(); Content = null; item = null; });
        }
    }
}
