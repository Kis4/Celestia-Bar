// Alt+Tab e Win+Tab novos. As miniaturas sao ao vivo e quem as desenha e o proprio Windows (DWM).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public class Alternar : Window
    {
        [StructLayout(LayoutKind.Sequential)] struct PROPS { public uint flags; public RECT dst, src; public byte opacidade; public bool visivel, soCliente; }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dest, IntPtr orig, out IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out SIZE s);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref PROPS p);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRoundRectRgn(int a, int b, int c, int d, int e, int f);
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool redesenhar);

        class Carta { public Janela J; public IntPtr Id; public Rect Alvo, Origem, Caixa; public Grid G; public double Asp; }
        public static volatile bool Ativo, Geral; // Alt+Tab em andamento; Win+Tab aberto (lidos pelo gancho do teclado)
        readonly Barra barra; readonly double dpi; readonly IntPtr hwnd; readonly List<Carta> cartas = new List<Carta>(); List<Janela> lista = new List<Janela>(); int sel; bool visivel; readonly DispatcherTimer espera = new DispatcherTimer(); Canvas chao; Border anel; EventHandler quadro; Compasso.Obra obra; int vez; double orX, orY; Grid fundo; StackPanel faixa;
        const double CAB = 34, VAO = 16;

        public Alternar(Barra b, double d)
        {
            barra = b; dpi = d; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Topmost = true; Focusable = false; UseLayoutRounding = true; Title = "Alternar"; Left = -4000; Top = 0; Width = 400; Height = 300; Background = Tema.B(Tema.Fundo);
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); Nat.Estilo(hwnd, Nat.TOOLWINDOW | Nat.NOACTIVATE); HwndSource.FromHwnd(hwnd).AddHook(Msg); espera.Interval = TimeSpan.FromMilliseconds(90); espera.Tick += delegate { espera.Stop(); if (Ativo) Mostrar(false); };
        }
        IntPtr Msg(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok) { if (m == 0x21) { ok = true; return new IntPtr(3); } return IntPtr.Zero; }

        // As janelas desta area, da mais recente para a mais antiga
        List<Janela> Janelas_()
        {
            Dictionary<IntPtr, int> z = new Dictionary<IntPtr, int>(); Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { z[h] = z.Count; return true; }, IntPtr.Zero); List<Janela> r = new List<Janela>(); foreach (Janela j in Midia.Abertas) if (j.Aqui && z.ContainsKey(j.H) && Nat.IsWindowVisible(j.H)) r.Add(j);
            r.Sort(delegate(Janela a, Janela b) { bool ma = NatJ.IsIconic(a.H), mb = NatJ.IsIconic(b.H); return ma != mb ? (ma ? 1 : -1) : z[a.H].CompareTo(z[b.H]); }); return r;
        }

        // ---------- Alt+Tab ----------
        public void Passo(int p)
        {
            if (Geral) return; if (!Ativo || lista.Count == 0) { Ativo = true; lista = Janelas_(); if (lista.Count == 0) { Ativo = false; return; } sel = lista[0].H == Nat.GetForegroundWindow() ? 0 : -1; if (sel < 0 && p < 0) sel = 0; espera.Stop(); espera.Start(); }
            sel = (sel + p + lista.Count) % lista.Count; if (visivel) Marcar(true); else if (espera.IsEnabled == false) Mostrar(false);
        }
        public void Andar(int dx, int dy)
        {
            if (cartas.Count == 0) return; if (dx != 0) { sel = (sel + dx + lista.Count) % lista.Count; Marcar(true); return; }
            Rect a = cartas[Math.Max(0, Math.Min(cartas.Count - 1, sel))].Caixa; int melhor = -1; double nota = 1e9; for (int i = 0; i < cartas.Count; i++) { Rect c = cartas[i].Caixa; double v = (c.Y - a.Y) * dy; if (v < 10) continue; double n = v * 3 + Math.Abs(c.X + c.Width / 2 - a.X - a.Width / 2); if (n < nota) { nota = n; melhor = i; } } if (melhor >= 0) { sel = melhor; Marcar(true); }
        }
        public void Soltar() { if (!Ativo) return; Ativo = false; espera.Stop(); IntPtr h = sel >= 0 && sel < lista.Count ? lista[sel].H : IntPtr.Zero; lista = new List<Janela>(); if (h != IntPtr.Zero) Janelas.Forcar(h); Sumir(); } // primeiro a janela, depois a limpeza
        public void Cancelar() { Ativo = false; espera.Stop(); lista = new List<Janela>(); if (Geral) FecharGeral(IntPtr.Zero); else Sumir(); }
        public void FecharJanela() { if (sel < 0 || sel >= lista.Count) return; Janelas.Fechar(lista[sel].H); lista.RemoveAt(sel); if (lista.Count == 0) { Cancelar(); return; } sel = Math.Min(sel, lista.Count - 1); if (visivel) Mostrar(true); }

        // ---------- Desenho ----------
        void Tirar() { foreach (Carta c in cartas) if (c.Id != IntPtr.Zero) DwmUnregisterThumbnail(c.Id); cartas.Clear(); }
        void Camuflar(bool s) { int v = s ? 1 : 0; try { DwmSetWindowAttribute(hwnd, 13, ref v, 4); } catch (Exception) { } }
        static double Trava(double a) { return Math.Max(.55, Math.Min(2.4, a)); }
        void Registrar(List<Janela> l)
        {
            Tirar(); foreach (Janela j in l)
            {
                Carta c = new Carta(); c.J = j; SIZE s; s.cx = s.cy = 0; try { if (DwmRegisterThumbnail(hwnd, j.H, out c.Id) != 0) c.Id = IntPtr.Zero; else if (DwmQueryThumbnailSourceSize(c.Id, out s) != 0 || s.cx < 1 || s.cy < 1 || s.cy < 60 && NatJ.IsIconic(j.H)) { DwmUnregisterThumbnail(c.Id); c.Id = IntPtr.Zero; } } catch (Exception) { c.Id = IntPtr.Zero; }
                c.Asp = c.Id == IntPtr.Zero ? 1.45 : (double)s.cx / s.cy; cartas.Add(c);
            }
        }
        // Distribui em linhas centralizadas; devolve o tamanho usado. "alt" e a altura de cada miniatura.
        Size Arrumar(double larg, double alt, double margem)
        {
            List<List<Carta>> ls = new List<List<Carta>>(); List<Carta> at = null; double soma = 0; foreach (Carta c in cartas) { double w = alt * Trava(c.Asp) + 16; if (at == null || soma + w + VAO > larg) { at = new List<Carta>(); ls.Add(at); soma = 0; } at.Add(c); soma += w + VAO; }
            double maior = 0, y = margem; foreach (List<Carta> l in ls) { double t = -VAO; foreach (Carta c in l) t += alt * Trava(c.Asp) + 16 + VAO; maior = Math.Max(maior, t); }
            foreach (List<Carta> l in ls)
            {
                double t = -VAO; foreach (Carta c in l) t += alt * Trava(c.Asp) + 16 + VAO; double x = margem + (maior - t) / 2;
                foreach (Carta c in l) { double w = alt * Trava(c.Asp) + 16; c.Caixa = new Rect(x, y, w, alt + CAB + 12); double mw = w - 16, mh = alt, k = Math.Min(mw / c.Asp, mh), tw = Math.Min(mw, k * c.Asp), th = tw / c.Asp; c.Alvo = new Rect(x + 8 + (mw - tw) / 2, y + CAB + 4 + (mh - th) / 2, tw, th); x += w + VAO; } y += alt + CAB + 12 + VAO;
            }
            return new Size(maior + margem * 2, Math.Max(margem, y - VAO) + margem); // sem janelas, sobra so a margem
        }
        double AlturaQueCabe(double larg, double altura, double max, double margem) { double a = max; while (a > 60) { Size s = Arrumar(larg - margem * 2, a, margem); if (s.Height <= altura) return a; a *= .94; } return a; }

        void Cartoes(bool geral)
        {
            chao = new Canvas(); anel = new Border(); anel.CornerRadius = new CornerRadius(16); anel.Background = Tema.B(geral ? Color.FromArgb(70, Tema.Ac.R, Tema.Ac.G, Tema.Ac.B) : Tema.Alto); anel.BorderBrush = Tema.B(Tema.Ac); anel.BorderThickness = new Thickness(2); chao.Children.Add(anel);
            for (int i = 0; i < cartas.Count; i++)
            {
                Carta c = cartas[i]; int k = i; Grid g = new Grid(); c.G = g; g.Background = Brushes.Transparent; g.Width = c.Caixa.Width; g.Height = c.Caixa.Height; Canvas.SetLeft(g, c.Caixa.X); Canvas.SetTop(g, c.Caixa.Y); DockPanel cab = new DockPanel(); cab.VerticalAlignment = VerticalAlignment.Top; cab.Height = CAB; cab.Margin = new Thickness(12, 2, 8, 0);
                Fixado pin = Tema.C.Fixados.Find(delegate(Fixado f) { return Janelas.Combina(f, c.J); }); Func<double, FrameworkElement> icone = delegate(double t) { return pin != null ? Icones.App(pin.Nome, pin.Id, pin.Arquivo, null, pin.Icone, t) : Icones.App(c.J.Titulo, c.J.AppId, false, c.J.Exe, null, t); };
                FrameworkElement ic = icone(18); ic.Margin = new Thickness(0, 0, 8, 0); DockPanel.SetDock(ic, Dock.Left); cab.Children.Add(ic); if (geral) { Botao x = Ui.Mini("x", null, delegate { Janelas.Fechar(c.J.H); lista.Remove(c.J); Depois(260, delegate { if (Geral) Montar(false); }); }); x.Width = x.Height = 26; DockPanel.SetDock(x, Dock.Right); cab.Children.Add(x); }
                TextBlock tt = Ui.Rotulo(c.J.Titulo, 13.5); tt.Foreground = Tema.B(geral ? Colors.White : Tema.Tinta); cab.Children.Add(tt); g.Children.Add(cab);
                if (c.Id == IntPtr.Zero) { Border f = new Border(); f.Margin = new Thickness(8, CAB + 4, 8, 8); f.CornerRadius = new CornerRadius(10); f.Background = Tema.B(Tema.Pilula); FrameworkElement gr = icone(44); gr.HorizontalAlignment = HorizontalAlignment.Center; gr.VerticalAlignment = VerticalAlignment.Center; f.Child = gr; g.Children.Add(f); }
                g.Cursor = Cursors.Hand; g.MouseEnter += delegate { if (sel != k) { sel = k; Marcar(true); } }; g.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; sel = k; if (Geral) FecharGeral(c.J.H); else Soltar(); }; g.MouseUp += delegate(object s, MouseButtonEventArgs e) { if (e.ChangedButton == MouseButton.Middle) { sel = k; if (!Geral) FecharJanela(); else { Janelas.Fechar(c.J.H); lista.Remove(c.J); Depois(260, delegate { if (Geral) Montar(false); }); } } }; chao.Children.Add(g);
            }
        }
        static void Depois(double ms, Action a) { DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(ms); t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
        void Marcar(bool anima)
        {
            if (anel == null || sel < 0 || sel >= cartas.Count) { if (anel != null) anel.Visibility = Visibility.Hidden; return; } anel.Visibility = Visibility.Visible; Rect r = cartas[sel].Caixa; double[] v = { r.X, r.Y, r.Width, r.Height }; DependencyProperty[] p = { Canvas.LeftProperty, Canvas.TopProperty, WidthProperty, HeightProperty };
            for (int i = 0; i < 4; i++) if (anima) Anim.Para(anel, p[i], v[i], .28, true, null); else { anel.BeginAnimation(p[i], null); anel.SetValue(p[i], v[i]); }
        }
        // Coordenadas em unidades da janela; "k" de 0 (lugar de origem) a 1 (lugar final)
        void Pintar(double k, double op) { Pintar(cartas.ToArray(), k, op); }
        void Pintar(Carta[] l, double k, double op)
        {
            foreach (Carta c in l) { if (c.Id == IntPtr.Zero) continue; Rect a = c.Origem, b = c.Alvo; double x = a.X + (b.X - a.X) * k, y = a.Y + (b.Y - a.Y) * k, w = a.Width + (b.Width - a.Width) * k, h = a.Height + (b.Height - a.Height) * k; PROPS p = new PROPS(); p.flags = 1 | 4 | 8; p.dst.Left = Px(x); p.dst.Top = Px(y); p.dst.Right = Px(x + w); p.dst.Bottom = Px(y + h); p.opacidade = (byte)(255 * Math.Max(0, Math.Min(1, op))); p.visivel = true; DwmUpdateThumbnailProperties(c.Id, ref p); }
        }
        int Px(double v) { return (int)Math.Round(v * dpi); }
        void Parar() { vez++; if (quadro != null) CompositionTarget.Rendering -= quadro; quadro = null; if (obra != null) { Compasso.Parar(obra); obra = null; } }
        // As miniaturas andam no fio das animacoes; o "passo" nao pode tocar em nada da tela
        void Rodar(string nome, double ms, IEasingFunction f, Action<double> passo, Action fim)
        {
            Parar(); int meu = vez; Action acabou = fim == null ? (Action)null : delegate { Dispatcher.BeginInvoke(new Action(delegate { if (meu == vez) { obra = null; fim(); } })); }; obra = Compasso.Comecar(nome, Tema.C.Rapida ? Math.Min(ms, 280) : ms, f, delegate(double k, double q) { passo(k); }, null, acabou);
        }
        // Espera a janela, ainda escondida, ter dois quadros prontos: assim ela nunca aparece em branco
        void Quando(Action a) { Parar(); int n = 0; quadro = delegate { if (++n < 3) return; CompositionTarget.Rendering -= quadro; quadro = null; Medidor.Apareceu(); a(); }; CompositionTarget.Rendering += quadro; }
        MONITORINFO Tela_() { MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); return mi; }
        void Lugar(double x, double y, double w, double h, double raio) { Left = x; Top = y; Width = w; Height = h; SetWindowRgn(hwnd, raio > 0 ? CreateRoundRectRgn(0, 0, Px(w) + 1, Px(h) + 1, Px(raio * 2), Px(raio * 2)) : IntPtr.Zero, true); orX = x; orY = y; }

        void Mostrar(bool ja) { if (!visivel) Medidor.Pediu("alt+tab"); Medidor.Obra("montar alt+tab", delegate { Mostrar_(ja); }); }
        void Mostrar_(bool ja)
        {
            Parar(); FontFamily = Tema.Fonte; Background = Tema.B(Tema.Fundo); MONITORINFO mi = Tela_(); double tw = (mi.rcMonitor.Right - mi.rcMonitor.Left) / dpi, th = (mi.rcMonitor.Bottom - mi.rcMonitor.Top) / dpi; Registrar(lista); double alt = AlturaQueCabe(tw * .82, th * .82, Aj.N("tab.altura"), 18); Size s = Arrumar(tw * .82 - 36, alt, 18);
            Cartoes(false); Content = chao; Lugar(mi.rcMonitor.Left / dpi + (tw - s.Width) / 2, mi.rcMonitor.Top / dpi + (th - s.Height) / 2, s.Width, s.Height, 22); foreach (Carta c in cartas) { Rect a = c.Alvo; c.Origem = new Rect(a.X + a.Width * .04, a.Y + a.Height * .04, a.Width * .92, a.Height * .92); } Marcar(false);
            if (ja && visivel) { Pintar(1, 1); return; } visivel = true; Camuflar(true); if (!IsVisible) Show(); Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Pintar(0, 1); Carta[] l = cartas.ToArray();
            Quando(delegate { bool nua = true; Rodar("alt+tab", 140, Tema.Suave, delegate(double k) { Pintar(l, k, 1); if (nua) { nua = false; Camuflar(false); } }, null); });
        }
        void Sumir() { if (!visivel) return; visivel = false; Parar(); Camuflar(true); int meu = vez; Dispatcher.BeginInvoke(new Action(delegate { if (meu == vez && !visivel) Fim(); }), DispatcherPriority.Background); } // some na hora; o resto e limpo depois
        void Fim() { Camuflar(true); Tirar(); Content = null; chao = null; anel = null; fundo = null; faixa = null; Hide(); if (Width > 1000) { Width = 400; Height = 300; } Fluidez.Recolher(); }

        // ---------- Win+Tab: tudo aberto, com as areas de trabalho em cima ----------
        public void AlternarGeral() { if (Geral) FecharGeral(IntPtr.Zero); else if (!Ativo) { Geral = true; lista = Janelas_(); sel = 0; try { Montar(true); } catch (Exception e) { Registro.Erro("win+tab", e); Geral = false; visivel = true; Sumir(); } } }
        public void Confirmar() { if (Geral) FecharGeral(sel >= 0 && sel < lista.Count ? lista[sel].H : IntPtr.Zero); }
        static BitmapSource Papel()
        {
            string a = FundoTela.CaminhoAtual(); try { if (string.IsNullOrEmpty(a) || !System.IO.File.Exists(a)) return null; BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; b.DecodePixelWidth = 960; b.UriSource = new Uri(a); b.EndInit(); b.Freeze(); return b; } catch (Exception) { return null; }
        }
        void Montar(bool entrada) { if (entrada) Medidor.Pediu("win+tab"); Medidor.Obra("montar win+tab", delegate { Montar_(entrada); }); }
        void Montar_(bool entrada)
        {
            Parar(); FontFamily = Tema.Fonte; MONITORINFO mi = Tela_(); double tw = (mi.rcMonitor.Right - mi.rcMonitor.Left) / dpi, th = (mi.rcMonitor.Bottom - mi.rcMonitor.Top) / dpi, mx = mi.rcMonitor.Left / dpi, my = mi.rcMonitor.Top / dpi; Registrar(lista); sel = Math.Min(sel, lista.Count - 1);
            const double TOPO = 118; double alt = AlturaQueCabe(tw * .92, th - TOPO - 30, Math.Min(420, th * .5), 0); Size s = Arrumar(tw * .92, alt, 0); double dx = (tw - s.Width) / 2, dy = TOPO + (th - TOPO - s.Height) / 2; foreach (Carta c in cartas) { c.Alvo.Offset(dx, dy); c.Caixa.Offset(dx, dy); }
            foreach (Carta c in cartas) { RECT r; if (c.Id != IntPtr.Zero && !NatJ.IsIconic(c.J.H) && NatJ.GetWindowRect(c.J.H, out r)) c.Origem = new Rect(r.Left / dpi - mx, r.Top / dpi - my, Math.Max(1, (r.Right - r.Left) / dpi), Math.Max(1, (r.Bottom - r.Top) / dpi)); else c.Origem = c.Alvo; }
            Cartoes(true); fundo = new Grid(); fundo.Background = Tema.B(Tema.Fundo); BitmapSource p = FundoTela.Copia(42); bool ja = p != null; if (!ja) p = Papel(); if (p != null) { Image i = new Image(); i.Source = p; i.Stretch = Stretch.UniformToFill; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.Linear); fundo.Children.Add(i); } Border escuro = new Border(); escuro.Background = Tema.B(Color.FromArgb(150, 0, 0, 0)); if (!ja) fundo.Children.Add(escuro); fundo.Children.Add(chao); fundo.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs e) { FecharGeral(IntPtr.Zero); };
            Areas_(); fundo.Children.Add(faixa); if (cartas.Count == 0) { TextBlock t = Ui.Texto("Nenhuma janela aberta nesta área", 18, Colors.White, false); t.HorizontalAlignment = HorizontalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; fundo.Children.Add(t); }
            Content = fundo; Lugar(mx, my, tw, th, 0); Marcar(false); visivel = true; if (!entrada) { Pintar(1, 1); return; }
            Camuflar(true); if (!IsVisible) Show(); Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Pintar(0, 1); Canvas ch = chao; StackPanel fx = faixa; ch.Opacity = fx.Opacity = 0; Carta[] l = cartas.ToArray(); // cada janela sai do lugar onde esta e vai para a grade
            Quando(delegate { bool nua = true; Anim.Para(fx, OpacityProperty, 1, .3, true, null); Anim.Para(ch, OpacityProperty, 1, .45, true, null); Rodar("win+tab", Tema.Ms * .38, Tema.Suave, delegate(double k) { Pintar(l, k, 1); if (nua) { nua = false; Camuflar(false); } }, null); });
        }
        void Areas_()
        {
            faixa = new StackPanel(); faixa.Orientation = Orientation.Horizontal; faixa.HorizontalAlignment = HorizontalAlignment.Center; faixa.VerticalAlignment = VerticalAlignment.Top; faixa.Margin = new Thickness(0, 22, 0, 0); Estado e = barra.Est;
            for (int i = 0; i < e.Areas; i++)
            {
                int k = i; StackPanel s = new StackPanel(); s.Margin = new Thickness(18, 8, 18, 8); TextBlock t = Ui.Rotulo("Área " + (i + 1), 14.5); t.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(t); BitmapSource ic = i < e.Icones.Count ? e.Icones[i] : null; FrameworkElement f = ic != null ? (FrameworkElement)Icones.Imagem(ic, 22) : Icones.Traco("desk", 22); f.Margin = new Thickness(0, 6, 0, 0); f.HorizontalAlignment = HorizontalAlignment.Center; s.Children.Add(f);
                Botao b = new Botao(s, null, delegate { if (k == barra.Est.Atual) return; barra.IrPara(k); Trocou(); }); b.Direito = delegate { barra.FecharArea(k); Trocou(); }; b.Meio = b.Direito; b.CornerRadius = new CornerRadius(16); b.MinWidth = 120; b.Margin = new Thickness(5, 0, 5, 0); b.Fundo(Tema.Pilula); b.Ativo = i == e.Atual; b.ToolTip = null; faixa.Children.Add(b);
            }
            Botao mais = new Botao(Icones.Traco("plus", 22), null, delegate { barra.NovaArea(); Trocou(); }); mais.Width = 64; mais.CornerRadius = new CornerRadius(16); mais.Margin = new Thickness(5, 0, 5, 0); mais.Fundo(Tema.Pilula); faixa.Children.Add(mais); faixa.MouseLeftButtonUp += delegate(object o, MouseButtonEventArgs a) { a.Handled = true; };
        }
        void Trocou() { foreach (Carta c in cartas) { if (c.Id == IntPtr.Zero) continue; PROPS p = new PROPS(); p.flags = 4; p.opacidade = 60; DwmUpdateThumbnailProperties(c.Id, ref p); } Depois(520, delegate { if (!Geral) return; lista = Janelas_(); sel = 0; Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); Montar(false); }); }
        void FecharGeral(IntPtr h)
        {
            if (!Geral) return; Geral = false; visivel = false; if (h != IntPtr.Zero) Janelas.Forcar(h); Grid f = fundo; Canvas ch = chao; StackPanel fx = faixa; if (h != IntPtr.Zero && f != null) foreach (Carta c in cartas) if (c.J.H == h && c.Id != IntPtr.Zero) { Rect a = c.Origem; DwmUnregisterThumbnail(c.Id); DwmRegisterThumbnail(hwnd, h, out c.Id); c.Origem = a; } // a escolhida passa por cima das outras
            lista = new List<Janela>(); if (ch != null) Anim.Para(ch, OpacityProperty, 0, .1, true, null); if (fx != null) Anim.Para(fx, OpacityProperty, 0, .15, true, null); Carta[] l = cartas.ToArray();
            Rodar("win+tab", Tema.Ms * .22, Tema.Suave, delegate(double k) { Pintar(l, 1 - k, 1); if (k >= 1) Camuflar(true); }, Fim);
        }
    }
}
