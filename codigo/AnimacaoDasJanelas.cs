// Animacoes das janelas dos programas: ao abrir, ao fechar e ao soltar depois de mover. Desligado, nada aqui roda.
// Abrir e mover: a propria janela anda, no fio das animacoes. Fechar: a janela ja sumiu, entao quem se mexe e a ultima imagem dela.
// Nenhum programa e modificado: se algo der errado no meio, a janela so fica no lugar que ela mesma pediu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace BarraLateral
{
    public static class AnimJanelas
    {
        delegate void Proc(IntPtr hook, uint ev, IntPtr h, int obj, int filho, uint th, uint t);
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Proc p, uint pid, uint th, uint f);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint f);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] hs, bool todos, uint ms, uint quais);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint q);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint op);

        public static readonly string[] Abre = { "Só a do Windows", "Subir", "Descer", "Da esquerda", "Da direita", "Da borda mais perto", "Queda com quique", "Mola", "Chacoalhar", "Em arco", "Crescer do centro", "Sortida" };
        public static readonly string[] Fecha = { "Só a do Windows", "Encolher", "Esmaecer", "Cair", "Subir", "Para a esquerda", "Para a direita", "Para dentro da barra", "TV antiga", "Persiana", "Dissolver", "Estourar", "Porta fechando", "Sortida" };
        public static readonly string[] Move = { "Parar na hora", "Deslizar com o impulso", "Mola", "Assentar", "Chacoalhar", "Rastro", "Sortida" };
        static readonly uint EU = (uint)Process.GetCurrentProcess().Id; static readonly Random sorte = new Random();
        static Proc guarda; static uint fio; static volatile bool fim; static Dispatcher tela; static readonly HashSet<IntPtr> vistas = new HashSet<IntPtr>(); static readonly Dictionary<IntPtr, int> quando = new Dictionary<IntPtr, int>();
        public static int Feitas; // para o relatorio de desempenho

        // Chamado ao abrir a barra e a cada mudanca nas configuracoes
        public static void Ligar(Dispatcher d)
        {
            tela = d; Config c = Tema.C; bool quer = c.JanAnim && c.Animar && (c.JanAbre > 0 || c.JanFecha > 0 || c.JanMove > 0); if (quer == (fio != 0)) return; if (!quer) { Desligar(); return; }
            fim = false; ManualResetEvent ok = new ManualResetEvent(false); Thread t = new Thread(delegate() { try { Rodar(ok); } catch (Exception e) { Registro.Erro("animacao das janelas", e); } fio = 0; }); t.IsBackground = true; t.Name = "janelas"; t.Start(); ok.WaitOne(2000);
        }
        public static void Desligar() { fim = true; uint f = fio; if (f != 0) PostThreadMessage(f, 0x12, IntPtr.Zero, IntPtr.Zero); fio = 0; }

        static void Rodar(ManualResetEvent ok)
        {
            Medidor.Fio("animacao das janelas"); MSG m; PeekMessage(out m, IntPtr.Zero, 0, 0, 0); uint eu = GetCurrentThreadId(); fio = eu; guarda = Aviso; lock (vistas) { vistas.Clear(); Nat.EnumWindows(delegate(IntPtr h, IntPtr l) { if (Nat.IsWindowVisible(h)) vistas.Add(h); return true; }, IntPtr.Zero); }
            // sumiu e apareceu; mover; e "descoberta", que e como os aplicativos da loja aparecem
            List<IntPtr> gs = new List<IntPtr>(); foreach (uint[] g in new[] { new uint[] { 0x8001, 0x8003 }, new uint[] { 0xA, 0xB }, new uint[] { 0x8018, 0x8018 } }) gs.Add(SetWinEventHook(g[0], g[1], IntPtr.Zero, guarda, 0, 0, 2)); ok.Set();
            while (!fim) { MsgWaitForMultipleObjects(0, null, false, movendo != IntPtr.Zero ? 15u : 90u, 0x4FF); while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) { if (m.m == 0x12) { fim = true; break; } DispatchMessage(ref m); } if (fim) break; try { if (movendo != IntPtr.Zero) Medir(); else Rondar(); } catch (Exception e) { Registro.Erro("ronda das janelas", e); } }
            foreach (IntPtr g in gs) UnhookWinEvent(g); Esquecer();
        }

        static void Aviso(IntPtr k, uint ev, IntPtr h, int obj, int filho, uint th, uint t)
        {
            if (obj != 0 || filho != 0 || h == IntPtr.Zero || fim) return; try
            {
                if (ev == 0x8002 || ev == 0x8018) { if (Tema.C.JanAbre > 0) Apareceu(h, ev == 0x8018); }
                else if (ev == 0x8003 || ev == 0x8001) { if (ev == 0x8001) lock (vistas) { vistas.Remove(h); quando.Remove(h); } Sumiu(h); }
                else if (ev == 0xA) Pegou(h); else if (ev == 0xB) Largou(h);
            }
            catch (Exception e) { Registro.Erro("aviso das janelas", e); }
        }
        // So janelas comuns de programas: com barra de titulo, sem dona, visiveis e fora da lista da pessoa
        static bool Serve(IntPtr h)
        {
            if (GetAncestor(h, 2) != h || !Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || Cheia.Agora || TelaLogin.Fechada) return false; long st = Nat.GetWindowLongPtr(h, -16).ToInt64(), ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(); if ((st & 0xC00000) != 0xC00000 || (st & 0x40000000) != 0 || (ex & (Nat.TOOLWINDOW | Nat.NOACTIVATE)) != 0 || Nat.GetWindowTextLength(h) == 0) return false;
            if (Nat.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return false; int o; if (Nat.DwmGetWindowAttribute(h, 14, out o, 4) == 0 && o != 0) return false; RECT r; if (!NatJ.GetWindowRect(h, out r) || r.Right - r.Left < 180 || r.Bottom - r.Top < 100) return false;
            uint pid; Nat.GetWindowThreadProcessId(h, out pid); if (pid == EU) return false; string e = Janelas.NomeExe(pid); return e != null && !Tema.C.JanFora.Contains(e);
        }

        // ---------- Abrir ----------
        static void Apareceu(IntPtr h, bool descoberta)
        {
            if (GetAncestor(h, 2) != h) return; bool nova; lock (vistas) nova = vistas.Add(h); if (descoberta && !nova) return; // trocar de area de trabalho tambem "descobre" janelas
            int agora = Environment.TickCount, antes; lock (vistas) { if (quando.TryGetValue(h, out antes) && unchecked(agora - antes) < 1500) return; } if (!Serve(h)) { if (!Nat.IsWindowVisible(h)) lock (vistas) vistas.Remove(h); return; } lock (vistas) quando[h] = agora;
            if (NatJ.IsZoomed(h) || Tema.C.Mosaico || NatJ.IsHungAppWindow(h)) return; int k = Tema.C.JanAbre; if (k == Abre.Length - 1) lock (sorte) k = sorte.Next(1, Abre.Length - 1); Entrar(h, k);
        }
        static void Pedir(Action a) { Dispatcher d = tela; if (d != null) d.BeginInvoke(a, DispatcherPriority.Send); }
        // Curva que passa do ponto e volta, com "n" idas
        static double Quique(double q) { const double N = 7.5625, D = 2.75; if (q < 1 / D) return N * q * q; if (q < 2 / D) { q -= 1.5 / D; return N * q * q + .75; } if (q < 2.5 / D) { q -= 2.25 / D; return N * q * q + .9375; } q -= 2.625 / D; return N * q * q + .984375; }
        static double Suave(double q) { return 1 - Math.Pow(1 - q, 4); }
        static double Elastica(double q) { return q >= 1 ? 1 : 1 - Math.Exp(-5.5 * q) * Math.Cos(9.5 * q); }
        static double Tremer(double q) { return Math.Exp(-3.6 * q) * Math.Sin(q * 26) * (1 - q); }

        public static void Entrar(IntPtr h, int k)
        {
            RECT r, a, m; if (!NatJ.GetWindowRect(h, out r) || !Janelas.Livre(h, out a, out m)) return; double d = Aj.N("jan.longe"), dx = 0, dy = 0; int w = r.Right - r.Left, alt = r.Bottom - r.Top;
            if (k == 5) { int e = r.Left - a.Left, c = r.Top - a.Top, dd = a.Right - r.Right, b = a.Bottom - r.Bottom, menor = Math.Min(Math.Min(e, dd), Math.Min(c, b)); k = menor == e ? 3 : menor == dd ? 4 : menor == c ? 2 : 1; }
            if (k == 1 || k == 7) dy = d; else if (k == 2) dy = -d; else if (k == 3) dx = -d; else if (k == 4) dx = d; else if (k == 6) dy = -Math.Max(d, 60); else if (k == 9) { dx = -d; dy = d * .8; } double forca = d * .32; bool cresce = k == 10 && (Nat.GetWindowLongPtr(h, -16).ToInt64() & 0x40000) != 0; if (k == 10 && !cresce) dy = d * .5;
            Func<double, double[]> passo = delegate(double q)
            {
                if (k == 8) return new[] { Tremer(q) * forca, 0, 1 }; if (cresce) return new[] { 0, 0, .8 + .2 * Suave(q) }; double v = k == 6 ? Quique(q) : k == 7 ? Elastica(q) : Suave(q); if (k == 9) return new[] { dx * (1 - Suave(q)), dy * (1 - Math.Sin(q * Math.PI / 2)) - Math.Sin(q * Math.PI) * d * .25, 1 }; return new[] { dx * (1 - v), dy * (1 - v), 1 };
            };
            Andar(h, r, passo, Aj.N("jan.abre") * (k == 6 || k == 7 || k == 8 ? 1.7 : 1), "abrir janela", r);
        }
        // Leva a janela por "passo" ate exatamente "r". Se o programa se mexer sozinho no meio, ou a pessoa pegar a janela, quem manda sao eles
        static void Andar(IntPtr h, RECT r, Func<double, double[]> passo, double ms, string nome, RECT de)
        {
            Interlocked.Increment(ref Feitas); int w = r.Right - r.Left, alt = r.Bottom - r.Top; List<POINT> postos = new List<POINT>(); POINT p0; p0.X = r.Left; p0.Y = r.Top; postos.Add(p0); p0.X = de.Left; p0.Y = de.Top; postos.Add(p0); bool solta = false, mudou = false; // "de": onde ela esta agora
            Action<double> por = delegate(double q)
            {
                if (solta) return; RECT z; if (!NatJ.GetWindowRect(h, out z) || NatJ.IsIconic(h) || NatJ.IsZoomed(h) || Eventos.Arrastando == h || movendo == h) { solta = true; return; }
                bool conhece = false; foreach (POINT p in postos) if (Math.Abs(p.X - z.Left) <= 2 && Math.Abs(p.Y - z.Top) <= 2) { conhece = true; break; } if (!conhece || !mudou && (z.Right - z.Left != w || z.Bottom - z.Top != alt)) { solta = true; return; }
                double[] v = q >= 1 ? new double[] { 0, 0, 1 } : passo(q); int nw = w, nh = alt; if (v[2] != 1) { nw = (int)(w * v[2]); nh = (int)(alt * v[2]); mudou = true; } POINT n; n.X = r.Left + (int)Math.Round(v[0]) + (w - nw) / 2; n.Y = r.Top + (int)Math.Round(v[1]) + (alt - nh) / 2;
                postos.Add(n); Nat.SetWindowPos(h, IntPtr.Zero, n.X, n.Y, nw, nh, mudou ? 0x4014u : 0x4015u); // sem trocar a ordem, sem tomar o foco e sem esperar pelo programa
            };
            por(0); Pedir(delegate
            {
                Compasso.Comecar(nome, Math.Max(60, ms), null, delegate(double k, double q) { por(q); }, null, delegate
                {
                    // um programa que ainda esta abrindo pode atender os pedidos atrasado: confere uma vez se ela pousou
                    if (!solta) ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(350); RECT z; if (Eventos.Arrastando == h || movendo == h || !NatJ.GetWindowRect(h, out z) || z.Left == r.Left && z.Top == r.Top || NatJ.IsIconic(h) || NatJ.IsZoomed(h)) return; foreach (POINT p in postos) if (Math.Abs(p.X - z.Left) <= 2 && Math.Abs(p.Y - z.Top) <= 2) { Nat.SetWindowPos(h, IntPtr.Zero, r.Left, r.Top, w, alt, mudou ? 0x4014u : 0x4015u); return; } });
                });
            });
        }

        // ---------- Mover ----------
        static volatile IntPtrCaixa mov = new IntPtrCaixa(IntPtr.Zero); class IntPtrCaixa { public readonly IntPtr H; public IntPtrCaixa(IntPtr h) { H = h; } } static IntPtr movendo { get { return mov.H; } set { mov = new IntPtrCaixa(value); } }
        static RECT inicio; static readonly List<double[]> rastro = new List<double[]>(); static readonly Stopwatch rel = Stopwatch.StartNew(); static Foto sombra; static int comoMove, solto;
        static void Pegou(IntPtr h)
        {
            if (Tema.C.JanMove == 0 || Tema.C.Mosaico || NatJ.IsZoomed(h) || !Serve(h) || !NatJ.GetWindowRect(h, out inicio)) return; rastro.Clear(); comoMove = Tema.C.JanMove; if (comoMove == Move.Length - 1) lock (sorte) comoMove = sorte.Next(1, Move.Length - 1); if (comoMove == 5) sombra = Foto.Tirar(h); solto = Environment.TickCount; movendo = h; Medir();
        }
        static void Medir()
        {
            RECT r; IntPtr h = movendo; int agora = Environment.TickCount; if ((NatJ.GetAsyncKeyState(1) & 0x8000) != 0 || (NatJ.GetAsyncKeyState(2) & 0x8000) != 0) solto = agora; // um aviso de "soltou" que nunca chegou nao pode prender a barra aqui
            if (!NatJ.GetWindowRect(h, out r) || unchecked(agora - solto) > 5000) { movendo = IntPtr.Zero; SoltarSombra(); return; }
            rastro.Add(new[] { rel.Elapsed.TotalMilliseconds, r.Left, r.Top }); if (rastro.Count > 40) rastro.RemoveAt(0);
        }
        static void Largou(IntPtr h)
        {
            if (movendo != h) return; movendo = IntPtr.Zero; RECT r; if (!NatJ.GetWindowRect(h, out r) || r.Right - r.Left != inicio.Right - inicio.Left || r.Bottom - r.Top != inicio.Bottom - inicio.Top) { SoltarSombra(); return; } if (Math.Abs(r.Left - inicio.Left) + Math.Abs(r.Top - inicio.Top) < 24) { SoltarSombra(); return; }
            double vx = 0, vy = 0, agora = rel.Elapsed.TotalMilliseconds; double[] de = null; foreach (double[] p in rastro) if (agora - p[0] < 110) { de = p; break; } if (de != null && agora - de[0] > 8) { vx = (r.Left - de[1]) / (agora - de[0]); vy = (r.Top - de[2]) / (agora - de[0]); }
            int k = comoMove; if (k == 5) { Foto s = sombra; sombra = null; if (s != null) Pedir(delegate { Fantasma.Soltar(s, 2, h, 520); }); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                // encaixar na borda ou num canto muda a janela logo depois de soltar: ai a animacao e do Windows
                Thread.Sleep(20); RECT z, a, m; if (!NatJ.GetWindowRect(h, out z) || z.Left != r.Left || z.Top != r.Top || z.Right != r.Right || z.Bottom != r.Bottom || NatJ.IsZoomed(h) || !Janelas.Livre(h, out a, out m)) return; double ms = Aj.N("jan.move"), d = Aj.N("jan.longe");
                if (k == 1)
                {
                    double ix = Math.Max(-3 * d, Math.Min(3 * d, vx * 170)), iy = Math.Max(-3 * d, Math.Min(3 * d, vy * 170)); if (Math.Abs(ix) + Math.Abs(iy) < 6) return; int w = r.Right - r.Left, alt = r.Bottom - r.Top; RECT f = r;
                    // para antes de sair da area livre, e nunca puxa de volta quem ja estava fora
                    f.Left = (int)(ix > 0 ? Math.Max(r.Left, Math.Min(r.Left + ix, a.Right - w)) : Math.Min(r.Left, Math.Max(r.Left + ix, a.Left))); f.Top = (int)(iy > 0 ? Math.Max(r.Top, Math.Min(r.Top + iy, a.Bottom - alt)) : Math.Min(r.Top, Math.Max(r.Top + iy, a.Top))); f.Right = f.Left + w; f.Bottom = f.Top + alt; double tx = r.Left - f.Left, ty = r.Top - f.Top; if (tx == 0 && ty == 0) return;
                    Andar(h, f, delegate(double q) { double v = 1 - Suave(q); return new[] { tx * v, ty * v, 1 }; }, ms, "mover janela", r); return;
                }
                double fx = Math.Max(-d, Math.Min(d, vx * 60)), fy = Math.Max(-d, Math.Min(d, vy * 60)); if (k == 2 && Math.Abs(fx) + Math.Abs(fy) < 4) return;
                Andar(h, r, delegate(double q) { if (k == 2) { double s = Math.Exp(-4 * q) * Math.Sin(q * 13) * (1 - q); return new[] { fx * s, fy * s, 1 }; } if (k == 3) return new[] { 0, -Math.Abs(Math.Sin(q * Math.PI * 2.5)) * d * .22 * (1 - q) * (1 - q), 1 }; return new[] { Tremer(q) * d * .2, 0, 1 }; }, ms, "mover janela", r);
            });
        }
        static void SoltarSombra() { Foto s = sombra; sombra = null; if (s != null) s.Dispose(); }

        // ---------- Fechar ----------
        // A foto da janela e tirada quando o mouse chega nos botoes do canto dela, com Alt+F4, ou quando a propria barra a fecha
        static Foto foto; static readonly object trava = new object(); static int perto;
        static void Rondar()
        {
            if (Tema.C.JanFecha == 0) return; POINT p; NatJ.GetCursorPos(out p); IntPtr f = Nat.GetForegroundWindow(); RECT r; int agora = Environment.TickCount; bool canto = f != IntPtr.Zero && Quadro(f, out r) && p.X > r.Right - 170 && p.X <= r.Right && p.Y >= r.Top && p.Y < r.Top + 48;
            if (!canto) { lock (trava) if (foto != null && unchecked(agora - foto.Quando) > 3000) Esquecer(); return; } if ((NatJ.GetAsyncKeyState(1) & 0x8000) != 0) { lock (trava) if (foto != null && foto.H == f) foto.Quando = agora; return; }
            lock (trava) if (foto != null && foto.H == f && unchecked(agora - perto) < 450) { foto.Quando = agora; return; } if (!Serve(f)) return; perto = agora; Guardar(Foto.Tirar(f));
        }
        static void Guardar(Foto n) { if (n == null) return; lock (trava) { if (foto != null) foto.Dispose(); foto = n; } }
        static void Esquecer() { lock (trava) { if (foto != null) foto.Dispose(); foto = null; } }
        // Pode ser chamado de qualquer fio
        public static void VaiFechar(IntPtr h) { if (fio == 0 || Tema.C.JanFecha == 0) return; try { if (Serve(h) && h == Nat.GetForegroundWindow()) Guardar(Foto.Tirar(h)); } catch (Exception e) { Registro.Erro("foto da janela", e); } }
        // Ja no Alt: ha programas que fecham antes de dar tempo de copiar a janela no F4
        static int alt; public static void AltF4() { if (fio == 0 || Tema.C.JanFecha == 0) return; int t = Environment.TickCount; if (unchecked(t - alt) < 1200) { alt = t; Foto f = foto; if (f != null) f.Quando = t; return; } alt = t; ThreadPool.QueueUserWorkItem(delegate { VaiFechar(Nat.GetForegroundWindow()); }); }
        static void Sumiu(IntPtr h)
        {
            Foto f = null; lock (trava) { if (foto == null || foto.H != h || unchecked(Environment.TickCount - foto.Quando) > 6000) return; if (NatJ.IsWindow(h) && NatJ.IsIconic(h)) return; f = foto; foto = null; } int k = Tema.C.JanFecha; if (k == Fecha.Length - 1) lock (sorte) k = sorte.Next(1, Fecha.Length - 1); Interlocked.Increment(ref Feitas); Pedir(delegate { Fantasma.Soltar(f, k, IntPtr.Zero, Aj.N("jan.fecha")); });
        }
        // O que aparece da janela, sem a sombra em volta
        static bool Quadro(IntPtr h, out RECT r) { return NatJ.DwmGetWindowAttribute(h, 9, out r, 16) == 0 && r.Right > r.Left || NatJ.GetWindowRect(h, out r); }

        // A imagem de uma janela, copiada da tela. So a parte dentro do monitor
        public sealed class Foto : IDisposable
        {
            public IntPtr H; public RECT R; public Tela T; public int Quando; public int W { get { return T.W; } } public int Alt { get { return T.H; } }
            public static Foto Tirar(IntPtr h)
            {
                RECT r, a, m; if (!Quadro(h, out r) || !Janelas.Livre(h, out a, out m)) return null; r.Left = Math.Max(r.Left, m.Left); r.Top = Math.Max(r.Top, m.Top); r.Right = Math.Min(r.Right, m.Right); r.Bottom = Math.Min(r.Bottom, m.Bottom); int w = r.Right - r.Left, alt = r.Bottom - r.Top; if (w < 60 || alt < 40 || (long)w * alt > 9000000) return null;
                Foto f = new Foto(); f.H = h; f.R = r; f.Quando = Environment.TickCount; f.T = new Tela(w, alt); IntPtr dc = Nat.GetDC(IntPtr.Zero); bool ok = f.T.Bits != IntPtr.Zero && BitBlt(f.T.Dc, 0, 0, w, alt, dc, r.Left, r.Top, 0x00CC0020); Nat.ReleaseDC(IntPtr.Zero, dc); if (!ok) { f.Dispose(); return null; }
                int[] l = new int[w]; for (int y = 0; y < alt; y++) { IntPtr p = new IntPtr(f.T.Bits.ToInt64() + (long)y * w * 4); Marshal.Copy(p, l, 0, w); for (int x = 0; x < w; x++) l[x] |= unchecked((int)0xFF000000); Marshal.Copy(l, 0, p, w); } return f;
            }
            public void Dispose() { if (T != null) T.Dispose(); T = null; }
        }

        // ---------- A imagem que se mexe depois que a janela sumiu ----------
        static class Fantasma
        {
            [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alfa, fmt; }
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
            [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
            [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
            [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref POINT pos, ref SIZE tam, IntPtr dc, ref POINT src, int cor, ref BLEND b, int f);
            [DllImport("gdi32.dll")] static extern bool StretchBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int sw, int sh, uint op);
            [DllImport("gdi32.dll")] static extern int SetStretchBltMode(IntPtr d, int m);

            // Tudo daqui roda no fio das animacoes. "atras": a janela que deve ficar por cima da imagem
            public static void Soltar(Foto f, int k, IntPtr atras, double ms)
            {
                IntPtr h = IntPtr.Zero; Tela t = null; int W = f.W, H = f.Alt; int[] ordem = null; int feito = 0; const int BLOCO = 24; int[] nada = new int[W]; POINT alvo; alvo.X = f.R.Left + W / 2; alvo.Y = f.R.Bottom; if (k == 7) alvo = Barra1();
                Compasso.Comecar("fechar janela", Math.Max(60, ms * (k == 8 || k == 7 ? 1.25 : 1)), null, delegate(double z, double q)
                {
                    if (h == IntPtr.Zero)
                    {
                        h = CreateWindowEx(0x80000 | 0x80 | 0x08000000 | 0x20 | 0x8, "Static", "", unchecked((int)0x80000000), f.R.Left, f.R.Top, W, H, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); t = new Tela(W, H); SetStretchBltMode(t.Dc, 3); StretchBlt(t.Dc, 0, 0, W, H, f.T.Dc, 0, 0, W, H, 0x00CC0020);
                        if (k == 10) { int n = ((W + BLOCO - 1) / BLOCO) * ((H + BLOCO - 1) / BLOCO); ordem = new int[n]; for (int i = 0; i < n; i++) ordem[i] = i; Random s = new Random(); for (int i = n - 1; i > 0; i--) { int j = s.Next(i + 1), x = ordem[i]; ordem[i] = ordem[j]; ordem[j] = x; } }
                    }
                    double some = 1 - q, e = q * q, sx = 1, sy = 1, dx = 0, dy = 0, alfa = 1; int corte = 0;
                    if (k == 1) { sx = sy = 1 - .25 * Suave(q); alfa = 1 - Suave(q); } else if (k == 2) alfa = some; else if (k == 3) { dy = e * 260; alfa = 1 - e; } else if (k == 4) { dy = -e * 200; alfa = 1 - e; } else if (k == 5) { dx = -e * 320; alfa = 1 - e; } else if (k == 6) { dx = e * 320; alfa = 1 - e; }
                    else if (k == 7) { double g = q * q * (3 - 2 * q); sx = 1 - .94 * g; sy = 1 - .94 * g; dx = (alvo.X - (f.R.Left + W / 2.0)) * g; dy = (alvo.Y - (f.R.Top + H / 2.0)) * g; alfa = q < .7 ? 1 : (1 - q) / .3; }
                    else if (k == 8) { if (q < .6) sy = Math.Max(3.0 / H, 1 - Suave(q / .6)); else { sy = 3.0 / H; sx = Math.Max(3.0 / W, 1 - Suave((q - .6) / .4)); } }
                    else if (k == 11) { sx = sy = 1 + .14 * Suave(q); alfa = some * some; } else if (k == 12) corte = (int)(W / 2 * Suave(q));
                    if (k == 9) { const int TIRA = 40; int ate = (int)(TIRA * q); for (int y = 0; y < H; y++) if (y % TIRA >= feito && y % TIRA < ate) Marshal.Copy(nada, 0, new IntPtr(t.Bits.ToInt64() + (long)y * W * 4), W); feito = Math.Max(feito, ate); }
                    else if (k == 10) { int col = (W + BLOCO - 1) / BLOCO, ate = (int)(ordem.Length * q); for (; feito < ate; feito++) { int bx = ordem[feito] % col * BLOCO, by = ordem[feito] / col * BLOCO, n = Math.Min(BLOCO, W - bx); for (int y = by; y < by + BLOCO && y < H; y++) Marshal.Copy(nada, 0, new IntPtr(t.Bits.ToInt64() + ((long)y * W + bx) * 4), n); } }
                    int w = Math.Max(1, (int)(W * Math.Min(1, sx))), a = Math.Max(1, (int)(H * Math.Min(1, sy))); if (sx > 1) { w = W; a = H; int cw = (int)(W / sx), ch = (int)(H / sy); StretchBlt(t.Dc, 0, 0, W, H, f.T.Dc, (W - cw) / 2, (H - ch) / 2, cw, ch, 0x00CC0020); } else if (sx < 1 || sy < 1) StretchBlt(t.Dc, 0, 0, w, a, f.T.Dc, 0, 0, W, H, 0x00CC0020);
                    POINT de, src; src.X = corte; src.Y = 0; if (corte > 0) w = Math.Max(1, W - corte * 2); de.X = f.R.Left + (W - w) / 2 + (int)dx; de.Y = f.R.Top + (H - a) / 2 + (int)dy; SIZE tam; tam.cx = w; tam.cy = a; BLEND b; b.op = 0; b.flags = 0; b.alfa = (byte)Math.Max(0, Math.Min(255, 255 * alfa)); b.fmt = 1; UpdateLayeredWindow(h, IntPtr.Zero, ref de, ref tam, t.Dc, ref src, 0, ref b, 2);
                    if (z == 0 && q == 0) { if (atras != IntPtr.Zero) { Nat.SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x13); Nat.SetWindowPos(h, atras, 0, 0, 0, 0, 0x13 | 0x40); } else Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x13 | 0x40); }
                }, null, delegate { if (h != IntPtr.Zero) { ShowWindow(h, 0); DestroyWindow(h); } if (t != null) t.Dispose(); f.Dispose(); });
            }
            static POINT Barra1() { POINT p; p.X = p.Y = 0; MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); if (!Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi)) return p; RECT m = mi.rcMonitor; int l = Tema.C.Lado; p.X = l == 0 ? m.Left + 20 : l == 2 ? m.Right - 20 : (m.Left + m.Right) / 2; p.Y = l == 1 ? m.Top + 20 : l == 3 ? m.Bottom - 20 : (m.Top + m.Bottom) / 2; return p; }
        }

        // ---------- Amostra das configuracoes: uma janela de mentira abre, balanca e fecha ----------
        static Window amostra;
        public static void Mostrar(int abre, int move, int fecha)
        {
            if (amostra != null) return; Window w = amostra = new Window(); w.Title = "Janela de exemplo"; w.WindowStyle = WindowStyle.None; w.ResizeMode = ResizeMode.CanResize; w.Width = 460; w.Height = 300; w.WindowStartupLocation = WindowStartupLocation.CenterScreen; w.ShowInTaskbar = false; w.ShowActivated = false; w.Topmost = true; w.Background = Tema.B(Tema.Fundo); w.FontFamily = Tema.Fonte; System.Windows.Shell.WindowChrome.SetWindowChrome(w, new System.Windows.Shell.WindowChrome { CaptionHeight = 0, GlassFrameThickness = new Thickness(0), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
            StackPanel s = new StackPanel(); s.VerticalAlignment = VerticalAlignment.Center; Border b = new Border(); b.Width = b.Height = 64; b.CornerRadius = new CornerRadius(20); b.Background = Tema.B(Tema.Ac); b.Child = Topo.Tr("janela", 32, Tema.On); TextBlock t = Ui.Texto("Janela de exemplo", 20, Tema.Tinta, true); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 14, 0, 0); s.Children.Add(b); s.Children.Add(t); Border c = new Border(); c.BorderBrush = Tema.B(Tema.Alto); c.BorderThickness = new Thickness(1); c.Child = s; w.Content = c;
            IntPtr h = new WindowInteropHelper(w).EnsureHandle(); lock (sorte) { if (abre == Abre.Length - 1) abre = sorte.Next(1, Abre.Length - 1); if (move == Move.Length - 1) move = sorte.Next(1, Move.Length - 1); if (fecha == Fecha.Length - 1) fecha = sorte.Next(1, Fecha.Length - 1); } w.Show(); double espera = 700; if (abre > 0) { Entrar(h, abre); espera = Aj.N("jan.abre") * 1.8 + 350; }
            Daqui(espera, delegate
            {
                RECT r; double d = Aj.N("jan.longe"); if (move > 0 && NatJ.GetWindowRect(h, out r)) { if (move == 5) { Foto q = Foto.Tirar(h); Nat.SetWindowPos(h, IntPtr.Zero, r.Left + 120, r.Top - 40, 0, 0, 0x15); if (q != null) Fantasma.Soltar(q, 2, h, 520); } else { RECT f = r; if (move == 1) { f.Left += (int)d; f.Right += (int)d; } Andar(h, f, delegate(double q) { if (move == 1) return new[] { -d * (1 - Suave(q)), 0, 1 }; if (move == 2) return new[] { d * Math.Exp(-4 * q) * Math.Sin(q * 13) * (1 - q), 0, 1 }; if (move == 3) return new[] { 0, -Math.Abs(Math.Sin(q * Math.PI * 2.5)) * d * .22 * (1 - q) * (1 - q), 1 }; return new[] { Tremer(q) * d * .2, 0, 1 }; }, Aj.N("jan.move"), "mover janela", r); } }
                Daqui(move > 0 ? Aj.N("jan.move") + 350 : 100, delegate { Foto f = fecha > 0 ? Foto.Tirar(h) : null; w.Close(); amostra = null; if (f != null) Fantasma.Soltar(f, fecha, IntPtr.Zero, Aj.N("jan.fecha")); });
            });
        }
        static void Daqui(double ms, Action a) { DispatcherTimer t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(ms); t.Tick += delegate { t.Stop(); a(); }; t.Start(); }
    }
}
