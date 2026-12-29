// Barra original do Windows (esconder e restaurar), inicio automatico e preferencias do sistema.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Media;
using Microsoft.Win32;

namespace BarraLateral
{
    public static class Sistema
    {
        const string RUN = @"Software\Microsoft\Windows\CurrentVersion\Run";
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint n, StringBuilder s, uint f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(uint a, uint n, string s, uint f);

        public static readonly string Programa = Assembly.GetExecutingAssembly().Location, Arquivo = System.IO.Path.GetFileName(Programa), Nome = System.IO.Path.GetFileNameWithoutExtension(Programa).Replace(".anterior", "");

        // Caminho completo de um programa do Windows. Chamado so pelo nome, um arquivo com o mesmo nome na pasta da barra abriria no lugar dele
        public static string Do(string nome)
        {
            if (string.IsNullOrEmpty(nome) || nome.IndexOfAny(new[] { '\\', '/', ':', '"' }) >= 0) return nome; string s = Environment.SystemDirectory, w = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            foreach (string f in System.IO.Path.HasExtension(nome) ? new[] { nome } : new[] { nome + ".exe", nome + ".cpl", nome + ".msc" }) foreach (string d in new[] { s, w, System.IO.Path.Combine(s, "WindowsPowerShell\\v1.0") }) { string c = System.IO.Path.Combine(d, f); if (System.IO.File.Exists(c)) return c; } return nome;
        }

