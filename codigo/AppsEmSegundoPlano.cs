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
    public class IconeFundo { public IntPtr H; public uint Id, Aviso, Versao; public ImageSource Imagem; public string Nome, Exe; public bool Escondido; }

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
        public static List<IconeFundo> Ler()
        {
            IntPtr fora = FindWindowEx(FindWindow("NotifyIconOverflowWindow", null), IntPtr.Zero, "ToolbarWindow32", null), t = FindWindowEx(FindWindow("Shell_TrayWnd", null), IntPtr.Zero, "TrayNotifyWnd", null), pager = t == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(t, IntPtr.Zero, "SysPager", null), dentro = pager == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(pager, IntPtr.Zero, "ToolbarWindow32", null);
            if (FindWindow("NotifyIconOverflowWindow", null) == IntPtr.Zero) fora = IntPtr.Zero; if (fora == IntPtr.Zero && dentro == IntPtr.Zero) return null; List<IconeFundo> l = new List<IconeFundo>(); inteira = true; Juntar(fora, true, l); if (Tema.C.SetaTudo) Juntar(dentro, false, l); return l;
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
                    IntPtr ic = new IntPtr(BitConverter.ToInt64(d, 24)); if (ic != IntPtr.Zero) try { x.Imagem = Imaging.CreateBitmapSourceFromHIcon(ic, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); x.Imagem.Freeze(); } catch (Exception) { } l.Add(x);
                }
            }
            finally { if (m != IntPtr.Zero) VirtualFreeEx(p, m, IntPtr.Zero, 0x8000); Nat.CloseHandle(p); }
        }
        static string Texto(byte[] d, int de, int tam) { string s = Encoding.Unicode.GetString(d, de, tam); int f = s.IndexOf('\0'); return f < 0 ? s : s.Substring(0, f); }

        // O programa recebe o mesmo aviso que receberia da bandeja do Windows. false: ele roda como administrador e o Windows nao entrega o recado
        static bool Avisar(IconeFundo x, params uint[] ms)
        {
            uint pid; Nat.GetWindowThreadProcessId(x.H, out pid); AllowSetForegroundWindow(pid); POINT c; NatJ.GetCursorPos(out c); bool foi = true;
            foreach (uint m in ms) foi &= x.Versao >= 4 ? NatJ.PostMessage(x.H, x.Aviso, new IntPtr((c.Y & 0xFFFF) << 16 | c.X & 0xFFFF), new IntPtr(unchecked((int)(x.Id << 16 | m)))) : NatJ.PostMessage(x.H, x.Aviso, new IntPtr(unchecked((int)x.Id)), new IntPtr((int)m)); return foi || !NatJ.IsWindow(x.H);
        }
        static bool Esquerdo(IconeFundo x, bool dois) { if (dois) return Avisar(x, 0x203, 0x202); return x.Versao >= 3 ? Avisar(x, 0x200, 0x201, 0x202, 0x400) : Avisar(x, 0x200, 0x201, 0x202); }
        static bool Direito(IconeFundo x) { return x.Versao >= 3 ? Avisar(x, 0x200, 0x204, 0x205, 0x7B) : Avisar(x, 0x200, 0x204, 0x205); }

        // A ultima lista lida fica guardada: o painel abre cheio na hora, e a leitura nova chega em seguida
        static List<IconeFundo> ultima; static volatile bool lendo;
        static string Marca(List<IconeFundo> l) { if (l == null) return "?"; StringBuilder s = new StringBuilder(); foreach (IconeFundo x in l) s.Append(x.H).Append(' ').Append(x.Id).Append(' ').Append(x.Nome).Append(';'); return s.ToString(); }
        static void Buscar(Dispatcher d, Action<List<IconeFundo>> a)
        {
            if (lendo) return; lendo = true; ThreadPool.QueueUserWorkItem(delegate
            {
                List<IconeFundo> l = ultima; try { List<IconeFundo> n = Ler(); if (n == null || inteira || ultima == null) l = n; } catch (Exception e) { Registro.Erro("ler a bandeja", e); } finally { lendo = false; } ultima = l; d.BeginInvoke(new Action(delegate { a(l); }));
            });
        }
        public static void Aquecer(Dispatcher d) { if (Legivel) Buscar(d, delegate { }); }

        public static void Painel(Painel p)
        {
            StackPanel corpo = p.Corpo, meio = new StackPanel(); corpo.Children.Add(Ui.Titulo("Em segundo plano", 0)); corpo.Children.Add(meio); Original(p); string posto = null; bool lida = ultima != null;
            Action<List<IconeFundo>> por = delegate(List<IconeFundo> l) { string m = Marca(l); if (p.Corpo != corpo || m == posto) return; bool havia = posto != null; posto = m; Encher(p, meio, l, lida); if (havia) p.Medir(); };
            por(ultima ?? new List<IconeFundo>()); DispatcherTimer t = new DispatcherTimer(DispatcherPriority.Background); t.Interval = TimeSpan.FromMilliseconds(1200); Action le = delegate { Buscar(p.Dispatcher, delegate(List<IconeFundo> l) { if (!lida) { lida = true; posto = "nova"; } if (p.Aberto) por(l); }); };
            t.Tick += delegate { if (p.Corpo != corpo || !p.Aberto) { t.Stop(); return; } if ((NatJ.GetAsyncKeyState(1) & 0x8000) == 0) le(); }; t.Start(); le();
        }
        static void Encher(Painel p, StackPanel onde, List<IconeFundo> l, bool lida)
        {
            onde.Children.Clear(); if (l == null || l.Count == 0) { onde.Children.Add(Ui.Nota(l == null ? "Este Windows não deixa outros programas lerem a bandeja. Use a opção abaixo." : lida ? "Nenhum aplicativo em segundo plano agora." : "Procurando...")); return; }
            WrapPanel w = new WrapPanel(); w.Margin = new Thickness(0, 4, 0, 8);
            foreach (IconeFundo z in l)
            {
                IconeFundo x = z; FrameworkElement ic; if (x.Imagem != null) { Image i = new Image(); i.Source = x.Imagem; i.Width = i.Height = 22; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); ic = i; } else ic = x.Exe != null ? Icones.App(x.Nome, null, false, x.Exe, null, 22) : Icones.Traco("ponto", 22);
                Action barrado = delegate { p.Fechar(); if (BarraWindows.Escondida) BarraWindows.Espiar(); };
                // Alguns programas so abrem com dois cliques: o painel espera um instante antes de fechar
                DispatcherTimer t = null; Botao b = new Botao(ic, x.Nome == "" ? null : x.Nome, delegate
                {
                    if (t != null) { t.Stop(); t = null; Esquerdo(x, true); p.Fechar(); return; }
                    if (!Esquerdo(x, false)) { barrado(); return; } t = new DispatcherTimer(); t.Interval = TimeSpan.FromMilliseconds(450); t.Tick += delegate { if (t != null) t.Stop(); t = null; p.Fechar(); }; t.Start();
                }); b.Direito = delegate { if (!Direito(x)) barrado(); }; b.Width = b.Height = 44; b.Margin = new Thickness(0, 0, 6, 6); w.Children.Add(b);
            }
            onde.Children.Add(w); onde.Children.Add(Ui.Nota("Clique para abrir. O botão direito mostra o menu do programa."));
        }
        static void Original(Painel p) { if (BarraWindows.Escondida) p.Corpo.Children.Add(Ui.Linha(Icones.Traco("up", 19), "Mostrar a bandeja do Windows", delegate { p.Fechar(); BarraWindows.Espiar(); })); }
    }
}
