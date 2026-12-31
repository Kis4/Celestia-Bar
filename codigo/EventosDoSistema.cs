// Tudo o que deixa a barra leve: avisos do Windows em vez de verificacao constante, medidor e janelas nativas.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Media;

namespace BarraLateral
{
    // O Windows avisa quando algo muda; enquanto nada muda, a barra dorme.
    public static class Eventos
    {
        delegate void Proc(IntPtr hook, uint ev, IntPtr h, int obj, int filho, uint th, uint t);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Proc p, uint pid, uint th, uint f);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        static Proc guarda; static readonly List<IntPtr> ganchos = new List<IntPtr>();
        public static readonly AutoResetEvent Vigia = new AutoResetEvent(false), Mosaico = new AutoResetEvent(false);
        public static IntPtr Arrastando, Solta; // janela que o usuario esta movendo, e a que acabou de soltar

        [DllImport("user32.dll")] static extern int GetMessage(out MSGE m, IntPtr h, uint a, uint b);
        [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [StructLayout(LayoutKind.Sequential)] struct MSGE { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        static uint fio;
        // Os avisos do Windows chegam num fio so deles: a tela da barra nunca acorda por causa de outro programa
        public static void Ligar()
        {
            guarda = delegate(IntPtr k, uint ev, IntPtr h, int obj, int filho, uint th, uint t)
            {
                if (obj != 0) return;
                if (ev == 0xA) Arrastando = h; else if (ev == 0xB) { Solta = h; Arrastando = IntPtr.Zero; }
                if (ev == 3) { MenuDesk.Frente(h); Widgets.Frente(h); }
                Cheia.Avisar(); CantosApps.Avisar(); Medidor.Avisos++; Vigia.Set(); Mosaico.Set();
            };
            Thread f = new Thread(delegate()
            {
                Medidor.Fio("avisos"); fio = GetCurrentThreadId();
                // frente, mover/redimensionar, minimizar, troca de area de trabalho
                foreach (uint[] g in new[] { new uint[] { 3, 3 }, new uint[] { 0xA, 0xB }, new uint[] { 0x16, 0x17 }, new uint[] { 0x8017, 0x8018 } }) ganchos.Add(SetWinEventHook(g[0], g[1], IntPtr.Zero, guarda, 0, 0, 2));
                MSGE m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { } foreach (IntPtr g in ganchos) UnhookWinEvent(g); ganchos.Clear();
            }); f.IsBackground = true; f.Start();
        }
        // Enquanto uma janela esta sendo arrastada a barra nao faz nada, para nao atrapalhar o movimento
        public static bool Mexendo { get { if (Arrastando == IntPtr.Zero) return false; if ((NatJ.GetAsyncKeyState(1) & 0x8000) != 0 || (NatJ.GetAsyncKeyState(2) & 0x8000) != 0) return true; Arrastando = IntPtr.Zero; return false; } }
        public static void Desligar() { if (fio != 0) PostThreadMessage(fio, 0x12, IntPtr.Zero, IntPtr.Zero); fio = 0; Acordar(); }
        public static void Acordar() { Vigia.Set(); Mosaico.Set(); }
    }

    // Avisa quando uma chave do registro muda (areas de trabalho virtuais)
    public class ChaveViva
    {
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegOpenKeyEx(IntPtr raiz, string sub, int o, int acesso, out IntPtr k);
        [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(IntPtr k, bool sub, int filtro, IntPtr ev, bool assincrono);
        readonly string nome; IntPtr k; public readonly AutoResetEvent Ev = new AutoResetEvent(false);
        public ChaveViva(string n) { nome = n; }
        public void Armar()
        {
            if (k == IntPtr.Zero && RegOpenKeyEx(new IntPtr(unchecked((int)0x80000001)), nome, 0, 0x10, out k) != 0) { k = IntPtr.Zero; return; }
            RegNotifyChangeKeyValue(k, true, 5, Ev.SafeWaitHandle.DangerousGetHandle(), true);
        }
    }

    // Grava desempenho.txt poucas vezes depois de abrir, para dar para achar lentidao sem adivinhar.
    public static class Medidor
    {
        public static int Avisos, Leituras, Mudancas, Posicoes, TelaCheia, BarraVoltou, Papel, Paineis, Quadros, Iniciar, Fotos, Adiados, Cantos, CantosPresos, Mortos, Puxadas; public static double SomaLeitura; public static double PiorQuadro, SomaQuadros;
        static readonly DateTime inicio = DateTime.Now; static double cpuAntes, segAntes; static Timer relogio; static int vez;
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr a, IntPtr b);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        static readonly Dictionary<int, string> fios = new Dictionary<int, string>();
        // Cada parte da barra diz o nome do seu fio, para o relatorio mostrar quem gasta o que
        public static void Fio(string nome) { lock (fios) fios[(int)GetCurrentThreadId()] = nome; }
// Recolhe a sobra sem parar a tela. A memoria em uso fica na RAM de proposito: mandar para o disco deixava tudo lento na volta.
        public static void Aliviar() { Fluidez.Recolher(); }
        public static void Encolher() { try { GC.Collect(); using (Process p = Process.GetCurrentProcess()) SetProcessWorkingSetSize(p.Handle, new IntPtr(-1), new IntPtr(-1)); } catch (Exception) { } } // so para o processo da guarda
        // Do clique ao primeiro quadro na tela
        static readonly Stopwatch pedido = new Stopwatch(); static int aberturas; static double somaAb, piorAb; public static string UltimaAb = "";
        public static void Pediu(string o) { UltimaAb = o; pedido.Restart(); }
        public static void Apareceu() { if (!pedido.IsRunning) return; pedido.Stop(); double t = pedido.Elapsed.TotalMilliseconds; aberturas++; somaAb += t; if (t > piorAb) { piorAb = t; piorNome = UltimaAb; } } static string piorNome = "";
        static readonly Dictionary<string, double[]> quadros = new Dictionary<string, double[]>();
        public static void Quadro(string nome, double ms) { lock (quadros) { double[] q; if (!quadros.TryGetValue(nome, out q)) quadros[nome] = q = new double[4]; q[0]++; q[1] += ms; q[2] = Math.Max(q[2], ms); if (ms > 25) q[3]++; Quadros++; SomaQuadros += ms; PiorQuadro = Math.Max(PiorQuadro, ms); } }
        // Quanto cada trabalho segurou o fio da tela
        static readonly Dictionary<string, double[]> obras = new Dictionary<string, double[]>();
        public static void Obra(string nome, Action a) { Stopwatch s = Stopwatch.StartNew(); try { a(); } finally { Obra(nome, s.Elapsed.TotalMilliseconds); } }
        public static void Obra(string nome, double ms) { lock (obras) { double[] q; if (!obras.TryGetValue(nome, out q)) obras[nome] = q = new double[3]; q[0]++; q[1] += ms; q[2] = Math.Max(q[2], ms); } }
        // Todo trabalho que segura o fio da tela por mais de 30 ms: e nesse intervalo que um clique parece nao responder
        static readonly List<string> travadas = new List<string>(); static int nTravadas; static double somaTravadas, ocupado; static readonly Stopwatch desde = Stopwatch.StartNew(); public static void Trecho(string n, Action a) { double i = desde.Elapsed.TotalMilliseconds; a(); double ms = desde.Elapsed.TotalMilliseconds - i; lock (travadas) travadas.Add((i / 1000).ToString("0.0") + " s: " + ms.ToString("0") + " ms " + n); } static readonly Stack<double> dentro = new Stack<double>(); static FieldInfo metodo;
        public static void Olhar(System.Windows.Threading.Dispatcher d)
        {
            metodo = typeof(System.Windows.Threading.DispatcherOperation).GetField("_method", BindingFlags.Instance | BindingFlags.NonPublic);
            d.Hooks.OperationStarted += delegate { dentro.Push(desde.Elapsed.TotalMilliseconds); };
            d.Hooks.OperationCompleted += delegate(object o, System.Windows.Threading.DispatcherHookEventArgs e)
            {
                if (dentro.Count == 0) return; double ini = dentro.Pop(), ms = desde.Elapsed.TotalMilliseconds - ini; if (dentro.Count == 0) ocupado += ms; if (ms < 30) return; string n = "?"; try { Delegate q = metodo == null ? null : metodo.GetValue(e.Operation) as Delegate; if (q != null) { n = (q.Method.DeclaringType == null ? "" : q.Method.DeclaringType.Name + ".") + q.Method.Name; System.Windows.Threading.DispatcherTimer t = q.Target as System.Windows.Threading.DispatcherTimer; if (t != null) { FieldInfo k = typeof(System.Windows.Threading.DispatcherTimer).GetField("Tick", BindingFlags.Instance | BindingFlags.NonPublic); Delegate z = k == null ? null : k.GetValue(t) as Delegate; if (z != null) n += " > " + z.Method.DeclaringType.Name + "." + z.Method.Name; } } } catch (Exception) { }
                nTravadas++; somaTravadas += ms; lock (travadas) if (travadas.Count < 60) travadas.Add((ini / 1000).ToString("0.0") + " s: " + ms.ToString("0") + " ms " + n);
            };
        }
        public static void Ligar()
        {
            int nivel = RenderCapability.Tier >> 16;
            relogio = new Timer(delegate { vez++; Aliviar(); Gravar(nivel); relogio.Change(vez == 1 ? 40000 : vez == 2 ? 120000 : 600000, -1); }, null, 20000, -1);
        }
        public static void Final() { Gravar(RenderCapability.Tier >> 16); }
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d); [DllImport("gdi32.dll")] static extern int GetDeviceCaps(IntPtr d, int i);
        public static int Hz() { IntPtr d = GetDC(IntPtr.Zero); int v = GetDeviceCaps(d, 116); ReleaseDC(IntPtr.Zero, d); return v; }
        static string memoria = "";
        static void Gravar(int nivel)
        {
            try
            {
                using (Process p = Process.GetCurrentProcess())
                {
                    double s = (DateTime.Now - inicio).TotalSeconds; StringBuilder b = new StringBuilder(); MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); Nat.GetMonitorInfo(Nat.MonitorFromWindow(IntPtr.Zero, 1), ref mi);
                    b.AppendLine("Medido " + Math.Round(s) + " s depois de abrir (" + DateTime.Now + ")");
                    b.AppendLine("CPU media: " + (p.TotalProcessorTime.TotalSeconds / s * 100).ToString("0.00") + "% de um nucleo; nucleos: " + Environment.ProcessorCount);
                    double cpu = p.TotalProcessorTime.TotalSeconds; if (segAntes > 0) b.AppendLine("CPU nos ultimos " + Math.Round(s - segAntes) + " s: " + ((cpu - cpuAntes) / (s - segAntes) * 100).ToString("0.00") + "% de um nucleo"); cpuAntes = cpu; segAntes = s;
                    b.AppendLine("Memoria: " + p.PrivateMemorySize64 / 1048576 + " MB privada, " + p.WorkingSet64 / 1048576 + " MB em uso");
                    if (memoria.Length < 400) memoria += (memoria == "" ? "" : ", ") + Math.Round(s / 60) + " min " + p.PrivateMemorySize64 / 1048576; b.AppendLine("Memoria ao longo do tempo (MB): " + memoria);
                    b.AppendLine("Nivel de video (0 a 2): " + nivel + "; tela: " + (mi.rcMonitor.Right - mi.rcMonitor.Left) + "x" + (mi.rcMonitor.Bottom - mi.rcMonitor.Top) + " a " + Hz() + " Hz; area livre " + (mi.rcWork.Right - mi.rcWork.Left) + "x" + (mi.rcWork.Bottom - mi.rcWork.Top) + ", barra " + Janelas.Ocupa + "; Windows " + Environment.OSVersion.Version);
                    b.AppendLine("Avisos " + Avisos + ", leituras " + Leituras + ", mudancas " + Mudancas + ", posicionamentos " + Posicoes + ", tela cheia " + TelaCheia + ", barra do Windows voltou " + BarraVoltou + ", papel refeito " + Papel + ", Iniciar antigo fechado " + Iniciar + ", programas encerrados " + Mortos + ", maximizadas corrigidas " + Puxadas);
                    b.AppendLine("Ritmo do monitor " + Batida.Ms.ToString("0.0") + " ms; Windows voltou cedo " + Batida.Cedo + " de " + Batida.Total); b.AppendLine("Paineis abertos " + Paineis + "; media por quadro " + (Quadros > 0 ? SomaQuadros / Quadros : 0).ToString("0.0") + " ms; pior quadro " + PiorQuadro.ToString("0.0") + " ms");
                    b.AppendLine("Do clique ao primeiro quadro: media " + (aberturas > 0 ? somaAb / aberturas : 0).ToString("0") + " ms, pior " + piorAb.ToString("0") + " ms (" + piorNome + "); memoria recolhida " + Fluidez.Recolhidas + " vezes (pior " + Fluidez.PiorRecolha + " ms), reservada " + Fluidez.Reservado + " MB; processador agora " + Fluidez.Cpu + "%, RAM " + Fluidez.Ram + "%; programas contidos " + Fluidez.Contidos + "; janelas animadas " + AnimJanelas.Feitas);
                    lock (quadros) foreach (KeyValuePair<string, double[]> z in quadros) b.AppendLine("  quadros de " + z.Key + ": media " + (z.Value[1] / z.Value[0]).ToString("0.0") + " ms, pior " + z.Value[2].ToString("0") + " ms, atrasados " + z.Value[3] + " de " + z.Value[0]);
                    lock (obras) foreach (KeyValuePair<string, double[]> z in obras) b.AppendLine("  fio da tela, " + z.Key + ": " + z.Value[0] + " vezes, media " + (z.Value[1] / z.Value[0]).ToString("0") + " ms, pior " + z.Value[2].ToString("0") + " ms");
                    b.AppendLine("Fio da tela ocupado " + (ocupado / 1000).ToString("0.0") + " s; travadas acima de 30 ms: " + nTravadas + ", somando " + (somaTravadas / 1000).ToString("0.0") + " s"); lock (travadas) foreach (string z in travadas) b.AppendLine("  aos " + z); b.AppendLine("Leitura media " + (Leituras > 0 ? SomaLeitura / Leituras : 0).ToString("0.0") + " ms; cantos pintados " + Cantos + " (presos atras da janela: " + CantosPresos + ")" + ", pedacos lidos da tela " + Fotos + "; trabalho adiado por arrasto " + Adiados + "; ultimo comando de musica: " + Controle.Ultimo); b.AppendLine("Ultimo som analisado: " + Midia.Diario);
                    List<KeyValuePair<double, string>> f = new List<KeyValuePair<double, string>>(); lock (fios) foreach (ProcessThread t in p.Threads) try { string n; f.Add(new KeyValuePair<double, string>(t.TotalProcessorTime.TotalSeconds, fios.TryGetValue(t.Id, out n) ? n : "sistema")); } catch (Exception) { }
                    f.Sort(delegate(KeyValuePair<double, string> x, KeyValuePair<double, string> y) { return y.Key.CompareTo(x.Key); }); for (int i = 0; i < Math.Min(9, f.Count); i++) b.AppendLine("  " + f[i].Value + ": " + f[i].Key.ToString("0.0") + " s");
                    b.AppendLine("Servico de midia do Windows: " + (Midia.Falta ? "sem resposta" : "ok ou ainda nao usado") + ", inicio " + Midia.Servico());
                    File.WriteAllText(Path.Combine(Registro.Diario, "desempenho.txt"), b.ToString());
                }
            }
            catch (Exception) { }
        }
    }

    // Quatro janelinhas nativas com uma imagem parada: nao gastam nada depois de desenhadas.
    public static class Cantos
    {
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte op, flags, alfa, fmt; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateWindowEx(int ex, string cls, string nome, int est, int x, int y, int w, int h, IntPtr pai, IntPtr menu, IntPtr inst, IntPtr p);
        [DllImport("user32.dll")] static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcTela, ref POINT pos, ref SIZE tam, IntPtr dc, ref POINT src, int cor, ref BLEND b, int f);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int c);
        static readonly IntPtr[] js = new IntPtr[4]; static string feito = "";

        static byte alfaC = 255;
        public static void Por(RECT a, int r, Color c, bool ver, int opac)
        {
            string chave = ver ? a.Left + "," + a.Top + "," + a.Right + "," + a.Bottom + "," + r + c + opac : ""; alfaC = (byte)(opac * 255 / 100); if (chave == feito) return; feito = chave;
            for (int i = 0; i < 4; i++)
            {
                if (!ver || r < 1) { if (js[i] != IntPtr.Zero) ShowWindow(js[i], 0); continue; }
                POINT p; p.X = i % 2 == 0 ? a.Left : a.Right - r; p.Y = i < 2 ? a.Top : a.Bottom - r;
                if (js[i] == IntPtr.Zero) js[i] = CreateWindowEx(0x80000 | 0x20 | 0x80 | 0x08000000 | 0x8, "Static", "", unchecked((int)0x80000000), p.X, p.Y, r, r, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
                Desenhar(js[i], i, r, c, p); ShowWindow(js[i], 8);
            }
        }
        static void Desenhar(IntPtr h, int i, int r, Color c, POINT pos)
        {
            byte[] px = new byte[r * r * 4]; double cx = i % 2 == 0 ? r : 0, cy = i < 2 ? r : 0;
            for (int y = 0; y < r; y++) for (int x = 0; x < r; x++)
                {
                    double d = Math.Sqrt((x + .5 - cx) * (x + .5 - cx) + (y + .5 - cy) * (y + .5 - cy)), k = Math.Max(0, Math.Min(1, d - r + .5)); int o = (y * r + x) * 4;
                    px[o] = (byte)(c.B * k); px[o + 1] = (byte)(c.G * k); px[o + 2] = (byte)(c.R * k); px[o + 3] = (byte)(255 * k);
                }
            using (Tela t = new Tela(r, r))
            {
                Marshal.Copy(px, 0, t.Bits, px.Length); SIZE s; s.cx = r; s.cy = r; POINT z = new POINT(); BLEND b; b.op = 0; b.flags = 0; b.alfa = alfaC; b.fmt = 1; UpdateLayeredWindow(h, IntPtr.Zero, ref pos, ref s, t.Dc, ref z, 0, ref b, 2);
            }
        }
        public static void Fechar() { for (int i = 0; i < 4; i++) if (js[i] != IntPtr.Zero) { DestroyWindow(js[i]); js[i] = IntPtr.Zero; } feito = ""; }
    }

    // Imagem em memoria que o Windows copia direto para a tela
    public class Tela : IDisposable
    {
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern IntPtr CreateDIBSection(IntPtr dc, ref BITMAPINFOHEADER bi, uint uso, out IntPtr bits, IntPtr sec, uint of);
        public readonly IntPtr Dc, Bits; readonly IntPtr bmp, velho; public readonly int W, H;
        public Tela(int w, int h)
        {
            W = w; H = h; BITMAPINFOHEADER bi = new BITMAPINFOHEADER(); bi.biSize = 40; bi.biWidth = w; bi.biHeight = -h; bi.biPlanes = 1; bi.biBitCount = 32;
            Dc = CreateCompatibleDC(IntPtr.Zero); IntPtr b; bmp = CreateDIBSection(Dc, ref bi, 0, out b, IntPtr.Zero, 0); Bits = b; velho = SelectObject(Dc, bmp);
        }
        public void Dispose() { SelectObject(Dc, velho); Nat.DeleteObject(bmp); DeleteDC(Dc); }
    }
}
