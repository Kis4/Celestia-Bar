// O que ha atras das janelas quando o papel de parede nao e o da barra: um quadro do papel animado, ou a imagem do Windows.
// E o vigia que devolve a animacao do Wallpaper Engine quando ela nao volta sozinha depois de uma janela maximizada.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Media;

namespace BarraLateral
{
    public static class PapelAtras
    {
        class Pedaco { public RECT M; public int X, Y, W, H, Visto; public int[] P; }
        const int VALE = 8000; static readonly List<Pedaco> pedacos = new List<Pedaco>(); static readonly object trava = new object(); static int tirado; static string origem = "";

        // Canto da tela no lugar pedido (em pontos da tela). So as pecas pequenas ficam na memoria: o quadro inteiro e solto na hora
        public static bool Recorte(RECT m, int x, int y, int w, int h, int[] px)
        {
            lock (trava)
            {
                int agora = Environment.TickCount; IntPtr j = FundoTela.JanelaEm(m); string de = j != IntPtr.Zero ? "vivo " + j : "parado " + Sistema.PapelCru() + Tema.Fundo;
                if (de != origem || pedacos.Count > 24) { origem = de; pedacos.Clear(); } Pedaco p = pedacos.Find(delegate(Pedaco q) { return q.M.Left == m.Left && q.M.Top == m.Top && q.X == x && q.Y == y && q.W == w && q.H == h; });
                if (p == null) { p = new Pedaco(); p.M = m; p.X = x; p.Y = y; p.W = w; p.H = h; pedacos.Add(p); } p.Visto = agora;
                if (p.P == null || j != IntPtr.Zero && unchecked(agora - tirado) > VALE)
                {
                    tirado = agora; pedacos.RemoveAll(delegate(Pedaco q) { return unchecked(agora - q.Visto) > 60000; }); List<Pedaco> l = pedacos.FindAll(delegate(Pedaco q) { return q.M.Left == m.Left && q.M.Top == m.Top; });
                    if (j == IntPtr.Zero || !DoVivo(j, l)) DaImagem(m, l);
                }
                if (p.P == null) return false; Array.Copy(p.P, px, w * h); return true;
            }
        }
        static bool DoVivo(IntPtr j, List<Pedaco> l)
        {
            bool ok = PapelVivo.Pecas(j, delegate(RECT r, IntPtr bits, int larg, int alt) { foreach (Pedaco p in l) { if (larg < p.W || alt < 1) continue; int[] n = new int[p.W * p.H]; for (int i = 0; i < p.H; i++) { int yy = Math.Max(0, Math.Min(alt - 1, p.Y + i - r.Top)), xx = Math.Max(0, Math.Min(larg - p.W, p.X - r.Left)); Marshal.Copy(new IntPtr(bits.ToInt64() + ((long)yy * larg + xx) * 4), n, i * p.W, p.W); } p.P = n; } });
            foreach (Pedaco p in l) if (p.P == null) ok = false; return ok;
        }
        static void DaImagem(RECT m, List<Pedaco> l)
        {
            using (Tela t = new Tela(m.Right - m.Left, m.Bottom - m.Top))
            {
                bool tem = FundoTela.Imagem(Sistema.PapelCru(), t); Color f = Sistema.CorDaMesa(); int liso = f.R << 16 | f.G << 8 | f.B;
                foreach (Pedaco p in l) { if (p.P != null && tem == false && origem.StartsWith("vivo")) continue; int[] n = new int[p.W * p.H]; for (int i = 0; i < p.H; i++) if (tem) Marshal.Copy(new IntPtr(t.Bits.ToInt64() + ((long)Math.Max(0, Math.Min(t.H - 1, p.Y - m.Top + i)) * t.W + Math.Max(0, Math.Min(t.W - p.W, p.X - m.Left))) * 4), n, i * p.W, p.W); else for (int k = 0; k < p.W; k++) n[i * p.W + k] = liso; p.P = n; }
            }
        }
    }

    // O Wallpaper Engine para de desenhar quando uma janela cobre a tela, e as vezes nao recomeca quando ela sai.
    // Aqui a barra confere: se a area de trabalho reapareceu, a imagem se mexia antes e agora esta parada, ela pede para ele continuar.
    public static class Despertador
    {
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint f);
        [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, uint op);
        const int LADO = 40; static Thread fio; static volatile bool sair; static readonly AutoResetEvent ev = new AutoResetEvent(false); static volatile bool forcar;
        // 0 nao da para saber, 1 em movimento, 2 parada
        public static volatile int Estado; public static int Vezes;

        public static void Ligar() { if (fio != null) return; sair = false; fio = new Thread(Rodar); fio.IsBackground = true; fio.Priority = ThreadPriority.BelowNormal; fio.Start(); }
        public static void Desligar() { sair = true; ev.Set(); fio = null; }
        public static void Agora() { forcar = true; ev.Set(); }

