// Bordas ao redor da tela. Paradas, nao gastam nada; quando o cursor encosta, a borda sobe em onda e o segue.
// Tudo roda em uma thread propria e so enquanto ha movimento.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Media;

namespace BarraLateral
{
    public class Moldura
    {
        delegate IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct WNDCLASS { public uint style; public WndProc proc; public int a, b; public IntPtr inst, icone, cursor, fundo; public string menu, nome; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alfa, fmt; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClass(ref WNDCLASS c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProc(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern int GetMessage(out MSG m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint f);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref POINT pos, ref SIZE tam, IntPtr dc, ref POINT src, int cor, ref BLEND b, int f);
        // A mesma coisa, mas avisando que so um pedaco mudou: o Windows nao recopia a borda inteira a cada quadro
        [StructLayout(LayoutKind.Sequential)] struct ULWI { public int tam; public IntPtr dcTela, pos, size, dc, src; public int cor; public IntPtr blend; public int f; public IntPtr sujo; }
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindowIndirect(IntPtr h, ref ULWI i);
        [DllImport("user32.dll")] static extern IntPtr LoadCursor(IntPtr i, IntPtr n);

        // lado: 0 esquerda, 1 em cima, 2 direita, 3 embaixo
        class Lado { public int Id; public bool Barra; public IntPtr H; public bool Reservado; public int X, Y, W, A; public Tela T; public int[] Px; public double Alt, Vel, Cx, Alvo; public bool Vivo, Visto, Muda; public RECT Ult; public int Pedidos; public int De, Ate; public bool Inteiro = true; }
        readonly Lado[] lados = new Lado[4]; static WndProc proc; static Moldura viva; uint fio, msgBarra; readonly ManualResetEvent pronto = new ManualResetEvent(false); volatile bool sair, mudou = true; double dpi; int larguraBarra, ladoBarra; bool ver; Color cFundo, cAc; double cOpac = 1; int modo, tipo; Color cAc2; bool linha; readonly IntPtr barra;

        public Moldura(IntPtr hBarra, double d)
        {
            barra = hBarra; dpi = d; Thread t = new Thread(Rodar); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start(); pronto.WaitOne(3000);
        }
        // Chamado quando a barra muda de lugar, de tamanho, de cor, ou quando algo entra em tela cheia
        // lado: em que borda a barra esta; -1 quando ela flutua e as quatro bordas sao da moldura
        public void Ajustar(int larg, int lado, bool visivel) { larguraBarra = lado < 0 ? 0 : larg; ladoBarra = lado; ver = visivel; cFundo = Aj.CorDe("Borda") ?? Tema.Fundo; cAc = Tema.Ac; cOpac = Tema.C.OpacBarra / 100.0; modo = Tema.C.MolduraModo; linha = Tema.C.MolduraLinha; tipo = linha ? Tema.C.MolduraLinhaTipo : 0; double mh, ms, mv; Tema.Hsv(cAc, out mh, out ms, out mv); cAc2 = Tema.DeHsv(mh + 80, Math.Max(.35, ms), mv); mudou = true; PostThreadMessage(fio, 0x8001, IntPtr.Zero, IntPtr.Zero); }
        public static volatile bool Quieta; // com um painel saindo da barra, a onda do lado dela descansa
        public Action Apareceu; // as bordas subiram na pilha: quem fica por cima delas precisa voltar
        public void Tocar() { PostThreadMessage(fio, 0x8002, IntPtr.Zero, IntPtr.Zero); }
        // Sobe de novo na pilha, por cima de quem entrou em tela cheia
        public void Subir() { PostThreadMessage(fio, 0x8003, IntPtr.Zero, IntPtr.Zero); }
        // Alguma borda que deveria estar a vista foi escondida ou perdeu o lugar no alto? Chamado de fora, so le
        public bool Caida()
        {
            if (!ver) return false; for (int i = 0; i < 4; i++) { Lado l = lados[i]; if (l == null || !l.Visto || l.H == IntPtr.Zero) continue; if (!Nat.IsWindowVisible(l.H) || (Nat.GetWindowLongPtr(l.H, Nat.EXSTYLE).ToInt64() & 8) == 0) return true; } return false;
        }
        public void Fechar() { sair = true; PostThreadMessage(fio, 0x8001, IntPtr.Zero, IntPtr.Zero); }

        void Rodar()
        {
            Medidor.Fio("bordas"); fio = GetCurrentThreadId(); msgBarra = Nat.RegisterWindowMessage("BarraLateral_Borda"); viva = this; if (proc == null) { proc = Receber; WNDCLASS c = new WNDCLASS(); c.proc = proc; c.nome = "BarraLateralBorda"; c.cursor = LoadCursor(IntPtr.Zero, new IntPtr(32512)); RegisterClass(ref c); } MSG m; PeekMessage(out m, IntPtr.Zero, 0, 0, 0); pronto.Set();
            Stopwatch s = new Stopwatch(); double antes = 0; bool anda = false; Batida monitor = new Batida();
            while (!sair)
            {
                if (!anda) { if (GetMessage(out m, IntPtr.Zero, 0, 0) <= 0) break; Tratar(ref m, ref anda); }
                while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) Tratar(ref m, ref anda);
                if (sair) break; if (mudou) { mudou = false; try { Posicionar(); } catch (Exception e) { Registro.Erro("bordas", e); } }
                if (anda && !ver) { anda = false; foreach (Lado l in lados) if (l != null) { l.Alt = l.Vel = l.Alvo = 0; l.Vivo = l.Muda = false; l.Inteiro = true; } Passar(false); } if (!anda) { s.Reset(); monitor.Parar(); continue; }
                if (!s.IsRunning) { s.Start(); antes = 0; } double q = s.Elapsed.TotalSeconds, dt = Math.Min(.05, q - antes); antes = q; if (dt <= 0) dt = .001;
                try { anda = Passo(dt); } catch (Exception e) { Registro.Erro("bordas", e); anda = false; } if (!anda) Passar(false); if (anda && parado) { Thread.Sleep(45); antes = s.Elapsed.TotalSeconds; } else monitor.Esperar();
            }
            monitor.Parar(); foreach (Lado l in lados) if (l != null) Soltar(l);
        }
        void Tratar(ref MSG m, ref bool anda) { if (m.m == 0x8002) { if (!anda && modo != 2 && ver) { anda = true; Passar(true); } } else if (m.m == 0x8003 && ver) foreach (Lado l in lados) if (l != null && l.Visto) { ShowWindow(l.H, 8); Nat.SetWindowPos(l.H, new IntPtr(-1), 0, 0, 0, 0, 0x13); } DispatchMessage(ref m); }
        // Enquanto a onda esta alta, os cliques passam por ela e chegam na janela de baixo
        void Passar(bool sim) { foreach (Lado l in lados) if (l != null) { long x = Nat.GetWindowLongPtr(l.H, Nat.EXSTYLE).ToInt64(); Nat.SetWindowLongPtr(l.H, Nat.EXSTYLE, new IntPtr(sim ? x | 0x20 : x & ~0x20L)); } }
        static IntPtr Receber(IntPtr h, uint m, IntPtr w, IntPtr l) { return viva.Janela(h, m, w, l); }
        IntPtr Janela(IntPtr h, uint m, IntPtr w, IntPtr l)
        {
            if (m == 0x200 && (NatJ.GetAsyncKeyState(1) & 0x8000) == 0) { PostThreadMessage(fio, 0x8002, IntPtr.Zero, IntPtr.Zero); return IntPtr.Zero; } if (m == 0x21) return new IntPtr(3);
            if (m == msgBarra && w.ToInt64() == 1) { mudou = true; return IntPtr.Zero; } return DefWindowProc(h, m, w, l);
        }

        APPBARDATA Dados(Lado l) { APPBARDATA d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = l.H; d.uCallbackMessage = msgBarra; d.uEdge = (uint)l.Id; return d; }
        void Soltar(Lado l) { if (l.Reservado) { APPBARDATA d = Dados(l); Nat.SHAppBarMessage(1, ref d); l.Reservado = false; } if (l.T != null) l.T.Dispose(); l.T = null; if (l.H != IntPtr.Zero) DestroyWindow(l.H); l.H = IntPtr.Zero; lados[l.Id] = null; }

        // Medidas da tela em uso; "h" de cada lado e quanto ele sobe naquele ponto
        RECT mon; int x1, x2, y1, y2, S; double esp, alt, larg, raio;
        void Posicionar()
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); mon = mi.rcMonitor; RECT t = mon; int e = Math.Max(1, (int)Math.Round(Aj.N("borda.esp") * dpi)); int da = ladoBarra; bool liga = Tema.C.Moldura, novo = false;
            esp = e; alt = Aj.N("borda.alt") * dpi; larg = Aj.N("borda.larg") * dpi; raio = Tema.C.Cantos ? Aj.N("cantos.raio") * dpi : 0; S = (int)Math.Ceiling(esp + alt * 1.5 + raio) + 5; x1 = t.Left + (da == 0 ? larguraBarra : 0); x2 = t.Right - (da == 2 ? larguraBarra : 0); y1 = t.Top + (da == 1 ? larguraBarra : 0); y2 = t.Bottom - (da == 3 ? larguraBarra : 0);
            for (int i = 0; i < 4; i++)
            {
                Lado l = lados[i]; bool b = i == da; if (!liga) { if (l != null) Soltar(l); continue; } if (l != null && l.Barra != b) { Soltar(l); l = null; } // do lado da barra a borda e a propria barra, e so a onda e desenhada
                if (l == null) { l = lados[i] = new Lado(); l.Id = i; l.Barra = b; l.H = CreateWindowEx(0x80000 | 0x80 | 0x08000000 | 0x8, "BarraLateralBorda", "", unchecked((int)0x80000000), 0, 0, 1, 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); if (!b) { APPBARDATA n = Dados(l); Nat.SHAppBarMessage(0, ref n); l.Reservado = true; } }
                // reserva a faixa, para as janelas maximizadas pararem antes da borda
                APPBARDATA d = Dados(l); RECT q = t; Faixa(ref q, i, e); d.rc = q; bool falta = Perdida(mi.rcWork, t, i, e); if (!falta) l.Pedidos = 0; if (!b && (falta && l.Pedidos++ < 3 || l.Ult.Left != q.Left || l.Ult.Top != q.Top || l.Ult.Right != q.Right || l.Ult.Bottom != q.Bottom)) { l.Ult = q; Nat.SHAppBarMessage(3, ref d); }
                // em cima e embaixo cuidam tambem dos cantos; os lados cobrem so o meio, para nada ser pintado duas vezes
                if (i == 1 || i == 3) { l.X = x1; l.W = x2 - x1; l.A = S; l.Y = i == 1 ? y1 : y2 - S; } else { l.X = i == 0 ? x1 : x2 - S; l.W = S; l.Y = y1 + S; l.A = y2 - y1 - S * 2; }
                if (l.T == null || l.T.W != l.W || l.T.H != l.A) { if (l.T != null) l.T.Dispose(); l.T = new Tela(l.W, l.A); l.Px = new int[l.W * l.A]; }
                l.Inteiro = true;
            }
            foreach (Lado l in lados) if (l != null) { if (ver) { if (!l.Visto && !l.Vivo) { l.Alt = l.Vel = 0; } Desenhar(l); if (!l.Visto) { l.Visto = novo = true; ShowWindow(l.H, 8); Nat.SetWindowPos(l.H, new IntPtr(-1), 0, 0, 0, 0, 0x13); } } else if (l.Visto) { l.Visto = false; ShowWindow(l.H, 0); } }
            if (novo && Apareceu != null) Apareceu();
        }
        // O Windows esqueceu a faixa desta borda: as janelas maximizadas passariam por baixo dela
        static bool Perdida(RECT w, RECT t, int lado, int e) { return lado == 0 ? w.Left < t.Left + e : lado == 1 ? w.Top < t.Top + e : lado == 2 ? w.Right > t.Right - e : w.Bottom > t.Bottom - e; }
        static void Faixa(ref RECT r, int lado, int e) { if (lado == 0) r.Right = r.Left + e; else if (lado == 1) r.Bottom = r.Top + e; else if (lado == 2) r.Left = r.Right - e; else r.Top = r.Bottom - e; }

