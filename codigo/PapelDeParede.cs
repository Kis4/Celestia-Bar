// Papel de parede com relogio. A imagem e montada uma vez e so a faixa do relogio e refeita, a cada minuto.
// Vive em uma thread propria: a janela fica ligada a do explorer e nao pode segurar a barra, nem o contrario.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public class FundoTela
    {
        delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct WNDCLASS { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icone, cursor, fundo; public string menu, nome; }
        [StructLayout(LayoutKind.Sequential)] struct PAINTSTRUCT { public IntPtr hdc; public int erase; public RECT rc; public int a, b; public long r1, r2, r3, r4; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WNDCLASS c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr BeginPaint(IntPtr h, out PAINTSTRUCT p);
        [DllImport("user32.dll")] static extern bool EndPaint(IntPtr h, ref PAINTSTRUCT p);
        [DllImport("user32.dll")] static extern bool InvalidateRect(IntPtr h, ref RECT r, bool e);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint op);

        readonly double dpi; double esq, dir; Dispatcher disp; readonly ManualResetEvent pronto = new ManualResetEvent(false); WndProc proc; DispatcherTimer relogio;
        IntPtr hwnd, pai; Tela tela; BitmapSource faixaTras, faixaFrente; int faixaY; string visto; int falhas; bool alterou;

        public FundoTela(double d, double e, double r)
        {
            viva = this;
            dpi = d; esq = e; dir = r; Thread t = new Thread(Rodar); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start(); pronto.WaitOne();
        }
        void Rodar()
        {
            disp = Dispatcher.CurrentDispatcher; disp.UnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Registro.Erro("papel de parede", e.Exception); e.Handled = true; };
            proc = Janela; WNDCLASS c = new WNDCLASS(); c.proc = proc; c.nome = "BarraLateralFundo"; RegisterClass(ref c);
            relogio = new DispatcherTimer(DispatcherPriority.Background, disp); relogio.Tick += delegate { Tique(); }; pronto.Set(); disp.BeginInvoke(new Action(Refazer)); Dispatcher.Run();
        }
        public void Atualizar(double e, double r) { disp.BeginInvoke(new Action(delegate { esq = e; dir = r; Refazer(); })); }
        public void Fechar() { disp.Invoke(new Action(Soltar)); disp.BeginInvokeShutdown(DispatcherPriority.Normal); }

        IntPtr Janela(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            if (m == 0x14) return new IntPtr(1);
            if (m == 0x0F)
            {
                PAINTSTRUCT p; IntPtr dc = BeginPaint(h, out p); Tela t = tela;
                if (t != null) BitBlt(dc, p.rc.Left, p.rc.Top, p.rc.Right - p.rc.Left, p.rc.Bottom - p.rc.Top, t.Dc, p.rc.Left, p.rc.Top, 0x00CC0020);
                EndPaint(h, ref p); return IntPtr.Zero;
            }
            return DefWindowProc(h, m, w, l);
        }

        // Copia do que esta pintado agora, na metade do tamanho (usada pelo Win+Tab)
        static FundoTela viva; static readonly object trava = new object();
        public static BitmapSource Copia(int luz)
        {
            lock (trava)
            {
                FundoTela v = viva; Tela t = v == null ? null : v.tela; if (t == null || !Tema.C.Fundo) return null; int w = t.W / 2, h = t.H / 2; int[] a = new int[t.W], r = new int[w * h]; int k = luz * 256 / 100;
                for (int y = 0; y < h; y++) { Marshal.Copy(new IntPtr(t.Bits.ToInt64() + (long)y * 2 * t.W * 4), a, 0, t.W); for (int x = 0; x < w; x++) { uint p = (uint)a[x * 2], q = (uint)a[x * 2 + 1]; p = (p >> 1 & 0x7F7F7F) + (q >> 1 & 0x7F7F7F); r[y * w + x] = (int)(((p & 0xFF00FF) * (uint)k >> 8 & 0xFF00FF) | ((p & 0xFF00) * (uint)k >> 8 & 0xFF00)); } }
                BitmapSource b = BitmapSource.Create(w, h, 96, 96, PixelFormats.Bgr32, null, r, w * 4); b.Freeze(); return b;
            }
        }
        public static void Repintar() { FundoTela v = viva; if (v == null || v.hwnd == IntPtr.Zero || v.tela == null) return; RECT r; r.Left = r.Top = 0; r.Right = v.tela.W; r.Bottom = v.tela.H; InvalidateRect(v.hwnd, ref r, false); }
        // Um pedaco do papel de parede, ponto a ponto, do jeito que esta na tela
        public static bool Recorte(int x, int y, int w, int h, int[] px)
        {
            lock (trava)
            {
                FundoTela v = viva; Tela t = v == null || v.hwnd == IntPtr.Zero ? null : v.tela; if (t == null || !Tema.C.Fundo || t.W < w || t.H < h) return false; x = Math.Max(0, Math.Min(t.W - w, x)); y = Math.Max(0, Math.Min(t.H - h, y));
                for (int i = 0; i < h; i++) Marshal.Copy(new IntPtr(t.Bits.ToInt64() + ((long)(y + i) * t.W + x) * 4), px, i * w, w); return true;
            }
        }
        public static string CaminhoAtual()
        {
            Config c = Tema.C; string pais = System.IO.Path.Combine(Registro.Pasta, "recursos", "paisagem.jpg");
            if (!c.Fundo || c.FundoTipo == 1) return Sistema.PapelDoWindows(); if (c.FundoTipo == 3) return PapelDaPasta.Atual() ?? pais;
            if (c.FundoTipo == 2 && !string.IsNullOrEmpty(c.FundoImagem) && File.Exists(c.FundoImagem)) return c.FundoImagem;
            return pais;
        }
        static string Frente()
        {
            Config c = Tema.C; if (c.FundoTipo == 0) return System.IO.Path.Combine(Registro.Pasta, "recursos", "paisagem-frente.png");
            return c.FundoTipo == 2 ? c.FundoFrente : null;
        }
        // Le a imagem ja no tamanho da tela, para nao ocupar memoria a toa
        static BitmapSource Abrir(string arq, int w, int a)
        {
            if (string.IsNullOrEmpty(arq) || !File.Exists(arq)) return null;
            try
            {
                double iw, ia; using (FileStream f = File.OpenRead(arq)) { BitmapFrame q = BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0]; iw = q.PixelWidth; ia = q.PixelHeight; }
                double k = Math.Max(w / iw, a / ia); BitmapImage b = new BitmapImage(); b.BeginInit(); b.CacheOption = BitmapCacheOption.OnLoad; b.CreateOptions = BitmapCreateOptions.IgnoreImageCache; if (k < .95) b.DecodePixelWidth = (int)Math.Ceiling(iw * k); b.UriSource = new Uri(arq); b.EndInit(); b.Freeze(); return b;
            }
            catch (Exception e) { Registro.Erro("papel de parede " + arq, e); return null; }
        }
        // Sem nada por cima, a imagem vai do arquivo para a tela aos poucos, sem nenhuma copia inteira no meio do caminho
        static bool Direto(string arq, Tela t)
        {
            if (string.IsNullOrEmpty(arq) || !File.Exists(arq)) return false;
            try
            {
                using (FileStream f = new FileStream(arq, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    BitmapFrame q = BitmapDecoder.Create(f, BitmapCreateOptions.DelayCreation | BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None).Frames[0]; double k = Math.Max((double)t.W / q.PixelWidth, (double)t.H / q.PixelHeight); BitmapSource b = q; if (Math.Abs(k - 1) > .0005) { TransformedBitmap z = new TransformedBitmap(q, new ScaleTransform(k * 1.0002, k * 1.0002)); RenderOptions.SetBitmapScalingMode(z, BitmapScalingMode.HighQuality); b = z; }
                    FormatConvertedBitmap c = new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0); if (c.PixelWidth < t.W || c.PixelHeight < t.H) return false; const int LOTE = 128; int x = (c.PixelWidth - t.W) / 2, y = (c.PixelHeight - t.H) / 2;
                    for (int i = 0; i < t.H; i += LOTE) { int n = Math.Min(LOTE, t.H - i); c.CopyPixels(new Int32Rect(x, y + i, t.W, n), new IntPtr(t.Bits.ToInt64() + (long)i * t.W * 4), n * t.W * 4, t.W * 4); } return true;
                }
            }
            catch (Exception e) { Registro.Erro("papel de parede direto", e); return false; }
        }
        static Rect Cobrir(BitmapSource b, int w, int a) { double k = Math.Max((double)w / b.PixelWidth, (double)a / b.PixelHeight), bw = b.PixelWidth * k, ba = b.PixelHeight * k; return new Rect((w - bw) / 2, (a - ba) / 2, bw, ba); }
        static RenderTargetBitmap Pintar(int w, int a, Action<DrawingContext> f)
        {
            DrawingVisual v = new DrawingVisual(); RenderOptions.SetBitmapScalingMode(v, BitmapScalingMode.HighQuality); using (DrawingContext d = v.RenderOpen()) f(d);
            RenderTargetBitmap r = new RenderTargetBitmap(w, a, 96, 96, PixelFormats.Pbgra32); r.Render(v); r.Freeze(); return r;
        }
        static BitmapSource Faixa(BitmapSource b, int w, int a, int y, int h) { Rect r = Cobrir(b, w, a); r.Y -= y; return Pintar(w, h, delegate(DrawingContext d) { d.DrawImage(b, r); }); }

        // A camada do explorer entre o papel de parede e os icones. Outros programas tambem tem janelas "WorkerW": so vale a que for do explorer, visivel e do tamanho da tela
        static bool Serve(IntPtr w, uint dono, int larg, int alt) { uint p; RECT r; Nat.GetWindowThreadProcessId(w, out p); return p == dono && Nat.IsWindowVisible(w) && FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero && NatJ.GetWindowRect(w, out r) && r.Right - r.Left >= larg && r.Bottom - r.Top >= alt; }
        static IntPtr Procurar(IntPtr prog, int larg, int alt)
        {
            uint dono; Nat.GetWindowThreadProcessId(prog, out dono); IntPtr achou = IntPtr.Zero;
            Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { if (FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true; IntPtr w = IntPtr.Zero; while ((w = FindWindowEx(IntPtr.Zero, achou == IntPtr.Zero && w == IntPtr.Zero ? h : w, "WorkerW", null)) != IntPtr.Zero) if (Serve(w, dono, larg, alt)) { achou = w; break; } return achou == IntPtr.Zero; }, IntPtr.Zero);
            if (achou == IntPtr.Zero) { IntPtr w = IntPtr.Zero; while ((w = FindWindowEx(prog, w, "WorkerW", null)) != IntPtr.Zero) if (Serve(w, dono, larg, alt)) { achou = w; break; } } // versoes novas guardam a camada dentro do Progman
            return achou;
        }
        // Windows 11 24H2: icones e papel de parede vivem dentro do Progman, que nao tem desenho proprio. A nossa janela entra ali, transparente a 255, abaixo dos icones e acima do papel do Windows
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte alfa, uint f);
        static bool Erguida(IntPtr h) { return h != IntPtr.Zero && (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 0x200000) != 0 && FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero; }
        void Encaixar(IntPtr prog)
        {
            SetLayeredWindowAttributes(hwnd, 0, 255, 2); IntPtr icones = FindWindowEx(prog, IntPtr.Zero, "SHELLDLL_DefView", null), papel = FindWindowEx(prog, IntPtr.Zero, "WorkerW", null); Nat.SetWindowPos(hwnd, icones, 0, 0, 0, 0, 0x13); if (papel != IntPtr.Zero) Nat.SetWindowPos(papel, new IntPtr(1), 0, 0, 0, 0, 0x13);
        }
        static IntPtr Camada(int larg, int alt)
        {
            IntPtr prog = FindWindow("Progman", null), x; if (prog == IntPtr.Zero) return IntPtr.Zero; if (Onze.Compilacao >= 26000) { if (FindWindowEx(prog, IntPtr.Zero, "WorkerW", null) == IntPtr.Zero) SendMessageTimeout(prog, 0x052C, new IntPtr(0xD), new IntPtr(1), 2, 1000, out x); if (Erguida(prog)) return prog; } IntPtr a = Procurar(prog, larg, alt); if (a != IntPtr.Zero) return a;
            foreach (int[] z in new[] { new[] { 0, 0 }, new[] { 0xD, 0 }, new[] { 0xD, 1 } }) { SendMessageTimeout(prog, 0x052C, new IntPtr(z[0]), new IntPtr(z[1]), 2, 1000, out x); a = Procurar(prog, larg, alt); if (a != IntPtr.Zero) return a; } return IntPtr.Zero;
        }
        // Sem a camada, quem aparece e o papel de parede do Windows. Em "centralizar", uma imagem maior que a tela parece com zoom.
        void SemCamada(int larg, int alt)
        {
            IntPtr prog = FindWindow("Progman", null); uint dono; Nat.GetWindowThreadProcessId(prog, out dono); string t = "sem camada; icones em"; int n = 0;
            Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { StringBuilder c = new StringBuilder(40); Nat.GetClassName(h, c, 40); string k = c.ToString(); if (k != "WorkerW" && k != "Progman") return true; bool tem = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero; uint p; RECT r; Nat.GetWindowThreadProcessId(h, out p); NatJ.GetWindowRect(h, out r); if (n++ < 12) t += " [" + k + (tem ? " icones" : "") + (p == dono ? "" : " outro programa") + (Nat.IsWindowVisible(h) ? " visivel " : " oculta ") + (r.Right - r.Left) + "x" + (r.Bottom - r.Top) + "]"; return true; }, IntPtr.Zero);
            Registro.Nota("papel.txt", t + "; ajuste do Windows: " + Sistema.AjustePapel()); if (Sistema.PreencherPapel()) Registro.Nota("papel.txt", "o papel de parede do Windows passou de centralizar para preencher");
        }

        void Refazer()
        {
            falhas = 0; visto = null; Medidor.Papel++; if (Tema.C.Fundo && Ceder()) return; Montar(); Marcar();
        }
        // Wallpaper Engine, Lively e parecidos desenham na mesma camada que nos. Quando um deles esta la, a imagem da barra sai da frente, e volta quando ele fecha
        bool cedido; public static bool Cedido { get { FundoTela v = viva; return v != null && v.cedido || Animado; } }
        bool Ceder()
        {
            uint dele = 0; bool ha = Tema.C.PapelConvive && Outro(out dele); if (ha) { dono = dele; sumiu = DateTime.MinValue; } else if (Tema.C.PapelConvive) ha = Volta(); if (!ha) { if (!cedido && hwnd == IntPtr.Zero && PapelContinuo.Esperando) { relogio.Interval = TimeSpan.FromSeconds(2); relogio.Start(); return true; } if (cedido) { cedido = false; falhas = 0; Registro.Nota("papel.txt", "o outro papel de parede saiu; o da barra voltou"); } return false; }
            if (!cedido) { cedido = true; Registro.Nota("papel.txt", "outro programa cuida do papel de parede; o da barra saiu da frente"); if (hwnd != IntPtr.Zero && NatJ.IsWindow(hwnd)) DestroyWindow(hwnd); hwnd = pai = IntPtr.Zero; faixaTras = faixaFrente = null; lock (trava) { Tela velha = tela; tela = null; if (velha != null) velha.Dispose(); } Avisar(); Fluidez.Recolher(); }
            relogio.Interval = TimeSpan.FromSeconds(2); relogio.Start(); return true;
        }
        // A janela do outro programa some por alguns segundos quando ele troca de papel, reinicia ou descansa durante um jogo. Voltar com a nossa imagem nessa hora a deixaria por cima da animacao
        uint dono; DateTime sumiu = DateTime.MinValue; static readonly string[] ANIMAM = { "wallpaper32", "wallpaper64", "Lively", "livelywpf" };
        public static bool Rodando { get { foreach (string n in ANIMAM) foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName(n)) using (p) return true; return false; } }
        bool Volta()
        {
            if (!cedido && hwnd != IntPtr.Zero) return false; bool roda = false; if (dono != 0) try { using (System.Diagnostics.Process p = System.Diagnostics.Process.GetProcessById((int)dono)) roda = !p.HasExited; } catch (Exception) { }
            foreach (string n in ANIMAM) { if (roda) break; foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName(n)) using (p) roda = true; }
            if (!cedido && !roda) return false; if (sumiu == DateTime.MinValue || Cheia.Agora) sumiu = DateTime.Now; return (DateTime.Now - sumiu).TotalSeconds < (roda ? 25 : 4);
        }
        // Resposta guardada por dois segundos, para quem pergunta a toda hora
        static bool animado; static int perguntou = Environment.TickCount - 60000;
        public static bool Animado { get { int t = Environment.TickCount; if (unchecked(t - perguntou) > 2000) { perguntou = t; try { animado = Outro(); } catch (Exception) { animado = false; } } return animado; } }
        // Uma janela de outro programa, visivel e cobrindo quase toda a tela principal, dentro da camada do papel de parede
        static string Classe(IntPtr h) { StringBuilder s = new StringBuilder(64); Nat.GetClassName(h, s, 64); return s.ToString(); }
        public static bool Outro() { uint q; return Outro(out q); }
        public static IntPtr JanelaDoOutro() { uint q; IntPtr h; return Outro(out q, out h) ? h : IntPtr.Zero; }
        // A janela do papel animado que cobre este monitor
        public static IntPtr JanelaEm(RECT m) { uint q; IntPtr h; return Outro(out q, out h, m) ? h : IntPtr.Zero; }
        public static bool Imagem(string arq, Tela t) { return Direto(arq, t); }
        static bool Outro(out uint quem) { IntPtr h; return Outro(out quem, out h); }
        static bool Outro(out uint quem, out IntPtr qual) { MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); if (Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi)) return Outro(out quem, out qual, mi.rcMonitor); quem = 0; qual = IntPtr.Zero; return false; }
        static bool Outro(out uint quem, out IntPtr qual, RECT m)
        {
            quem = 0; qual = IntPtr.Zero;
            IntPtr prog = FindWindow("Progman", null); if (prog == IntPtr.Zero) return false; uint dono, eu = (uint)System.Diagnostics.Process.GetCurrentProcess().Id; Nat.GetWindowThreadProcessId(prog, out dono); double area = (double)(m.Right - m.Left) * (m.Bottom - m.Top);
            List<IntPtr> pais = new List<IntPtr>(); pais.Add(prog); IntPtr w = IntPtr.Zero; while ((w = FindWindowEx(prog, w, "WorkerW", null)) != IntPtr.Zero) pais.Add(w); w = IntPtr.Zero; while ((w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero && pais.Count < 60) { uint q; Nat.GetWindowThreadProcessId(w, out q); if (q == dono && Nat.IsWindowVisible(w)) pais.Add(w); }
            foreach (IntPtr p in pais) { IntPtr f = IntPtr.Zero; while ((f = FindWindowEx(p, f, null, null)) != IntPtr.Zero) { uint q; RECT r; Nat.GetWindowThreadProcessId(f, out q); if (q == dono || q == eu || Classe(f) == "BarraLateralFundo" || !Nat.IsWindowVisible(f) || !NatJ.GetWindowRect(f, out r)) continue; double x = Math.Min(r.Right, m.Right) - Math.Max(r.Left, m.Left), y = Math.Min(r.Bottom, m.Bottom) - Math.Max(r.Top, m.Top); if (x > 0 && y > 0 && x * y > area * .8) { quem = q; qual = f; return true; } } } return false;
        }
        void Marcar() { DateTime n = DateTime.Now; relogio.Interval = hwnd == IntPtr.Zero ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(Math.Min((n - nasceu).TotalMinutes < 3 ? 1500 : 2500, (60 - n.Second) * 1000 - n.Millisecond + 40)); relogio.Start(); }
        void Tique()
        {
            if (!Tema.C.Fundo) { if (hwnd != IntPtr.Zero) Soltar(); relogio.Stop(); return; }
            if (Ceder()) return;
            if (hwnd == IntPtr.Zero || !NatJ.IsWindow(hwnd)) { hwnd = IntPtr.Zero; if (falhas++ < 60) Montar(); } // explorer ainda abrindo, ou reiniciado
            else { string t = Torto(); if (t == null) tentado = null; if (t != null && t != tentado) { tentado = t; bool passou = Tema.C.FundoTipo == 3 && t.StartsWith("a imagem mudou"); if (!passou) Registro.Nota("papel.txt", "refeito: " + t); Montar(); if (passou) PapelDaPasta.Trocou(); } else if (Tema.C.Relogio) Hora(); }
            Marcar();
        }

        // Ao ligar o PC, a resolucao, o arquivo do papel de parede e a janela do explorer podem mudar depois que a imagem ja foi montada
        string tentado, usado; readonly DateTime nasceu = DateTime.Now;
        static string Marca(string arq) { try { FileInfo f = new FileInfo(arq); return arq + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; } catch (Exception) { return arq; } }
        string Torto()
        {
            if (tela == null) return null; MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); if (!Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi)) return null; RECT m = mi.rcMonitor, r; int w = m.Right - m.Left, a = m.Bottom - m.Top;
            if (w != tela.W || a != tela.H) return "tela " + tela.W + "x" + tela.H + " virou " + w + "x" + a; if (NatJ.GetWindowRect(hwnd, out r) && (r.Left != m.Left || r.Top != m.Top || r.Right != m.Right || r.Bottom != m.Bottom)) return "janela em " + r.Left + "," + r.Top + " " + (r.Right - r.Left) + "x" + (r.Bottom - r.Top) + " e a tela " + w + "x" + a;
            string q = Marca(CaminhoAtual()); return q == usado ? null : "a imagem mudou: " + q;
        }

        void Montar()
        {
            if (!Tema.C.Fundo) { Soltar(); return; }
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi);
            int w = mi.rcMonitor.Right - mi.rcMonitor.Left, a = mi.rcMonitor.Bottom - mi.rcMonitor.Top; IntPtr cam = Camada(w, a); if (cam == IntPtr.Zero) { if (falhas == 6 && !Outro()) SemCamada(w, a); return; }
            string arq = CaminhoAtual(), arqF = Frente(); if (usado == null) Registro.Nota("papel.txt", "montado " + w + "x" + a + ": " + arq); usado = Marca(arq); Tela nova = new Tela(w, a); BitmapSource tras = null, frente = null; bool borra = Tema.C.FundoBorrao > 0; bool direto = !borra && (string.IsNullOrEmpty(arqF) || !File.Exists(arqF)) && Direto(arq, nova);
            if (!direto)
            {
                tras = borra ? Efeitos.Borrar(arq, w, a, Tema.C.FundoBorrao) : Abrir(arq, w, a); frente = Abrir(arqF, w, a); if (tras == null) { nova.Dispose(); Soltar(); return; }
                RenderTargetBitmap tudo = Pintar(w, a, delegate(DrawingContext d) { d.DrawImage(tras, Cobrir(tras, w, a)); if (frente != null) d.DrawImage(frente, Cobrir(frente, w, a)); }); tudo.CopyPixels(new Int32Rect(0, 0, w, a), nova.Bits, w * a * 4, w * 4);
            }
            Efeitos.Tingir(nova, Tema.C.FundoEscuro, Tema.C.FundoTinta, Tema.Ac);
            faixaTras = faixaFrente = null; lock (trava) { Tela velha = tela; tela = nova; if (velha != null) velha.Dispose(); }
            if (Tema.C.Relogio)
            {
                double td, th; Tamanhos(w, a, out td, out th); faixaY = Math.Min(a - 60, (int)(a * Tema.C.RelogioAltura / 100.0)); int fh = Math.Min(a - faixaY, (int)Math.Ceiling(td * 1.3 + th));
                faixaTras = direto || frente == null ? BitmapSource.Create(w, fh, 96, 96, PixelFormats.Bgr32, null, new IntPtr(nova.Bits.ToInt64() + (long)faixaY * w * 4), w * fh * 4, w * 4) : Faixa(tras, w, a, faixaY, fh); if (faixaTras.CanFreeze) faixaTras.Freeze(); if (frente != null) faixaFrente = Faixa(frente, w, a, faixaY, fh); visto = null; Hora();
            }
            RECT rc; NatJ.GetWindowRect(cam, out rc); int x = mi.rcMonitor.Left - rc.Left, y = mi.rcMonitor.Top - rc.Top;
            if (hwnd == IntPtr.Zero || pai != cam || !NatJ.IsWindow(hwnd))
            {
                if (hwnd != IntPtr.Zero) DestroyWindow(hwnd);
                bool dentro = Erguida(cam); hwnd = CreateWindowEx(dentro ? 0x08080000 : 0x08000000, "BarraLateralFundo", "", 0x40000000 | 0x10000000, x, y, w, a, cam, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); pai = cam; alterou = true; if (dentro && hwnd != IntPtr.Zero) Encaixar(cam);
                if (hwnd == IntPtr.Zero) Registro.Erro("papel de parede", new Exception("janela nao criada: " + Marshal.GetLastWin32Error()));
            }
            else Nat.SetWindowPos(hwnd, IntPtr.Zero, x, y, w, a, 0x14);
            RECT t; t.Left = 0; t.Top = 0; t.Right = w; t.Bottom = a; if (hwnd != IntPtr.Zero) InvalidateRect(hwnd, ref t, false); Avisar();
            Fluidez.Recolher();
        }
        // Quem copia pedacos do papel de parede (os cantos dos programas) refaz a copia agora, e de novo quando a imagem ja esta na tela
        void Avisar() { CantosApps.Repintar(); DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background, disp); t.Interval = TimeSpan.FromMilliseconds(350); t.Tick += delegate { t.Stop(); CantosApps.Repintar(); }; t.Start(); }
        static void Tamanhos(int w, int a, out double data, out double hora) { double k = Tema.C.RelogioTamanho / 100.0; hora = Math.Min(w * .27, a * .44) * k; data = Math.Max(14, w * .032 * k); }

        void Hora()
        {
            DateTime n = DateTime.Now; string h = Tema.C.Relogio12 ? n.ToString("h:mm") : n.ToString("HH:mm"); if (h == visto || faixaTras == null) return; visto = h; CultureInfo pt = CultureInfo.GetCultureInfo("pt-BR"); string d = n.ToString("dddd, d 'de' MMMM", pt); d = char.ToUpper(d[0]) + d.Substring(1);
            int w = tela.W, fh = faixaTras.PixelHeight; double td, th; Tamanhos(w, tela.H, out td, out th); Brush cor = Tema.B(Tema.Vidrar(Tema.Relogio, Tema.C.RelogioOpac)); cor.Freeze(); double margem = w * .03, lado = Math.Max(0, Math.Min(100, Tema.C.RelogioLado)) / 100.0, ini = esq * dpi + margem, util = w - esq * dpi - dir * dpi - margem * 2;
#pragma warning disable 618
            FormattedText fd = new FormattedText(d, pt, FlowDirection.LeftToRight, new Typeface(Tema.Fonte, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), td, cor), fz = new FormattedText(h, pt, FlowDirection.LeftToRight, new Typeface(Tema.Fonte, FontStyles.Normal, FontWeight.FromOpenTypeWeight(Math.Max(100, Math.Min(900, Tema.C.RelogioPeso))), FontStretches.Normal), th, cor);
#pragma warning restore 618
            RenderTargetBitmap r = Pintar(w, fh, delegate(DrawingContext c)
            {
                Rect f = new Rect(0, 0, w, fh); c.DrawImage(faixaTras, f); if (Tema.C.RelogioData) c.DrawText(fd, new Point(ini + (util - fd.Width) * lado, 0)); c.DrawText(fz, new Point(ini + (util - fz.Width) * lado, fd.Height + th * .79 - fz.Baseline)); if (faixaFrente != null) c.DrawImage(faixaFrente, f);
            });
            r.CopyPixels(new Int32Rect(0, 0, w, fh), new IntPtr(tela.Bits.ToInt64() + (long)faixaY * w * 4), w * fh * 4, w * 4);
            RECT z; z.Left = 0; z.Top = faixaY; z.Right = w; z.Bottom = faixaY + fh; if (hwnd != IntPtr.Zero) InvalidateRect(hwnd, ref z, false);
        }
        void Soltar()
        {
            relogio.Stop(); if (hwnd != IntPtr.Zero) DestroyWindow(hwnd); hwnd = IntPtr.Zero; lock (trava) if (tela != null) { tela.Dispose(); tela = null; } faixaTras = faixaFrente = null;
            if (alterou && !Outro()) { alterou = false; Sistema.RedesenharPapel(); Avisar(); } // com outro programa na camada, recarregar o papel do Windows faria a animacao dele piscar ou sumir
        }
    }
}
