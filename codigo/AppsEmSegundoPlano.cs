// A setinha dos aplicativos em segundo plano: le os icones que o explorer guarda na bandeja e repassa os cliques para os programas.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BarraLateral
{
    public class IconeFundo { public IntPtr H; public uint Id, Aviso, Versao; public ImageSource Imagem; public string Nome, Exe; public bool Escondido; public string Chave; public IntPtr Barra, Dados, Desenho; public int Indice; }

    public static class SegundoPlano
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string c, string t);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr p, IntPtr d, string c, string t);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint pid);
        [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr p, IntPtr a, IntPtr t, uint tipo, uint prot);
        [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr p, IntPtr a, IntPtr t, uint tipo);
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr p, IntPtr a, byte[] b, IntPtr t, out IntPtr lidos);

        // Volume, rede, bateria e central de acoes ja tem lugar proprio na barra
        static readonly string[] DOSISTEMA = { "7820ae73", "7820ae74", "7820ae75", "7820ae76" };

        // O Windows 11 novo desenha a bandeja de outro jeito, e ninguem de fora consegue ler os icones dela
        public static bool Legivel { get { IntPtr t = FindWindowEx(FindWindow("Shell_TrayWnd", null), IntPtr.Zero, "TrayNotifyWnd", null); return FindWindow("NotifyIconOverflowWindow", null) != IntPtr.Zero || t != IntPtr.Zero && FindWindowEx(t, IntPtr.Zero, "SysPager", null) != IntPtr.Zero; } }
        static bool inteira; // false: o explorer demorou a responder no meio da leitura
        // null: este Windows guarda a bandeja de outro jeito (Windows 11 novo)
        public static List<IconeFundo> Ler(out bool completa)
        {
            IntPtr fora = FindWindowEx(FindWindow("NotifyIconOverflowWindow", null), IntPtr.Zero, "ToolbarWindow32", null), t = FindWindowEx(FindWindow("Shell_TrayWnd", null), IntPtr.Zero, "TrayNotifyWnd", null), pager = t == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(t, IntPtr.Zero, "SysPager", null), dentro = pager == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(pager, IntPtr.Zero, "ToolbarWindow32", null);
            if (FindWindow("NotifyIconOverflowWindow", null) == IntPtr.Zero) fora = IntPtr.Zero; completa = true; if (fora == IntPtr.Zero && dentro == IntPtr.Zero) return null; List<IconeFundo> l = new List<IconeFundo>(); inteira = true; Juntar(dentro, false, l); Juntar(fora, true, l); completa = inteira; Dictionary<string, int> n = new Dictionary<string, int>(); foreach (IconeFundo x in l) { int k; n.TryGetValue(x.Chave, out k); n[x.Chave] = ++k; if (k > 1) x.Chave += "#" + k; } return l;
        }
        static void Juntar(IntPtr barra, bool escondido, List<IconeFundo> l)
        {
            if (barra == IntPtr.Zero) return; uint pid; Nat.GetWindowThreadProcessId(barra, out pid); IntPtr n, r; if (SendMessageTimeout(barra, 0x418, IntPtr.Zero, IntPtr.Zero, 2, 300, out n) == IntPtr.Zero) { inteira = false; return; } if (n.ToInt64() < 1) return;
            IntPtr p = Nat.OpenProcess(0x38, false, pid); if (p == IntPtr.Zero) return; IntPtr m = VirtualAllocEx(p, IntPtr.Zero, new IntPtr(64), 0x3000, 4);
            try
            {
                byte[] b = new byte[32], d = new byte[1108]; IntPtr q; if (m == IntPtr.Zero) return;
                for (int i = 0; i < Math.Min(n.ToInt64(), 200); i++)
                {
                    if (SendMessageTimeout(barra, 0x417, new IntPtr(i), m, 2, 300, out r) == IntPtr.Zero) { inteira = false; return; } if (r == IntPtr.Zero || !ReadProcessMemory(p, m, b, new IntPtr(32), out q)) continue;
                    if ((b[8] & 8) != 0) continue; if (!ReadProcessMemory(p, new IntPtr(BitConverter.ToInt64(b, 16)), d, new IntPtr(d.Length), out q)) continue;
                    IconeFundo x = new IconeFundo(); x.H = new IntPtr(BitConverter.ToInt64(d, 0)); x.Id = BitConverter.ToUInt32(d, 8); x.Aviso = BitConverter.ToUInt32(d, 12); x.Versao = BitConverter.ToUInt32(d, 20); x.Escondido = escondido; if (!NatJ.IsWindow(x.H)) continue; // o programa ja fechou
                    if (Array.IndexOf(DOSISTEMA, BitConverter.ToUInt32(d, 1092).ToString("x8")) >= 0) continue;
                    x.Nome = Texto(d, 568, 520).Trim(); uint dele; Nat.GetWindowThreadProcessId(x.H, out dele); x.Exe = Janelas.CaminhoExe(dele); if (x.Nome == "" && x.Exe != null) x.Nome = System.IO.Path.GetFileNameWithoutExtension(x.Exe);
                    // Pelo nome do programa, e nao pela pasta: o Discord e outros mudam de pasta a cada atualizacao
                    byte[] g = new byte[16]; Array.Copy(d, 1092, g, 0, 16); Guid id = new Guid(g); x.Chave = (x.Exe == null ? "?" + x.Nome : System.IO.Path.GetFileName(x.Exe).ToLowerInvariant()) + (x.Exe != null && x.Exe.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase) ? "|" + id.ToString("N") : "");
                    x.Barra = barra; x.Indice = i; x.Dados = new IntPtr(BitConverter.ToInt64(b, 16)); x.Desenho = new IntPtr(BitConverter.ToInt64(d, 24)); x.Imagem = Desenhar(x.Desenho); l.Add(x);
                }
            }
            finally { if (m != IntPtr.Zero) VirtualFreeEx(p, m, IntPtr.Zero, 0x8000); Nat.CloseHandle(p); }
        }
        static ImageSource Desenhar(IntPtr ic) { if (ic == IntPtr.Zero) return null; try { ImageSource i = Imaging.CreateBitmapSourceFromHIcon(ic, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); i.Freeze(); return i; } catch (Exception) { return null; } }
        // Olha de novo um icone ja conhecido, direto na memoria do explorer, sem incomodar ninguem. 0 igual, 1 mudou, -1 nao esta mais ali
        static int Reler(IntPtr p, IconeFundo x, byte[] d)
        {
            IntPtr q; if (!ReadProcessMemory(p, x.Dados, d, new IntPtr(d.Length), out q) || BitConverter.ToInt64(d, 0) != x.H.ToInt64() || BitConverter.ToUInt32(d, 8) != x.Id || !NatJ.IsWindow(x.H)) return -1; int r = 0; x.Aviso = BitConverter.ToUInt32(d, 12); x.Versao = BitConverter.ToUInt32(d, 20);
            IntPtr ic = new IntPtr(BitConverter.ToInt64(d, 24)); if (ic != x.Desenho) { ImageSource i = Desenhar(ic); x.Desenho = ic; if (i != null) { x.Imagem = i; r = 1; } } string t = Texto(d, 568, 520).Trim(); if (t != "" && t != x.Nome) { x.Nome = t; r = 1; } return r;
        }
        static int Quantos(IntPtr barra) { IntPtr n; return barra == IntPtr.Zero || SendMessageTimeout(barra, 0x418, IntPtr.Zero, IntPtr.Zero, 2, 200, out n) == IntPtr.Zero ? -1 : (int)n.ToInt64(); }
        // Em que icone da bandeja do Windows o mouse esta
        public static IconeFundo NoPonto(IntPtr barra, POINT p)
        {
            bool c; List<IconeFundo> l = Ler(out c); if (l == null) return null; uint pid; Nat.GetWindowThreadProcessId(barra, out pid); IntPtr h = Nat.OpenProcess(0x38, false, pid); if (h == IntPtr.Zero) return null; IntPtr m = VirtualAllocEx(h, IntPtr.Zero, new IntPtr(64), 0x3000, 4);
            try { RECT o; byte[] b = new byte[16]; IntPtr r, q; if (m == IntPtr.Zero || !NatJ.GetWindowRect(barra, out o)) return null; int x = p.X - o.Left, y = p.Y - o.Top; foreach (IconeFundo z in l) if (z.Barra == barra && SendMessageTimeout(barra, 0x41D, new IntPtr(z.Indice), m, 2, 200, out r) != IntPtr.Zero && r != IntPtr.Zero && ReadProcessMemory(h, m, b, new IntPtr(16), out q) && x >= BitConverter.ToInt32(b, 0) && y >= BitConverter.ToInt32(b, 4) && x < BitConverter.ToInt32(b, 8) && y < BitConverter.ToInt32(b, 12)) return z; return null; }
            finally { if (m != IntPtr.Zero) VirtualFreeEx(h, m, IntPtr.Zero, 0x8000); Nat.CloseHandle(h); }
        }
        static string Texto(byte[] d, int de, int tam) { string s = Encoding.Unicode.GetString(d, de, tam); int f = s.IndexOf('\0'); return f < 0 ? s : s.Substring(0, f); }

        // O programa recebe o mesmo aviso que receberia da bandeja do Windows. false: ele roda como administrador e o Windows nao entrega o recado
        static bool Avisar(IconeFundo x, params uint[] ms)
        {
            uint pid; Nat.GetWindowThreadProcessId(x.H, out pid); AllowSetForegroundWindow(pid); POINT c; NatJ.GetCursorPos(out c); bool foi = true;
            foreach (uint m in ms) foi &= x.Versao >= 4 ? NatJ.PostMessage(x.H, x.Aviso, new IntPtr((c.Y & 0xFFFF) << 16 | c.X & 0xFFFF), new IntPtr(unchecked((int)(x.Id << 16 | m)))) : NatJ.PostMessage(x.H, x.Aviso, new IntPtr(unchecked((int)x.Id)), new IntPtr((int)m)); return foi || !NatJ.IsWindow(x.H);
        }
        public static bool Esquerdo(IconeFundo x, bool dois) { if (dois) return Avisar(x, 0x203, 0x202); return x.Versao >= 3 ? Avisar(x, 0x200, 0x201, 0x202, 0x400) : Avisar(x, 0x200, 0x201, 0x202); }
        public static void Passar(IconeFundo x) { Avisar(x, 0x200); } // o mouse esta em cima: alguns programas mostram uma janelinha propria
        public static bool Direito(IconeFundo x) { return x.Versao >= 3 ? Avisar(x, 0x200, 0x204, 0x205, 0x7B) : Avisar(x, 0x200, 0x204, 0x205); }

        // ---------- Ao vivo ----------
        // Um fio so olha os icones, e apenas enquanto alguem os mostra. Com um jogo em tela cheia ou a tela de login, ele espera
        static readonly Dictionary<object, Action<List<IconeFundo>>> ouvintes = new Dictionary<object, Action<List<IconeFundo>>>(); static readonly AutoResetEvent ev = new AutoResetEvent(false); static bool vivo; static volatile List<IconeFundo> ultima;
        public static List<IconeFundo> Ultima { get { return ultima; } }
        public static void Ouvir(object quem, Action<List<IconeFundo>> a)
        {
            lock (ouvintes) { ouvintes[quem] = a; if (!vivo) { vivo = true; Thread t = new Thread(Olhar); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start(); } } ev.Set();
        }
        public static void Parar(object quem) { lock (ouvintes) ouvintes.Remove(quem); }
        static bool Alguem { get { lock (ouvintes) return ouvintes.Count > 0; } }
        static void Contar(List<IconeFundo> l) { List<Action<List<IconeFundo>>> a; lock (ouvintes) a = new List<Action<List<IconeFundo>>>(ouvintes.Values); foreach (Action<List<IconeFundo>> x in a) x(l); }
        static void Olhar()
        {
            Medidor.Fio("bandeja ao vivo"); byte[] d = new byte[1108]; IntPtr p = IntPtr.Zero; int lida = 0, conta = 0; List<IconeFundo> l = null; bool tudo = true; Dictionary<IntPtr, int> eram = new Dictionary<IntPtr, int>();
            while (true)
            {
                try
                {
                    if (!Alguem) { if (p != IntPtr.Zero) Nat.CloseHandle(p); p = IntPtr.Zero; tudo = true; ev.WaitOne(); continue; } if (Cheia.Agora || TelaLogin.Fechada) { ev.WaitOne(1000); continue; }
                    if (!Legivel) { ultima = l = null; Contar(null); ev.WaitOne(10000); continue; } int t = Environment.TickCount;
                    if (tudo || l == null || unchecked(t - lida) > 6000)
                    {
                        bool completa; List<IconeFundo> n = Ler(out completa); lida = conta = t; tudo = !completa; if (completa || l == null) { l = n; ultima = n; } if (p != IntPtr.Zero) { Nat.CloseHandle(p); p = IntPtr.Zero; } eram.Clear();
                        if (l != null) foreach (IconeFundo x in l) if (!eram.ContainsKey(x.Barra)) eram[x.Barra] = Quantos(x.Barra); if (l != null && l.Count > 0) { uint pid; Nat.GetWindowThreadProcessId(l[0].Barra, out pid); p = Nat.OpenProcess(0x10, false, pid); } Contar(l); if (!completa) ev.WaitOne(700);
                    }
                    else
                    {
                        bool mudou = false; foreach (IconeFundo x in l) { int k = p == IntPtr.Zero ? -1 : Reler(p, x, d); if (k < 0) { tudo = true; break; } if (k > 0) mudou = true; } if (mudou && !tudo) Contar(l);
                        if (unchecked(t - conta) > 1200) { conta = t; foreach (KeyValuePair<IntPtr, int> x in eram) if (Quantos(x.Key) != x.Value) tudo = true; }
                    }
                    ev.WaitOne(l == null || l.Count == 0 ? 1500 : tudo ? 60 : 110);
                }
                catch (Exception e) { Registro.Erro("ler a bandeja", e); tudo = true; ev.WaitOne(3000); }
            }
        }

        public static void Painel(Painel p)
        {
            StackPanel corpo = p.Corpo, meio = new StackPanel(); corpo.Children.Add(Ui.Titulo("Em segundo plano", 0)); corpo.Children.Add(meio); Original(p); string posto = null; Dictionary<string, Botao> bs = new Dictionary<string, Botao>(); object eu = new object();
            Action<List<IconeFundo>, bool> por = delegate(List<IconeFundo> l, bool lida)
            {
                if (l != null) l = l.FindAll(delegate(IconeFundo x) { return x.Escondido || Tema.C.SetaTudo; }); StringBuilder s = new StringBuilder(l == null ? "?" : lida ? "!" : "-"); if (l != null) foreach (IconeFundo x in l) s.Append(x.Chave).Append(x.H).Append(';'); bool havia = posto != null;
                if (posto == s.ToString()) { foreach (IconeFundo x in l ?? new List<IconeFundo>()) { Botao b; if (bs.TryGetValue(x.Chave, out b)) Vestir(b, x); } return; } if (Arrastador.Ativo) return; posto = s.ToString(); Encher(p, meio, l, lida, bs); if (havia) p.Medir();
            };
            por(ultima ?? new List<IconeFundo>(), ultima != null); Ouvir(eu, delegate(List<IconeFundo> l) { p.Dispatcher.BeginInvoke(new Action(delegate { if (p.Corpo != corpo || !p.Aberto) Parar(eu); else por(l, true); })); });
            // quem fecha o painel antes de a bandeja mudar tambem para a leitura
            DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background); t.Interval = TimeSpan.FromMilliseconds(900); t.Tick += delegate { if (p.Corpo == corpo && p.Aberto) return; t.Stop(); Parar(eu); }; t.Start();
        }
        // Troca so o desenho e o nome, com o botao no lugar
        public static void Vestir(Botao b, IconeFundo x)
        {
            b.Tag = x; Image i = b.Child as Image; if (x.Imagem != null) { if (i == null) { i = new Image(); i.Width = i.Height = 22; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); b.Child = i; } if (i.Source != x.Imagem) i.Source = x.Imagem; } else if (b.Child == null) b.Child = x.Exe != null ? Icones.App(x.Nome, null, false, x.Exe, null, 22) : Icones.Traco("ponto", 22);
            string d = x.Nome == "" ? null : x.Nome; if (b.ToolTip as string != d) if (d == null) b.ToolTip = null; else b.Dica(d); System.Windows.Automation.AutomationProperties.SetName(b, x.Nome);
        }
        // Clique, clique duplo, botao direito e mouse em cima chegam ao programa como chegariam na bandeja do Windows. "fim": depois do clique, para fechar o painel
        public static void Ligar(Botao b, Action fim)
        {
            Action barrado = delegate { if (fim != null) fim(); if (BarraWindows.Escondida) BarraWindows.Espiar(); }; DispatcherTimer t = null;
            b.Clique = delegate
            {
                IconeFundo x = b.Tag as IconeFundo; if (x == null) return; if (t != null) { t.Stop(); t = null; Esquerdo(x, true); if (fim != null) fim(); return; } // alguns programas so abrem com dois cliques: espera um instante antes de fechar
                if (!Esquerdo(x, false)) { barrado(); return; } t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(450); t.Tick += delegate { if (t != null) t.Stop(); t = null; if (fim != null) fim(); }; t.Start();
            };
            b.Direito = delegate { IconeFundo x = b.Tag as IconeFundo; if (x != null && !Direito(x)) barrado(); }; b.MouseEnter += delegate { IconeFundo x = b.Tag as IconeFundo; if (x != null) Passar(x); };
        }
        static void Encher(Painel p, StackPanel onde, List<IconeFundo> l, bool lida, Dictionary<string, Botao> bs)
        {
            onde.Children.Clear(); bs.Clear(); if (l == null || l.Count == 0) { onde.Children.Add(Ui.Nota(l == null ? "Este Windows não deixa outros programas lerem a bandeja. Use a opção abaixo." : lida ? "Nenhum aplicativo em segundo plano agora." : "Procurando...")); return; }
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(0, 4, 0, 8);
            foreach (IconeFundo z in l)
            {
                Botao b = new Botao(null, null, null); b.Width = b.Height = 44; b.Margin = new Thickness(0, 0, 6, 6); Vestir(b, z); Ligar(b, p.Fechar); bs[z.Chave] = b; w.Children.Add(b);
                Arrastador.DoBotao(b, delegate { IconeFundo x = (IconeFundo)b.Tag; Barra barra = p.Barra; Arrastador.Comecar(barra, x.Imagem, "Solte na barra", delegate(POINT q) { p.Fechar(); barra.PorVivo(x.Chave, x.Nome, q); }); });
            }
            onde.Children.Add(w); onde.Children.Add(Ui.Nota("Clique para abrir. O botão direito mostra o menu do programa. Arraste um ícone para a barra e ele fica lá, sempre à vista."));
        }
        static void Original(Painel p) { if (BarraWindows.Escondida) p.Corpo.Children.Add(Ui.Linha(Icones.Traco("up", 19), "Mostrar a bandeja do Windows", delegate { p.Fechar(); BarraWindows.Espiar(); })); }
    }
}