        bool parado; POINT ultCursor;
        bool Passo(double dt)
        {
            POINT p; NatJ.GetCursorPos(out p); bool algo = false, mudaAlgo = p.X != ultCursor.X || p.Y != ultCursor.Y; ultCursor = p; double mola = 260, freio = 32 - Aj.N("borda.mola") * .2; bool dentro = p.X >= mon.Left && p.X < mon.Right && p.Y >= mon.Top && p.Y < mon.Bottom; bool canto = false;
            foreach (Lado l in lados)
            {
                if (l == null || l.T == null) continue; double dist = l.Id == 0 ? p.X - x1 : l.Id == 1 ? p.Y - y1 : l.Id == 2 ? x2 - 1 - p.X : y2 - 1 - p.Y, ao = l.Id == 0 || l.Id == 2 ? p.Y : p.X;
                bool perto = l.Barra ? dentro && !Quieta && Tema.C.MolduraBarra && dist <= Math.Max(2, l.Alt * .5) : dentro && p.X >= x1 - 2 && p.X <= x2 + 2 && p.Y >= y1 - 2 && p.Y <= y2 + 2 && dist <= esp + Math.Max(3, l.Alt * .5); if (perto && l.Alt < .5) l.Cx = ao; l.Alvo = perto ? alt : 0; if (perto) l.Cx += (ao - l.Cx) * (1 - Math.Exp(-dt * 16));
                for (int k = 0; k < 4; k++) { double q = dt / 4; l.Vel += ((l.Alvo - l.Alt) * mola - l.Vel * freio) * q; l.Alt += l.Vel * q; } if (l.Alt < 0) { l.Alt = 0; if (l.Vel < 0) l.Vel *= -.25; }
                l.Muda = Math.Abs(l.Alvo - l.Alt) > .25 || Math.Abs(l.Vel) > 2 || perto && Math.Abs(ao - l.Cx) > .5; if (!l.Muda) { l.Alt = l.Alvo; l.Vel = 0; } mudaAlgo |= l.Muda; algo |= perto || l.Muda; canto |= l.Muda || l.Vivo; 
            }
            // so redesenha os lados que mudaram, mais os de cima e de baixo quando a onda chega num canto
            foreach (Lado l in lados) if (l != null && l.T != null) { bool h = l.Id == 1 || l.Id == 3; if (l.Muda || l.Vivo || h && canto && (Toca(lados[0], h1(l)) || Toca(lados[2], h1(l)))) Desenhar(l); else if (l.Inteiro) Desenhar(l); }
            foreach (Lado l in lados) if (l != null) l.Vivo = l.Muda; parado = !mudaAlgo; return algo;
        }
        double h1(Lado l) { return l.Id == 1 ? y1 + S / 2.0 : y2 - S / 2.0; }
        bool Toca(Lado l, double pos) { return l != null && (l.Muda || l.Vivo) && (modo == 1 || Math.Abs(l.Cx - pos) < larg * 1.6 + S); }

