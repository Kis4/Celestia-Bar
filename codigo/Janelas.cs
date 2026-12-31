// Janelas abertas (lista da barra) e mosaico no estilo dwindle do Hyprland.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace BarraLateral
{
    [StructLayout(LayoutKind.Sequential, Pack = 4)] public struct PROPERTYKEY { public Guid fmtid; public uint pid; }
    [StructLayout(LayoutKind.Sequential)] public struct PROPVARIANT { public ushort vt, r1, r2, r3; public IntPtr p, p2; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint n);
        [PreserveSig] int GetAt(uint i, out PROPERTYKEY k);
        [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
        [PreserveSig] int SetValue(ref PROPERTYKEY k, ref PROPVARIANT v);
        [PreserveSig] int Commit();
    }

    public static class NatJ
    {
        [DllImport("shell32.dll")] public static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
        [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PROPVARIANT v);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern int GetApplicationUserModelId(IntPtr p, ref uint n, StringBuilder s);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern void SwitchToThisWindow(IntPtr h, bool alt);
        [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetLastActivePopup(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmFlush();
    }

    public class Janela { public IntPtr H; public string Chave, Exe, AppId, Titulo; public bool Ativa, Aqui; public Guid Area; }

    public static class Janelas
    {
        static bool semAreas;
        // Sem o servico de areas de trabalho virtuais, trata tudo como uma area so
        public static IVirtualDesktopManager Areas() { if (semAreas) return null; try { return (IVirtualDesktopManager)new VirtualDesktopManager(); } catch (COMException e) { if (e.ErrorCode == unchecked((int)0x80040154)) semAreas = true; return null; } }
        // Quando o explorer reinicia, o servico das areas de trabalho cai e todas as janelas sumiam da barra. Cada queda pede uma ligacao nova
        public static volatile int Quedas; static bool Caiu(int r) { if (r != unchecked((int)0x800706BA) && r != unchecked((int)0x800706BE) && r != unchecked((int)0x80010108) && r != unchecked((int)0x80010012) && r != unchecked((int)0x800401FD)) return false; Quedas++; return true; }
        public static bool Onde(IVirtualDesktopManager vd, IntPtr h, out bool aqui, out Guid id)
        {
            aqui = true; id = Guid.Empty; if (vd == null) return true;
            int q = vd.IsWindowOnCurrentVirtualDesktop(h, out aqui); if (q == 0) q = vd.GetWindowDesktopId(h, out id); if (q == 0) return true; if (!Caiu(q)) return false; aqui = true; id = Guid.Empty; return true;
        }
        class Dados { public string Chave, Exe, AppId; public int Vezes; }
        static readonly Dictionary<IntPtr, Dados> cache = new Dictionary<IntPtr, Dados>();

        static string Exe(IntPtr p) { StringBuilder s = new StringBuilder(1024); uint n = 1024; return Nat.QueryFullProcessImageName(p, 0, s, ref n) ? s.ToString() : null; }

        static string IdDaJanela(IntPtr h)
        {
            IPropertyStore s = null;
            try
            {
                Guid iid = typeof(IPropertyStore).GUID; if (NatJ.SHGetPropertyStoreForWindow(h, ref iid, out s) != 0 || s == null) return null;
                PROPERTYKEY k; k.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"); k.pid = 5; PROPVARIANT v;
                if (s.GetValue(ref k, out v) != 0) return null;
                string r = v.vt == 31 && v.p != IntPtr.Zero ? Marshal.PtrToStringUni(v.p) : null; NatJ.PropVariantClear(ref v); return string.IsNullOrEmpty(r) ? null : r;
            }
            catch (Exception) { return null; }
            finally { if (s != null) Marshal.ReleaseComObject(s); }
        }

        static Dados Quem(IntPtr h, uint pid)
        {
            Dados d; if (cache.TryGetValue(h, out d) && d.Vezes > 6) return d;
            if (d == null) cache[h] = d = new Dados(); d.Vezes++;
            IntPtr p = Nat.OpenProcess(0x1000, false, pid);
            if (p != IntPtr.Zero)
                try
                {
                    d.Exe = Exe(p); StringBuilder s = new StringBuilder(512); uint n = 512;
                    try { if (NatJ.GetApplicationUserModelId(p, ref n, s) == 0) d.AppId = s.ToString(); } catch (EntryPointNotFoundException) { }
                }
                finally { Nat.CloseHandle(p); }
            string w = IdDaJanela(h); if (w != null) d.AppId = w;
            if (d.AppId == null && d.Exe != null && Path.GetFileName(d.Exe).Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)) d.AppId = "Microsoft.Windows.Explorer";
            d.Chave = d.AppId ?? (d.Exe != null ? d.Exe.ToLowerInvariant() : "pid" + pid); return d;
        }

        // Em ordem de profundidade: a primeira e a que esta na frente.
        // Perguntar ao Windows em que area cada janela esta custa caro: so repete quando algo mudou
        static readonly Dictionary<IntPtr, KeyValuePair<bool, Guid>> onde = new Dictionary<IntPtr, KeyValuePair<bool, Guid>>();
        public static List<Janela> Ler(IVirtualDesktopManager vd, bool renovar)
        {
            List<Janela> r = new List<Janela>(); IntPtr frente = Nat.GetForegroundWindow(); HashSet<IntPtr> vivas = new HashSet<IntPtr>();
            Nat.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Nat.IsWindowVisible(h) || Nat.GetWindowTextLength(h) == 0) return true;
                long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64();
                if ((ex & Nat.TOOLWINDOW) != 0 || (ex & Nat.NOACTIVATE) != 0) return true;
                if (Nat.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return true;
                StringBuilder cls = new StringBuilder(64); Nat.GetClassName(h, cls, 64); string c = cls.ToString(); if (c == "Progman" || c == "WorkerW") return true;
                bool aqui; Guid id; KeyValuePair<bool, Guid> on; if (!renovar && onde.TryGetValue(h, out on)) { aqui = on.Key; id = on.Value; } else { if (!Onde(vd, h, out aqui, out id)) return true; onde[h] = new KeyValuePair<bool, Guid>(aqui, id); }
                int oculto; if (aqui && Nat.DwmGetWindowAttribute(h, 14, out oculto, 4) == 0 && oculto != 0) return true;
                uint pid; Nat.GetWindowThreadProcessId(h, out pid); vivas.Add(h); Dados d = Quem(h, pid);
                StringBuilder t = new StringBuilder(260); NatJ.GetWindowText(h, t, 260);
                Janela j = new Janela(); j.H = h; j.Chave = d.Chave; j.Exe = d.Exe; j.AppId = d.AppId; j.Titulo = t.ToString(); j.Ativa = h == frente; j.Aqui = aqui; j.Area = id; r.Add(j);
                return true;
            }, IntPtr.Zero);
            foreach (IntPtr k in new List<IntPtr>(cache.Keys)) if (!vivas.Contains(k)) { cache.Remove(k); onde.Remove(k); }
            return r;
        }

        public static bool Explorador(Fixado f) { return f.Id == Opacidade.EXPLORADOR || f.Id.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase); }
        public static bool Combina(Fixado f, Janela j)
        {
            if (f.Separador) return false; if (Tema.C.NoLugar && Explorador(f) && j.AppId == Arquivos.APP) return true;
            if (f.Arquivo) return j.Exe != null && j.Exe.Equals(f.Id, StringComparison.OrdinalIgnoreCase);
            if (j.AppId != null && (j.AppId.Equals(f.Id, StringComparison.OrdinalIgnoreCase) || j.AppId.StartsWith(f.Id + ".", StringComparison.OrdinalIgnoreCase))) return true;
            if (j.Exe == null) return false; string n = Path.GetFileName(j.Exe);
            if (f.Id.EndsWith("\\" + n, StringComparison.OrdinalIgnoreCase)) return true;
            return f.Id.StartsWith("com.squirrel.", StringComparison.OrdinalIgnoreCase) && f.Id.EndsWith("." + Path.GetFileNameWithoutExtension(n), StringComparison.OrdinalIgnoreCase);
        }

        public static string CaminhoExe(uint pid) { IntPtr p = Nat.OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null; try { return Exe(p); } finally { Nat.CloseHandle(p); } }
        public static string NomeExe(uint pid)
        {
            IntPtr p = Nat.OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null;
            try { StringBuilder s = new StringBuilder(1024); uint n = 1024; return Nat.QueryFullProcessImageName(p, 0, s, ref n) ? Path.GetFileName(s.ToString()).ToLowerInvariant() : null; } finally { Nat.CloseHandle(p); }
        }

        [StructLayout(LayoutKind.Sequential)] struct LUGAR { public int Tam, Flags, Mostra; public POINT Min, Max; public RECT Normal; }
        [DllImport("user32.dll")] static extern bool GetWindowPlacement(IntPtr h, ref LUGAR l);
        // Como tirar a janela da barra. Pedir "restaurar" duas vezes a uma janela maximizada faz ela encolher e mostrar o programa de tras;
        // pedir "maximizar" (ou restaurar uma que ja era normal) pode repetir a vontade
        static int Volta(IntPtr h) { LUGAR l = new LUGAR(); l.Tam = Marshal.SizeOf(typeof(LUGAR)); return GetWindowPlacement(h, ref l) && (l.Flags & 2) != 0 ? 3 : 9; }
        // Pede na hora e confere depois: ha programas que recusam o primeiro pedido, ou que demoram a responder
        public static void Ativar(IntPtr h)
        {
            int meu = Interlocked.Increment(ref ordemForca); IntPtr antes = Nat.GetForegroundWindow(); bool aceitou = Pedir(h);
            ThreadPool.QueueUserWorkItem(delegate { try { Firmar(h, meu, antes, aceitou, 150); } catch (Exception e) { Registro.Erro("trazer janela", e); } });
        }
        // false: o Windows nao deixou, porque o programa roda como administrador
        static bool Pedir(IntPtr h) { bool ok = true; if (NatJ.IsIconic(h)) ok = NatJ.ShowWindowAsync(h, Volta(h)); NatJ.SetForegroundWindow(Alvo(h)); return ok; }
        // Fora do fio da tela, espera a janela chegar a frente e insiste uma vez de cada jeito. Desiste se a pessoa foi para outro programa
        static void Firmar(IntPtr h, int meu, IntPtr antes, bool aceitou, int paciencia)
        {
            Stopwatch r = Stopwatch.StartNew(); bool tecla = false, troca = false; uint dona, outra; Nat.GetWindowThreadProcessId(h, out dona);
            while (r.ElapsedMilliseconds < 5000)
            {
                if (meu != ordemForca || !NatJ.IsWindow(h)) return; long t = r.ElapsedMilliseconds; IntPtr a = Alvo(h), f = Nat.GetForegroundWindow(); bool min = NatJ.IsIconic(h);
                if (f == a && !min) { Nat.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x4013); return; } // na frente e por cima
                if (t > 400 && f != IntPtr.Zero && f != antes && f != a && f != h) { Nat.GetWindowThreadProcessId(f, out outra); if (outra != EU && outra != dona) return; }
                if (min) { if (!troca && (!aceitou || t > 1500 && !NatJ.IsHungAppWindow(h))) { troca = true; NatJ.SwitchToThisWindow(h, true); } }
                else if (!tecla && t >= paciencia) { tecla = true; Nat.Teclas(0xE8); NatJ.SetForegroundWindow(a); } // ser o ultimo a mexer no teclado da direito de ir para a frente
                else if (!troca && t >= paciencia + 150) { troca = true; NatJ.SwitchToThisWindow(a, true); Nat.SetWindowPos(h, IntPtr.Zero, 0, 0, 0, 0, 0x4013); }
                Thread.Sleep(t < 400 ? 10 : 40);
            }
        }
        // Com uma pergunta aberta (salvar, abrir, aviso), a janela principal nao aceita o foco: quem deve vir e a pergunta
        static IntPtr Alvo(IntPtr h) { if (NatJ.IsWindowEnabled(h)) return h; IntPtr p = NatJ.GetLastActivePopup(h); return p != IntPtr.Zero && p != h && Nat.IsWindowVisible(p) ? p : h; }
        // Traz para a frente mesmo quando o ultimo clique foi em outro programa
