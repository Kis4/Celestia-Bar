// Cantos arredondados nos outros programas. O Windows 10 nao tem isso, e recortar as janelas estraga a borda delas;
// entao quatro tampinhas ficam por cima de cada janela, pintadas com o que ha atras. Paradas, nao gastam nada.
// Atras da janela quase sempre esta o papel de parede, e a barra ja tem essa imagem pronta: a tela nunca e fotografada inteira.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace BarraLateral
{
    public static class CantosApps
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alfa, fmt; }
        [StructLayout(LayoutKind.Sequential)] struct MSG { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref POINT pos, ref SIZE tam, IntPtr dc, ref POINT src, int cor, ref BLEND b, int f);
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h, out uint cor, out byte alfa, out uint f);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint op);
        [DllImport("user32.dll")] static extern bool PeekMessage(out MSG m, IntPtr h, uint a, uint b, uint f);
        [DllImport("user32.dll")] static extern IntPtr DispatchMessage(ref MSG m);
        [DllImport("user32.dll")] static extern uint MsgWaitForMultipleObjects(uint n, IntPtr[] hs, bool todos, uint ms, uint quais);

        class Quatro { public readonly IntPtr[] H = new IntPtr[4]; public RECT R; public bool Ver, Max, Suja, Vivo; public int Mudou, Teima; public bool Papel, Fundo; public int Feito; }
        class Outra { public IntPtr H; public RECT R; public bool Max, Camada, Sem; }
        const int CALMA = 90, POUSO = 420; // espera a janela parar; e confere de novo quando a animacao de abrir do Windows termina
        static readonly AutoResetEvent ev = new AutoResetEvent(false); static Thread fio; static volatile bool sair, refazer, reler; static double dpi = 1;
        static readonly Dictionary<IntPtr, Quatro> feitos = new Dictionary<IntPtr, Quatro>(); static List<Outra> pilha = new List<Outra>(); static int lido; static RECT tela; static string chave = ""; static int voltas;

        public static void Ligar(double d) { dpi = d; refazer = true; if (Tema.C.CantosApps && !Onze.Sim && fio == null) { sair = false; fio = new Thread(Rodar); fio.IsBackground = true; fio.SetApartmentState(ApartmentState.STA); fio.Start(); } ev.Set(); }
        public static void Desligar() { sair = true; ev.Set(); Thread f = fio; if (f != null) f.Join(800); }
        // Alguma janela abriu, fechou ou mudou de ordem
        public static void Avisar() { if (fio == null) return; reler = true; ev.Set(); }
        // O vigia le as janelas a cada poucos segundos: so incomoda se apareceu ou sumiu alguma
        static int eram; public static void Novas(List<Janela> js) { int n = 17; foreach (Janela j in js) n = n * 31 + j.H.GetHashCode() + (j.Aqui ? 1 : 0); if (n == eram) return; eram = n; Avisar(); }
        public static void Repintar() { refazer = true; ev.Set(); }

        static void Rodar()
        {
            Medidor.Fio("cantos dos programas");
            while (!sair)
            {
                int espera = -1;
                try
                {
                    if (!Tema.C.CantosApps || Onze.Sim) Limpar();
                    else
                    {
                        // Olhar o lugar de cada janela custa milesimos de milesimo; receber aviso de cada movimento do Windows custava muito mais
                        bool calmo = Olhar(); espera = MenuDesk.Cheia ? 1000 : calmo ? 100 : 30;
                    }
                }
                catch (Exception e) { Registro.Erro("cantos dos programas", e); espera = 1000; }
                MSG m; while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref m); if (!sair) Esperar(espera);
            }
            Limpar(); fio = null;
        }
        // Espera sem deixar de atender o Windows: as tampinhas sao janelas deste fio
        static void Esperar(int ms)
        {
            IntPtr[] h = { ev.SafeWaitHandle.DangerousGetHandle() }; int ini = Environment.TickCount;
            while (!sair) { int foi = unchecked(Environment.TickCount - ini); if (ms >= 0 && foi >= ms) return; uint r = MsgWaitForMultipleObjects(1, h, false, ms < 0 ? 0xFFFFFFFF : (uint)(ms - foi), 0x4FF); if (r != 1) return; MSG m; while (PeekMessage(out m, IntPtr.Zero, 0, 0, 1)) DispatchMessage(ref m); }
        }
        static void Limpar() { foreach (Quatro q in feitos.Values) Apagar(q); feitos.Clear(); pouso.Clear(); pilha = new List<Outra>(); chave = ""; }
        static void Apagar(Quatro q) { for (int i = 0; i < 4; i++) if (q.H[i] != IntPtr.Zero) { DestroyWindow(q.H[i]); q.H[i] = IntPtr.Zero; } }
        static void Sumir(Quatro q) { if (!q.Ver) return; foreach (IntPtr x in q.H) if (x != IntPtr.Zero) ShowWindow(x, 0); q.Ver = false; }
        static bool Igual(RECT a, RECT b) { return a.Left == b.Left && a.Top == b.Top && a.Right == b.Right && a.Bottom == b.Bottom; }
        static bool Lugar(IntPtr h, out RECT r) { return NatJ.DwmGetWindowAttribute(h, 9, out r, 16) == 0 && r.Right > r.Left || NatJ.GetWindowRect(h, out r); }

        // Todas as janelas que aparecem na tela, de cima para baixo
        static void Reler()
        {
            Dictionary<IntPtr, bool> daBarra = new Dictionary<IntPtr, bool>(); foreach (Janela j in Midia.Abertas) daBarra[j.H] = Tema.C.CantosFora.Contains(Midia.Exe(j)); List<Outra> l = new List<Outra>(); int fora = 0;
            Nat.EnumWindows(delegate(IntPtr h, IntPtr p)
            {
                if (!Nat.IsWindowVisible(h) || NatJ.IsIconic(h)) return true; long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(), es = Nat.GetWindowLongPtr(h, -16).ToInt64(); if ((ex & 0x20) != 0) return true; bool reto = false, conhecida = daBarra.TryGetValue(h, out reto);
                if (!conhecida && ((es & 0xC00000) != 0xC00000 || (ex & (Nat.TOOLWINDOW | Nat.NOACTIVATE)) != 0)) return true; // sem titulo e fora da barra: menus, dicas, janelas escondidas
                if (Nat.DwmGetWindowAttribute(h, 14, out fora, 4) == 0 && fora != 0) return true; StringBuilder s = new StringBuilder(32); Nat.GetClassName(h, s, 32); string c = s.ToString(); if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd") return true;
                Outra o = new Outra(); o.H = h; if (!Lugar(h, out o.R)) return true; uint cor, fl; byte alfa; o.Camada = (ex & 0x80000) != 0; o.Sem = reto || o.Camada && !GetLayeredWindowAttributes(h, out cor, out alfa, out fl); o.Max = NatJ.IsZoomed(h); l.Add(o); return true; // as que se desenham ponto a ponto ja cuidam da propria forma
            }, IntPtr.Zero);
            pilha = l; HashSet<IntPtr> vivos = new HashSet<IntPtr>(); foreach (Outra o in l) vivos.Add(o.H); foreach (IntPtr h in new List<IntPtr>(feitos.Keys)) if (!vivos.Contains(h)) { Apagar(feitos[h]); pouso.Remove(feitos[h]); feitos.Remove(h); }
            StringBuilder t = new StringBuilder(); foreach (Outra o in l) t.Append(o.H).Append(' ').Append(o.R.Left).Append(' ').Append(o.R.Top).Append(' ').Append(o.R.Right).Append(' ').Append(o.R.Bottom).Append(o.Sem).Append(';'); string nova = t.ToString(); bool vez = ++voltas % 2 == 0; foreach (Quatro q in feitos.Values) { q.Teima = 0; q.Suja |= nova != chave || q.Vivo && vez; } chave = nova;
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); tela = mi.rcMonitor;
        }
        // Devolve true quando nao falta fazer nada
        static bool Olhar()
        {
            int agora = Environment.TickCount; if (reler || unchecked(agora - lido) > 1500) { reler = false; lido = agora; Reler(); } if (Alternar.Ativo || Alternar.Geral || Compasso.Ocupado) return false; bool tudo = refazer, calmo = true; refazer = false; int r = (int)Math.Round(Aj.N("apps.raio") * dpi); IntPtr arrasta = Eventos.Mexendo ? Eventos.Arrastando : IntPtr.Zero;
            foreach (Outra o in pilha)
            {
                RECT w; Quatro q; if (o.Sem) { if (feitos.TryGetValue(o.H, out q)) Sumir(q); continue; } if (!NatJ.IsWindow(o.H) || !Nat.IsWindowVisible(o.H) || NatJ.IsIconic(o.H) || !Lugar(o.H, out w)) { if (feitos.TryGetValue(o.H, out q)) Sumir(q); reler = true; continue; }
                bool max = NatJ.IsZoomed(o.H); o.R = w; o.Max = max; if (!feitos.TryGetValue(o.H, out q)) { feitos[o.H] = q = new Quatro(); q.R = w; q.Max = max; q.Mudou = agora - CALMA; q.Suja = true; pouso.Add(q); }
                if (!Igual(q.R, w) || q.Max != max) { q.R = w; q.Max = max; q.Mudou = agora; q.Suja = true; pouso.Add(q); Sumir(q); if (o.H == Nat.GetForegroundWindow()) Eventos.Vigia.Set(); calmo = false; continue; }
                if (o.H == arrasta) { Sumir(q); q.Mudou = agora; q.Suja = true; pouso.Add(q); calmo = false; continue; }
                int parada = unchecked(agora - q.Mudou); if (parada < CALMA) { calmo = false; continue; }
                bool pousou = pouso.Contains(q) && parada >= POUSO; if (pousou) pouso.Remove(q); else if (pouso.Contains(q)) calmo = false;
                if (q.Papel && !q.Suja && unchecked(agora - q.Feito) > 600 && FundoTela.Animado || q.Fundo && unchecked(agora - q.Feito) > 8200 && FundoTela.Animado) q.Suja = true;
                if (q.Suja || tudo || pousou) { q.Suja = false; Fazer(o, q, r); } else if (q.Ver && q.Teima < 4 && !NoLugar(o.H, q)) { q.Teima++; Ordenar(o.H, q); }
            }
            return calmo && !reler;
        }
        static readonly HashSet<Quatro> pouso = new HashSet<Quatro>();
        // As quatro tampinhas precisam estar logo acima da janela. Clicar numa janela a sobe por cima delas sem mudar a ordem entre os programas.
        static bool NoLugar(IntPtr h, Quatro q) { int n = 0, falta = 0; foreach (IntPtr x in q.H) if (x != IntPtr.Zero && Nat.IsWindowVisible(x)) falta++; if (falta == 0) return true; for (IntPtr a = Nat.GetWindow(h, 3); a != IntPtr.Zero && n < falta; a = Nat.GetWindow(a, 3)) { if (Array.IndexOf(q.H, a) < 0) { if (!Nat.IsWindowVisible(a)) continue; return false; } n++; } return n == falta; }

        static bool Cobre(RECT r, int x, int y) { return x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom; }
        static void Fazer(Outra o, Quatro q, int raio)
        {
            RECT w = q.R; MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); IntPtr mon = Nat.MonitorFromWindow(o.H, 2); Nat.GetMonitorInfo(mon, ref mi); RECT t = mi.rcMonitor, a = mi.rcWork;
            bool cheia = w.Left <= t.Left && w.Top <= t.Top && w.Right >= t.Right && w.Bottom >= t.Bottom, max = q.Max || w.Left <= a.Left && w.Top <= a.Top && w.Right >= a.Right && w.Bottom >= a.Bottom; if (raio < 2 || !(cheia ? Tema.C.CurvaCheia : max ? Tema.C.CurvaMax : Tema.C.CurvaJanela)) { Sumir(q); return; }
            if (cheia) { w = t; a = t; } else if (q.Max) { w.Left = Math.Max(w.Left, a.Left); w.Top = Math.Max(w.Top, a.Top); w.Right = Math.Min(w.Right, a.Right); w.Bottom = Math.Min(w.Bottom, a.Bottom); }
            bool principal = t.Left == tela.Left && t.Top == tela.Top; int curva = Tema.C.Cantos ? (int)Math.Ceiling(Aj.N("cantos.raio") * dpi) + 1 : 0; if (w.Right - w.Left < raio * 2 + 8 || w.Bottom - w.Top < raio * 2 + 8) { Sumir(q); return; }
            int eu = pilha.IndexOf(o); bool[] mostra = new bool[4]; q.Vivo = q.Papel = q.Fundo = false;
            for (int i = 0; i < 4; i++)
            {
                bool esq = i % 2 == 0, cima = i < 2; int cx = esq ? w.Left : w.Right - 1, cy = cima ? w.Top : w.Bottom - 1; if (!Cobre(t, cx, cy)) continue;
                bool tapado = false; for (int k = 0; k < eu && !tapado; k++) { RECT z = pilha[k].R; tapado = Cobre(z, esq ? cx : cx - raio, cima ? cy : cy - raio) && Cobre(z, esq ? cx + raio : cx, cima ? cy + raio : cy); } if (tapado) continue; // outra janela cobre este canto
                bool encosta = (esq ? cx - a.Left : a.Right - 1 - cx) <= 2 && (cima ? cy - a.Top : a.Bottom - 1 - cy) <= 2; int r = encosta && principal ? Math.Max(raio, curva) : raio; // no canto da tela a curva nunca e menor que a da borda, que e transparente
                int[] px = Pintar(q, eu, i, r, w, a, t, principal); if (px == null) continue; mostra[i] = true;
                if (q.H[i] == IntPtr.Zero) { q.H[i] = CreateWindowEx(0x80000 | 0x20 | 0x80 | 0x08000000, "Static", "", unchecked((int)0x80000000), 0, 0, r, r, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); }
                using (Tela b = new Tela(r, r)) { Marshal.Copy(px, 0, b.Bits, px.Length); POINT pos, z = new POINT(); pos.X = esq ? w.Left : w.Right - r; pos.Y = cima ? w.Top : w.Bottom - r; SIZE s; s.cx = r; s.cy = r; BLEND f; f.op = 0; f.flags = 0; f.alfa = 255; f.fmt = 1; UpdateLayeredWindow(q.H[i], IntPtr.Zero, ref pos, ref s, b.Dc, ref z, 0, ref f, 2); }
            }
            q.Ver = true; q.Feito = Environment.TickCount; Medidor.Cantos++; Ordenar(o.H, q, mostra);
        }
        static void Ordenar(IntPtr dona, Quatro q) { bool[] m = new bool[4]; for (int i = 0; i < 4; i++) m[i] = q.H[i] != IntPtr.Zero && Nat.IsWindowVisible(q.H[i]); Ordenar(dona, q, m); }
        static void Ordenar(IntPtr dona, Quatro q, bool[] mostra)
        {
            bool topo = (Nat.GetWindowLongPtr(dona, Nat.EXSTYLE).ToInt64() & 8) != 0;
            // logo acima da janela, nunca acima das outras. Se a de cima e uma "sempre visivel" (a barra, por exemplo), o topo das comuns ja e o lugar certo
            IntPtr acima = Nat.GetWindow(dona, 3); while (acima != IntPtr.Zero && (Array.IndexOf(q.H, acima) >= 0 || !Nat.IsWindowVisible(acima))) acima = Nat.GetWindow(acima, 3); IntPtr alto = acima; if (acima != IntPtr.Zero && !topo && (Nat.GetWindowLongPtr(acima, Nat.EXSTYLE).ToInt64() & 8) != 0) acima = IntPtr.Zero;
            const uint F = 0x13 | 0x200 | 0x400; for (int i = 0; i < 4; i++)
            {
                IntPtr h = q.H[i]; if (h == IntPtr.Zero) continue; if (!mostra[i]) { ShowWindow(h, 0); continue; } bool alta = (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 8) != 0;
                if (acima != IntPtr.Zero) { if (alta && !topo) Nat.SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, F); Nat.SetWindowPos(h, acima, 0, 0, 0, 0, F | 0x40); continue; }
                // Pedir o topo comum nao basta: o Windows poe a tampinha ATRAS da janela em uso quando quem pede e outro programa.
                // Subir para "sempre visivel" e descer em seguida a deixa no topo das comuns, acima da janela em uso
                Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, F | 0x40); if (!topo) Nat.SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, F);
            }
            if (acima != IntPtr.Zero || topo || NoLugar(dona, q)) return; Medidor.CantosPresos++;
            // Se nem assim ela subiu, fica como a mais baixa das "sempre visiveis": acima da janela, abaixo da barra, das bordas e dos paineis
            if (alto != IntPtr.Zero) foreach (IntPtr h in q.H) if (h != IntPtr.Zero && Nat.IsWindowVisible(h)) { Nat.SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, F); Nat.SetWindowPos(h, alto, 0, 0, 0, 0, F); }
        }

        // O que ha atras do canto: o papel de parede (imagem exata) ou outra janela (um quadradinho da tela, espelhado para dentro)
        static int[] Pintar(Quatro dono, int eu, int i, int r, RECT w, RECT a, RECT mon, bool principal)
        {
            bool esq = i % 2 == 0, cima = i < 2; int x0 = esq ? w.Left : w.Right - r, y0 = cima ? w.Top : w.Bottom - r, bx = esq ? w.Left : w.Right - 1, by = cima ? w.Top : w.Bottom - 1, sx = esq ? -1 : 1, sy = cima ? -1 : 1; int[] cor = new int[r * r];
            bool ladoLivre = bx + sx * r >= a.Left && bx + sx * r < a.Right, topoLivre = by + sy * r >= a.Top && by + sy * r < a.Bottom; Outra atras = null; // a borda da tela e a barra nao servem de amostra
            for (int k = eu + 1; k < pilha.Count && atras == null; k++) if (Cobre(pilha[k].R, bx + sx * 2, by + sy * 2)) atras = pilha[k];
            bool papel = false; if (principal && (atras == null || !ladoLivre && !topoLivre)) papel = FundoTela.Recorte(x0 - tela.Left, y0 - tela.Top, r, r, cor); 
            // Maximizada nao ha nada em volta para copiar: vale o papel de parede de quem estiver cuidando dele
            if (!papel && !ladoLivre && !topoLivre) { papel = PapelAtras.Recorte(mon, x0, y0, r, r, cor); if (!papel) return null; dono.Fundo = true; }
            dono.Vivo |= !papel && atras != null && !atras.Camada; dono.Papel |= !papel && atras == null; if (ladoLivre || topoLivre) using (Tela f = new Tela(r * 2, r * 2))
                {
                    int fx = esq ? w.Left - r : w.Right - r, fy = cima ? w.Top - r : w.Bottom - r; IntPtr dc = Nat.GetDC(IntPtr.Zero); BitBlt(f.Dc, 0, 0, r * 2, r * 2, dc, fx, fy, atras != null && atras.Camada ? 0x40CC0020u : 0x00CC0020u); Nat.ReleaseDC(IntPtr.Zero, dc); Medidor.Fotos++; int[] ft = new int[r * r * 4]; Marshal.Copy(f.Bits, ft, 0, ft.Length);
                    if (papel) Sombrear(cor, ft, r, fx, fy, w, esq, cima, ladoLivre, topoLivre);
                    else for (int b = 0; b < r; b++) for (int c = 0; c < r; c++)
                            {
                                // perto da lateral vale a lateral; perto do topo, o topo
                                int p = ft[(by - sy * b - fy) * r * 2 + bx + sx * (1 + Math.Min(c, r - 1)) - fx], q = ft[(by + sy * (1 + Math.Min(b, r - 1)) - fy) * r * 2 + bx - sx * c - fx]; double k = !ladoLivre ? 0 : !topoLivre ? 1 : b + c == 0 ? .5 : (double)b / (b + c);
                                cor[(cima ? b : r - 1 - b) * r + (esq ? c : r - 1 - c)] = Mistura(p, q, k);
                            }
                }
            for (int y = 0; y < r; y++) for (int x = 0; x < r; x++)
                {
                    double dx = esq ? r - x - .5 : x + .5, dy = cima ? r - y - .5 : y + .5, cob = Math.Max(0, Math.Min(1, Math.Sqrt(dx * dx + dy * dy) - r + .5)); int n = y * r + x, p = cor[n];
                    cor[n] = cob <= 0 ? 0 : ((int)(cob * 255 + .5) << 24) | ((int)(((p >> 16) & 255) * cob + .5) << 16) | ((int)(((p >> 8) & 255) * cob + .5) << 8) | (int)((p & 255) * cob + .5);
                }
            return cor;
        }
        static int Mistura(int p, int q, double k) { int R = (int)(((p >> 16) & 255) * k + ((q >> 16) & 255) * (1 - k)), G = (int)(((p >> 8) & 255) * k + ((q >> 8) & 255) * (1 - k)), B = (int)((p & 255) * k + (q & 255) * (1 - k)); return R << 16 | G << 8 | B; }
        static double Luz(int p) { return ((p >> 16) & 255) + ((p >> 8) & 255) * 2 + (p & 255); }
        // A janela faz sombra no papel de parede: mede quanto ela escurece em volta e escurece o canto igual
        static void Sombrear(int[] cor, int[] ft, int r, int fx, int fy, RECT w, bool esq, bool cima, bool lado, bool topo)
        {
            int[] pp = new int[r * r * 4]; if (!FundoTela.Recorte(fx - tela.Left, fy - tela.Top, r * 2, r * 2, pp)) return; List<double> rz = new List<double>();
            for (int k = 0; k < r; k++) for (int d = 1; d <= 3; d++)
                {
                    int lx = (esq ? w.Left - d : w.Right - 1 + d) - fx, ly = (cima ? w.Top + k : w.Bottom - 1 - k) - fy, tx = (esq ? w.Left + k : w.Right - 1 - k) - fx, ty = (cima ? w.Top - d : w.Bottom - 1 + d) - fy; double n;
                    if (lado) { n = Luz(pp[ly * r * 2 + lx]); if (n > 40) rz.Add(Luz(ft[ly * r * 2 + lx]) / n); } if (topo) { n = Luz(pp[ty * r * 2 + tx]); if (n > 40) rz.Add(Luz(ft[ty * r * 2 + tx]) / n); }
                }
            if (rz.Count < r) return; rz.Sort(); double m = Math.Max(.45, Math.Min(1, rz[rz.Count / 2])); if (m > .985) return;
            for (int n = 0; n < cor.Length; n++) { int p = cor[n]; cor[n] = (int)(((p >> 16) & 255) * m) << 16 | (int)(((p >> 8) & 255) * m) << 8 | (int)((p & 255) * m); }
        }
    }
}
