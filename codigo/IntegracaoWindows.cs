// Conversa com o Windows: AppBar, areas de trabalho, som, icones e lista de aplicativos.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BarraLateral
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct APPBARDATA
    {
        public int cbSize; public IntPtr hWnd; public uint uCallbackMessage; public uint uEdge; public RECT rc; public IntPtr lParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }

    // Layout de 64 bits (o programa e compilado em x64)
    [StructLayout(LayoutKind.Explicit, Size = 40)]
    public struct INPUT
    {
        [FieldOffset(0)] public uint type;
        [FieldOffset(8)] public ushort wVk;
        [FieldOffset(10)] public ushort wScan;
        [FieldOffset(12)] public uint dwFlags;
        [FieldOffset(16)] public uint time;
        [FieldOffset(24)] public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SYSTEM_POWER_STATUS
    {
        public byte ACLineStatus, BatteryFlag, BatteryLifePercent, SystemStatusFlag; public int BatteryLifeTime, BatteryFullLifeTime;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAP { public int bmType, bmWidth, bmHeight, bmWidthBytes; public ushort bmPlanes, bmBitsPixel; public IntPtr bmBits; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BITMAPINFOHEADER
    {
        public int biSize, biWidth, biHeight; public short biPlanes, biBitCount; public int biCompression, biSizeImage, biXPelsPerMeter, biYPelsPerMeter, biClrUsed, biClrImportant, extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct SIZE { public int cx, cy; }

    public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    public static class Nat
    {
        [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint msg, ref APPBARDATA d);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessage(string s);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [DllImport("user32.dll")] public static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO mi);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("user32.dll", SetLastError = true)] public static extern uint SendInput(uint n, INPUT[] p, int size);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumWindowsProc p, IntPtr l);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32.dll")] public static extern bool LockWorkStation();
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder s, ref uint size);
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);
        [DllImport("powrprof.dll")] [return: MarshalAs(UnmanagedType.U1)]
        public static extern bool SetSuspendState([MarshalAs(UnmanagedType.U1)] bool hibernate, [MarshalAs(UnmanagedType.U1)] bool force, [MarshalAs(UnmanagedType.U1)] bool noWake);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        public static extern int SHCreateItemFromParsingName(string path, IntPtr bc, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory item);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr h);
        [DllImport("gdi32.dll", EntryPoint = "GetObjectW")] public static extern int GetObject(IntPtr h, int size, out BITMAP b);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] public static extern int GetDIBits(IntPtr dc, IntPtr bmp, uint start, uint lines, byte[] bits, ref BITMAPINFOHEADER bi, uint usage);

        public const int EXSTYLE = -20;
        public const long TOOLWINDOW = 0x80, NOACTIVATE = 0x08000000, TRANSPARENT = 0x20;

        public static void Estilo(IntPtr h, long extra)
        {
            SetWindowLongPtr(h, EXSTYLE, new IntPtr(GetWindowLongPtr(h, EXSTYLE).ToInt64() | extra));
        }

        static INPUT Tecla(ushort vk, bool solta)
        {
            INPUT i = new INPUT(); i.type = 1; i.wVk = vk;
            bool ext = vk >= 0x21 && vk <= 0x28 || vk == 0x2D || vk == 0x2E || vk == 0x5B || vk == 0x5C || vk == 0x5D;
            i.dwFlags = (ext ? 1u : 0u) | (solta ? 2u : 0u);
            return i;
        }

        // Uma tecla completa e, em seguida, so o "soltar" de outra
        public static void Soltar(ushort toque, ushort solta) { INPUT[] p = { Tecla(toque, false), Tecla(toque, true), Tecla(solta, true) }; SendInput(3, p, Marshal.SizeOf(typeof(INPUT))); }

        // Escreve qualquer letra, com acento e tudo, sem depender do teclado da pessoa
        public static void Escrever(string s)
        {
            foreach (char c in (s ?? "").Replace("\r\n", "\n")) { if (c == '\n') { Teclas(0x0D); continue; } INPUT[] p = new INPUT[2]; for (int i = 0; i < 2; i++) { p[i].type = 1; p[i].wScan = c; p[i].dwFlags = i == 0 ? 4u : 6u; } SendInput(2, p, Marshal.SizeOf(typeof(INPUT))); }
        }
        public static void Teclas(params ushort[] vks)
        {
            INPUT[] p = new INPUT[vks.Length * 2];
            for (int k = 0; k < vks.Length; k++)
            {
                p[k] = Tecla(vks[k], false);
                p[p.Length - 1 - k] = Tecla(vks[k], true);
            }
            SendInput((uint)p.Length, p, Marshal.SizeOf(typeof(INPUT)));
        }
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IShellItemImageFactory { [PreserveSig] int GetImage(SIZE size, int flags, out IntPtr hbm); }

    [ComImport, Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IVirtualDesktopManager
    {
        [PreserveSig] int IsWindowOnCurrentVirtualDesktop(IntPtr h, [MarshalAs(UnmanagedType.Bool)] out bool on);
        [PreserveSig] int GetWindowDesktopId(IntPtr h, out Guid id);
        [PreserveSig] int MoveWindowToDesktop(IntPtr h, ref Guid id);
    }
    [ComImport, Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A")] public class VirtualDesktopManager { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr list);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice dev);
    }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] public class MMDeviceEnumerator { }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IAudioEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr p);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr p);
        [PreserveSig] int GetChannelCount(out uint n);
        [PreserveSig] int SetMasterVolumeLevel(float db, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float db);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
        [PreserveSig] int SetChannelVolumeLevel(uint c, float db, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint c, float v, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint c, out float db);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint c, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    public static class Som
    {
        // fluxo: 0 = saida, 1 = microfone
        static bool Usar(int fluxo, Action<IAudioEndpointVolume> f)
        {
            object en = null; IMMDevice dev = null; object vol = null;
            try
            {
                en = new MMDeviceEnumerator();
                if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(fluxo, 1, out dev) != 0 || dev == null) return false;
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                if (dev.Activate(ref iid, 23, IntPtr.Zero, out vol) != 0 || vol == null) return false;
                f((IAudioEndpointVolume)vol);
                return true;
            }
            catch (Exception) { return false; }
            finally
            {
                if (vol != null) Marshal.ReleaseComObject(vol);
                if (dev != null) Marshal.ReleaseComObject(dev);
                if (en != null) Marshal.ReleaseComObject(en);
            }
        }
        // O Vigia guarda o canal de som aberto em vez de abrir um novo a cada leitura
        public static IAudioEndpointVolume Canal(int fluxo)
        {
            object en = null; IMMDevice dev = null; object vol = null;
            try { en = new MMDeviceEnumerator(); if (((IMMDeviceEnumerator)en).GetDefaultAudioEndpoint(fluxo, 1, out dev) != 0 || dev == null) return null; Guid iid = typeof(IAudioEndpointVolume).GUID; return dev.Activate(ref iid, 23, IntPtr.Zero, out vol) == 0 ? vol as IAudioEndpointVolume : null; }
            catch (Exception) { return null; }
            finally { if (dev != null) Marshal.ReleaseComObject(dev); if (en != null) Marshal.ReleaseComObject(en); }
        }
        public static bool Ler(int fluxo, out double v, out bool mudo)
        {
            float x = 0; bool m = false;
            bool ok = Usar(fluxo, delegate(IAudioEndpointVolume a) { a.GetMasterVolumeLevelScalar(out x); a.GetMute(out m); });
            v = x; mudo = m; return ok;
        }
        public static void Volume(double v)
        {
            Guid g = Guid.Empty; float x = (float)Math.Max(0, Math.Min(1, v));
            Usar(0, delegate(IAudioEndpointVolume a) { a.SetMasterVolumeLevelScalar(x, ref g); if (x > 0) a.SetMute(false, ref g); });
        }
        public static void Mudo(int fluxo, bool m)
        {
            Guid g = Guid.Empty;
            Usar(fluxo, delegate(IAudioEndpointVolume a) { a.SetMute(m, ref g); });
        }
    }

    public class AppInfo { public string Nome; public string Id; public bool Arquivo; }

    public static class Apps
    {
        // Uma unica thread STA cuida do Shell (lista de apps e icones), sem travar a barra.
        static readonly BlockingCollection<Action> fila = new BlockingCollection<Action>();
        static readonly Dictionary<string, BitmapSource> cache = new Dictionary<string, BitmapSource>();
        public static List<AppInfo> Lista = new List<AppInfo>();

        static Apps()
        {
            Thread t = new Thread(delegate()
            {
                foreach (Action a in fila.GetConsumingEnumerable())
                    try { a(); } catch (Exception e) { Registro.Erro("apps", e); }
            });
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start();
        }

        // Chamada direta: o "dynamic" carregaria um compilador inteiro na memoria so para isto
        static object Chamar(object o, string n, params object[] a) { return o.GetType().InvokeMember(n, System.Reflection.BindingFlags.InvokeMethod, null, o, a); }
        static object Ler(object o, string n) { return o.GetType().InvokeMember(n, System.Reflection.BindingFlags.GetProperty, null, o, null); }
        public static void Carregar(Action pronto)
        {
            fila.Add(delegate
            {
                List<AppInfo> l = new List<AppInfo>();
                try
                {
                    object shell = Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")), itens = Chamar(Chamar(shell, "NameSpace", "shell:AppsFolder"), "Items"); int n = Convert.ToInt32(Ler(itens, "Count"));
                    for (int i = 0; i < n; i++)
                    {
                        object it = Chamar(itens, "Item", i); AppInfo a = new AppInfo(); a.Nome = Ler(it, "Name") as string; a.Id = Ler(it, "Path") as string; Marshal.ReleaseComObject(it);
                        if (!string.IsNullOrEmpty(a.Nome) && !string.IsNullOrEmpty(a.Id)) l.Add(a);
                    }
                    l.Sort(delegate(AppInfo x, AppInfo y) { return string.Compare(x.Nome, y.Nome, StringComparison.CurrentCultureIgnoreCase); });
                }
                catch (Exception e) { Registro.Erro("lista de aplicativos", e); }
                Lista = l;
                if (pronto != null) pronto();
            });
        }

        static string Caminho(string id, bool arquivo) { return arquivo ? id : "shell:AppsFolder\\" + id; }

        // reserva: caminho do .exe, usado quando o aplicativo nao tem icone no menu Iniciar
        public static void Icone(string id, bool arquivo, string reserva, Action<BitmapSource> pronto)
        {
            string c = string.IsNullOrEmpty(id) ? reserva : Caminho(id, arquivo); if (c == null) return;
            BitmapSource b;
            lock (cache) if (cache.TryGetValue(c, out b) && b != null) { pronto(b); return; }
            fila.Add(delegate { BitmapSource r = IconeAgora(c) ?? (reserva == null ? null : IconeAgora(reserva)); if (r != null) pronto(r); });
        }

        // Acima de 48 o Windows carrega a lista de icones gigantes (256 px) dentro do nosso processo: 32 MB so para isso. Em telas ampliadas vale a pena
        static int Lado { get { return Icones.Escala <= 1.55 ? 48 : 64; } }
        public static BitmapSource IconeAgora(string caminho)
        {
            BitmapSource b;
            lock (cache) if (cache.TryGetValue(caminho, out b)) return b;
            b = null;
            IShellItemImageFactory f = null; IntPtr h = IntPtr.Zero;
            try
            {
                Guid iid = typeof(IShellItemImageFactory).GUID;
                if (Nat.SHCreateItemFromParsingName(caminho, IntPtr.Zero, ref iid, out f) == 0 && f != null)
                {
                    SIZE s; s.cx = s.cy = Lado;
                    if (f.GetImage(s, 4, out h) == 0 && h != IntPtr.Zero) b = DeBitmap(h);
                }
            }
            catch (Exception) { }
            finally
            {
                if (h != IntPtr.Zero) Nat.DeleteObject(h);
                if (f != null) Marshal.ReleaseComObject(f);
            }
            lock (cache) cache[caminho] = b;
            return b;
        }

        // Miniatura (foto, video, documento) ou so o icone, no tamanho pedido em pixels
        public static BitmapSource Miniatura(string caminho, int t, bool soIcone)
        {
            IShellItemImageFactory f = null; IntPtr h = IntPtr.Zero; Guid iid = typeof(IShellItemImageFactory).GUID;
            try { if (Nat.SHCreateItemFromParsingName(caminho, IntPtr.Zero, ref iid, out f) != 0 || f == null) return null; SIZE s; s.cx = s.cy = Math.Max(16, Math.Min(256, t)); return f.GetImage(s, soIcone ? 4 : 0, out h) == 0 && h != IntPtr.Zero ? DeBitmap(h) : null; }
            finally { if (h != IntPtr.Zero) Nat.DeleteObject(h); if (f != null) Marshal.ReleaseComObject(f); }
        }

        static BitmapSource DeBitmap(IntPtr h)
        {
            BITMAP bm; if (Nat.GetObject(h, Marshal.SizeOf(typeof(BITMAP)), out bm) == 0) return null;
            int w = bm.bmWidth, a = Math.Abs(bm.bmHeight);
            BITMAPINFOHEADER bi = new BITMAPINFOHEADER(); bi.biSize = 40; bi.biWidth = w; bi.biHeight = -a; bi.biPlanes = 1; bi.biBitCount = 32;
            byte[] px = new byte[w * a * 4];
            IntPtr dc = Nat.GetDC(IntPtr.Zero);
            int ok = Nat.GetDIBits(dc, h, 0, (uint)a, px, ref bi, 0);
            Nat.ReleaseDC(IntPtr.Zero, dc);
            if (ok == 0) return null;
            bool alfa = false;
            for (int i = 3; i < px.Length; i += 4) if (px[i] != 0) { alfa = true; break; }
            if (!alfa) for (int i = 3; i < px.Length; i += 4) px[i] = 255;
            BitmapSource b = BitmapSource.Create(w, a, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
            b.Freeze(); return b;
        }

        public static void Abrir(string id, bool arquivo) { Fora(delegate { AbrirJa(id, arquivo); }); }
        static void AbrirJa(string id, bool arquivo)
        {
            try
            {
                ProcessStartInfo p;
                if (arquivo) { p = new ProcessStartInfo(id); p.WorkingDirectory = Path.GetDirectoryName(id); }
                else p = new ProcessStartInfo(Sistema.Do("explorer.exe"), "\"shell:AppsFolder\\" + id + "\"");
                p.UseShellExecute = true;
                using (Process.Start(p)) { }
            }
            catch (Exception e) { Registro.Erro("abrir " + id, e); }
        }
        // Abrir um programa pode demorar segundos com o PC cheio; a barra nao espera
        public static void Fora(Action a) { Thread t = new Thread(delegate() { try { a(); } catch (Exception e) { Registro.Erro("abrir", e); } }); t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Start(); }
        public static void Uri(string u) { Fora(delegate { UriJa(u); }); }
        static void UriJa(string u) { try { ProcessStartInfo p = new ProcessStartInfo(Sistema.Do(u)); p.UseShellExecute = true; using (Process.Start(p)) { } } catch (Exception e) { Registro.Erro(u, e); } }
    }

    public class Estado
    {
        public int Areas = 1, Atual; public List<BitmapSource> Icones = new List<BitmapSource>();
        public double Vol; public bool Mudo, TemSom, MicMudo, TemMic, Rede, TemBateria, Carregando, Cheia; public int Bateria; public string Idioma = "", Marca = ""; public List<Janela> Janelas = new List<Janela>();
    }

    public static class Areas
    {
        const string CHAVE = @"Software\Microsoft\Windows\CurrentVersion\Explorer\";
        static readonly int sessao = Process.GetCurrentProcess().SessionId;

        static byte[] Valor(string sub, string nome)
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(CHAVE + sub)) return k == null ? null : k.GetValue(nome) as byte[];
        }

        public static List<Guid> Ler(out int atual)
        {
            List<Guid> l = new List<Guid>(); atual = 0;
            try
            {
                byte[] ids = Valor("VirtualDesktops", "VirtualDesktopIDs");
                byte[] cur = Valor("SessionInfo\\" + sessao + "\\VirtualDesktops", "CurrentVirtualDesktop");
                if (cur == null || cur.Length != 16) cur = Valor("VirtualDesktops", "CurrentVirtualDesktop");
                if (ids != null)
                    for (int i = 0; i + 16 <= ids.Length; i += 16) { byte[] g = new byte[16]; Array.Copy(ids, i, g, 0, 16); l.Add(new Guid(g)); }
                if (cur != null && cur.Length == 16) atual = Math.Max(0, l.IndexOf(new Guid(cur)));
            }
            catch (Exception) { }
            return l;
        }

        const ushort CTRL = 0x11, WIN = 0x5B;
        static readonly object trava = new object();
        static void Fora(Action a) { ThreadPool.QueueUserWorkItem(delegate { lock (trava) a(); }); }
        static void Andar(int passos)
        {
            for (int i = 0; i < Math.Abs(passos); i++) { Nat.Teclas(CTRL, WIN, (ushort)(passos > 0 ? 0x27 : 0x25)); Thread.Sleep(70); }
        }
        public static void Criar() { Fora(delegate { Nat.Teclas(CTRL, WIN, 0x44); }); }
        public static void Ir(int passos) { Fora(delegate { Andar(passos); }); }
        // Vai ate a area e a fecha; o Windows move as janelas para a vizinha.
        public static void Fechar(int passos) { Fora(delegate { Andar(passos); Thread.Sleep(150); Nat.Teclas(CTRL, WIN, 0x73); }); }

        // Icone da janela mais a frente de cada area
        public static List<BitmapSource> Icones(List<Janela> js, List<Guid> areas)
        {
            BitmapSource[] r = new BitmapSource[Math.Max(1, areas.Count)]; bool[] visto = new bool[r.Length];
            foreach (Janela j in js)
            {
                int k = areas.Count > 0 ? areas.IndexOf(j.Area) : 0; if (k < 0 || visto[k]) continue;
                BitmapSource b = (j.AppId == null ? null : Apps.IconeAgora("shell:AppsFolder\\" + j.AppId)) ?? (j.Exe == null ? null : Apps.IconeAgora(j.Exe));
                if (b != null) { visto[k] = true; r[k] = b; }
            }
            return new List<BitmapSource>(r);
        }
    }

    // Observa o sistema em segundo plano e avisa a barra so quando algo muda.
    public class Vigia
    {
        readonly Action<Estado> aviso; volatile bool parar;
        public Vigia(Action<Estado> a) { aviso = a; Thread t = new Thread(Rodar); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.SetApartmentState(ApartmentState.MTA); t.Start(); }
        public void Parar() { parar = true; Eventos.Vigia.Set(); }

        static bool Som(ref IAudioEndpointVolume c, bool renovar, int fluxo, ref double v, ref bool mudo)
        {
            if (renovar && c != null) { Marshal.ReleaseComObject(c); c = null; }
            if (c == null && renovar) c = BarraLateral.Som.Canal(fluxo);
            if (c == null) return false; float x; bool m;
            if (c.GetMasterVolumeLevelScalar(out x) != 0 || c.GetMute(out m) != 0) { Marshal.ReleaseComObject(c); c = null; return false; }
            v = x; mudo = m; return true;
        }

        void Rodar()
        {
            IVirtualDesktopManager vd = null; int volta = 0; string antes = null, marca = ""; List<Janela> js = new List<Janela>(); List<BitmapSource> icones = new List<BitmapSource>();
            bool mudou = true, cheia = false, rede = true, mudo = false, micMudo = false; double vol = 0, x = 0; IAudioEndpointVolume som = null, mic = null; StringBuilder s = new StringBuilder(1024);
            string b = @"Software\Microsoft\Windows\CurrentVersion\Explorer\"; ChaveViva k1 = new ChaveViva(b + "VirtualDesktops"), k2 = new ChaveViva(b + "SessionInfo\\" + System.Diagnostics.Process.GetCurrentProcess().SessionId + "\\VirtualDesktops"); k1.Armar(); k2.Armar();
            WaitHandle[] esperas = { Eventos.Vigia, k1.Ev, k2.Ev };
            Medidor.Fio("vigia"); Stopwatch cron = new Stopwatch(); int caidas = Janelas.Quedas;
            while (!parar)
            {
                if (Eventos.Mexendo) { Medidor.Adiados++; while (Eventos.Mexendo && !parar) Thread.Sleep(120); }
                try
                {
                    cron.Restart(); Medidor.Leituras++; Estado e = new Estado(); int cur; List<Guid> ids = Areas.Ler(out cur); e.Areas = Math.Max(1, ids.Count); e.Atual = cur;
                    if (volta % 5 == 0) { string m = Sistema.Marca(); if (m != marca) { marca = m; Tema.Adiantar(); } rede = System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(); }
                    e.Marca = marca; e.Rede = rede; BarraWindows.Manter();
                    try { if (caidas != Janelas.Quedas) { caidas = Janelas.Quedas; vd = null; mudou = true; } if (vd == null) vd = Janelas.Areas(); js = Janelas.Ler(vd, mudou); icones = Areas.Icones(js, ids); Midia.Abertas = js; e.Cheia = cheia = Cheia.Agora; Opacidade.Aplicar(js, cheia); Janelas.Respeitar(js); CantosApps.Novas(js); } catch (Exception) { vd = null; }
                    e.Icones = icones; e.Janelas = js;
                    bool renovar = volta % 15 == 0; e.TemSom = Som(ref som, renovar || som == null && volta % 5 == 0, 0, ref vol, ref mudo); e.Vol = vol; e.Mudo = mudo; e.TemMic = Som(ref mic, renovar, 1, ref x, ref micMudo); e.MicMudo = micMudo;
                    SYSTEM_POWER_STATUS p;
                    if (Nat.GetSystemPowerStatus(out p)) { e.TemBateria = (p.BatteryFlag & 128) == 0 && p.BatteryLifePercent <= 100; e.Bateria = p.BatteryLifePercent; e.Carregando = p.ACLineStatus == 1; }
                    uint pid; uint th = Nat.GetWindowThreadProcessId(Nat.GetForegroundWindow(), out pid); int lang = (int)(Nat.GetKeyboardLayout(th).ToInt64() & 0xFFFF);
                    if (lang != 0) try { e.Idioma = CultureInfo.GetCultureInfo(lang).TwoLetterISOLanguageName.ToUpperInvariant(); } catch (Exception) { }
                    s.Length = 0; s.Append(e.Areas).Append('|').Append(e.Atual).Append('|').Append(Math.Round(e.Vol, 2)).Append(e.Mudo).Append(e.TemSom).Append(e.MicMudo).Append(e.TemMic).Append(e.Rede).Append(e.TemBateria).Append(e.Bateria).Append(e.Carregando).Append(e.Idioma).Append(marca).Append(e.Cheia);
                    foreach (Janela j in js) s.Append('|').Append(j.H.ToInt64()).Append(j.Ativa).Append(j.Aqui).Append(j.Titulo).Append(j.Chave);
                    foreach (BitmapSource q in icones) s.Append('|').Append(q == null ? 0 : q.GetHashCode());
                    string agora = s.ToString(); if (agora != antes) { antes = agora; Medidor.Mudancas++; aviso(e); } Medidor.SomaLeitura += cron.Elapsed.TotalMilliseconds;
                }
                catch (Exception ex) { Registro.Erro("vigia", ex); Thread.Sleep(2000); }
                volta++;
                int qual = WaitHandle.WaitAny(esperas, cheia ? 5000 : 3000); if (parar) break;
                mudou = qual != WaitHandle.WaitTimeout; if (mudou) Thread.Sleep(40); // junta varios avisos em uma leitura
                if (qual == 1 || qual == WaitHandle.WaitTimeout && volta < 3) k1.Armar(); if (qual == 2) k2.Armar();
            }
        }
    }

    public static class Registro
    {
        public static readonly string Pasta = AppDomain.CurrentDomain.BaseDirectory;
        // Tudo o que o programa anota fica junto, fora da pasta principal
        public static readonly string Diario = Preparar();
        static string Preparar()
        {
            string d = Path.Combine(Pasta, "registros"); try { Directory.CreateDirectory(d); foreach (string n in new[] { "erros.txt", "desempenho.txt", "papel.txt", "login.txt", "musica.txt", "quedas.txt", "atualizacao.txt", "compilacao.txt", "inicio.cache" }) { string v = Path.Combine(Pasta, n), p = Path.Combine(d, n); if (File.Exists(v) && !File.Exists(p)) try { File.Move(v, p); } catch (IOException) { } } return d; } catch (Exception) { return Pasta; }
        }
        static readonly HashSet<string> ja = new HashSet<string>();
        // Anotacoes curtas, uma por linha, para entender depois o que aconteceu
        public static void Nota(string arquivo, string t) { try { string a = Path.Combine(Diario, arquivo); FileInfo f = new FileInfo(a); if (f.Exists && f.Length > 20000) f.Delete(); File.AppendAllText(a, DateTime.Now.ToString("dd/MM HH:mm:ss") + "  " + t + "\r\n"); } catch (Exception) { } }
        public static void Erro(string onde, Exception e)
        {
            try
            {
                lock (ja)
                {
                    if (ja.Count > 300 || !ja.Add(onde + (e == null ? "" : e.Message))) return; string a = Path.Combine(Diario, "erros.txt"); FileInfo f = new FileInfo(a); if (f.Exists && f.Length > 400000) { File.Copy(a, a + ".antigo", true); f.Delete(); }
                    File.AppendAllText(Path.Combine(Diario, "erros.txt"), DateTime.Now + "  " + onde + "\r\n" + e + "\r\n\r\n");
                }
            }
            catch (Exception) { }
        }
    }
}