        static string Classe(IntPtr h) { StringBuilder s = new StringBuilder(40); Nat.GetClassName(h, s, 40); return s.ToString(); }
        // Pontos da tela principal onde a area de trabalho esta a vista
        static List<POINT> Livres()
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi); RECT m = mi.rcWork; List<POINT> l = new List<POINT>(); int w = m.Right - m.Left, h = m.Bottom - m.Top;
            for (int y = 0; y < 4; y++) for (int x = 0; x < 6; x++) { POINT p; p.X = m.Left + w * (2 * x + 1) / 12; p.Y = m.Top + h * (2 * y + 1) / 8; IntPtr a = GetAncestor(WindowFromPoint(p), 2); if (a == IntPtr.Zero) continue; string c = Classe(a); if (c == "Progman" || c == "WorkerW") l.Add(p); }
            return l;
        }
        static List<int[]> Amostra(List<POINT> ps)
        {
            List<int[]> r = new List<int[]>(); IntPtr dc = Nat.GetDC(IntPtr.Zero); try { using (Tela t = new Tela(LADO, LADO)) foreach (POINT p in ps) { BitBlt(t.Dc, 0, 0, LADO, LADO, dc, p.X - LADO / 2, p.Y - LADO / 2, 0x00CC0020); int[] b = new int[LADO * LADO]; Marshal.Copy(t.Bits, b, 0, b.Length); r.Add(b); } } finally { Nat.ReleaseDC(IntPtr.Zero, dc); } return r;
        }
        static bool Mexeu(List<int[]> a, List<int[]> b) { int n = 0; for (int i = 0; i < a.Count && i < b.Count; i++) for (int k = 0; k < a[i].Length; k += 3) if (((a[i][k] ^ b[i][k]) & 0xF8F8F8) != 0) { n++; break; } return n > 0; }
        static void Dormir(int ms) { if (!sair) ev.WaitOne(ms); }
        // Olha por ate "ms"; para no primeiro movimento. null: algo cobriu a tela no meio
        static bool? Anda(List<POINT> ps, int ms)
        {
            List<int[]> a = Amostra(ps); for (int t = 0; t < ms && !sair; t += 300) { Thread.Sleep(300); if (Mexeu(a, Amostra(ps))) return Livres().Count >= ps.Count - 1 ? true : (bool?)null; } return Livres().Count >= ps.Count - 1 ? false : (bool?)null;
        }
        static string Programa()
        {
            foreach (string n in new[] { "wallpaper64", "wallpaper32" }) foreach (Process p in Process.GetProcessesByName(n)) using (p) { string c = Janelas.CaminhoExe((uint)p.Id); if (!string.IsNullOrEmpty(c) && File.Exists(c)) return c; } return null;
        }
        static bool Mandar(string c)
        {
            string e = Programa(); if (e == null) return false; try { ProcessStartInfo i = new ProcessStartInfo(e, "-control " + c); i.WorkingDirectory = Path.GetDirectoryName(e); i.UseShellExecute = false; i.CreateNoWindow = true; using (Process.Start(i)) { } return true; } catch (Exception x) { Registro.Erro("falar com o Wallpaper Engine", x); return false; }
        }
        static void Rodar()
        {
            Medidor.Fio("vigia do papel animado"); bool andava = false; int coberta = 0, olhou = 0, tentei = 0; bool cobria = false;
            while (!sair)
            {
                try
                {
                    if (!FundoTela.Animado || !Tema.C.PapelAcorda && !forcar) { Estado = 0; andava = false; cobria = false; forcar = false; Dormir(5000); continue; }
                    int agora = Environment.TickCount; List<POINT> ps = TelaLogin.Trancada ? new List<POINT>() : Livres(); if (ps.Count > 8) ps.RemoveRange(8, ps.Count - 8);
                    if (ps.Count < 2) { if (!cobria) { cobria = true; coberta = agora; } Dormir(1000); continue; }
                    bool voltou = cobria && unchecked(agora - coberta) > 15000, pedido = forcar; cobria = false; forcar = false;
                    if (voltou && andava || pedido)
                    {
                        Thread.Sleep(900); bool? x = Anda(ps, 3600); if (x == null) { cobria = true; continue; } if (x == true) { Estado = 1; andava = true; tentei = 0; Dormir(5000); continue; }
                        if (tentei >= 3 && !pedido) { Estado = 2; andava = false; Dormir(5000); continue; } tentei++; Vezes++; Registro.Nota("papel.txt", "a animacao nao voltou; pedindo ao Wallpaper Engine para continuar"); if (!Mandar("play")) { andava = false; continue; }
                        x = Anda(ps, 4500); if (x == false) { Registro.Nota("papel.txt", "continuou parada; reabrindo o papel de parede"); Mandar("stop"); Thread.Sleep(700); Mandar("play"); x = Anda(ps, 8000); }
                        Registro.Nota("papel.txt", x == true ? "a animacao voltou" : x == null ? "a tela foi coberta antes de dar para ver" : "continuou parada"); Estado = x == true ? 1 : 2; andava = x != false; Dormir(4000); continue;
                    }
                    if (olhou == 0 || unchecked(agora - olhou) > (andava ? 6000 : 15000)) { olhou = agora; bool? x = Anda(ps, andava ? 2400 : 1500); if (x == true) { andava = true; tentei = 0; Estado = 1; } else if (x == false) { andava = false; Estado = 2; } } // parou com a tela a vista: foi a pessoa que pausou
                }
                catch (Exception e) { Registro.Erro("vigia do papel animado", e); Dormir(10000); }
                Dormir(1500);
            }
        }
    }
}
