// Tudo o que mantem a interface rapida quando o PC esta no limite de processador ou de memoria.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;

namespace BarraLateral
{
    public static class Fluidez
    {
        [StructLayout(LayoutKind.Sequential)] struct LUID { public uint a; public int b; }
        [StructLayout(LayoutKind.Sequential)] struct TOKEN { public uint n; public LUID l; public uint atr; }
        [StructLayout(LayoutKind.Sequential)] struct ENERGIA { public uint versao, controle, estado; }
        [StructLayout(LayoutKind.Sequential)] struct MEM { public uint tam, uso; public ulong total, livre, tp, lp, tv, lv, le; }
        [DllImport("advapi32.dll")] static extern bool OpenProcessToken(IntPtr p, uint a, out IntPtr t);
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern bool LookupPrivilegeValue(string s, string n, out LUID l);
        [DllImport("advapi32.dll")] static extern bool AdjustTokenPrivileges(IntPtr t, bool d, ref TOKEN n, int a, IntPtr b, IntPtr c);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetProcessWorkingSetSizeEx(IntPtr p, IntPtr min, IntPtr max, uint f);
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr p, int c, ref ENERGIA e, int t);
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out long parado, out long nucleo, out long usuario);
        [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx(ref MEM m);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] static extern bool SetThreadPriority(IntPtr t, int p);

        public static volatile bool Pressao; public static volatile int Cpu, Ram; public static int Contidos, Reservado; static volatile bool sair;
        // Trabalho demorado (indice, miniaturas) cede processador, disco e memoria para todo o resto
        public static void SegundoPlano() { try { SetThreadPriority(GetCurrentThread(), 0x10000); } catch (Exception) { } }

        public static void Inicio()
        {
            try { using (Process p = Process.GetCurrentProcess()) p.PriorityClass = ProcessPriorityClass.High; } catch (Exception e) { Registro.Erro("prioridade", e); } // os programas abertos pela barra continuam com prioridade normal
            try { ENERGIA e; e.versao = 1; e.controle = 1; e.estado = 0; using (Process p = Process.GetCurrentProcess()) SetProcessInformation(p.Handle, 4, ref e, 12); } catch (EntryPointNotFoundException) { }
            int a, b; ThreadPool.GetMinThreads(out a, out b); ThreadPool.SetMinThreads(Math.Max(a, 8), b);
        }
        // Reserva memoria de verdade: o Windows nao manda estas paginas para o disco, nem com a RAM cheia
        public static void Reservar()
        {
            try
            {
                using (Process p = Process.GetCurrentProcess())
                {
                    IntPtr t; if (OpenProcessToken(p.Handle, 0x28, out t)) { TOKEN k = new TOKEN(); k.n = 1; k.atr = 2; if (LookupPrivilegeValue(null, "SeIncreaseWorkingSetPrivilege", out k.l)) AdjustTokenPrivileges(t, false, ref k, 0, IntPtr.Zero, IntPtr.Zero); Nat.CloseHandle(t); }
                    MEM m = new MEM(); m.tam = 64; GlobalMemoryStatusEx(ref m); long mb = 1048576, min = Math.Max(60 * mb, Math.Min(110 * mb, p.PrivateMemorySize64 * 7 / 10)); if (m.total > 0) min = Math.Min(min, (long)(m.total / 25));
                    if (SetProcessWorkingSetSizeEx(p.Handle, new IntPtr(min), new IntPtr(min * 3), 1 | 8)) Reservado = (int)(min / mb); else Registro.Erro("reserva de memoria", new Win32Exception(Marshal.GetLastWin32Error()));
                }
            }
            catch (Exception e) { Registro.Erro("reserva de memoria", e); }
        }
        [StructLayout(LayoutKind.Sequential)] struct ULTIMO { public uint tam, quando; }
        [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref ULTIMO u); [DllImport("kernel32.dll")] static extern IntPtr GetProcessHeap(); [DllImport("kernel32.dll")] static extern UIntPtr HeapCompact(IntPtr h, uint f);
        [StructLayout(LayoutKind.Sequential)] struct HOR { public uint versao, flags; }
        [DllImport("kernel32.dll")] static extern bool HeapSetInformation(IntPtr h, int c, ref HOR i, IntPtr t); // devolve ao Windows o que as reservas internas guardam sem usar
        public static double Parado { get { ULTIMO u = new ULTIMO(); u.tam = 8; return GetLastInputInfo(ref u) ? unchecked((uint)Environment.TickCount - u.quando) / 1000.0 : 0; } }
        public const int TETO = 118; static long pisoMb; public static int MB;
        // Confere de tempos em tempos; so age se a memoria cresceu de verdade desde a ultima limpeza. Muito alta, ja solta o que da sem parar a tela, mesmo com a pessoa mexendo
        static void Conferir() { using (Process p = Process.GetCurrentProcess()) MB = (int)(p.PrivateMemorySize64 / 1048576); if (MB > TETO && MB > pisoMb + 5) { Recolher(); if (MB > TETO + 7) GC.Collect(2, GCCollectionMode.Forced, false); } }
         public static Action Soltos; public static int Recolhidas, PiorRecolha; static Timer recolhe; static DateTime pedida = DateTime.MaxValue; static DateTime ultima = DateTime.MinValue; static bool folga;
        // Antes de montar uma pagina das configuracoes: solta a anterior se a memoria ja esta alta, e pede a limpeza completa para quando a pessoa parar.
        // Passear por muitas paginas seguidas nao acumula
        static DateTime folgou = DateTime.MinValue; public static int Folgas;
        public static void Folgar()
        {
            try { using (Process p = Process.GetCurrentProcess()) MB = (int)(p.PrivateMemorySize64 / 1048576); if (MB <= TETO - 7 || (DateTime.Now - folgou).TotalSeconds < 3) return; folgou = DateTime.Now; Folgas++; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); Recolher(); } catch (InvalidOperationException) { }
        }
        // Algo grande acabou de fechar ou de ser trocado: devolve a memoria assim que a pessoa parar de mexer
        public static void Recolher() { lock (NUNCA) { if (recolhe == null) recolhe = new Timer(delegate { Tentar(); }); pedida = DateTime.Now; recolhe.Change((int)Math.Max(2500, 15000 - (DateTime.Now - ultima).TotalMilliseconds), -1); } }
        static void Tentar()
        {
            if (sair) return; if (Compasso.Ocupado || Eventos.Mexendo || Parado < 1.2 && (DateTime.Now - pedida).TotalSeconds < 45) { recolhe.Change(1500, -1); return; }
            try
            {
                Stopwatch t = Stopwatch.StartNew(); GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); HeapCompact(GetProcessHeap(), 0); try { HOR o; o.versao = 1; o.flags = 0; HeapSetInformation(IntPtr.Zero, 3, ref o, (IntPtr)8); } catch (EntryPointNotFoundException) { } ultima = DateTime.Now; Recolhidas++; PiorRecolha = Math.Max(PiorRecolha, (int)t.ElapsedMilliseconds); long mb; using (Process p = Process.GetCurrentProcess()) mb = p.PrivateMemorySize64 / 1048576;
                // passou do limite mesmo assim: solta tambem o que estava pronto para abrir mais rapido
                MB = (int)mb; pisoMb = mb; if (mb > TETO && !folga && Soltos != null) { folga = true; Dispatcher d = System.Windows.Application.Current == null ? null : System.Windows.Application.Current.Dispatcher; if (d != null) d.BeginInvoke(Soltos, DispatcherPriority.ApplicationIdle); recolhe.Change(3000, -1); } else folga = false; if (folga) pisoMb = 0;
            }
            catch (Exception e) { Registro.Erro("recolher memoria", e); }
        }
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        // "Mostrar a area de trabalho" minimiza tudo, ate um painel da barra que ainda esteja fechando. Minimizado, ele nunca mais apareceria.
        static IntPtr Firme(IntPtr h, int m, IntPtr w, IntPtr l, ref bool ok)
        {
            if (m == 0x112 && (w.ToInt64() & 0xFFF0) == 0xF020 && Fixa(h)) ok = true; else if (m == 5 && w.ToInt64() == 1 && Fixa(h)) Dispatcher.CurrentDispatcher.BeginInvoke(new Action(delegate { Erguer(h); }), DispatcherPriority.Send); return IntPtr.Zero;
        }
        static bool Fixa(IntPtr h) { return (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & Nat.TOOLWINDOW) != 0; }
        public static void Erguer(IntPtr h)
        {
            if (!NatJ.IsIconic(h)) return; HwndSource s = HwndSource.FromHwnd(h); System.Windows.Window j = s == null ? null : s.RootVisual as System.Windows.Window; bool vista = j != null && j.IsVisible; if (j != null) j.WindowState = System.Windows.WindowState.Normal; if (NatJ.IsIconic(h)) ShowWindow(h, 4); if (!vista) ShowWindow(h, 0);
        }
        // Janelas transparentes pequenas saem mais rapido desenhadas pelo processador: a placa de video obrigaria a copiar cada quadro de volta, e trava quando um jogo a ocupa
        public static void Janela(IntPtr h) { try { HwndSource s = HwndSource.FromHwnd(h); if (s == null) return; s.CompositionTarget.RenderMode = s.UsesPerPixelOpacity || !Tema.C.Placa ? RenderMode.SoftwareOnly : RenderMode.Default; s.RemoveHook(Firme); s.AddHook(Firme); if (Fixa(h)) Onze.Reto(h); } catch (Exception e) { Registro.Erro("modo de desenho", e); } }

        // So de existir uma janela desenhada pela placa, o driver dela ocupa uns 50 MB. Por isso ela so entra em cena com o explorador aberto, que e a janela grande
        static int naPlaca;
        public static void NaPlaca(System.Windows.Window w)
        {
            if (!Tema.C.Placa || w.AllowsTransparency) return; naPlaca++; System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.Default; w.Closed += delegate { if (--naPlaca == 0) System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly; };
        }
        // Compila todo o programa com antecedencia, para o primeiro clique em qualquer coisa ja ser rapido
        static bool preparado;
        public static void Preparar()
        {
            if (preparado) return; preparado = true;
            Thread t = new Thread(delegate()
            {
                Medidor.Fio("preparo"); Thread.Sleep(1500); int n = 0;
                foreach (Type k in Assembly.GetExecutingAssembly().GetTypes())
                {
                    if (sair) return; if (k.ContainsGenericParameters || k.IsInterface || !DePronto(k)) continue;
                    foreach (MethodBase m in k.GetMembers(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).ToMetodos()) { if (m.IsAbstract || m.ContainsGenericParameters || (m.Attributes & MethodAttributes.PinvokeImpl) != 0) continue; try { RuntimeHelpers.PrepareMethod(m.MethodHandle); } catch (Exception) { } if (++n % 40 == 0) Thread.Sleep(5); }
                }
            }); t.IsBackground = true; t.Priority = ThreadPriority.Lowest; t.Start();
        }
        // So o que abre com um clique. Configuracoes, explorador e o resto sao preparados quando usados, e nao ocupam memoria antes
        static readonly HashSet<string> PRONTOS = new HashSet<string> { "Painel", "Paineis", "Topo", "Previa", "Alternar", "Cortina", "Voo", "Compasso", "MenuModerno", "Movedor", "Encaixe", "Anim", "Botao", "Ui", "Mola", "Bezier", "Barra", "Teclado", "Arrasto", "Frente", "Janelas", "Regua", "Anel" };
        static bool DePronto(Type k) { while (k.DeclaringType != null) k = k.DeclaringType; return PRONTOS.Contains(k.Name); }
        static IEnumerable<MethodBase> ToMetodos(this MemberInfo[] l) { foreach (MemberInfo m in l) { MethodBase b = m as MethodBase; if (b != null && !(b is ConstructorInfo && b.IsStatic)) yield return b; } }

        // Executa uma lista de tarefas, uma por vez, so quando a tela esta parada
        public static void Aquecer(Dispatcher d, params Action[] passos) { int i = 0; Action um = null; um = delegate { if (i >= passos.Length || sair) return; Action a = passos[i++]; try { a(); } catch (Exception e) { Registro.Erro("aquecimento", e); } d.BeginInvoke(um, DispatcherPriority.ApplicationIdle); }; d.BeginInvoke(um, DispatcherPriority.ApplicationIdle); }

        // ---------- Protecao: quando um programa em segundo plano toma o processador, ele cede a vez ----------
        static readonly HashSet<string> NUNCA = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "dwm", "explorer", "audiodg", "csrss", "winlogon", "lsass", "services", "svchost", "System", "Idle", "smss", "wininit", "fontdrvhost", "sihost", "ctfmon", "BarraLateral", "CelestiaBar", "SearchHost", "ShellHost", "Discord", "obs64", "obs32", "Spotify", "taskmgr", "TextInputHost", "ShellExperienceHost", "StartMenuExperienceHost", "wallpaper32", "wallpaper64", "webwallpaper32", "webwallpaper64", "Lively", "livelywpf", "Rainmeter" }; // com menos prioridade, um papel de parede animado engasga na frente da pessoa
        class Contido { public ProcessPriorityClass Era; public DateTime Nasceu; public string Nome; }
        static readonly Dictionary<int, Contido> contidos = new Dictionary<int, Contido>(); static Thread vigia;
        public static void Proteger()
        {
            if (vigia != null) return; vigia = new Thread(delegate()
            {
                Medidor.Fio("protecao"); long p0, n0, u0, p1, n1, u1; GetSystemTimes(out p0, out n0, out u0); int alta = 0, baixa = 0, giro = 0;
                while (!sair)
                {
                    if (acabou.WaitOne(2000)) break; if (++giro % 10 == 0) try { Conferir(); } catch (Exception) { }
                    try
                    {
                        GetSystemTimes(out p1, out n1, out u1); double tudo = n1 - n0 + u1 - u0, livre = p1 - p0; p0 = p1; n0 = n1; u0 = u1; Cpu = tudo <= 0 ? 0 : (int)(100 - livre * 100 / tudo); MEM m = new MEM(); m.tam = 64; if (GlobalMemoryStatusEx(ref m)) Ram = (int)m.uso;
                        if (Cpu >= 88) { alta++; baixa = 0; } else { alta = 0; if (Cpu < 70) baixa++; } Pressao = Cpu >= 90 || Ram >= 94;
                        if (Tema.C.Protecao && alta >= 2) Conter(); if (contidos.Count > 0) Devolver(baixa >= 3 || !Tema.C.Protecao);
                    }
                    catch (Exception e) { Registro.Erro("protecao", e); }
                }
                Devolver(true);
            }); vigia.IsBackground = true; vigia.Priority = ThreadPriority.AboveNormal; vigia.Start();
        }
        static int DaFrente() { uint pid; Nat.GetWindowThreadProcessId(Nat.GetForegroundWindow(), out pid); return (int)pid; }
        static void Conter()
        {
            int sessao = Process.GetCurrentProcess().SessionId; Dictionary<int, double> antes = new Dictionary<int, double>(); foreach (Process p in Process.GetProcesses()) using (p) try { if (p.SessionId == sessao && !NUNCA.Contains(p.ProcessName)) antes[p.Id] = p.TotalProcessorTime.TotalMilliseconds; } catch (Exception) { }
            Stopwatch s = Stopwatch.StartNew(); Thread.Sleep(700); double cem = s.Elapsed.TotalMilliseconds * Environment.ProcessorCount; int frente = DaFrente(); string nf = ""; try { using (Process f = Process.GetProcessById(frente)) nf = f.ProcessName; } catch (Exception) { }
            foreach (KeyValuePair<int, double> k in antes)
            {
                if (k.Key == frente || contidos.ContainsKey(k.Key)) continue; try { using (Process p = Process.GetProcessById(k.Key)) { if (p.ProcessName == nf || (p.TotalProcessorTime.TotalMilliseconds - k.Value) / cem < .08) continue; ProcessPriorityClass era = p.PriorityClass; if (era != ProcessPriorityClass.Normal && era != ProcessPriorityClass.AboveNormal) continue; Contido c = new Contido(); c.Era = era; c.Nasceu = p.StartTime; c.Nome = p.ProcessName; p.PriorityClass = ProcessPriorityClass.BelowNormal; contidos[k.Key] = c; Contidos++; } } catch (Exception) { } // sem permissao: fica como esta
            }
        }
        static void Devolver(bool todos)
        {
            int frente = DaFrente(); foreach (int id in new List<int>(contidos.Keys)) { if (!todos && id != frente) continue; Contido c = contidos[id]; contidos.Remove(id); try { using (Process p = Process.GetProcessById(id)) if (p.StartTime == c.Nasceu && p.PriorityClass == ProcessPriorityClass.BelowNormal) p.PriorityClass = c.Era; } catch (Exception) { } }
        }
        static readonly ManualResetEvent acabou = new ManualResetEvent(false); public static void Fim() { sair = true; acabou.Set(); Thread t = vigia; if (t != null) t.Join(1500); }
    }
}
