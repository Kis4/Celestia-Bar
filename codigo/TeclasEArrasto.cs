// Tecla Windows, opacidade de janelas, movimento de janelas e arrastar itens da barra.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;

namespace BarraLateral
{
    // Apertar e soltar so a tecla Windows abre a barra; combinacoes como Win+E continuam iguais.
    public static class Teclado
    {
        [StructLayout(LayoutKind.Sequential)] struct TECLA { public uint vk, scan, flags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        delegate IntPtr Proc(int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetWindowsHookEx(int id, Proc p, IntPtr mod, uint th);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int n, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string n);
        [DllImport("user32.dll")] static extern short GetKeyState(int k);
        static Proc guarda; static IntPtr gancho; static uint fio; static bool baixa, sozinha, comeu; static Action acao; static readonly HashSet<uint> comidas = new HashSet<uint>(); static readonly Dictionary<uint, int> vistas = new Dictionary<uint, int>();

        // Win e a tecla Windows sozinha; os outros atalhos vem prontos na lista. Null ou fora da lista fica com o Windows
        public static Action Win, Confirmar; public static Action<int, int> Andar; public static Action Soltou, Cancelar, FecharUma; public static volatile Regra[] Regras = new Regra[0];
        // Enquanto a pessoa escolhe as teclas de um atalho, tudo o que ela aperta vem para ca: modificadores e tecla (0 enquanto so ha modificadores)
        public static Action<int, int> Captar;
        public static Func<int, bool> Baixa = delegate(int k) { return (NatJ.GetAsyncKeyState(k) & 0x8000) != 0; };
        static int dono; static volatile bool preso; // dono: o modificador que segura a troca de janelas aberta
        // Com a tela de login fechada, nenhum atalho que troca de janela ou abre programa passa
        static int ultima; public static void Prender(bool v) { preso = v; Ligar(); if (v && fio != 0) PostThreadMessage(fio, 0x8001, IntPtr.Zero, IntPtr.Zero); }
        static bool Proibida(uint k, bool alt)
        {
            bool c = Baixa(0x11); return k == 0x5B || k == 0x5C || k == 0x5D || k == 0x5F || alt && (k == 9 || k == 0x1B || k == 0x20 || k == 0x73 || k == 0x0D) || c && (k == 0x1B || k == 0x20) || k >= 0xA6 && k <= 0xAC || k >= 0xB4 && k <= 0xB7;
        }
        public static void Ligar()
        {
            acao = Win; bool sim = preso || Win != null || Regras.Length > 0 || Captar != null; if (sim == (fio != 0)) return;
            if (!sim) { PostThreadMessage(fio, 0x12, IntPtr.Zero, IntPtr.Zero); fio = 0; return; }
            ManualResetEvent ok = new ManualResetEvent(false);
            Thread t = new Thread(delegate()
            {
                Medidor.Fio("teclado"); uint eu = GetCurrentThreadId(); fio = eu; guarda = Ouvir; gancho = SetWindowsHookEx(13, guarda, GetModuleHandle(null), 0); ok.Set();
                MSG m; // o Windows solta o gancho sem avisar quando o PC engasga, e ai os atalhos paravam e a tela de login deixava teclas passarem: ele e renovado sempre
                using (Timer novo = new Timer(delegate { PostThreadMessage(eu, 0x8001, IntPtr.Zero, IntPtr.Zero); }, null, 30000, 30000)) while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
                {
                    if (m.m != 0x8001 || !preso && Captar != null || (dono != 0 || comidas.Count > 0 || baixa) && unchecked(Environment.TickCount - ultima) < 5000) continue; IntPtr g = SetWindowsHookEx(13, guarda, GetModuleHandle(null), 0); if (g == IntPtr.Zero) continue; UnhookWindowsHookEx(gancho); gancho = g;
                }
                UnhookWindowsHookEx(gancho);
            });
            t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start(); ok.WaitOne(2000);
        }
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int e);
        // Em tela cheia a tecla pode ficar com o jogo. O Windows sabe dizer quando a tela e exclusiva; o resto e janela sem borda
        static bool SoDoJogo() { if (!Cheia.Agora) return false; bool c = Tema.C.BuscaCheia, s = Tema.C.BuscaSemBorda; if (c == s) return !c; int e; return SHQueryUserNotificationState(out e) == 0 && e == 3 ? !c : !s; }
        static bool PulaBusca() { if (SoDoJogo()) return true; uint pid; Nat.GetWindowThreadProcessId(Nat.GetForegroundWindow(), out pid); string e = Janelas.NomeExe(pid); return e != null && Tema.C.BuscaFora.Contains(e); }
        static readonly IntPtr UM = new IntPtr(1);
        static bool Do(int d, uint vk) { return d == 2 ? vk == 0x12 || vk == 0xA4 || vk == 0xA5 : d == 1 ? vk == 0x11 || vk == 0xA2 || vk == 0xA3 : d == 8 && (vk == 0x5B || vk == 0x5C); }
        static bool Segura(int d) { return d == 8 ? Baixa(0x5B) || Baixa(0x5C) : Baixa(d == 2 ? 0x12 : 0x11); }
        static void Acabou() { dono = 0; if (Soltou != null) Soltou(); }
        static bool Modificador(uint vk) { return vk >= 0x10 && vk <= 0x12 || vk >= 0xA0 && vk <= 0xA5 || vk == 0x5B || vk == 0x5C; }
        // O AltGr chega como Ctrl+Alt, e e com ele que se escreve / e ? em muitos teclados: ele nunca vale como atalho
        static int Mods(bool alt) { bool c = Baixa(0x11); return c && alt && Baixa(0xA5) && !Baixa(0xA4) ? -1 : (c ? 1 : 0) | (alt ? 2 : 0) | (Baixa(0x10) ? 4 : 0) | (baixa ? 8 : 0); }
        static Regra Achar(int mods, uint vk)
        {
            if (mods < 0) return null; Regra troca = null; foreach (Regra r in Regras) { if (r.Tecla != vk) continue; if (r.Mod == mods) return r; if (r.Tipo == 1 && (r.Mod | 4) == mods) troca = r; } return troca; // na troca de janelas, o Shift anda para tras
        }
        // true: a tecla e nossa e o Windows nao deve ve-la
        static bool Nossa(uint vk, bool desce, bool alt)
        {
            if (Modificador(vk)) { if (!desce && dono != 0 && Do(dono, vk)) Acabou(); return false; }
            if (!desce) return comidas.Remove(vk);
            if (Alternar.Ativo || Alternar.Geral)
            {
                int dx = vk == 0x27 ? 1 : vk == 0x25 ? -1 : 0, dy = vk == 0x28 ? 1 : vk == 0x26 ? -1 : 0; if (dx != 0 || dy != 0) { comidas.Add(vk); Andar(dx, dy); return true; }
                if (vk == 0x1B) { comidas.Add(vk); dono = 0; Cancelar(); return true; } if (vk == 0x0D && Alternar.Geral) { comidas.Add(vk); Confirmar(); return true; } if (vk == 0x2E && Alternar.Ativo) { comidas.Add(vk); FecharUma(); return true; }
            }
            int mods = Mods(alt); Regra r = Achar(mods, vk); if (r == null) return false; if (r.Tipo == 2 ? PulaBusca() : r.SoJanela && Cheia.Agora) return false;
            if (baixa) { sozinha = false; comeu = true; } bool nova = comidas.Add(vk);
            if (r.Tipo == 1) { if (Alternar.Geral) return true; if (dono == 0) { dono = (r.Mod & 2) != 0 ? 2 : (r.Mod & 8) != 0 ? 8 : 1; if (alt) Nat.Teclas(0xE8); } r.Fazer((mods & 4) != 0 && (r.Mod & 4) == 0 ? -1 : 1); return true; }
            if (!nova && !r.Repete) return true; if (alt && nova) Nat.Teclas(0xE8); r.Fazer(1); return true; // a tecla vazia evita que o Alt abra o menu do programa
        }
        static bool Captando(Action<int, int> c, uint vk, bool desce, bool alt)
        {
            int m = (Baixa(0x11) ? 1 : 0) | (alt ? 2 : 0) | (Baixa(0x10) ? 4 : 0) | (baixa ? 8 : 0); if (Modificador(vk)) { int e = vk == 0x5B || vk == 0x5C ? 8 : vk == 0x10 || vk == 0xA0 || vk == 0xA1 ? 4 : vk == 0x11 || vk == 0xA2 || vk == 0xA3 ? 1 : 2; if (e == 8) { sozinha = false; comeu = true; } else if (e == 2 && desce) Nat.Teclas(0xE8); c(desce ? m | e : m & ~e, 0); return false; }
            if (!desce) return comidas.Remove(vk); if (comidas.Add(vk)) c(m, (int)vk); return true;
        }
        static IntPtr Ouvir(int n, IntPtr w, IntPtr l)
        {
            ultima = Environment.TickCount;
            if (n >= 0)
            {
                TECLA k = (TECLA)Marshal.PtrToStructure(l, typeof(TECLA)); int m = w.ToInt32(); bool desce = m == 0x100 || m == 0x104;
                if ((k.flags & 0x10) == 0) // ignora teclas simuladas, inclusive as da propria barra
                {
                    if (preso) { if (desce && Proibida(k.vk, (k.flags & 0x20) != 0 || Baixa(0x12))) return UM; if (!desce) { comidas.Remove(k.vk); if (k.vk == 0x5B || k.vk == 0x5C) baixa = sozinha = comeu = false; } return CallNextHookEx(gancho, n, w, l); }
                    Action<int, int> cap = Captar; if (cap == null && desce && k.vk == 0x1B && MenuModerno.Aberto) { MenuModerno.Fechar(true); comidas.Add(k.vk); return UM; }
                    if (k.vk == 0x5B || k.vk == 0x5C)
                    {
                        if (desce) { if (!baixa || !Baixa((int)k.vk)) { baixa = sozinha = true; comeu = false; } if (cap != null) Captando(cap, k.vk, true, false); }
                        else
                        {
                            baixa = false; if (cap != null) Captando(cap, k.vk, false, false); if (dono == 8) Acabou(); bool so = sozinha && acao != null;
                            if (so || comeu)
                            {
                                // Segura o "soltar" verdadeiro e manda outro, com uma tecla sem funcao antes:
                                // o Windows entende que foi uma combinacao e nao abre o menu Iniciar.
                                Nat.Soltar(0xE8, (ushort)k.vk); if (so) { acao(); Vigiar(); } return UM;
                            }
                        }
                    }
                    else
                    {
                        // o Windows engole o "soltar" ao bloquear a tela ou ao abrir um aviso de seguranca: sem isto a tecla ficaria presa e a proxima se perderia
                        if (desce && baixa && !Baixa(0x5B) && !Baixa(0x5C)) baixa = sozinha = comeu = false; if (desce && dono != 0 && !Segura(dono)) Acabou();
                        if (desce) { int t = Environment.TickCount, u; if (vistas.TryGetValue(k.vk, out u) && unchecked(t - u) > 1200) comidas.Remove(k.vk); vistas[k.vk] = t; }
                        if (desce && (k.vk == 0xA4 || k.vk == 0x73 && ((k.flags & 0x20) != 0 || Baixa(0x12)))) AnimJanelas.AltF4(); if (cap != null) { if (Captando(cap, k.vk, desce, (k.flags & 0x20) != 0 || Baixa(0x12))) return UM; return CallNextHookEx(gancho, n, w, l); }
                        if (desce && k.vk == 0x1B && Topo.Fixo && Topo.Sair != null) { Topo.Sair(); comidas.Add(k.vk); return UM; }
                        if (Nossa(k.vk, desce, (k.flags & 0x20) != 0 || Baixa(0x12))) return UM;
                        if (desce && baixa) sozinha = false;
                        else if (desce && k.vk == 0x1B && acao != null && Baixa(0x11) && !Baixa(0x10)) { if (comidas.Add(k.vk)) { acao(); Vigiar(); } return UM; } // Ctrl+Esc tambem abria o Iniciar
                    }
                }
            }
            return CallNextHookEx(gancho, n, w, l);
        }
        // Se mesmo assim o Iniciar antigo aparecer, fecha na hora
        static void Vigiar()
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                for (int i = 0; i < 8; i++)
                {
                    Thread.Sleep(60); IntPtr f = Nat.GetForegroundWindow(); uint pid; Nat.GetWindowThreadProcessId(f, out pid); string exe = Janelas.NomeExe(pid);
                    if (exe == "startmenuexperiencehost.exe" || exe == "searchhost.exe" || exe == "searchapp.exe" || exe == "searchui.exe" || exe == "shellexperiencehost.exe") { Medidor.Iniciar++; Nat.Teclas(0x1B); Thread.Sleep(80); acao(); return; }
                }
            });
        }
    }

    public static class Frente
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool ligar);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        // Traz uma janela da barra para a frente mesmo quando outro programa esta em uso
        public static void Trazer(IntPtr h)
        {
            IntPtr f = Nat.GetForegroundWindow(); if (f == h) return; NatJ.SetForegroundWindow(h); if (Nat.GetForegroundWindow() == h) return;
            ThreadPool.QueueUserWorkItem(delegate { Insistir(h, f); }); // o resto pode esperar por outro programa: nunca no fio da tela
        }
        static void Insistir(IntPtr h, IntPtr f)
        {
            Nat.Teclas(0xE8); NatJ.SetForegroundWindow(h); if (Nat.GetForegroundWindow() == h) return; // ser o ultimo a mexer no teclado da direito de ir para a frente
            // ultimo recurso, so se o outro programa responder
            IntPtr r; uint pid, deles = Nat.GetWindowThreadProcessId(f, out pid), meu = GetCurrentThreadId(); if (deles == 0 || deles == meu || NatJ.IsHungAppWindow(f) || SendMessageTimeout(f, 0, IntPtr.Zero, IntPtr.Zero, 2, 40, out r) == IntPtr.Zero) return;
            if (AttachThreadInput(meu, deles, true)) { NatJ.SetForegroundWindow(h); AttachThreadInput(meu, deles, false); }
        }
    }

    public static class Opacidade
    {
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte alfa, uint f);
        public const string EXPLORADOR = "Microsoft.Windows.Explorer", CONFIG = "windows.immersivecontrolpanel_cw5n1h2txyewy!microsoft.windows.immersivecontrolpanel";
        static readonly Dictionary<IntPtr, int> feito = new Dictionary<IntPtr, int>(); static readonly HashSet<IntPtr> era = new HashSet<IntPtr>();

        public static void Por(IntPtr h, int v)
        {
            if (h == IntPtr.Zero) return; long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(); bool tem = (ex & 0x80000) != 0; v = Math.Max(20, Math.Min(100, v));
            if (v >= 100) { if (tem) { SetLayeredWindowAttributes(h, 0, 255, 2); Nat.SetWindowLongPtr(h, Nat.EXSTYLE, new IntPtr(ex & ~0x80000L)); } return; }
            if (!tem) Nat.SetWindowLongPtr(h, Nat.EXSTYLE, new IntPtr(ex | 0x80000)); SetLayeredWindowAttributes(h, 0, (byte)(v * 255 / 100), 2);
        }
        public static int De(string chave) { foreach (Opaco o in Tema.C.Opacos) if (string.Equals(o.Chave, chave, StringComparison.OrdinalIgnoreCase)) return o.Valor; return 100; }
        public static void Mudar(string chave, string nome, int v)
        {
            List<Opaco> l = new List<Opaco>(Tema.C.Opacos); l.RemoveAll(delegate(Opaco o) { return string.Equals(o.Chave, chave, StringComparison.OrdinalIgnoreCase); });
            if (v < 100) { Opaco n = new Opaco(); n.Chave = chave; n.Nome = nome; n.Valor = v; l.Add(n); } Tema.C.Opacos = l; Eventos.Vigia.Set();
        }
        // Chamado pelo Vigia sempre que a lista de janelas e lida
        public static void Aplicar(List<Janela> js, bool cheia)
        {
            if (Tema.C.Opacos.Count == 0 && feito.Count == 0) return; HashSet<IntPtr> vivas = new HashSet<IntPtr>();
            foreach (Janela j in js)
            {
                if (j.AppId == Arquivos.APP || j.Exe != null && j.Exe.EndsWith("\\" + Sistema.Arquivo, StringComparison.OrdinalIgnoreCase)) continue; vivas.Add(j.H); int v = De(j.Chave), a; if (v < 100 && cheia && Janelas.Cobrindo(j.H)) v = 100; bool ja = feito.TryGetValue(j.H, out a); if (!ja && v >= 100 || ja && a == v) continue;
                if (!ja && (Nat.GetWindowLongPtr(j.H, Nat.EXSTYLE).ToInt64() & 0x80000) != 0) era.Add(j.H); // ja usava transparencia: nao remove o estilo depois
                if (v >= 100 && era.Contains(j.H)) SetLayeredWindowAttributes(j.H, 0, 255, 2); else Por(j.H, v);
                if (v >= 100) { feito.Remove(j.H); era.Remove(j.H); } else feito[j.H] = v;
            }
            foreach (IntPtr h in new List<IntPtr>(feito.Keys)) if (!vivas.Contains(h)) { feito.Remove(h); era.Remove(h); }
        }
        public static void Devolver() { foreach (IntPtr h in new List<IntPtr>(feito.Keys)) if (NatJ.IsWindow(h)) { if (era.Contains(h)) SetLayeredWindowAttributes(h, 0, 255, 2); else Por(h, 100); } feito.Clear(); }
    }

    // Abre e fecha um conteudo como uma gaveta. A janela ja nasce no lugar final e quem desliza e o conteudo:
    // assim o Windows nunca corta um pedaco que comecou fora da tela.
    public class Cortina
    {
        readonly FrameworkElement alvo; readonly TranslateTransform t = new TranslateTransform(); EventHandler quadro; double k; public double Dx, Dy; public Action<double> Passo;
        Window janela; IntPtr hwnd; bool some, camuflada; Func<FrameworkElement> miolo; Voo voo; Compasso.Obra obra; double atual; int pedido; long pronta; RenderTargetBitmap foto; public string Nome = "painel";
        public Cortina(FrameworkElement a) { alvo = a; alvo.RenderTransform = t; }
        // Com a janela ligada, a animacao sai do fio da tela. "aparece": alem de deslizar, surge aos poucos. "m": a parte que entra linha por linha
        public void Ligar(string nome, Window w, IntPtr h, bool aparece, Func<FrameworkElement> m) { Nome = nome; janela = w; hwnd = h; some = aparece; miolo = m; }
        public bool Voa { get { return janela != null && Voo.Pode(hwnd); } }
        public double K { get { return obra != null ? atual : k; } }
        public void Por(double v) { k = v; t.X = Dx * (1 - v); t.Y = Dy * (1 - v); if (Passo != null) Passo(v); }
        public void Parar() { if (quadro != null) { CompositionTarget.Rendering -= quadro; quadro = null; } if (obra != null) { Compasso.Parar(obra); obra = null; k = atual; pedido++; } }
        public void Ir(double para, double ms, IEasingFunction c, Action fim)
        {
            double de = K; Parar(); if (Tema.C.Rapida) ms = Math.Min(ms, para > 0 ? 260 : 150); if (Fluidez.Pressao) ms *= .6;
            if (ms >= 1 && janela != null && janela.IsVisible && Voa && Voar(de, para, ms, c, fim)) return;
            if (camuflada) { camuflada = false; Voo.Esconder(hwnd, false); if (voo != null) { Voo v = voo; Compasso.Na(delegate { v.Pousar(new Voo.Cena(), false); }); } } if (ms < 1) { Por(para); if (fim != null) fim(); return; }
            Por(de); int n = 0; TimeSpan ultimo = TimeSpan.Zero; Stopwatch s = new Stopwatch(); double antes = 0; if (alvo.CacheMode == null) alvo.CacheMode = new BitmapCache(Icones.Escala > 1 ? Icones.Escala / 1.2 : 1);
            quadro = delegate(object o, EventArgs e)
            {
                TimeSpan agora = ((RenderingEventArgs)e).RenderingTime; if (agora == ultimo) return; ultimo = agora; if (n++ < 1) return; if (!s.IsRunning) { s.Start(); Medidor.Apareceu(); }
                double q = s.Elapsed.TotalMilliseconds, x = Math.Min(1, q / ms); if (n > 3) Medidor.Quadro(Nome, q - antes); antes = q;
                Por(de + (para - de) * c.Ease(x)); if (x >= 1) { Parar(); Por(para); alvo.CacheMode = null; if (fim != null) fim(); }
            };
            CompositionTarget.Rendering += quadro;
        }
        int[] Foto(FrameworkElement r, int w, int h, double dpi) { if (foto == null || foto.PixelWidth != w || foto.PixelHeight != h) foto = new RenderTargetBitmap(w, h, 96 * dpi, 96 * dpi, PixelFormats.Pbgra32); else foto.Clear(); foto.Render(r); int[] px = new int[w * h]; foto.CopyPixels(px, w * 4, 0); return px; }
        bool Voar(double de, double para, double ms, IEasingFunction c, Action fim)
        {
            FrameworkElement raiz = janela.Content as FrameworkElement; RECT r; if (raiz == null || !NatJ.GetWindowRect(hwnd, out r)) return false; int w = r.Right - r.Left, h = r.Bottom - r.Top; if (w < 4 || h < 4 || (long)w * h > 6000000) return false;
            Por(1); janela.UpdateLayout(); double dpi = HwndSource.FromHwnd(hwnd).CompositionTarget.TransformToDevice.M11; Voo.Cena cena = new Voo.Cena(); cena.X = r.Left; cena.Y = r.Top; cena.W = w; cena.H = h; cena.Dx = Dx * dpi; cena.Dy = Dy * dpi; cena.Some = some; cena.Tipo = some ? 0 : Tema.C.AnimEntrada; cena.De = de; cena.Para = para; if (Voo.PorLinha(cena.Tipo)) { cena.Curva = new double[161]; for (int i = 0; i <= 160; i++) cena.Curva[i] = c.Ease(i / 160.0); cena.Curva[0] = 0; cena.Curva[160] = 1; } cena.Dona = hwnd; cena.Cheio = Foto(raiz, w, h, dpi);
            FrameworkElement m = para > 0 && Tema.C.AnimCascata && miolo != null ? miolo() : null; if (m != null) { double op = m.Opacity; m.Opacity = 0; cena.Fundo = Foto(raiz, w, h, dpi); m.Opacity = op; }
            if (voo == null) voo = new Voo(); Voo v = voo; int meu = ++pedido; bool primeiro = true; atual = de; pronta = 0; if (para > 0) janela.Dispatcher.BeginInvoke(new Action(delegate { System.Threading.Interlocked.Exchange(ref pronta, Stopwatch.GetTimestamp()); }), DispatcherPriority.Loaded); camuflada = true;
            obra = Compasso.Comecar(Nome, ms, c, delegate(double x, double q) { atual = de + (para - de) * x; v.Quadro(cena, atual, q, para > 0); if (primeiro) { primeiro = false; if (para > 0) Medidor.Apareceu(); } },
                // a janela de verdade precisa de um instante, ja escondida no lugar, para se desenhar
                delegate { if (para <= 0) { v.Pousar(cena, false); return true; } long p = System.Threading.Interlocked.Read(ref pronta); if (p == 0 || (Stopwatch.GetTimestamp() - p) * 1000 / Stopwatch.Frequency < 45) return false; v.Pousar(cena, true); return true; },
                delegate { janela.Dispatcher.BeginInvoke(new Action(delegate { if (meu != pedido) return; obra = null; k = para; if (para > 0) camuflada = false; else { foto = null; Fluidez.Recolher(); } if (fim != null) fim(); })); });
            return true;
        }
    }

    // A curva que liga um painel a borda de onde ele sai, como se os dois fossem uma peca so
    public static class Encaixe
    {
        public const double R = 14;
        // direita/baixo: em que canto do quadradinho fica a parte cheia, a que encosta no painel e na borda
        public static System.Windows.Shapes.Path Novo(bool direita, bool baixo)
        {
            StreamGeometry g = new StreamGeometry(); using (StreamGeometryContext c = g.Open()) { c.BeginFigure(new Point(0, 0), true, true); c.LineTo(new Point(R, 0), false, false); c.LineTo(new Point(R, R), false, false); c.ArcTo(new Point(0, 0), new Size(R, R), 0, false, SweepDirection.Counterclockwise, false, false); }
            g.Transform = new ScaleTransform(direita ? 1 : -1, baixo ? -1 : 1, R / 2, R / 2); g.Freeze(); System.Windows.Shapes.Path p = new System.Windows.Shapes.Path(); p.Data = g; p.Width = p.Height = R; p.IsHitTestVisible = false; p.RenderTransformOrigin = new Point(direita ? 1 : 0, baixo ? 1 : 0); p.RenderTransform = new ScaleTransform(0, 0);
            p.HorizontalAlignment = HorizontalAlignment.Left; p.VerticalAlignment = VerticalAlignment.Top; return p;
        }
        // Cresce junto com o painel, enquanto ele sai da borda
        public static void Crescer(System.Windows.Shapes.Path p, double visto) { double k = Math.Max(0, Math.Min(1, visto / R)); ScaleTransform t = (ScaleTransform)p.RenderTransform; if (t.ScaleX != k) t.ScaleX = t.ScaleY = k; }
    }

    // Move uma janela no fio das animacoes; o conteudo ja esta pronto, entao quem trabalha e o compositor do Windows.
    public class Movedor
    {
        readonly IntPtr h; readonly Dispatcher tela = Dispatcher.CurrentDispatcher; readonly string nome; Compasso.Obra obra; int pedido; public int X, Y;
        public Movedor(string n, IntPtr hwnd) { nome = n; h = hwnd; }
        public void Por(int x, int y) { X = x; Y = y; Nat.SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x15); }
        public void Parar() { pedido++; if (obra != null) { Compasso.Parar(obra); obra = null; } }
        // "passo" roda no fio das animacoes; "fim", no da tela
        public void Ir(int x, int y, double ms, IEasingFunction c, Action<double> passo, Action fim)
        {
            Parar(); if (ms < 1) { Por(x, y); if (passo != null) passo(1); if (fim != null) fim(); return; }
            int x0 = X, y0 = Y, meu = pedido;
            obra = Compasso.Comecar(nome, ms, c, delegate(double k, double q)
            {
                k = Math.Min(1, k); X = x0 + (int)Math.Round((x - x0) * k); Y = y0 + (int)Math.Round((y - y0) * k); if (x != x0 || y != y0) Nat.SetWindowPos(h, IntPtr.Zero, X, Y, 0, 0, 0x4015); if (passo != null) passo(k);
            }, null, delegate { tela.BeginInvoke(new Action(delegate { if (meu != pedido) return; obra = null; if (fim != null) fim(); })); });
        }
    }

    // Empilha os blocos da barra. "apps" usa o que sobrar e cada "espaco" divide a folga.
    // Em pe ou deitada, conforme a borda em que a barra esta.
    public class Coluna : Panel
    {
        public bool Deitada;
        static string Id(UIElement e) { return ((FrameworkElement)e).Tag as string; }
        double Longo(Size s) { return Deitada ? s.Width : s.Height; }
        double Curto(Size s) { return Deitada ? s.Height : s.Width; }
        Size Montar(double longo, double curto) { return Deitada ? new Size(longo, curto) : new Size(curto, longo); }
        protected override Size MeasureOverride(Size d)
        {
            double h = 0, w = 0, max = Longo(d), lado = Curto(d); UIElement apps = null; bool livre = double.IsInfinity(max);
            foreach (UIElement e in InternalChildren) { if (Id(e) == "apps") { apps = e; continue; } if (Id(e) == "espaco") { e.Measure(Montar(0, lado)); continue; } e.Measure(Montar(double.PositiveInfinity, lado)); h += Longo(e.DesiredSize); w = Math.Max(w, Curto(e.DesiredSize)); }
            if (apps != null) { apps.Measure(Montar(livre ? double.PositiveInfinity : Math.Max(40, max - h), lado)); h += Longo(apps.DesiredSize); w = Math.Max(w, Curto(apps.DesiredSize)); }
            return Montar(livre ? h : max, w);
        }
        protected override Size ArrangeOverride(Size f)
        {
            double h = 0; int n = 0; foreach (UIElement e in InternalChildren) if (Id(e) == "espaco") n++; else h += Longo(e.DesiredSize); double folga = n > 0 ? Math.Max(0, (Longo(f) - h) / n) : 0, y = 0;
            foreach (UIElement e in InternalChildren) { double a = Id(e) == "espaco" ? folga : Longo(e.DesiredSize); e.Arrange(Deitada ? new Rect(y, 0, a, f.Height) : new Rect(0, y, f.Width, a)); y += a; } return f;
        }
    }

    // Segure e arraste um item: os vizinhos abrem espaco. Soltar longe da barra remove.
    public static class Arrasto
    {
        static int quando; static FrameworkElement cand; static Panel pai; static Point ini; static bool ativo, longe; static double andou; static List<FrameworkElement> vis; static List<double> topo; static int de, para; static Action<List<FrameworkElement>> soltarA; static Action foraA; static Func<FrameworkElement, bool> filtro;
        public static bool Ativo { get { return ativo; } }
        // A lista pode estar em pe ou deitada: "ao longo" e o sentido em que os itens se seguem
        static bool deitada; static double Tam(FrameworkElement f) { return deitada ? f.ActualWidth : f.ActualHeight; } static DependencyProperty Eixo { get { return deitada ? TranslateTransform.XProperty : TranslateTransform.YProperty; } }
        static bool Deitou(Panel p) { StackPanel s = p as StackPanel; Coluna c = p as Coluna; return s != null ? s.Orientation == Orientation.Horizontal : c != null && c.Deitada; }
        public static void Ligar(FrameworkElement e, Func<FrameworkElement, bool> quais, Action<List<FrameworkElement>> soltar, Action fora)
        {
            e.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs a) { Escutar(Window.GetWindow(e)); cand = e; quando = Environment.TickCount; ativo = false; filtro = quais; soltarA = soltar; foraA = fora; pai = e.Parent as Panel; if (pai != null) { ini = a.GetPosition(pai); deitada = Deitou(pai); } };
            e.LostMouseCapture += delegate { if (ativo && cand == e) { cand = null; Limpar(); } };
        }
        // Clique rapido com a mao em movimento nao e arrasto. Escuta pela janela: num movimento rapido o mouse ja esta sobre o vizinho antes de o arrasto comecar
        static Window ouvindo;
        static void Escutar(Window w)
        {
            if (w == null || w == ouvindo) return; ouvindo = w;
            w.PreviewMouseMove += delegate(object s, MouseEventArgs a)
            {
                FrameworkElement e = cand; if (e == null || pai == null) return; if (a.LeftButton != MouseButtonState.Pressed) { cand = null; if (ativo) Limpar(); return; }
                Point p = a.GetPosition(pai); double dy = deitada ? p.X - ini.X : p.Y - ini.Y, dx = deitada ? p.Y - ini.Y : p.X - ini.X; if (!ativo) { bool cedo = unchecked(Environment.TickCount - quando) < 170; if (Math.Abs(dy) < (cedo ? 22 : 9) && Math.Abs(dx) < (cedo ? 30 : 16)) return; if (!Comecar(e)) { cand = null; return; } } Mover(e, dx, dy); a.Handled = true;
            };
            w.MouseLeave += delegate(object s, MouseEventArgs a) { if (cand != null && !ativo && pai != null && a.LeftButton == MouseButtonState.Pressed && !Comecar(cand)) cand = null; }; // puxao rapido para fora
            w.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs a) { FrameworkElement e = cand; cand = null; if (e != null && ativo) { a.Handled = true; Largar(e); } };
        }
        static bool Comecar(FrameworkElement e)
        {
            vis = new List<FrameworkElement>(); topo = new List<double>(); foreach (UIElement u in pai.Children) { FrameworkElement f = u as FrameworkElement; if (f != null && filtro(f) && (Tam(f) > 0 || f.Tag as string == "espaco")) { vis.Add(f); Point o = f.TranslatePoint(new Point(0, 0), pai); topo.Add(deitada ? o.X : o.Y); } }
            de = para = vis.IndexOf(e); if (de < 0 || !e.CaptureMouse()) return false; ativo = true; longe = false; Panel.SetZIndex(e, 9); foreach (FrameworkElement f in vis) f.RenderTransform = new TranslateTransform(); e.Opacity = .85; return true;
        }
        static void Mover(FrameworkElement e, double dx, double dy)
        {
            andou = Math.Abs(dy); longe = Math.Abs(dx) > 90; e.Opacity = longe && foraA != null ? .35 : .9; TranslateTransform t = (TranslateTransform)e.RenderTransform; double fora = Math.Max(-14, Math.Min(14, dx)); t.X = deitada ? dy : fora; t.Y = deitada ? fora : dy;
            double meio = topo[de] + dy + Tam(e) / 2; int novo = 0; for (int i = 0; i < vis.Count; i++) if (i != de && topo[i] + Tam(vis[i]) / 2 < meio) novo++;
            if (novo == para) return; para = novo;
            for (int i = 0; i < vis.Count; i++) { if (i == de) continue; int pos = i < de ? i : i - 1; double alvo = i < de && pos >= para ? Tam(e) : i > de && pos < para ? -Tam(e) : 0; Anim.Para((TranslateTransform)vis[i].RenderTransform, Eixo, alvo, .35, true, null); }
        }
        static void Largar(FrameworkElement e)
        {
            int d = de, p = para; bool l = longe; List<FrameworkElement> todos = new List<FrameworkElement>(); foreach (UIElement u in pai.Children) { FrameworkElement f = u as FrameworkElement; if (f != null && filtro(f)) todos.Add(f); }
            List<FrameworkElement> v = vis; Limpar(); if (l && foraA != null) { foraA(); return; } if (d == p && !(e.Tag as string == "extra" && andou > 14)) { Botao b = Botao.Ultimo; if (!l && b != null && unchecked(Environment.TickCount - quando) < 400 && e.IsAncestorOf(b)) b.Clicar(); return; }
            v.RemoveAt(d); FrameworkElement antes = p < v.Count ? v[p] : null; todos.Remove(e); if (antes == null) { int k = v.Count > 0 ? todos.IndexOf(v[v.Count - 1]) + 1 : 0; todos.Insert(k, e); } else todos.Insert(todos.IndexOf(antes), e); soltarA(todos);
        }
        static void Limpar() { ativo = false; if (vis == null) return; foreach (FrameworkElement f in vis) { f.RenderTransform = null; f.Opacity = 1; Panel.SetZIndex(f, 0); if (f.IsMouseCaptured) f.ReleaseMouseCapture(); } vis = null; }
    }
}