        // Jeitos de a borda reagir (Config.MolduraModo) e estilos da linha (Config.MolduraLinhaTipo). O numero de cada um nao muda
        public static readonly string[] Modos = { "Onda que segue o mouse", "A borda inteira sobe", "Parada", "Colina larga", "Gota", "Três ondas", "Ponta" }, Linhas = { "Só ao encostar", "Sempre acesa", "Degradê", "Arco-íris" };
        // O desenho da onda: altura de 0 a 1 em cada distancia do mouse, e quanto ela esta mudando ali
        static double Perfil(int modo, double u, out double d)
        {
            double g; if (modo == 3) { g = Math.Exp(-u * u * u * u * 1.4); d = -5.6 * u * u * u * g; return g; }
            if (modo == 4) { g = Math.Exp(-u * u * 7); d = -14 * u * g; return g; }
            if (modo == 5) { g = Math.Exp(-u * u * 1.4); double c = .5 + .5 * Math.Cos(u * 6.6); d = -2.8 * u * g * c - 3.3 * Math.Sin(u * 6.6) * g; return g * c; }
            if (modo == 6) { double a = Math.Sqrt(u * u + .004); g = Math.Exp(-a * 3.2) * 1.2; d = -3.2 * u / a * g; return g; }
            g = Math.Exp(-u * u * 2.2); d = -4.4 * u * g; return g;
        }
        Color CorEm(double x, double y)
        {
            if (tipo < 2) return cAc; double t = ((x - mon.Left) / Math.Max(1, mon.Right - mon.Left) + (y - mon.Top) / Math.Max(1, mon.Bottom - mon.Top)) / 2; if (tipo == 3) return Tema.Hsl(t * 720, .85, .66);
            double z = .5 - .5 * Math.Cos(t * Math.PI * 4); return Color.FromRgb((byte)(cAc.R + (cAc2.R - cAc.R) * z), (byte)(cAc.G + (cAc2.G - cAc.G) * z), (byte)(cAc.B + (cAc2.B - cAc.B) * z));
        }
        // Altura da borda naquele ponto, e a inclinacao dela
        double Altura(Lado l, double pos, out double inc) { inc = 0; if (l == null) return 0; double esp = l.Barra ? 0 : this.esp; if (l.Alt <= .01) return esp; if (modo == 1) return esp + l.Alt; double u = (pos - l.Cx) / larg, di, g = Perfil(modo, u, out di); inc = di / larg * l.Alt; return esp + l.Alt * g; }
        double Forca(Lado l, double pos) { if (tipo > 0 && l != null && !l.Barra) return 1; if (!linha || l == null || l.Alt <= .01) return 0; double u = (pos - l.Cx) / larg; return Math.Max(0, Math.Min(1, l.Alt / Math.Max(1, alt))) * (modo == 1 ? 1 : Math.Exp(-u * u * 3)); }
        // f < 0 fica dentro da borda. A linha de destaque acompanha o contorno por dentro.
        int Ponto(double f, double forca, Color ac)
        {
            double cob = Math.Max(0, Math.Min(1, .5 - f)); if (cob <= 0) return 0; double z = forca <= .02 ? 0 : Math.Max(0, Math.Min(1, f + 2.6)) * forca;
            if (z <= 0) return cob >= 1 ? cheio : Pre(cFundo, cob * cOpac); return Pre(Color.FromRgb((byte)(cFundo.R + (ac.R - cFundo.R) * z), (byte)(cFundo.G + (ac.G - cFundo.G) * z), (byte)(cFundo.B + (ac.B - cFundo.B) * z)), cob * (cOpac + (1 - cOpac) * z));
        }
        int cheio;
        readonly IntPtr caixa = Marshal.AllocHGlobal(64);
        // Refaz so o trecho onde a onda esta ou estava, e os cantos que ela alcanca
        void Desenhar(Lado l)
        {
            cheio = Pre(cFundo, cOpac); bool h = l.Id == 1 || l.Id == 3; int fim = h ? l.W : l.A, ini = h ? l.X : l.Y, de = 0, ate = fim, a0 = fim, a1 = 0;
            if (modo != 1 && !l.Inteiro)
            {
                int meio = (int)(larg * 1.8) + 4; int nd = l.Alt > .01 ? (int)l.Cx - ini - meio : fim, na = l.Alt > .01 ? (int)l.Cx - ini + meio : 0; de = Math.Max(0, Math.Min(nd, l.De)); ate = Math.Min(fim, Math.Max(na, l.Ate)); l.De = Math.Max(0, nd); l.Ate = Math.Min(fim, na);
                if (h && Toca(lados[0], h1(l))) { Trecho(l, 0, Math.Min(S, fim)); a0 = 0; a1 = Math.Min(S, fim); } if (h && Toca(lados[2], h1(l))) { int k = Math.Max(0, fim - S); Trecho(l, k, fim); a0 = Math.Min(a0, k); a1 = fim; }
            }
            else { l.De = 0; l.Ate = fim; }
            if (ate > de) { Trecho(l, de, ate); a0 = Math.Min(a0, de); a1 = Math.Max(a1, ate); } if (a1 <= a0) return;
            BLEND m; m.op = 0; m.flags = 0; m.alfa = 255; m.fmt = 1;
            if (!l.Inteiro)
            {
                RECT r; r.Left = h ? a0 : 0; r.Right = h ? a1 : l.W; r.Top = h ? 0 : a0; r.Bottom = h ? l.A : a1; SIZE z; z.cx = l.W; z.cy = l.A; POINT p; p.X = l.X; p.Y = l.Y; long c = caixa.ToInt64(); ULWI u = new ULWI(); u.tam = Marshal.SizeOf(typeof(ULWI)); u.dc = l.T.Dc; u.f = 2;
                u.pos = caixa; Marshal.StructureToPtr(p, u.pos, false); u.size = new IntPtr(c + 8); Marshal.StructureToPtr(z, u.size, false); u.src = new IntPtr(c + 16); Marshal.StructureToPtr(new POINT(), u.src, false); u.blend = new IntPtr(c + 24); Marshal.StructureToPtr(m, u.blend, false); u.sujo = new IntPtr(c + 32); Marshal.StructureToPtr(r, u.sujo, false); if (UpdateLayeredWindowIndirect(l.H, ref u)) return;
            }
            l.Inteiro = false; POINT pos, zero = new POINT(); pos.X = l.X; pos.Y = l.Y; SIZE s; s.cx = l.W; s.cy = l.A; UpdateLayeredWindow(l.H, IntPtr.Zero, ref pos, ref s, l.T.Dc, ref zero, 0, ref m, 2);
        }
        double[] hy = new double[0], ny, fy;
        void Trecho(Lado l, int de, int ate)
        {
            int W = l.W, A = l.A; int[] px = l.Px; bool h = l.Id == 1 || l.Id == 3; double inc;
            if (h)
            {
                bool cima = l.Id == 1; for (int d = 0; d < A; d++) Array.Clear(px, d * W + de, ate - de);
                if (de < S || ate > W - S)
                {
                    if (hy.Length != A * 2) { hy = new double[A * 2]; ny = new double[A * 2]; fy = new double[A * 2]; } // alturas dos dois lados, linha por linha
                    for (int d = 0; d < A; d++) { double y = cima ? y1 + d : y2 - 1 - d; for (int k = 0; k < 2; k++) { Lado v = lados[k == 0 ? 0 : 2]; int n = d * 2 + k; hy[n] = Altura(v, y, out inc); ny[n] = 1 / Math.Sqrt(1 + inc * inc); fy[n] = Forca(v, y); } }
                }
                for (int x = de; x < ate; x++)
                {
                    double ax = x1 + x, hb = Altura(l, ax, out inc), nb = 1 / Math.Sqrt(1 + inc * inc), fb = Forca(l, ax); Color ac = CorEm(ax, cima ? y1 : y2); int lado = x < S ? 0 : x >= W - S ? 1 : -1; int alto = lado < 0 ? Math.Min(A, (int)(hb + 2 / nb) + 1) : A;
                    for (int d = 0; d < alto; d++)
                    {
                        double b = (d + .5 - hb) * nb, f = b, fo = fb;
                        if (lado >= 0)
                        {
                            int n = d * 2 + lado; double a = ((lado == 0 ? x : W - 1 - x) + .5 - hy[n]) * ny[n]; if (a > raio && b > raio) continue; double u = Math.Max(0, raio - a), v = Math.Max(0, raio - b); f = Math.Max(raio, Math.Min(a, b)) - Math.Sqrt(u * u + v * v); // une os dois lados com uma curva
                            double alcance = Math.Max(4, raio * .75); fo = Math.Max(fb <= 0 ? 0 : fb * Math.Exp(-Math.Max(0, b) / alcance), fy[n] <= 0 ? 0 : fy[n] * Math.Exp(-Math.Max(0, a) / alcance));
                        }
                        int c = lado < 0 && b < -3.6 ? cheio : Ponto(f, fo, ac); if (c != 0) px[(cima ? d : A - 1 - d) * W + x] = c;
                    }
                }
                for (int d = 0; d < A; d++) Marshal.Copy(px, d * W + de, new IntPtr(l.T.Bits.ToInt64() + ((long)d * W + de) * 4), ate - de);
            }
            else
            {
                bool esq = l.Id == 0; Array.Clear(px, de * W, (ate - de) * W);
                for (int y = de; y < ate; y++)
                {
                    double ay = l.Y + y, hb = Altura(l, ay, out inc), nb = 1 / Math.Sqrt(1 + inc * inc), fb = Forca(l, ay); Color ac = CorEm(esq ? x1 : x2, ay); int alto = Math.Min(W, (int)(hb + 2 / nb) + 1), o = y * W;
                    for (int d = 0; d < alto; d++) { double b = (d + .5 - hb) * nb; int c = b < -3.6 ? cheio : Ponto(b, fb, ac); if (c != 0) px[o + (esq ? d : W - 1 - d)] = c; }
                }
                Marshal.Copy(px, de * W, new IntPtr(l.T.Bits.ToInt64() + (long)de * W * 4), (ate - de) * W);
            }
        }
        static int Pre(Color c, double a) { a = Math.Max(0, Math.Min(1, a)); return ((int)(a * 255 + .5) << 24) | ((int)(c.R * a + .5) << 16) | ((int)(c.G * a + .5) << 8) | (int)(c.B * a + .5); }
    }
}
