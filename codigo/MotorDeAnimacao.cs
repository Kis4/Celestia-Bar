// Animacoes num fio so delas, no ritmo do monitor. O fio da tela monta o conteudo e segue a vida:
// nada do que ele esteja fazendo atrasa um quadro.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    // O compasso do monitor. O DwmFlush as vezes volta antes da hora; sozinho, ele deixaria os passos desiguais e o movimento tremido
    public class Batida
    {
        [DllImport("dwmapi.dll")] static extern int DwmGetCompositionTimingInfo(IntPtr h, byte[] i);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms); [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        const int TAM = 292; readonly byte[] info = new byte[TAM]; long antes, lido, batida; double t = Stopwatch.Frequency / 60.0; bool fino; public static double Ms; public static int Cedo, Total;
        public Batida() { BitConverter.GetBytes(TAM).CopyTo(info, 0); }
        void Ler(long agora)
        {
            if (lido != 0 && agora - lido < Stopwatch.Frequency / 4) return; lido = agora; double p = 0; batida = 0;
            try { if (DwmGetCompositionTimingInfo(IntPtr.Zero, info) == 0) { p = BitConverter.ToInt64(info, 12); batida = BitConverter.ToInt64(info, 28); } } catch (Exception) { }
            double f = Stopwatch.Frequency; if (p < f / 400 || p > f / 24) { int hz = Medidor.Hz(); p = f / (hz >= 24 && hz <= 400 ? hz : 60); batida = 0; } t = p; Ms = p * 1000 / f;
        }
        // Volta quando o monitor vai mostrar o proximo quadro
        public void Esperar()
        {
            long agora = Stopwatch.GetTimestamp(); Ler(agora); if (!fino) { fino = true; try { timeBeginPeriod(1); } catch (Exception) { } } if (antes == 0 || agora - antes > t * 4) antes = agora;
            bool foi = NatJ.DwmFlush() == 0; long z = Stopwatch.GetTimestamp(); Total++; if (foi && z - antes >= t * .7) { antes = z; return; } Cedo++;
            double alvo = antes + t; if (batida > 0) { double n = Math.Round((alvo - batida) / t); alvo = batida + n * t; if (alvo - antes < t * .5) alvo += t; } // cai junto com o monitor
            while (true) { z = Stopwatch.GetTimestamp(); double falta = (alvo - z) * 1000 / Stopwatch.Frequency; if (falta <= 0) break; if (falta > 2) Thread.Sleep((int)(falta - 1)); else if (falta > .3) Thread.Sleep(0); else Thread.SpinWait(40); } antes = Math.Max((long)alvo, z - (long)(t * .5));
        }
        // Nada se mexendo: o relogio fino do Windows e devolvido, para nao gastar energia
        public void Parar() { antes = 0; if (!fino) return; fino = false; try { timeEndPeriod(1); } catch (Exception) { } }
    }

    public static class Compasso
    {
        public class Obra { public double Ms; public double[] Curva; public Action<double, double> Passo; public Func<bool> Pousou; public Action Fim; public readonly Stopwatch S = new Stopwatch(); public bool Morta; public string Nome; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint f);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] hs, bool todos, uint ms, uint quais);
        [DllImport("avrt.dll", CharSet = CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string tarefa, ref uint indice);
        static readonly List<Obra> obras = new List<Obra>(); static readonly Queue<Action> pedidos = new Queue<Action>(); static readonly AutoResetEvent ev = new AutoResetEvent(false); static Thread fio; static volatile int ativas;
        // Ha algo se mexendo na tela? Trabalho que pode esperar, espera
        public static bool Ocupado { get { return ativas > 0; } }

        static void Garantir() { lock (obras) if (fio == null) { fio = new Thread(Rodar); fio.IsBackground = true; fio.Priority = ThreadPriority.Highest; fio.Start(); } }
        // Roda "a" no fio das animacoes
        public static void Na(Action a) { Garantir(); lock (pedidos) pedidos.Enqueue(a); ev.Set(); }
        // passo(k, q): k segue a curva, q e o tempo de 0 a 1. A curva e lida aqui, porque so o fio da tela pode usa-la.
        public static Obra Comecar(string nome, double ms, IEasingFunction f, Action<double, double> passo, Func<bool> pousou, Action fim)
        {
            Obra o = new Obra(); o.Nome = nome; o.Ms = Math.Max(1, ms); o.Passo = passo; o.Pousou = pousou; o.Fim = fim; o.Curva = new double[161]; for (int i = 0; i <= 160; i++) o.Curva[i] = f == null ? i / 160.0 : f.Ease(i / 160.0); o.Curva[0] = 0; o.Curva[160] = 1;
            Garantir(); lock (obras) { obras.Add(o); ativas = obras.Count; } ev.Set(); return o;
        }
        // Depois que volta, nenhum passo desta obra roda mais
        public static void Parar(Obra o) { if (o == null) return; bool peguei = Monitor.TryEnter(o, 250); o.Morta = true; if (peguei) Monitor.Exit(o); }

        static void Bombear() { MSG m; while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref m); }
        static void Rodar()
        {
            Medidor.Fio("animacoes"); try { uint i = 0; AvSetMmThreadCharacteristics("Window Manager", ref i); } catch (Exception) { } Stopwatch rel = Stopwatch.StartNew(); double antes = -1; IntPtr[] hs = { ev.SafeWaitHandle.DangerousGetHandle() }; Batida monitor = new Batida();
            while (true)
            {
                Bombear(); while (true) { Action a = null; lock (pedidos) if (pedidos.Count > 0) a = pedidos.Dequeue(); if (a == null) break; try { a(); } catch (Exception e) { Registro.Erro("animacao", e); } }
                Obra[] l; lock (obras) l = obras.ToArray(); if (l.Length == 0) { antes = -1; monitor.Parar(); MsgWaitForMultipleObjects(1, hs, false, 0xFFFFFFFF, 0x4FF); continue; }
                double ini = rel.Elapsed.TotalMilliseconds; if (antes >= 0) Medidor.Quadro(l[0].Nome, ini - antes); antes = ini;
                foreach (Obra o in l)
                {
                    bool acabou = false; lock (o)
                    {
                        if (!o.Morta) try
                            {
                                double q = o.S.IsRunning ? Math.Min(1, o.S.Elapsed.TotalMilliseconds / o.Ms) : 0, p = q * 160; int n = Math.Min(159, (int)p); double k = q >= 1 ? 1 : o.Curva[n] + (o.Curva[n + 1] - o.Curva[n]) * (p - n);
                                o.Passo(k, q); if (!o.S.IsRunning) o.S.Start(); acabou = q >= 1 && (o.Pousou == null || o.Pousou());
                            }
                            catch (Exception e) { Registro.Erro("animacao " + o.Nome, e); acabou = true; }
                    }
                    if (acabou || o.Morta) { lock (obras) { obras.Remove(o); ativas = obras.Count; } if (acabou && o.Fim != null) o.Fim(); }
                }
                // o proximo quadro comeca junto com o do monitor
                monitor.Esperar();
            }
        }
    }

    // Leva uma janela pronta, em forma de imagem, da borda ate o lugar dela
    public class Voo
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alfa, fmt; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref POINT pos, ref SIZE tam, IntPtr dc, ref POINT src, int cor, ref BLEND b, int f);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);

        public class Cena { public int X, Y, W, H; public int[] Cheio, Fundo; public double Dx, Dy; public bool Some; public IntPtr Dona; public int Tipo; public double De, Para; public double[] Curva; }
        // Jeitos de um painel entrar (Config.AnimEntrada)
        public static readonly string[] Entradas = { "Deslizar", "Surgir", "Cortina", "Onda", "Diagonal", "Persiana", "Esmaecer", "Pinça" };
        // Nestes, cada linha do painel chega num tempo
        public static bool PorLinha(int t) { return t == 3 || t == 4 || t == 5 || t == 7; }
        static double Ler(double[] c, double q) { q = Math.Max(0, Math.Min(1, q)) * 160; int n = Math.Min(159, (int)q); return c[n] + (c[n + 1] - c[n]) * (q - n); }
        IntPtr h; Tela t; int[] linha = new int[0], nada = new int[0]; bool visivel;

        static int pode = -1;
        // O Windows precisa saber esconder uma janela sem fecha-la. Sem isso a animacao antiga continua valendo.
        public static bool Pode(IntPtr teste)
        {
            if (pode < 0) { pode = 0; try { int v = 1, r = 0; if (Environment.GetEnvironmentVariable("BARRA_VOO") == "1") pode = 1; else if (DwmSetWindowAttribute(teste, 13, ref v, 4) == 0) { if (Nat.DwmGetWindowAttribute(teste, 14, out r, 4) == 0 && (r & 1) != 0) pode = 1; v = 0; DwmSetWindowAttribute(teste, 13, ref v, 4); } } catch (Exception) { } }
            return pode == 1;
        }
        public static void Esconder(IntPtr h, bool sim) { int v = sim ? 1 : 0; try { DwmSetWindowAttribute(h, 13, ref v, 4); } catch (Exception) { } }

        // Daqui para baixo, so no fio das animacoes. k: 0 na borda, 1 no lugar. q: tempo, para as linhas aparecerem uma depois da outra
        public void Quadro(Cena c, double k, double q, bool chegando)
        {
            if (h == IntPtr.Zero) h = CreateWindowEx(0x80000 | 0x80 | 0x08000000 | 0x8, "Static", "", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (t == null || t.W != c.W || t.H != c.H) { if (t != null) t.Dispose(); t = new Tela(c.W, c.H); linha = new int[c.W]; nada = new int[c.W]; }
            int tipo = PorLinha(c.Tipo) && Math.Abs(c.Dx) < 1 ? 2 : c.Tipo; double curto = tipo == 1 ? .14 : tipo == 2 || tipo == 6 ? 0 : 1; bool onda = PorLinha(tipo) && c.Curva != null;
            int W = c.W, H = c.H, ox = (int)Math.Round(c.Dx * curto * (1 - k)), oy = (int)Math.Round(c.Dy * curto * (1 - k)); bool passou = k > 1 && tipo != 2;
            int c0 = 0, c1 = W, l0 = 0, l1 = H; if (tipo == 2) { double v = Math.Max(0, Math.Min(1, k)); if (c.Dx < 0) c1 = (int)(W * v); else if (c.Dx > 0) c0 = (int)(W * (1 - v)); if (c.Dy < 0) l1 = (int)(H * v); else if (c.Dy > 0) l0 = (int)(H * (1 - v)); } long bits = t.Bits.ToInt64(); bool aos = chegando && c.Fundo != null && q < 1;
            for (int y = 0; y < H; y++)
            {
                IntPtr d = new IntPtr(bits + (long)y * W * 4); if (y < l0 || y >= l1 || c0 >= c1) { Marshal.Copy(nada, 0, d, W); continue; }
                if (onda) { double z = y * 2.0 / H - 1, ky = c.De + (c.Para - c.De) * Ler(c.Curva, q * 1.4 - .4 * (tipo == 4 ? y / (double)H : tipo == 5 ? (y * 9 / H) / 8.0 : tipo == 7 ? 1 - z * z : z * z)); ox = (int)Math.Round(c.Dx * (1 - ky)); passou = ky > 1; } // o meio chega primeiro
                int sy = y - oy; if (sy < 0 || sy >= H) { if (!passou) { Marshal.Copy(nada, 0, d, W); continue; } sy = sy < 0 ? 0 : H - 1; } // ao passar do ponto, a borda estica e nao abre fresta
                int o = 256; if (aos) { double z = Math.Max(0, Math.Min(1, (q - .1 - .4 * sy / H) / .42)); o = (int)(256 * (1 - (1 - z) * (1 - z))); }
                int[] f = c.Cheio; int ini = sy * W; if (o < 256) { if (o <= 0) f = c.Fundo; else { Misturar(c.Cheio, c.Fundo, ini, W, o); f = linha; ini = 0; } }
                if (tipo == 2) { if (c0 > 0) Marshal.Copy(nada, 0, d, c0); Marshal.Copy(f, ini + c0, new IntPtr(d.ToInt64() + c0 * 4), c1 - c0); if (c1 < W) Marshal.Copy(nada, 0, new IntPtr(d.ToInt64() + c1 * 4), W - c1); continue; }
                if (ox == 0) { Marshal.Copy(f, ini, d, W); continue; } int n = Math.Min(W, Math.Abs(ox)); if (n < W) Marshal.Copy(f, ini + (ox > 0 ? 0 : n), new IntPtr(d.ToInt64() + (ox > 0 ? n * 4 : 0)), W - n);
                IntPtr r = new IntPtr(d.ToInt64() + (ox > 0 ? 0 : (long)(W - n) * 4)); if (!passou) Marshal.Copy(nada, 0, r, n); else { int cor = f[ini + (ox > 0 ? 0 : W - 1)]; for (int i = 0; i < n; i++) Marshal.WriteInt32(r, i * 4, cor); }
            }
            POINT pos, zero = new POINT(); pos.X = c.X; pos.Y = c.Y; SIZE s; s.cx = W; s.cy = H; BLEND m; m.op = 0; m.flags = 0; m.alfa = (byte)(c.Some || tipo == 1 || tipo == 6 ? Math.Max(0, Math.Min(255, 255 * k * 1.5)) : 255); m.fmt = 1; UpdateLayeredWindow(h, IntPtr.Zero, ref pos, ref s, t.Dc, ref zero, 0, ref m, 2);
            if (!visivel) { visivel = true; Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13 | 0x40); Esconder(c.Dona, true); }
        }
        void Misturar(int[] a, int[] b, int ini, int n, int o) { const uint M = 0xFF00FF; int v = 256 - o; for (int i = 0; i < n; i++) { uint x = (uint)a[ini + i], y = (uint)b[ini + i]; if (x == y) { linha[i] = (int)x; continue; } linha[i] = (int)((((x & M) * (uint)o + (y & M) * (uint)v) >> 8) & M | (((x >> 8) & M) * (uint)o + ((y >> 8) & M) * (uint)v) & ~M); } }
        // Troca a imagem pela janela de verdade no mesmo quadro
        public void Pousar(Cena c, bool aparece) { if (aparece) Esconder(c.Dona, false); if (visivel) ShowWindow(h, 0); visivel = false; if (t != null) { t.Dispose(); t = null; } }
    }
}
