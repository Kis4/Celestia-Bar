// Menus modernos: o do botao direito na area de trabalho e os do explorador novo.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace BarraLateral
{
    // Uma linha de menu. Filhos abre um submenu embutido; Rapida vai para a fileira de icones no topo; Nome null e um separador.
    public class Opcao { public string Nome, Icone, Tecla; public Action Fazer; public List<Opcao> Filhos; public bool Rapida, Perigo; public Opcao(string n, string i, Action a) { Nome = n; Icone = i; Fazer = a; } }

    public class MenuModerno : Window
    {
        static MenuModerno unico; readonly Border casca = new Border(); readonly Cortina cortina; readonly IntPtr hwnd; bool aberto; IntPtr antes; double dpi = 1; Point onde; public static Action AoFechar; public static readonly string[] Entradas = { "Descer", "Esmaecer", "Subir", "Da esquerda", "Da direita", "Na hora" };
        MenuModerno()
        {
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true; WindowStartupLocation = WindowStartupLocation.Manual; UseLayoutRounding = true; Title = "Menu"; Focusable = true; FocusVisualStyle = null; Content = casca; cortina = new Cortina(casca); cortina.Dy = -14; cortina.Passo = delegate(double k) { casca.Opacity = Math.Max(0, Math.Min(1, k * 1.5)); }; casca.RenderTransformOrigin = new Point(0, 0); Width = 288;
            hwnd = new WindowInteropHelper(this).EnsureHandle(); Fluidez.Janela(hwnd); dpi = HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice.M11; Nat.Estilo(hwnd, Nat.TOOLWINDOW); cortina.Ligar("menu", this, hwnd, true, delegate { return casca.Child as FrameworkElement; }); Deactivated += delegate { Sumir(); }; PreviewKeyDown += Teclas;
        }
        public static bool Aberto { get { return unico != null && unico.aberto; } }
        public static bool Eu(IntPtr h) { return unico != null && unico.hwnd == h; }
        public static void Fechar(bool voltar) { MenuModerno m = unico; if (m != null) m.Dispatcher.BeginInvoke(new Action(delegate { bool a = m.aberto; m.Sumir(); if (a && voltar) m.Voltar(); }), DispatcherPriority.Input); }
        public static void Aquecer() { if (unico != null) return; unico = new MenuModerno(); unico.casca.Opacity = 0; unico.Left = -4000; unico.Height = 200; unico.ShowActivated = false; unico.Show(); unico.Hide(); unico.ShowActivated = true; }
        public static void Encerrar() { if (unico != null) { unico.Close(); unico = null; } }
        // x e y em pixels da tela
        public static void Mostrar(int x, int y, List<Opcao> l) { if (unico == null) unico = new MenuModerno(); unico.Abrir(x, y, l); }

        void Abrir(int x, int y, List<Opcao> l)
        {
            Medidor.Pediu("menu"); if (!aberto) antes = Nat.GetForegroundWindow(); cortina.Parar(); aberto = true; FontFamily = Tema.Fonte; int an = Tema.C.MenuAnim; cortina.Dy = an == 0 ? -14 : an == 2 ? 18 : 0; cortina.Dx = an == 3 ? -22 : an == 4 ? 22 : 0; Width = Aj.N("menu.largura"); casca.Background = Tema.B(Tema.Vidrar(Aj.CorDe("MenuFundo") ?? Tema.Fundo, Tema.C.OpacMenu)); casca.CornerRadius = new CornerRadius(Aj.N("menu.raio")); casca.BorderBrush = Tema.B(Aj.CorDe("MenuLinha") ?? Tema.Alto); casca.BorderThickness = new Thickness(Aj.N("menu.borda")); casca.Padding = new Thickness(Aj.N("menu.margem")); casca.VerticalAlignment = VerticalAlignment.Top;
            StackPanel s = new StackPanel(); StackPanel topo = new StackPanel(); topo.Orientation = Orientation.Horizontal; topo.HorizontalAlignment = HorizontalAlignment.Center; topo.Margin = new Thickness(0, 2, 0, 6);
            if (!Tema.C.MenuSemRapidas) foreach (Opcao o in l) if (o.Rapida) { Opcao k = o; Botao b = new Botao(Icones.Traco(k.Icone, 19), k.Nome, delegate { Rodar(k); }); b.Width = b.Height = 42; b.Margin = new Thickness(3, 0, 3, 0); if (k.Perigo) b.Tom(Tema.Perigo); topo.Children.Add(b); }
            if (topo.Children.Count > 0) s.Children.Add(topo); foreach (Opcao o in l) if (!o.Rapida) s.Children.Add(Linha(o, 0)); casca.Child = s; onde = new Point(x / dpi, y / dpi); Medir();
            cortina.Por(0); if (!IsVisible) Show(); Activate(); Frente.Trazer(hwnd); Keyboard.Focus(this); Dispatcher.BeginInvoke(new Action(delegate { if (aberto) Keyboard.Focus(this); }), DispatcherPriority.Input); Nat.SetWindowPos(hwnd, new IntPtr(-1), 0, 0, 0, 0, 0x13); cortina.Ir(1, an == 5 ? 0 : Tema.Ms * .3, Tema.Suave, null); if (Tema.C.AnimCascata && !cortina.Voa) Anim.Cascata(s, -12);
        }
        void Medir()
        {
            casca.Measure(new Size(Width, double.PositiveInfinity)); double h = Math.Ceiling(casca.DesiredSize.Height) + 2; Rect a = SystemParameters.WorkArea; Height = Math.Min(h, a.Height); Left = Math.Min(onde.X - 2, a.Right - Width - 4); Top = Math.Max(a.Top, Math.Min(onde.Y - 2, a.Bottom - Height - 4));
        }
        FrameworkElement Linha(Opcao o, int nivel)
        {
            if (o.Nome == null) { Border r = new Border(); r.Height = 1; r.Background = Tema.B(Tema.Alto); r.Margin = new Thickness(10, 5, 10, 5); return r; }
            DockPanel d = new DockPanel(); d.Margin = new Thickness(11 + nivel * 14, 0, 11, 0); if (o.Icone != null && !Tema.C.MenuSemIcones) { FrameworkElement i = o.Icone.StartsWith("arquivo:") ? Icones.App(o.Nome, o.Icone.Substring(8), true, null, 18) : Icones.Traco(o.Icone, 17); i.Margin = new Thickness(0, 0, 12, 0); i.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(i, Dock.Left); d.Children.Add(i); }
            FrameworkElement seta = null; if (o.Filhos != null) { seta = Icones.Traco("up", 14); seta.RenderTransformOrigin = new Point(.5, .5); seta.RenderTransform = new RotateTransform(180); seta.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(seta, Dock.Right); d.Children.Add(seta); }
            else if (o.Tecla != null && !Tema.C.MenuSemTeclas) { TextBlock t = Ui.Texto(o.Tecla, 13, Tema.Apagada, false); t.VerticalAlignment = VerticalAlignment.Center; DockPanel.SetDock(t, Dock.Right); d.Children.Add(t); }
            d.Children.Add(Ui.Rotulo(o.Nome, Aj.N("menu.letra"))); Botao b = new Botao(d, null, null); b.Height = Aj.N("menu.linha"); b.CornerRadius = new CornerRadius(Math.Max(0, Math.Min(10, Aj.N("menu.raio") - 3))); if (o.Perigo) b.Tom(Tema.Perigo); if (o.Filhos == null) { b.Clique = delegate { Rodar(o); }; return b; }
            StackPanel g = new StackPanel(), sub = new StackPanel(); sub.ClipToBounds = true; sub.Visibility = Visibility.Collapsed; g.Children.Add(b); g.Children.Add(sub); bool ab = false;
            b.Clique = delegate { ab = !ab; Anim.Para((RotateTransform)seta.RenderTransform, RotateTransform.AngleProperty, ab ? 0 : 180, .4, true, null); if (ab && sub.Children.Count == 0) foreach (Opcao f in o.Filhos) sub.Children.Add(Linha(f, nivel + 1)); sub.Visibility = ab ? Visibility.Visible : Visibility.Collapsed; Medir(); if (ab) Anim.Cascata(sub, -14); }; return g;
        }
        void Voltar() { if (antes != IntPtr.Zero && antes != hwnd && NatJ.IsWindow(antes)) Frente.Trazer(antes); }
        void Rodar(Opcao o) { Sumir(); Voltar(); if (o.Fazer != null) Dispatcher.BeginInvoke(o.Fazer, DispatcherPriority.Background); }
        void Sumir() { foco = null; if (!aberto) return; aberto = false; if (AoFechar != null) AoFechar(); cortina.Ir(0, Tema.Ms * .12, Tema.Suave, delegate { if (!aberto) { Hide(); casca.Child = null; } }); }
        void Teclas(object s, KeyEventArgs e)
        {
            if (e.Key == Key.Escape) { e.Handled = true; Sumir(); Voltar(); }
            else if (e.Key == Key.Down || e.Key == Key.Up) { e.Handled = true; Mudar(e.Key == Key.Down ? 1 : -1); } else if (e.Key == Key.Enter) { e.Handled = true; if (foco != null && foco.Clique != null) foco.Clique(); }
        }
        Botao foco; void Mudar(int p) { List<Botao> l = new List<Botao>(); Juntar(casca.Child as Panel, l); if (l.Count == 0) return; int i = l.IndexOf(foco); if (foco != null) foco.Fundo(Colors.Transparent); foco = l[(i < 0 ? (p > 0 ? 0 : l.Count - 1) : (i + p + l.Count) % l.Count)]; foco.Fundo(Tema.Alto); }
        static void Juntar(Panel p, List<Botao> l) { if (p == null || p.Visibility != Visibility.Visible) return; foreach (UIElement u in p.Children) { Botao b = u as Botao; if (b != null) l.Add(b); else Juntar(u as Panel, l); } }
    }

    // Botao direito na area de trabalho. O gancho do mouse so existe enquanto a area de trabalho esta em uso.
    public static class MenuDesk
    {
        [StructLayout(LayoutKind.Sequential)] struct RATO { public POINT pt; public uint dados, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        delegate IntPtr Proc(int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr mod, uint th);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint f);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
        [DllImport("user32.dll")] static extern bool SendNotifyMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
        [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        [DllImport("oleacc.dll")] static extern int AccessibleObjectFromPoint(POINT p, [MarshalAs(UnmanagedType.IUnknown)] out object acc, [MarshalAs(UnmanagedType.Struct)] out object filho);
        static Proc guarda; static uint fio; static Barra barra; static volatile bool ligado;

        public static void Ligar(Barra b) { barra = b; ligado = Tema.C.MenuDesk || Tema.C.MesaDuplo; if (!ligado) { if (fio != 0) PostThreadMessage(fio, 0x8002, IntPtr.Zero, IntPtr.Zero); return; } if (fio == 0) { ManualResetEvent ok = new ManualResetEvent(false); Thread t = new Thread(delegate() { Rodar(ok); }); t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start(); ok.WaitOne(2000); } Frente(Nat.GetForegroundWindow()); }
        public static void Desligar() { ligado = false; if (fio != 0) PostThreadMessage(fio, 0x12, IntPtr.Zero, IntPtr.Zero); fio = 0; }
        static string Classe(IntPtr h) { StringBuilder s = new StringBuilder(64); Nat.GetClassName(h, s, 64); return s.ToString(); }
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] hs, bool todos, uint ms, uint quais);
        public static void Frente(IntPtr h) { if (ligado && fio != 0) PostThreadMessage(fio, 0x8001, IntPtr.Zero, IntPtr.Zero); }
        public static volatile bool Cheia; // com algo em tela cheia nao ha area de trabalho para vigiar

        static void Rodar(ManualResetEvent ok)
        {
            Medidor.Fio("menu da area de trabalho"); fio = GetCurrentThreadId(); MSG m; PeekMessage(out m, IntPtr.Zero, 0, 0, 0); guarda = Ouvir; IntPtr g = IntPtr.Zero; int rapido = 0, idade = 0; bool fim = false; ok.Set(); ThreadPool.QueueUserWorkItem(delegate { try { POINT p; NatJ.GetCursorPos(out p); object a, f; if (AccessibleObjectFromPoint(p, out a, out f) == 0 && a != null) Marshal.ReleaseComObject(a); } catch (Exception) { } }); // a primeira pergunta e lenta, entao ja fica feita
            while (!fim)
            {
                // Dez vezes por segundo ve se o mouse esta sobre a area de trabalho. O gancho so existe enquanto esta, entao o clique direito e sempre pego, venha de onde vier.
                // Confere mesmo com o mouse parado: a janela que estava na frente pode ter acabado de sair. Logo depois de uma troca de janela, olha mais vezes.
                MsgWaitForMultipleObjects(0, null, false, !ligado ? 0xFFFFFFFF : rapido > 0 ? 20u : Cheia ? 250u : 100u, 0x4FF); if (rapido > 0) rapido--; while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { if (m.m == 0x12) { fim = true; break; } if (m.m == 0x8001 || m.m == 0x8002) rapido = 100; } if (fim) break;
                POINT p; NatJ.GetCursorPos(out p); IntPtr lv; bool quer = ligado && (NaMesa(p, out lv) || MenuModerno.Aberto || estado == 1);
                if (g != IntPtr.Zero && estado == 0 && !MenuModerno.Aberto && Environment.TickCount - idade > 3000) { UnhookWindowsHookEx(g); g = IntPtr.Zero; } // com o PC muito ocupado o Windows descarta o gancho sem avisar; renovar garante que ele esta vivo
                if (quer && g == IntPtr.Zero) { estado = 0; idade = Environment.TickCount; g = SetWindowsHookEx(14, guarda, GetModuleHandle(null), 0); } else if (!quer && g != IntPtr.Zero) { UnhookWindowsHookEx(g); g = IntPtr.Zero; estado = 0; }
            }
            if (g != IntPtr.Zero) UnhookWindowsHookEx(g);
        }
        [DllImport("user32.dll")] static extern uint GetDoubleClickTime(); static POINT clique; static uint cliqueT;
        static int estado; // do botao direito: 0 solto, 1 ficou com a barra, 2 ficou com o Windows
        static IntPtr Ouvir(int n, IntPtr w, IntPtr l)
        {
            int m = w.ToInt32(); if (n < 0 || m == 0x200) return CallNextHookEx(IntPtr.Zero, n, w, l); // movimento passa direto
            if ((m == 0x201 || m == 0x204 || m == 0x207) && MenuModerno.Aberto) { RATO r = (RATO)Marshal.PtrToStructure(l, typeof(RATO)); if (!MenuModerno.Eu(WindowFromPoint(r.pt))) MenuModerno.Fechar(false); }
            if (m == 0x201 && Tema.C.MesaDuplo && !MenuModerno.Aberto)
            {
                RATO r = (RATO)Marshal.PtrToStructure(l, typeof(RATO)); bool dois = unchecked(r.time - cliqueT) <= GetDoubleClickTime() && Math.Abs(r.pt.X - clique.X) <= 4 && Math.Abs(r.pt.Y - clique.Y) <= 4; clique = r.pt; cliqueT = dois ? 0 : r.time; IntPtr lv;
                if (dois && NaMesa(r.pt, out lv)) ThreadPool.QueueUserWorkItem(delegate { if (Vazio(r.pt)) Comando(0x7402); });
            }
            if (Tema.C.MenuDesk && (m == 0x204 || m == 0x205))
            {
                RATO r = (RATO)Marshal.PtrToStructure(l, typeof(RATO)); IntPtr lv;
                if ((r.flags & 1) == 0)
                {
                    bool shift = (NatJ.GetAsyncKeyState(0x10) & 0x8000) != 0; // com Shift apertado vale o menu original
                    if (m == 0x204) { estado = !shift && NaMesa(r.pt, out lv) && Vazio(r.pt) ? 1 : 2; if (estado == 1) return new IntPtr(1); }
                    else { int e = estado; estado = 0; if (e == 1) { Chamar(r.pt, false); return new IntPtr(1); } if (e == 0 && !shift && NaMesa(r.pt, out lv) && Vazio(r.pt)) { SendNotifyMessage(lv, 0x1F, IntPtr.Zero, IntPtr.Zero); Chamar(r.pt, true); return new IntPtr(1); } }
                }
            }
            return CallNextHookEx(IntPtr.Zero, n, w, l);
        }
        static bool NaMesa(POINT p, out IntPtr lv) { lv = WindowFromPoint(p); string c = Classe(lv); if (c == "SysListView32") return Classe(GetParent(lv)) == "SHELLDLL_DefView"; return c == "SHELLDLL_DefView"; }
        // Pergunta ao Windows se ha um icone nesse ponto. Se ele estiver ocupado demais para responder, vale o menu novo.
        static bool Vazio(POINT p)
        {
            bool vazio = false; ManualResetEvent ok = new ManualResetEvent(false);
            ThreadPool.QueueUserWorkItem(delegate { try { object a, f; if (AccessibleObjectFromPoint(p, out a, out f) == 0) { vazio = !(f is int) || (int)f == 0; if (a != null) Marshal.ReleaseComObject(a); } } catch (Exception) { } ok.Set(); }); return !ok.WaitOne(180) || vazio;
        }
        static void Chamar(POINT p, bool soltar) { barra.Dispatcher.BeginInvoke(new Action(delegate { Abrir(p.X, p.Y); if (soltar) barra.Dispatcher.BeginInvoke(new Action(delegate { mouse_event(0x10, 0, 0, 0, UIntPtr.Zero); }), DispatcherPriority.Background); }), DispatcherPriority.Input); }

        static IntPtr Mesa(out IntPtr topo) { IntPtr achou = IntPtr.Zero, t = IntPtr.Zero; Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { IntPtr d = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null); if (d == IntPtr.Zero) return true; achou = d; t = h; return false; }, IntPtr.Zero); topo = t; return achou; }
        static void Comando(int c) { IntPtr t, d = Mesa(out t); if (d != IntPtr.Zero) NatJ.PostMessage(d, 0x111, new IntPtr(c), IntPtr.Zero); }
        static void NaMesaTeclas(params ushort[] v) { IntPtr t; Mesa(out t); if (t == IntPtr.Zero) return; BarraLateral.Frente.Trazer(t); ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(140); Nat.Teclas(v); }); }
        public static string PastaMesa { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }

        public static void Abrir(int x, int y)
        {
            if (TelaLogin.Fechada) return; List<Opcao> l = Opcoes(x, y); List<string> fora = Tema.C.MenuFora; l.RemoveAll(delegate(Opcao o) { return o.Nome != null && fora.Contains(o.Nome); });
            for (int i = l.Count - 1; i >= 0; i--) if (l[i].Nome == null && (i == l.Count - 1 || l[i + 1].Nome == null || l.FindIndex(delegate(Opcao o) { return !o.Rapida && o.Nome != null; }) > i)) l.RemoveAt(i); MenuModerno.Mostrar(x, y, l);
        }
        public const string CONFIGURAR = "Configurações da barra"; // esta linha nunca some: e por ela que se volta
        // Todas as linhas do menu, na ordem
        public static List<Opcao> Opcoes(int x, int y)
        {
            List<Opcao> l = new List<Opcao>(); string p = PastaMesa;
            l.Add(new Opcao("Nova pasta", "pastanova", delegate { Disco.NovaPasta(p); }) { Rapida = true }); l.Add(new Opcao("Colar", "colar", delegate { NaMesaTeclas(0x11, 0x56); }) { Rapida = true }); l.Add(new Opcao("Atualizar", "redo", delegate { Comando(0x7103); }) { Rapida = true });
            l.Add(new Opcao("Terminal aqui", "term", delegate { Disco.Terminal(p); }) { Rapida = true }); l.Add(new Opcao("Mostrar ou esconder os ícones", "olho", delegate { Comando(0x7402); }) { Rapida = true });
            l.Add(new Opcao("Novo", "plus", null) { Filhos = new List<Opcao> { new Opcao("Pasta", "folder", delegate { Disco.NovaPasta(p); }), new Opcao("Documento de texto", "jornal", delegate { Disco.NovoTexto(p); }) } });
            l.Add(new Opcao("Tamanho dos ícones", "mos", null) { Filhos = new List<Opcao> { new Opcao("Grandes", null, delegate { NaMesaTeclas(0x11, 0x10, 0x32); }), new Opcao("Médios", null, delegate { NaMesaTeclas(0x11, 0x10, 0x33); }), new Opcao("Pequenos", null, delegate { NaMesaTeclas(0x11, 0x10, 0x34); }) } });
            l.Add(new Opcao("Desfazer", "volta", delegate { NaMesaTeclas(0x11, 0x5A); }) { Tecla = "Ctrl+Z" }); l.Add(new Opcao(null, null, null));
            l.Add(new Opcao("Explorador de arquivos", "folder", delegate { Arquivos.Abrir(null); })); l.Add(new Opcao("Painel rápido", "dash", barra.AlternarTopo)); l.Add(new Opcao("Papel de parede e relógio", "img", delegate { Central.AbrirEm(barra, 2); })); if (Tema.C.FundoTipo == 3 && Tema.C.Fundo) l.Add(new Opcao("Próximo papel de parede", "depois", PapelDaPasta.Proximo));
            List<Opcao> ws = new List<Opcao>(); foreach (string t in new[] { "foto", "video", "hora", "clima", "musica", "nota", "tarefas" }) { string k = t; string[] z = Widgets.Tipo(k); ws.Add(new Opcao(z[1], z[2], delegate { Widgets.Novo(k); Central.Redesenhar(); })); } ws.Add(new Opcao("Todos os widgets", "mais", delegate { Central.AbrirEm(barra, Central.WIDGETS); })); l.Add(new Opcao("Adicionar widget", "plus", null) { Filhos = ws });
            l.Add(new Opcao(CONFIGURAR, "gear", delegate { Central.Abrir(barra); }));
            foreach (BotaoMeu b in Tema.C.Botoes) if (b.Menu) { BotaoMeu k = b; l.Add(new Opcao(k.Nome, string.IsNullOrEmpty(k.Icone) || k.Icone.Contains("\\") ? "ponto" : k.Icone, delegate { Bandeja.Rodar(k.Comando); })); } try { Personalizado.AoMontarMenu(l); } catch (Exception e) { Registro.Erro("Personalizado.cs", e); }
            l.Add(new Opcao(null, null, null)); l.Add(new Opcao("Configurações de exibição", "desk", delegate { Apps.Uri("ms-settings:display"); })); l.Add(new Opcao("Personalizar o Windows", "pincel", delegate { Apps.Uri("ms-settings:personalization"); }));
            l.Add(new Opcao("Mais opções do Windows", "mais", delegate { DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(160); t.Tick += delegate { t.Stop(); POINT a; NatJ.GetCursorPos(out a); SetCursorPos(x, y); mouse_event(8, 0, 0, 0, UIntPtr.Zero); mouse_event(0x10, 0, 0, 0, UIntPtr.Zero); }; t.Start(); }));
            return l;
        }
    }

    // Icones extras da bandeja: atalhos do Windows, da barra e os criados pelo usuario.
    public static class Bandeja
    {
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        public static bool Acordado;
        public static readonly Dictionary<string, string[]> Extras = new Dictionary<string, string[]> {
            { "config", new[] { "Configurações do Windows", "engrenagem" } }, { "acoes", new[] { "Central de ações", "sino" } }, { "arquivos", new[] { "Explorador de arquivos", "folder" } }, { "rapido", new[] { "Painel rápido", "dash" } }, { "barra", new[] { "Configurações da barra", "gear" } }, { "captura", new[] { "Capturar a tela", "recorte" } }, { "copiados", new[] { "Itens copiados", "colar" } }, { "emoji", new[] { "Emojis", "rosto" } },
            { "acordado", new[] { "Manter o PC acordado", "caneca" } }, { "noturna", new[] { "Luz noturna", "moon" } }, { "tela", new[] { "Tela e brilho", "sol" } }, { "projetar", new[] { "Projetar em outra tela", "desk" } }, { "tarefas", new[] { "Gerenciador de Tarefas", "pulso" } }, { "terminal", new[] { "Terminal", "term" } }, { "calc", new[] { "Calculadora", "calc" } }, { "lixeira", new[] { "Lixeira", "lixo" } }, { "atualizar", new[] { "Windows Update", "redo" } }, { "programas", new[] { "Programas instalados", "mos" } }, { "som", new[] { "Mixer de volume", "vol" } }, { "bloquear", new[] { "Bloquear", "lock" } } };
        // Paginas prontas para criar botoes proprios
        public static readonly string[][] Paginas = { new[] { "Aplicativos padrão", "ms-settings:defaultapps" }, new[] { "Armazenamento", "ms-settings:storagesense" }, new[] { "Rede e internet", "ms-settings:network" }, new[] { "Impressoras", "ms-settings:printers" }, new[] { "Mouse", "ms-settings:mousetouchpad" }, new[] { "Teclado", "ms-settings:typing" }, new[] { "Contas", "ms-settings:yourinfo" }, new[] { "Data e hora", "ms-settings:dateandtime" }, new[] { "Jogos", "ms-settings:gaming-gamebar" }, new[] { "Privacidade", "ms-settings:privacy" }, new[] { "Segurança do Windows", "windowsdefender:" }, new[] { "Sobre o PC", "ms-settings:about" }, new[] { "Painel de Controle", "control" }, new[] { "Dispositivos", "devmgmt.msc" }, new[] { "Editor de registro", "regedit" } };

        public static void Fazer(string id, Barra b)
        {
            switch (id)
            {
                case "config": Apps.Uri("ms-settings:"); break; case "acoes": Nat.Teclas(0x5B, 0x41); break; case "arquivos": Arquivos.Abrir(null); break; case "rapido": b.AlternarTopo(); break; case "barra": Central.Abrir(b); break; case "captura": Nat.Teclas(0x5B, 0x10, 0x53); break; case "copiados": Nat.Teclas(0x5B, 0x56); break; case "emoji": Nat.Teclas(0x5B, 0xBE); break;
                case "acordado": Acordado = !Acordado; SetThreadExecutionState(Acordado ? 0x80000003u : 0x80000000u); b.Bandeja(); break;
                case "noturna": Apps.Uri("ms-settings:nightlight"); break; case "tela": Apps.Uri("ms-settings:display"); break; case "projetar": Nat.Teclas(0x5B, 0x50); break; case "tarefas": Apps.Uri("taskmgr"); break; case "terminal": Disco.Terminal(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)); break; case "calc": Apps.Uri("calc"); break; case "lixeira": Apps.Uri("shell:RecycleBinFolder"); break; case "atualizar": Apps.Uri("ms-settings:windowsupdate"); break; case "programas": Apps.Uri("ms-settings:appsfeatures"); break; case "som": Apps.Uri("sndvol"); break; case "bloquear": TelaLogin.Trancar(); break;
            }
        }
        // Aceita endereco, pagina ms-settings:, programa, arquivo ou "programa argumentos"
        public static void Rodar(string c)
        {
            if (string.IsNullOrEmpty(c)) return; Apps.Fora(delegate { RodarJa(c.Trim()); });
        }
        static void RodarJa(string c)
        {
            try
            {
                string prog = c, arg = ""; if (c[0] == '"' && c.IndexOf('"', 1) > 0) { int k = c.IndexOf('"', 1); prog = c.Substring(1, k - 1); arg = c.Substring(k + 1).Trim(); } else if (!File.Exists(c) && !Directory.Exists(c) && !c.Contains("://") && c.IndexOf(' ') > 0) { int k = c.IndexOf(' '); prog = c.Substring(0, k); arg = c.Substring(k + 1); }
                ProcessStartInfo p = new ProcessStartInfo(Sistema.Do(prog), arg); p.UseShellExecute = true; p.WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile); if (File.Exists(prog)) p.WorkingDirectory = System.IO.Path.GetDirectoryName(prog); using (Process.Start(p)) { }
            }
            catch (Exception e) { Registro.Erro("comando " + c, e); }
        }
    }
}