        public static void Inicio(bool ligar)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RUN))
                    if (ligar) k.SetValue("BarraLateral", "\"" + Programa + "\" /inicio"); else k.DeleteValue("BarraLateral", false);
            }
            catch (Exception e) { Registro.Erro("inicio automatico", e); }
        }
        static object Ler(string chave, string nome) { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(chave)) return k == null ? null : k.GetValue(nome); } catch (Exception) { return null; } }
        public static string NavegadorPadrao()
        {
            string p = Convert.ToString(Ler(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice", "ProgId")); foreach (string[] z in new[] { new[] { "MSEdge", "Edge" }, new[] { "Chrome", "Chrome" }, new[] { "Firefox", "Firefox" }, new[] { "Brave", "Brave" }, new[] { "Opera", "Opera" }, new[] { "Vivaldi", "Vivaldi" } }) if (p.StartsWith(z[0], StringComparison.OrdinalIgnoreCase)) return z[1]; return null;
        }
        public static bool WindowsClaro() { object o = Ler(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme"); return !(o is int) || (int)o != 0; }
        public static Color CorDoWindows()
        {
            object o = Ler(@"Software\Microsoft\Windows\DWM", "AccentColor"); if (!(o is int)) return Color.FromRgb(0, 120, 215);
            uint v = unchecked((uint)(int)o); return Color.FromRgb((byte)v, (byte)(v >> 8), (byte)(v >> 16));
        }
        public static string PapelDoWindows() { string p = PapelCru(); return PapelContinuo.Nosso(p) && Tema.C != null ? Tema.C.PapelAntes ?? "" : p; } // com o quadro da animacao no lugar, a imagem da pessoa continua sendo a dela
        public static bool PorPapel(string arq, string ajuste, bool avisa)
        {
            try { string[] j = ajuste.Split('/'); using (RegistryKey k = Registry.CurrentUser.OpenSubKey(MESA, true)) { if (k == null) return false; k.SetValue("WallpaperStyle", j[0] == "" ? "10" : j[0]); k.SetValue("TileWallpaper", j.Length > 1 && j[1] != "" ? j[1] : "0"); } return SystemParametersInfo(0x14, 0, arq, avisa ? 3u : 1u); } catch (Exception e) { Registro.Erro("por o papel de parede", e); return false; }
        }
        public static string PapelCru() { StringBuilder s = new StringBuilder(520); return SystemParametersInfo(0x73, 520, s, 0) ? s.ToString() : ""; }
        public static Color CorDaMesa() { string[] p = Convert.ToString(Ler(@"Control Panel\Colors", "Background")).Split(' '); byte r, g, b; return p.Length == 3 && byte.TryParse(p[0], out r) && byte.TryParse(p[1], out g) && byte.TryParse(p[2], out b) ? Color.FromRgb(r, g, b) : Tema.Fundo; }
        const string MESA = @"Control Panel\Desktop";
        public static string AjustePapel() { return Convert.ToString(Ler(MESA, "WallpaperStyle")) + "/" + Convert.ToString(Ler(MESA, "TileWallpaper")); }
        // So muda "centralizar" e "lado a lado", que mostram a imagem no tamanho original
        public static bool PreencherPapel()
        {
            if (Tema.C.FundoTipo != 1 || PapelContinuo.Nosso(PapelCru()) || Convert.ToString(Ler(MESA, "WallpaperStyle")) != "0") return false; string p = PapelDoWindows(); if (string.IsNullOrEmpty(p)) return false;
            try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(MESA, true)) { if (k == null) return false; k.SetValue("WallpaperStyle", "10"); k.SetValue("TileWallpaper", "0"); } return SystemParametersInfo(0x14, 0, p, 3); } catch (Exception e) { Registro.Erro("ajuste do papel de parede", e); return false; }
        }
        public static void RedesenharPapel() { SystemParametersInfo(0x14, 0, (string)null, 0); } // o Windows recarrega o papel de parede do usuario
        // Muda quando o usuario troca tema, cor ou papel de parede no Windows
        public static string Marca() { return WindowsClaro() + "|" + CorDoWindows() + "|" + PapelDoWindows(); }
    }

    // O que so existe no Windows 11
    public static class Onze
    {
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int t);
        public static readonly int Compilacao = Ler(); public static bool Sim { get { return Compilacao >= 22000; } }
        static int Ler() { try { using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion")) { int n; return k != null && int.TryParse(Convert.ToString(k.GetValue("CurrentBuildNumber")), out n) ? n : 0; } } catch (Exception) { return 0; } }
        // As janelas da barra ja tem os cantos delas; o arredondado do sistema por cima cortaria as curvas
        public static void Reto(IntPtr h) { if (!Sim) return; int v = 1; try { DwmSetWindowAttribute(h, 33, ref v, 4); } catch (Exception) { } }
    }

    public static class BarraWindows
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint cor, byte alfa, uint f);
        // Transparente e escondida: se o explorer a trouxer de volta por um instante, nada pisca na tela
        [DllImport("user32.dll")] static extern int SetWindowRgn(IntPtr h, IntPtr r, bool redesenhar);
        [DllImport("gdi32.dll")] static extern IntPtr CreateRectRgn(int a, int b, int c, int d);
        static void Sumir(IntPtr h) { if (Tema.C != null && Tema.C.SemBarra) SetWindowRgn(h, CreateRectRgn(0, 0, 0, 0), false); long ex = Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64(); if ((ex & 0x80000) == 0) Nat.SetWindowLongPtr(h, Nat.EXSTYLE, new IntPtr(ex | 0x80000)); SetLayeredWindowAttributes(h, 0, 0, 2); ShowWindow(h, 0); }
        static void Voltar(IntPtr h) { SetWindowRgn(h, IntPtr.Zero, true); if ((Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 0x80000) != 0) SetLayeredWindowAttributes(h, 0, 255, 2); ShowWindow(h, 5); }
        static volatile bool ativa; static long espiarAte; static readonly object trava = new object();
        public static bool Escondida { get { return ativa; } }
        public static bool AVista { get { return !ativa || espiarAte > 0; } }

        static List<IntPtr> Todas()
        {
            List<IntPtr> l = new List<IntPtr>(); IntPtr h = FindWindow("Shell_TrayWnd", null); if (h != IntPtr.Zero) l.Add(h); h = IntPtr.Zero;
            while ((h = FindWindowEx(IntPtr.Zero, h, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero && l.Count < 16) l.Add(h);
            return l;
        }
        static APPBARDATA Dados() { APPBARDATA d = new APPBARDATA(); d.cbSize = Marshal.SizeOf(typeof(APPBARDATA)); d.hWnd = FindWindow("Shell_TrayWnd", null); return d; }
        static int Estado() { APPBARDATA d = Dados(); return (int)Nat.SHAppBarMessage(4, ref d).ToInt64() & 3; }
        static void Estado(int e) { APPBARDATA d = Dados(); d.lParam = new IntPtr(e); Nat.SHAppBarMessage(10, ref d); }

        public static void Esconder(Config c)
        {
            lock (trava)
            {
                if (FindWindow("Shell_TrayWnd", null) == IntPtr.Zero) return; // explorer ainda abrindo; tenta de novo depois
                if (c.EstadoOriginal < 0) { c.EstadoOriginal = Estado(); c.Salvar(); }
                Estado(1 | (c.EstadoOriginal & 2)); // ocultar automaticamente libera o espaco que ela reservava
                foreach (IntPtr h in Todas()) Sumir(h);
                if (!ativa) Guarda(); ativa = true; espiarAte = 0;
            }
        }
        public static void Mostrar(Config c)
        {
            lock (trava)
            {
                ativa = false; if (c.EstadoOriginal >= 0) Estado(c.EstadoOriginal); else if (Estado() < 0) return;
                foreach (IntPtr h in Todas()) Voltar(h);
                if (c.EstadoOriginal >= 0) { c.EstadoOriginal = -1; c.Salvar(); }
            }
        }
        static bool NaBandeja()
        {
            StringBuilder s = new StringBuilder(64); Nat.GetClassName(Nat.GetForegroundWindow(), s, 64); string c = s.ToString();
            return c == "Shell_TrayWnd" || c == "NotifyIconOverflowWindow" || c == "TopLevelWindowForOverflowXamlIsland" || c == "XamlExplorerHostIslandWindow" || c == "#32768" || c == "Windows.UI.Core.CoreWindow";
        }
        // Ao ser mostrada, a barra do Windows pode perder o "ocultar automaticamente". Sem ele, ela reserva o espaco dela mesmo invisivel e as janelas ficam menores ate alguem reiniciar a barra
        static int firmou;
        static void Firmar()
        {
            int t = Environment.TickCount; if (unchecked(t - firmou) < 300 && firmou != 0) return; firmou = t == 0 ? 1 : t; if (FindWindow("Shell_TrayWnd", null) == IntPtr.Zero) return;
            lock (trava) { if (!ativa || (Estado() & 1) != 0) return; Estado(1 | (Tema.C != null && Tema.C.EstadoOriginal > 0 ? Tema.C.EstadoOriginal & 2 : 0)); } Registro.Nota("bandeja.txt", "a barra do Windows voltou a reservar espaco; devolvido para as janelas");
        }
        // O explorer as vezes traz a barra de volta (tecla Win, avisos); aqui ela e escondida de novo.
        public static void Manter()
        {
            if (!ativa) return; Firmar();
            if (espiarAte > 0) { if (DateTime.UtcNow.Ticks < espiarAte || NaBandeja()) return; espiarAte = 0; }
            lock (trava) { if (!ativa) return; foreach (IntPtr h in Todas()) if (Nat.IsWindowVisible(h)) { Medidor.BarraVoltou++; Sumir(h); } }
        }
        // Mostra a bandeja original por alguns segundos, para chegar aos icones de outros programas
        static int olhando;
        public static void Espiar()
        {
            if (!ativa) return; espiarAte = DateTime.UtcNow.AddSeconds(8).Ticks;
            foreach (IntPtr h in Todas()) Voltar(h);
            if (Interlocked.Exchange(ref olhando, 1) == 1) { ThreadPool.QueueUserWorkItem(delegate { Thread.Sleep(120); Nat.Teclas(0x5B, 0x42); }); return; }
            Thread t = new Thread(delegate() { try { Thread.Sleep(120); Nat.Teclas(0x5B, 0x42); while (ativa && espiarAte > 0) { Manter(); Thread.Sleep(150); } } catch (Exception e) { Registro.Erro("mostrar a bandeja", e); } finally { olhando = 0; } }); t.IsBackground = true; t.Start();
        }

        // Windows 11: abre so a caixinha dos icones escondidos, com a barra dele invisivel. Se a caixinha nao vier, mostra a barra dele por alguns segundos
        static int abrindo;
        public static void Setinha()
        {
            if (!ativa) { Nat.Teclas(0x5B, 0x42); return; } if (Interlocked.Exchange(ref abrindo, 1) == 1) return; espiarAte = DateTime.UtcNow.AddSeconds(30).Ticks;
            Thread t = new Thread(delegate()
            {
                try
                {
                    foreach (IntPtr h in Todas()) { SetWindowRgn(h, IntPtr.Zero, false); ShowWindow(h, 8); } Thread.Sleep(120); Nat.Teclas(0x5B, 0x42); Thread.Sleep(160); Nat.Teclas(0x0D); IntPtr c = IntPtr.Zero; for (int i = 0; i < 16 && c == IntPtr.Zero; i++) { Thread.Sleep(80); c = Caixinha(); }
                    if (c == IntPtr.Zero) { Registro.Nota("bandeja.txt", "a caixinha do Windows nao abriu; mostrando a barra dele"); foreach (IntPtr h in Todas()) Voltar(h); espiarAte = DateTime.UtcNow.AddSeconds(8).Ticks; return; }
                    while (Caixinha() != IntPtr.Zero && ativa) Thread.Sleep(200); Thread.Sleep(600); espiarAte = 1; Manter();
                }
                catch (Exception e) { Registro.Erro("setinha do Windows", e); espiarAte = 1; } finally { abrindo = 0; }
            }); t.IsBackground = true; t.Start();
        }
        static IntPtr Caixinha() { foreach (string n in new[] { "TopLevelWindowForOverflowXamlIsland", "NotifyIconOverflowWindow" }) { IntPtr h = FindWindow(n, null); int f; if (h != IntPtr.Zero && Nat.IsWindowVisible(h) && (Nat.DwmGetWindowAttribute(h, 14, out f, 4) != 0 || f == 0)) return h; } return IntPtr.Zero; }

        // Ao ligar o PC: a barra do Windows some assim que nasce, sem esperar a nossa terminar de carregar
        public static void Cedo(Config c)
        {
            if (!c.EsconderBarra) return; Thread t = new Thread(delegate() { try { for (int i = 0; i < 900 && !ativa && c.EsconderBarra; i++) { Esconder(c); if (!ativa) Thread.Sleep(i < 200 ? 30 : 100); } for (int i = 0; i < 100 && ativa; i++) { Manter(); Thread.Sleep(100); } } catch (Exception e) { Registro.Erro("esconder a barra do Windows cedo", e); } }); t.IsBackground = true; t.Start();
        }

        // Um segundo processo minimo: se a barra travar ou for encerrada a forca, ele devolve a do Windows.
        static void Guarda()
        {
            try { ProcessStartInfo i = new ProcessStartInfo(Sistema.Programa, "/guarda " + Process.GetCurrentProcess().Id); i.UseShellExecute = false; using (Process.Start(i)) { } }
            catch (Exception e) { Registro.Erro("guarda", e); }
        }
        // Sem a barra do Windows, se a nossa cair ela abre de novo sozinha. Depois de tres quedas em cinco minutos, volta a do Windows, para voce nunca ficar sem nenhuma.
        static bool PodeVoltar()
        {
            string a = System.IO.Path.Combine(Registro.Diario, "quedas.txt"); try { List<string> l = new List<string>(); if (System.IO.File.Exists(a)) foreach (string s in System.IO.File.ReadAllLines(a)) { long t; if (long.TryParse(s, out t) && (DateTime.UtcNow - new DateTime(t)).TotalMinutes < 5) l.Add(s); } if (l.Count >= 3) { System.IO.File.Delete(a); return false; } l.Add(DateTime.UtcNow.Ticks.ToString()); System.IO.File.WriteAllLines(a, l.ToArray()); return true; } catch (Exception) { return false; }
        }
        public static void Guardar(int pid, string unica)
        {
            Medidor.Encolher();
            bool caiu = false; try { using (Process p = Process.GetProcessById(pid)) { IntPtr h = p.Handle; p.WaitForExit(); caiu = p.ExitCode < 0; GC.KeepAlive(h); } } catch (Exception) { } // o Windows da um codigo negativo a quem cai; fechar pelo menu ou pelo Gerenciador de Tarefas nao
            Thread.Sleep(300);
            using (Mutex m = new Mutex(false, unica))
            {
                bool volta = false, livre; try { livre = m.WaitOne(0); } catch (AbandonedMutexException) { livre = true; }
                if (!livre) return; // outra barra ja assumiu
                try { Config c = Config.Ler(); if ((caiu || c.EstadoOriginal >= 0 && c.SemBarra) && PodeVoltar()) volta = true; else if (c.EstadoOriginal >= 0) Mostrar(c); if (!volta) Avisos.Devolver(c); } finally { m.ReleaseMutex(); }
                if (volta) try { ProcessStartInfo i = new ProcessStartInfo(Sistema.Programa, "/inicio"); i.UseShellExecute = false; using (Process.Start(i)) { } } catch (Exception) { Mostrar(Config.Ler()); }
            }
        }
    }
}