// Trocar de janela depende do outro programa: fora do fio da tela, e com tempo para ele responder antes de insistir
        static int ordemForca;
        public static void Forcar(IntPtr h)
        {
            int meu = Interlocked.Increment(ref ordemForca); ThreadPool.QueueUserWorkItem(delegate { try { IntPtr antes = Nat.GetForegroundWindow(); Nat.Teclas(0xE8); Firmar(h, meu, antes, Pedir(h), 120); } catch (Exception e) { Registro.Erro("trazer janela", e); } });
        }
        static readonly HashSet<string> CAPTURAS = new HashSet<string> { "explorer.exe", "screenclippinghost.exe", "snippingtool.exe", "screensketch.exe", "sharex.exe", "lightshot.exe", "greenshot.exe", "barralateral.exe", "celestiabar.exe", "searchhost.exe", "startmenuexperiencehost.exe", "shellexperiencehost.exe", "shellhost.exe", "textinputhost.exe", "applicationframehost.exe" };
        // Ha um programa em tela cheia agora? Quem decide e a janela em uso; so quando ela nao diz nada (a barra, um aviso do Windows) valem as que estao por cima.
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint q);
        static readonly HashSet<string> CASCA = new HashSet<string> { "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "NotifyIconOverflowWindow", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow", "TopLevelWindowForOverflowXamlIsland", "Shell_InputSwitchTopLevelWindow", "MultitaskingViewFrame", "ForegroundStaging", "TaskSwitcherWnd", "#32768", "#32771" };
        static string Classe(IntPtr h) { StringBuilder s = new StringBuilder(64); Nat.GetClassName(h, s, 64); return s.ToString(); }
        // Maximizada com a moldura dela nao e tela cheia, mesmo que passe das bordas do monitor
        static bool Ocupando(IntPtr h, RECT t) { RECT r; if (h == IntPtr.Zero || !Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || !NatJ.GetWindowRect(h, out r)) return false; bool moldura = (Nat.GetWindowLongPtr(h, -16).ToInt64() & 0xC00000) == 0xC00000;
            if (!moldura) { r.Left -= 2; r.Top -= 2; r.Right += 2; r.Bottom += 2; } return Cobre(r, t) && !(moldura && NatJ.IsZoomed(h)); } // alguns jogos sem borda deixam um pixel de fora de proposito
        // Camadas que os jogos e gravadores deixam por cima de tudo: invisiveis, ou que os cliques atravessam
        [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h, out uint cor, out byte alfa, out uint f);
        static bool Fantasma(IntPtr h) { long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(); int o; uint cor, fl; byte alfa; if ((ex & 0x80000) != 0 && GetLayeredWindowAttributes(h, out cor, out alfa, out fl) && (fl & 2) != 0 && alfa < 8) return true; return (ex & (Nat.TOOLWINDOW | Nat.NOACTIVATE | 0x20)) != 0 || Nat.GetWindowTextLength(h) == 0 || Nat.DwmGetWindowAttribute(h, 14, out o, 4) == 0 && o != 0; }
        static uint pidVisto; static string exeVisto; static readonly uint EU = (uint)Process.GetCurrentProcess().Id;
        static string Exe1(uint pid) { if (pid != pidVisto || exeVisto == null) { exeVisto = NomeExe(pid) ?? ""; pidVisto = pid; } return exeVisto; }
        public static bool TelaCheia()
        {
            MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); IntPtr mon = Nat.MonitorFromWindow(IntPtr.Zero, 1); if (!Nat.GetMonitorInfo(mon, ref mi)) return false; RECT t = mi.rcMonitor; IntPtr f = Nat.GetForegroundWindow(); uint pid;
            if (f != IntPtr.Zero && Nat.MonitorFromWindow(f, 2) == mon)
            {
                string c = Classe(f); if (c == "Progman" || c == "WorkerW") return false; Nat.GetWindowThreadProcessId(f, out pid);
                if (pid != EU && !CASCA.Contains(c)) { string e = Exe1(pid); if (e == "applicationframehost.exe" || !CAPTURAS.Contains(e)) { if (!Nat.IsWindowVisible(f) || NatJ.IsIconic(f)) return PorCima(t); return Ocupando(f, t) || Ocupando(GetAncestor(f, 3), t); } }
            }
            return PorCima(t);
        }
        static bool PorCima(RECT t)
        {
            bool sim = false; Nat.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                RECT r; if (!Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || Fantasma(h) || !NatJ.GetWindowRect(h, out r) || r.Right <= t.Left || r.Left >= t.Right || r.Bottom <= t.Top || r.Top >= t.Bottom) return true;
                uint pid; Nat.GetWindowThreadProcessId(h, out pid); string c = Classe(h); if (c == "Progman" || c == "WorkerW") return false; if (CASCA.Contains(c)) return true; bool cobre = Ocupando(h, t); if (pid == EU) return cobre; string e = NomeExe(pid) ?? ""; if (e != "applicationframehost.exe" && CAPTURAS.Contains(e)) return cobre; sim = cobre; return false;
            }, IntPtr.Zero); return sim;
        }
        public static bool Cobrindo(IntPtr h) { RECT r; MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); return Nat.GetMonitorInfo(Nat.MonitorFromWindow(h, 2), ref mi) && NatJ.GetWindowRect(h, out r) && Cobre(r, mi.rcMonitor); }
        // Alguns programas com moldura propria se maximizam na tela inteira e passam por baixo da barra: volta ao espaco que e deles
        public static volatile int Ocupa; // pixels que a barra ocupa no monitor principal; 0 quando ela esta escondida
        // Area livre do monitor. Desconta a barra mesmo que o Windows tenha perdido a reserva dela
        internal static bool Livre(IntPtr h, out RECT a, out RECT m) { MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); bool ok = Nat.GetMonitorInfo(Nat.MonitorFromWindow(h, 2), ref mi); a = mi.rcWork; m = mi.rcMonitor; if (ok && m.Left == 0 && m.Top == 0 && Ocupa > 0) { int l = Tema.C.Lado; if (l == 2) a.Right = Math.Min(a.Right, m.Right - Ocupa); else if (l == 0) a.Left = Math.Max(a.Left, m.Left + Ocupa); else if (l == 1) a.Top = Math.Max(a.Top, m.Top + Ocupa); else a.Bottom = Math.Min(a.Bottom, m.Bottom - Ocupa); } return ok; }
        static readonly Dictionary<IntPtr, int> puxadas = new Dictionary<IntPtr, int>();
        public static void Respeitar(List<Janela> js)
        {
            if (!Tema.C.RespeitaBarra) return; HashSet<IntPtr> max = new HashSet<IntPtr>();
            foreach (Janela j in js)
            {
                RECT r; if (!NatJ.IsZoomed(j.H) || NatJ.IsIconic(j.H) || (Nat.GetWindowLongPtr(j.H, -16).ToInt64() & 0xC00000) != 0xC00000) continue; max.Add(j.H); if (NatJ.DwmGetWindowAttribute(j.H, 9, out r, 16) != 0 && !NatJ.GetWindowRect(j.H, out r)) continue;
                RECT a, m; if (!Livre(j.H, out a, out m)) continue; if (a.Left == m.Left && a.Right == m.Right && a.Top == m.Top && a.Bottom == m.Bottom || r.Right <= a.Right + 9 && r.Left >= a.Left - 9 && r.Top >= a.Top - 9 && r.Bottom <= a.Bottom + 9) continue;
                int n; puxadas.TryGetValue(j.H, out n); if (n >= 3) continue; puxadas[j.H] = n + 1; Medidor.Puxadas++; Nat.SetWindowPos(j.H, IntPtr.Zero, a.Left, a.Top, a.Right - a.Left, a.Bottom - a.Top, 0x4014 | 0x20);
            }
            foreach (IntPtr h in new List<IntPtr>(puxadas.Keys)) if (!max.Contains(h)) puxadas.Remove(h);
        }
        // Dentro da propria janela: diz ao Windows o tamanho certo ao maximizar
        [StructLayout(LayoutKind.Sequential)] struct MINMAX { public POINT a, tam, pos, minimo, maximo; }
        public static void Limitar(IntPtr h, IntPtr l, int minX, int minY)
        {
            RECT a, t; if (!Livre(h, out a, out t)) return; MINMAX m = (MINMAX)Marshal.PtrToStructure(l, typeof(MINMAX));
            m.pos.X = a.Left - t.Left; m.pos.Y = a.Top - t.Top; m.tam.X = a.Right - a.Left; m.tam.Y = a.Bottom - a.Top; m.minimo.X = minX; m.minimo.Y = minY; Marshal.StructureToPtr(m, l, true);
        }
        static bool Cobre(RECT r, RECT t) { return r.Left <= t.Left && r.Top <= t.Top && r.Right >= t.Right && r.Bottom >= t.Bottom; }
        public static void Minimizar(IntPtr h) { NatJ.ShowWindowAsync(h, 6); }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        // Encerra todos os processos do programa, sem perguntar nada a ele
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool TerminateProcess(IntPtr p, uint codigo);
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint f, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr s, ref PROC p);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr s, ref PROC p);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PROC { public uint tam, uso, pid; public IntPtr heap; public uint mod, fios, pai; public int pri; public uint fl; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string nome; }
        // Como o kill -9 do Linux: o processo acaba na hora, sem ser consultado. Devolve false so se o Windows negar.
        static bool Acabar(uint pid) { IntPtr p = Nat.OpenProcess(1, false, pid); if (p == IntPtr.Zero) return Marshal.GetLastWin32Error() != 5; try { return TerminateProcess(p, 1); } finally { Nat.CloseHandle(p); } }
        public static void Matar(List<Janela> js)
        {
            List<Janela> l = new List<Janela>(js); Thread t = new Thread(delegate() { try { MatarJa(l); } catch (Exception e) { Registro.Erro("encerrar", e); } }); t.IsBackground = true; t.Priority = ThreadPriority.Highest; t.Start();
        }
        static void MatarJa(List<Janela> l)
        {
            uint eu = (uint)Process.GetCurrentProcess().Id; HashSet<uint> ids = new HashSet<uint>(), negados = new HashSet<uint>(); HashSet<string> exes = new HashSet<string>(StringComparer.OrdinalIgnoreCase); List<IntPtr> pastas = new List<IntPtr>();
            foreach (Janela j in l)
            {
                string n = j.Exe == null ? "" : Path.GetFileName(j.Exe).ToLowerInvariant(); uint pid; Nat.GetWindowThreadProcessId(j.H, out pid); if (n == "explorer.exe") { Fechar(j.H); pastas.Add(j.H); continue; }
                if (n == "applicationframehost.exe") { IntPtr c = FindWindowEx(j.H, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (c == IntPtr.Zero) { Fechar(j.H); continue; } Nat.GetWindowThreadProcessId(c, out pid); } else if (j.Exe != null) exes.Add(j.Exe);
                if (pid > 4 && pid != eu) ids.Add(pid);
            }
            // 1. quem e dono da janela, antes de qualquer outra coisa
            foreach (uint id in ids) if (!Acabar(id)) negados.Add(id);
            // 2. o resto do programa: as outras copias dele e tudo o que ele abriu
            if (ids.Count > 0)
            {
                List<PROC> todos = new List<PROC>(); IntPtr f = CreateToolhelp32Snapshot(2, 0); if (f != new IntPtr(-1)) { PROC p = new PROC(); p.tam = (uint)Marshal.SizeOf(typeof(PROC)); if (Process32FirstW(f, ref p)) do todos.Add(p); while (Process32NextW(f, ref p)); Nat.CloseHandle(f); }
                HashSet<uint> mais = new HashSet<uint>(ids); foreach (PROC p in todos) foreach (string e in exes) if (p.pid != eu && string.Equals(p.nome, Path.GetFileName(e), StringComparison.OrdinalIgnoreCase) && string.Equals(CaminhoExe(p.pid) ?? "", e, StringComparison.OrdinalIgnoreCase)) mais.Add(p.pid);
                foreach (PROC p in todos) if (mais.Contains(p.pai) && !mais.Contains(p.pid) && p.pid != eu && p.pid > 4 && Ajudante(p, exes)) mais.Add(p.pid);
                foreach (uint id in mais) if (!ids.Contains(id) && !Acabar(id)) negados.Add(id);
            }
            Medidor.Mortos += l.Count; Eventos.Acordar();
            if (negados.Count > 0)
            {
                // programa aberto como administrador: o Windows so deixa outro administrador encerrar
                string a = "/F"; foreach (uint id in negados) a += " /PID " + id; try { ProcessStartInfo s = new ProcessStartInfo(Sistema.Do("taskkill.exe"), a); s.Verb = "runas"; s.UseShellExecute = true; s.WindowStyle = ProcessWindowStyle.Hidden; using (Process p = Process.Start(s)) if (p != null) p.WaitForExit(5000); } catch (System.ComponentModel.Win32Exception) { }
            }
            // o explorer tambem e a area de trabalho: fecha a janela e, se ela estiver travada, reinicia o explorer
            if (pastas.Count > 0) { Thread.Sleep(700); foreach (IntPtr h in pastas) if (NatJ.IsWindow(h) && NatJ.IsHungAppWindow(h)) { uint pid; Nat.GetWindowThreadProcessId(h, out pid); if (pid > 4) Acabar(pid); break; } }
            Thread.Sleep(150); Eventos.Acordar();
        }
        // Processos filhos so entram se forem do mesmo lugar do programa: um navegador aberto por ele nao fecha junto
        static bool Ajudante(PROC p, HashSet<string> exes) { string c = CaminhoExe(p.pid); if (c == null) return false; foreach (string e in exes) { string d = Path.GetDirectoryName(e); if (d.Length > 3 && c.StartsWith(d + "\\", StringComparison.OrdinalIgnoreCase) && !d.EndsWith("\\system32", StringComparison.OrdinalIgnoreCase) && !d.EndsWith("\\Windows", StringComparison.OrdinalIgnoreCase)) return true; } return false; }
        public static void Fechar(IntPtr h) { Fecho.Pedir(h, false); }
        // So o processo dono desta janela, para um programa que nao responde mais ao pedido de fechar
        public static void MatarUma(IntPtr h)
        {
            Thread t = new Thread(delegate()
            {
                try
                {
                    uint pid, eu = (uint)Process.GetCurrentProcess().Id; Nat.GetWindowThreadProcessId(h, out pid); string n = NomeExe(pid) ?? ""; if (n == "applicationframehost.exe") { IntPtr c = FindWindowEx(h, IntPtr.Zero, "Windows.UI.Core.CoreWindow", null); if (c == IntPtr.Zero) return; Nat.GetWindowThreadProcessId(c, out pid); n = NomeExe(pid) ?? ""; }
                    if (pid <= 4 || pid == eu || n == "explorer.exe" || n == "dwm.exe") { NatJ.PostMessage(h, 0x10, IntPtr.Zero, IntPtr.Zero); return; } if (!Acabar(pid)) Admin("/F /PID " + pid); Medidor.Mortos++; Thread.Sleep(150); Eventos.Acordar();
                }
                catch (Exception e) { Registro.Erro("forcar fechamento", e); }
            }); t.IsBackground = true; t.Start();
        }
        // Programa aberto como administrador: so outro administrador pode falar com ele. O Windows pergunta antes
        public static void Admin(string a) { try { ProcessStartInfo s = new ProcessStartInfo(Sistema.Do("taskkill.exe"), a); s.Verb = "runas"; s.UseShellExecute = true; s.WindowStyle = ProcessWindowStyle.Hidden; using (Process p = Process.Start(s)) if (p != null) p.WaitForExit(5000); } catch (System.ComponentModel.Win32Exception) { } }
    }

    // Fechar uma janela e acompanhar ate ela sair. Programa pesado demora, pergunta se quer salvar atras de tudo, ou trava: em cada caso a pessoa precisa ver o que houve
    public static class Fecho
    {
        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern IntPtr HungWindowFromGhostWindow(IntPtr h);
        class Pedido { public DateTime Quando; public bool Preso; }
        static readonly Dictionary<IntPtr, Pedido> pedidos = new Dictionary<IntPtr, Pedido>(); public static Action Mudou; // chega de outro fio
        const int ESPERA = 4000;
        static Pedido De(IntPtr h) { lock (pedidos) { Pedido p; return pedidos.TryGetValue(h, out p) && (DateTime.Now - p.Quando).TotalSeconds < 90 ? p : null; } }
        public static int Estado(IntPtr h) { Pedido p = De(h); return p == null ? 0 : p.Preso ? 2 : 1; } // 0 normal, 1 fechando, 2 nao respondeu
        static void Tirar(IntPtr h) { lock (pedidos) pedidos.Remove(h); Avisar(); }
        static void Avisar() { Action a = Mudou; if (a != null) a(); }
        // O Windows troca uma janela travada por uma copia dele; o programa de verdade esta atras dela
        static IntPtr Real(IntPtr h) { try { IntPtr r = HungWindowFromGhostWindow(h); return r == IntPtr.Zero ? h : r; } catch (EntryPointNotFoundException) { return h; } }
        public static void Pedir(IntPtr h, bool podeForcar)
        {
            int e = Estado(h); if (e == 1) return; if (e == 2 && podeForcar) { Tirar(h); Janelas.MatarUma(Real(h)); return; } AnimJanelas.VaiFechar(h);
            lock (pedidos) pedidos[h] = new Pedido { Quando = DateTime.Now }; Avisar(); ThreadPool.QueueUserWorkItem(delegate { try { Seguir(h, Real(h)); } catch (Exception x) { Registro.Erro("fechar janela", x); Tirar(h); } });
        }
        static void Seguir(IntPtr h, IntPtr r)
        {
            if (!PostMessage(r, 0x10, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 5) { uint pid; Nat.GetWindowThreadProcessId(r, out pid); Janelas.Admin("/PID " + pid); }
            for (int t = 0; t < ESPERA; t += 100)
            {
                Thread.Sleep(100); if (!NatJ.IsWindow(r) || !Nat.IsWindowVisible(r)) { Tirar(h); Eventos.Acordar(); return; }
                // abriu uma pergunta, como "salvar antes de sair": traz para a frente, porque o programa so fecha depois da resposta
                IntPtr p = NatJ.GetLastActivePopup(r); if (t >= 300 && (p != IntPtr.Zero && p != r && Nat.IsWindowVisible(p) || !NatJ.IsWindowEnabled(r))) { Tirar(h); Janelas.Ativar(r); return; }
            }
            lock (pedidos) { Pedido q; if (pedidos.TryGetValue(h, out q)) { q.Preso = true; q.Quando = DateTime.Now; } } Avisar();
        }
    }

    // Organiza as janelas da area atual, no monitor principal, dividindo sempre o lado maior.
    public class Mosaico
    {
        class Antes { public RECT R; public bool Max; }
        readonly Dictionary<Guid, List<IntPtr>> ordens = new Dictionary<Guid, List<IntPtr>>();
        readonly Dictionary<IntPtr, Antes> antes = new Dictionary<IntPtr, Antes>();
        readonly Dictionary<IntPtr, RECT> alvo = new Dictionary<IntPtr, RECT>(); readonly Dictionary<IntPtr, int> tentou = new Dictionary<IntPtr, int>();
        readonly HashSet<IntPtr> recusa = new HashSet<IntPtr>();
        readonly Thread fio; volatile bool sair; IntPtr arrasta; IVirtualDesktopManager vd; int viu; readonly uint eu = (uint)Process.GetCurrentProcess().Id;

        public Mosaico() { fio = new Thread(Rodar); fio.IsBackground = true; fio.SetApartmentState(ApartmentState.MTA); fio.Start(); }
        public void Sair() { sair = true; Eventos.Mosaico.Set(); fio.Join(1500); }

        void Rodar()
        {
            bool ligado = false;
            while (!sair)
            {
                try
                {
                    if (Tema.C.Mosaico) { ligado = true; Passo(); }
                    else if (ligado) { ligado = false; Devolver(); }
                }
                catch (Exception e) { Registro.Erro("mosaico", e); vd = null; Thread.Sleep(1000); }
                if (!sair) Eventos.Mosaico.WaitOne(ligado ? 1000 : -1); // desligado, nao gasta nada
                if (ligado && !sair) Thread.Sleep(50);
            }
            try { if (ligado) Devolver(); } catch (Exception) { }
        }

        static bool Igual(RECT a, RECT b, int f) { return Math.Abs(a.Left - b.Left) <= f && Math.Abs(a.Top - b.Top) <= f && Math.Abs(a.Right - b.Right) <= f && Math.Abs(a.Bottom - b.Bottom) <= f; }
        static RECT Visivel(IntPtr h) { RECT r; if (NatJ.DwmGetWindowAttribute(h, 9, out r, 16) != 0) NatJ.GetWindowRect(h, out r); return r; }

        void Passo()
        {
            if (viu != Janelas.Quedas) { viu = Janelas.Quedas; vd = null; } if (vd == null) vd = Janelas.Areas();
            IntPtr mon = Nat.MonitorFromWindow(IntPtr.Zero, 1); MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(mon, ref mi);
            IntPtr frente = Nat.GetForegroundWindow();
            // Jogo ou video em tela cheia: nao mexe em nada
            RECT rf; if (NatJ.GetWindowRect(frente, out rf) && Igual(rf, mi.rcMonitor, 1) && !NatJ.IsZoomed(frente))
            { StringBuilder k = new StringBuilder(64); Nat.GetClassName(frente, k, 64); string kc = k.ToString(); if (kc != "WorkerW" && kc != "Progman") return; }

            List<IntPtr> cand = new List<IntPtr>(); Guid area = Guid.Empty; List<string> fora = Tema.C.MosaicoFora;
            Nat.EnumWindows(delegate(IntPtr h, IntPtr l)
            {
                if (!Nat.IsWindowVisible(h) || NatJ.IsIconic(h) || recusa.Contains(h) || Nat.GetWindowTextLength(h) == 0 || Nat.GetWindow(h, 4) != IntPtr.Zero) return true;
                long est = Nat.GetWindowLongPtr(h, -16).ToInt64(), ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64();
                if ((est & 0x40000) == 0 || (ex & (Nat.TOOLWINDOW | Nat.NOACTIVATE | 0x8)) != 0) return true; // sem borda de redimensionar, ou sempre no topo
                int oculto; if (Nat.DwmGetWindowAttribute(h, 14, out oculto, 4) == 0 && oculto != 0) return true;
                uint pid; Nat.GetWindowThreadProcessId(h, out pid); if (pid == eu || Nat.MonitorFromWindow(h, 2) != mon || NatJ.IsHungAppWindow(h)) return true;
                bool aqui; Guid id; if (!Janelas.Onde(vd, h, out aqui, out id) || !aqui) return true;
                if (fora.Count > 0) { string exe = NomeExe(pid); if (exe != null && fora.Contains(exe)) return true; }
                area = id; cand.Add(h); return true;
            }, IntPtr.Zero);
            if (cand.Count == 0) return;

            List<IntPtr> o; if (!ordens.TryGetValue(area, out o)) { ordens[area] = o = new List<IntPtr>(); cand.Reverse(); }
            if (Eventos.Arrastando != IntPtr.Zero) return; // esperando o usuario soltar a janela
            arrasta = Eventos.Solta; Eventos.Solta = IntPtr.Zero;
            if (arrasta != IntPtr.Zero)
            {
                POINT p; NatJ.GetCursorPos(out p); int de = o.IndexOf(arrasta);
                if (de >= 0) for (int i = 0; i < o.Count; i++) { RECT a; if (i != de && alvo.TryGetValue(o[i], out a) && p.X >= a.Left && p.X < a.Right && p.Y >= a.Top && p.Y < a.Bottom) { IntPtr t = o[i]; o[i] = o[de]; o[de] = t; break; } }
                tentou.Remove(arrasta); arrasta = IntPtr.Zero;
            }
            o.RemoveAll(delegate(IntPtr h) { return !cand.Contains(h); });
            foreach (IntPtr h in cand) if (!o.Contains(h)) { o.Add(h); tentou.Remove(h); }

            int v = Tema.C.MosaicoVao; RECT w = mi.rcWork; List<RECT> q = new List<RECT>();
            Dividir(q, o.Count, w.Left + v, w.Top + v, w.Right - v, w.Bottom - v, v);
            List<IntPtr> mover = new List<IntPtr>(); List<RECT> para = new List<RECT>();
            for (int i = 0; i < o.Count; i++)
            {
                IntPtr h = o[i]; bool nova = !antes.ContainsKey(h);
                if (nova) { Antes a = new Antes(); a.Max = NatJ.IsZoomed(h); NatJ.GetWindowRect(h, out a.R); antes[h] = a; if (a.Max) { NatJ.ShowWindowAsync(h, 4); Thread.Sleep(60); if (NatJ.IsZoomed(h)) { antes.Remove(h); continue; } NatJ.GetWindowRect(h, out a.R); } }
                else if (NatJ.IsZoomed(h)) continue; // maximizada de proposito: fica por cima, como o "fullscreen" do Hyprland
                RECT at; if (!alvo.TryGetValue(h, out at) || !Igual(at, q[i], 0)) tentou[h] = 0;
                alvo[h] = q[i]; int n; tentou.TryGetValue(h, out n);
                if (Igual(Visivel(h), q[i], 2)) { tentou[h] = 0; continue; }
                if (n >= 2) continue; // tem tamanho minimo maior que o espaco: nao insiste
                tentou[h] = n + 1; mover.Add(h); para.Add(q[i]);
            }
            if (mover.Count > 0) Mover(mover, para);
        }
        static string NomeExe(uint pid) { return Janelas.NomeExe(pid); }
        static void Dividir(List<RECT> r, int n, int x1, int y1, int x2, int y2, int v)
        {
            RECT a; a.Left = x1; a.Top = y1; a.Right = x2; a.Bottom = y2; if (n == 0) return; if (n == 1) { r.Add(a); return; }
            if (x2 - x1 >= y2 - y1) { int m = (x1 + x2 - v) / 2; a.Right = m; r.Add(a); Dividir(r, n - 1, m + v, y1, x2, y2, v); }
            else { int m = (y1 + y2 - v) / 2; a.Bottom = m; r.Add(a); Dividir(r, n - 1, x1, m + v, x2, y2, v); }
        }

        void Mover(List<IntPtr> hs, List<RECT> para)
        {
            const uint F = 0x4 | 0x10 | 0x200 | 0x4000; // sem ordem Z, sem ativar, assincrono
            int n = hs.Count; RECT[] de = new RECT[n], bd = new RECT[n];
            for (int i = 0; i < n; i++)
            {
                RECT j; NatJ.GetWindowRect(hs[i], out j); de[i] = Visivel(hs[i]); // borda invisivel do Windows 10
                bd[i].Left = de[i].Left - j.Left; bd[i].Top = de[i].Top - j.Top; bd[i].Right = j.Right - de[i].Right; bd[i].Bottom = j.Bottom - de[i].Bottom;
            }
            double ms = Tema.C.MosaicoAnimar ? Tema.Ms * .7 : 0; Bezier c = Tema.C.Curva == 1 ? new Bezier(.23, 1, .32, 1) : Tema.C.Curva == 2 ? new Bezier(.34, 1.25, .5, 1) : new Bezier(.05, .9, .1, 1.05);
            Stopwatch t = Stopwatch.StartNew(); bool fim = false; Batida monitor = new Batida();
            while (!fim)
            {
                double k = ms < 1 ? 1 : t.ElapsedMilliseconds / ms; fim = k >= 1 || sair; double e = fim ? 1 : c.Valor(k);
                for (int i = 0; i < n; i++)
                {
                    double x1 = de[i].Left + (para[i].Left - de[i].Left) * e, y1 = de[i].Top + (para[i].Top - de[i].Top) * e, x2 = de[i].Right + (para[i].Right - de[i].Right) * e, y2 = de[i].Bottom + (para[i].Bottom - de[i].Bottom) * e;
                    int x = (int)Math.Round(x1) - bd[i].Left, y = (int)Math.Round(y1) - bd[i].Top, w = (int)Math.Round(x2) + bd[i].Right - x, a = (int)Math.Round(y2) + bd[i].Bottom - y;
                    if (!Nat.SetWindowPos(hs[i], IntPtr.Zero, x, y, Math.Max(60, w), Math.Max(40, a), F) && Marshal.GetLastWin32Error() == 5) recusa.Add(hs[i]); // programa de administrador
                }
                if (!fim) monitor.Esperar();
            }
            monitor.Parar();
            Thread.Sleep(60); // da tempo de as janelas chegarem antes da proxima conferencia
        }

        void Devolver()
        {
            foreach (KeyValuePair<IntPtr, Antes> k in antes)
            {
                if (!NatJ.IsWindow(k.Key) || NatJ.IsIconic(k.Key)) continue; RECT r = k.Value.R;
                Nat.SetWindowPos(k.Key, IntPtr.Zero, r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top, 0x4 | 0x10 | 0x4000); if (k.Value.Max) NatJ.ShowWindowAsync(k.Key, 3);
            }
            antes.Clear(); alvo.Clear(); ordens.Clear(); tentou.Clear(); recusa.Clear();
        }
    }

    // Percebe na hora quando algo entra ou sai da tela cheia. Um aviso do Windows adianta a conferida; sem aviso nenhum, ela acontece do mesmo jeito.
    public static class Cheia
    {
        public static volatile bool Agora; public static Action Conferir; static Action mudou; static Thread fio; static volatile bool sair; static readonly AutoResetEvent ev = new AutoResetEvent(false);
        public static void Ligar(Action a) { mudou = a; if (fio != null) return; fio = new Thread(Rodar); fio.IsBackground = true; fio.Priority = ThreadPriority.AboveNormal; fio.Start(); }
        public static void Avisar() { ev.Set(); }
        public static void Desligar() { sair = true; ev.Set(); }
        static void Rodar()
        {
            Medidor.Fio("tela cheia"); int perto = 0, voltas = 0;
            while (!sair)
            {
                // logo depois de um aviso confere varias vezes: um jogo leva alguns instantes para sair da frente
                if (ev.WaitOne(perto > 0 ? 40 : Agora ? 150 : 400)) perto = 25; else if (perto > 0) perto--; if (sair) return;
                try { if (++voltas % 5 == 0 && Conferir != null) Conferir(); bool v = Janelas.TelaCheia(); if (v == Agora) continue; Agora = v; perto = 25; mudou(); } catch (Exception e) { Registro.Erro("tela cheia", e); Thread.Sleep(1000); }
            }
        }
    }
}
