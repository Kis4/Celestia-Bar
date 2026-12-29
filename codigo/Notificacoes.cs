// As notificacoes do Windows no visual da barra. O Windows continua recebendo e guardando todas; so o quadrinho que aparece no canto e trocado pelo nosso.
// Como so reagimos quando o Windows ia mostrar o quadrinho dele, "Nao incomodar", jogos e os aplicativos silenciados no Windows continuam valendo.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Xml;
using Microsoft.Win32;

namespace BarraLateral
{
    [DataContract] public class AppAviso { [DataMember] public string Id, Nome; [DataMember] public int Modo; } // 0 normal, 1 sem som, 2 fica com o Windows
    [DataContract] public class AvisoConf
    {
        [DataMember] public bool Ligado;
        [DataMember] public int Tema, Opac, Canto, Segundos, Tamanho, Entrada, Maximo; // Canto: 0 a 2 em cima (esquerda, meio, direita), 3 a 5 embaixo
        [DataMember] public int Som, Volume; [DataMember] public string SomMeu, Janela; [DataMember] public bool Mudo;
        [DataMember] public bool SemHora, SemImagem, SemLinha, Responder; // Responder: true mostra aqui tambem as que pedem resposta escrita
        [DataMember] public int SomAntes;      // como o som das notificacoes estava no Windows: -1 intacto, 0 desligado, 1 ligado, 2 nunca mexido
        [DataMember] public List<AppAviso> Apps;
        public AvisoConf() { Padrao(); }
        [OnDeserializing] void Antes(StreamingContext c) { Padrao(); }
        void Padrao() { Opac = 95; Canto = 5; Segundos = 6; Tamanho = 100; Maximo = 3; Volume = 60; Som = SonsDeAviso.WINDOWS; SomAntes = -1; Apps = new List<AppAviso>(); }
        public void Conferir() { if (Apps == null) Apps = new List<AppAviso>(); Apps.RemoveAll(delegate(AppAviso a) { return a == null || a.Id == null; }); Opac = Math.Max(20, Math.Min(100, Opac)); Canto = Math.Max(0, Math.Min(5, Canto)); Segundos = Math.Max(2, Math.Min(60, Segundos)); Tamanho = Math.Max(70, Math.Min(150, Tamanho)); Maximo = Math.Max(1, Math.Min(6, Maximo)); Volume = Math.Max(0, Math.Min(100, Volume)); if (!SonsDeAviso.Existe(Som)) Som = SonsDeAviso.WINDOWS; }
        public int Modo(string id) { foreach (AppAviso a in Apps) if (a.Id == id) return a.Modo; return 0; }
    }

    public class Aviso
    {
        public uint Id; public string App, Nome, Titulo, Texto, Imagem, Abrir; public DateTime Hora = DateTime.Now; public bool Mudo, Endereco; public readonly List<string[]> Botoes = new List<string[]>(); // nome, argumento, "1" se for um endereco
        public bool PedeResposta; public Guid Quem;
    }

    // Le a gaveta de notificacoes do proprio Windows, so para leitura: imagem, botoes e o que abrir. A lista oficial nao entrega essas partes
    static class Gaveta
    {
        [DllImport("winsqlite3.dll")] static extern int sqlite3_open_v2(byte[] n, out IntPtr db, int f, IntPtr v); [DllImport("winsqlite3.dll")] static extern int sqlite3_close(IntPtr db); [DllImport("winsqlite3.dll")] static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DllImport("winsqlite3.dll", CharSet = CharSet.Unicode)] static extern int sqlite3_prepare16_v2(IntPtr db, string s, int n, out IntPtr st, IntPtr r); [DllImport("winsqlite3.dll")] static extern int sqlite3_step(IntPtr s); [DllImport("winsqlite3.dll")] static extern int sqlite3_finalize(IntPtr s);
        [DllImport("winsqlite3.dll")] static extern IntPtr sqlite3_column_blob(IntPtr s, int c); [DllImport("winsqlite3.dll")] static extern int sqlite3_column_bytes(IntPtr s, int c);
        public static string Carga(uint id)
        {
            IntPtr db = IntPtr.Zero, st = IntPtr.Zero;
            try
            {
                string a = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Microsoft\Windows\Notifications\wpndatabase.db"); if (!File.Exists(a)) return null; if (sqlite3_open_v2(Encoding.UTF8.GetBytes(a + "\0"), out db, 1, IntPtr.Zero) != 0) return null; sqlite3_busy_timeout(db, 150);
                if (sqlite3_prepare16_v2(db, "select Payload from Notification where Id=" + id, -1, out st, IntPtr.Zero) != 0 || sqlite3_step(st) != 100) return null; int n = sqlite3_column_bytes(st, 0); IntPtr p = sqlite3_column_blob(st, 0); if (n <= 0 || p == IntPtr.Zero || n > 200000) return null; byte[] b = new byte[n]; Marshal.Copy(p, b, 0, n); return (n > 1 && b[1] == 0 ? Encoding.Unicode : Encoding.UTF8).GetString(b).Trim('\0', '\uFEFF');
            }
            catch (Exception e) { Registro.Erro("gaveta de notificacoes", e); return null; }
            finally { if (st != IntPtr.Zero) sqlite3_finalize(st); if (db != IntPtr.Zero) sqlite3_close(db); }
        }
    }

    public static class Avisos
    {
        static AvisoConf C { get { return Tema.C.Avisos; } }
        delegate void Proc(IntPtr k, uint ev, IntPtr h, int obj, int filho, uint th, uint t);
        [DllImport("user32.dll")] static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, Proc p, uint pid, uint th, uint f); [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r); [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint p); [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int p); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
        [StructLayout(LayoutKind.Sequential)] struct MSGE { public IntPtr h; public uint m; public IntPtr w, l; public uint t; public int x, y; }
        [DllImport("user32.dll")] static extern int GetMessage(out MSGE m, IntPtr h, uint a, uint b); [DllImport("user32.dll")] static extern bool PostThreadMessage(uint th, uint m, IntPtr w, IntPtr l); [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        static Barra barra; static Proc guarda; static uint fioGancho; static Thread leitor; static volatile bool vivo; static volatile int vez; static readonly AutoResetEvent chegou = new AutoResetEvent(false);
        static IntPtr quadrinho; static RECT lugar; static volatile bool aVista, devolve; const int LONGE = 20000;
        public static string Problema; // por que nao esta funcionando, em palavras simples

        public static void Ligar(Barra b) { barra = b; Mudar(); }
        // Liga ou desliga de acordo com as configuracoes
        public static void Mudar()
        {
            if (barra == null) return; if (!C.Ligado) { Parar(); return; } Silenciar(true); if (vivo) return; vez++; vivo = true; Problema = null;
            leitor = new Thread(Ler); leitor.IsBackground = true; leitor.SetApartmentState(ApartmentState.MTA); leitor.Start(); Thread g = new Thread(Escutar); g.IsBackground = true; g.Start();
        }
        static void Parar() { Silenciar(false); if (!vivo) return; vivo = false; chegou.Set(); if (fioGancho != 0) PostThreadMessage(fioGancho, 0x12, IntPtr.Zero, IntPtr.Zero); fioGancho = 0; if (pilha != null) { pilha.Close(); pilha = null; } SonsDeAviso.Parar(); }
        public static void Desligar() { Parar(); barra = null; }

        // ---------- O som do Windows fica calado enquanto o nosso toca, e volta como estava ----------
        const string SOM = @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings", VALOR = "NOC_GLOBAL_SETTING_ALLOW_NOTIFICATION_SOUND";
        static void Silenciar(bool sim)
        {
            try
            {
                if (sim) { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SOM)) { object v = k.GetValue(VALOR); if (C.SomAntes == -1) { C.SomAntes = v == null ? 2 : Convert.ToInt32(v) == 0 ? 0 : 1; Tema.C.Salvar(); } if (v == null || Convert.ToInt32(v) != 0) k.SetValue(VALOR, 0, RegistryValueKind.DWord); } }
                else Devolver(Tema.C);
            }
            catch (Exception e) { Registro.Erro("som das notificacoes do Windows", e); }
        }
        public static void Devolver(Config c)
        {
            if (c == null || c.Avisos == null || c.Avisos.SomAntes == -1) return; try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(SOM)) { if (c.Avisos.SomAntes == 2) k.DeleteValue(VALOR, false); else k.SetValue(VALOR, c.Avisos.SomAntes, RegistryValueKind.DWord); } c.Avisos.SomAntes = -1; c.Salvar(); } catch (Exception e) { Registro.Erro("devolver o som das notificacoes", e); }
        }

        // ---------- O quadrinho do Windows ----------
        // Ele e uma janela so, sempre a mesma. Muda de lugar uns 40 ms antes de aparecer, e nessa hora vai para fora da tela
        static void Escutar()
        {
            int minha = vez; fioGancho = GetCurrentThreadId(); if (!vivo || minha != vez) return; guarda = delegate(IntPtr k, uint ev, IntPtr h, int obj, int filho, uint th, uint t)
            {
                if (obj != 0 || !vivo) return; StringBuilder s = new StringBuilder(40); Nat.GetClassName(h, s, 40); if (s.ToString() != "Windows.UI.Core.CoreWindow") return;
                if (h != quadrinho && !string.IsNullOrEmpty(C.Janela)) { StringBuilder n = new StringBuilder(100); GetWindowText(h, n, 100); if (n.ToString() == C.Janela) quadrinho = h; } // ja conhecido de outra vez: nem a primeira notificacao pisca no canto
                if (h == quadrinho && ev == 0x800B) { RECT r; if (!devolve && GetWindowRect(h, out r) && r.Left < LONGE / 2) { if (r.Bottom - r.Top > 20) lugar = r; Nat.SetWindowPos(h, IntPtr.Zero, LONGE, r.Top, 0, 0, 0x4015); } return; }
                if (ev == 0x8018) { if (h == quadrinho) aVista = true; suspeito = h; chegou.Set(); } else if (ev == 0x8017 && h == quadrinho) { aVista = devolve = false; }
            };
            IntPtr g1 = IntPtr.Zero, g2 = IntPtr.Zero; uint pid = 0; Timer olha = null; uint eu = fioGancho; olha = new Timer(delegate { PostThreadMessage(eu, 0x8001, IntPtr.Zero, IntPtr.Zero); }, null, 0, 20000);
            MSGE m; while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0)
            {
                if (m.m != 0x8001) continue; uint p = 0; Process[] l = Process.GetProcessesByName("ShellExperienceHost"); int sessao; using (Process e = Process.GetCurrentProcess()) sessao = e.SessionId; foreach (Process x in l) { if (x.SessionId == sessao) p = (uint)x.Id; x.Dispose(); }
                if (p == pid) continue; if (g1 != IntPtr.Zero) { UnhookWinEvent(g1); UnhookWinEvent(g2); g1 = g2 = IntPtr.Zero; } pid = p; quadrinho = IntPtr.Zero; aVista = false; if (p != 0) { g1 = SetWinEventHook(0x8017, 0x8018, IntPtr.Zero, guarda, p, 0, 0); g2 = SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, guarda, p, 0, 0); }
            }
            olha.Dispose(); if (g1 != IntPtr.Zero) { UnhookWinEvent(g1); UnhookWinEvent(g2); } quadrinho = IntPtr.Zero;
        }
        static IntPtr suspeito;

        // ---------- A lista oficial de notificacoes ----------
        static Type Win(string n) { Type t = Type.GetType(n + ", " + n.Substring(0, n.LastIndexOf('.')) + ", ContentType=WindowsRuntime", false); if (t == null) throw new MissingMemberException(n); return t; }
        static MethodInfo asTask; static object lista; static Type tLista, tUma, tVarias;
        static object Esperar(object op, Type r)
        {
            if (asTask == null) foreach (MethodInfo m in Assembly.Load("System.Runtime.WindowsRuntime, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089").GetType("System.WindowsRuntimeSystemExtensions").GetMethods()) if (m.Name == "AsTask" && m.IsGenericMethodDefinition && m.GetGenericArguments().Length == 1 && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.Name == "IAsyncOperation`1") asTask = m;
            Task t = (Task)asTask.MakeGenericMethod(r).Invoke(null, new[] { op }); if (!t.Wait(5000)) throw new TimeoutException("lista de notificacoes"); return t.GetType().GetProperty("Result").GetValue(t, null);
        }
        static object P(object o, Type t, string n) { return o == null ? null : t.GetProperty(n).GetValue(o, null); }
        static bool Preparar()
        {
            tLista = Win("Windows.UI.Notifications.Management.UserNotificationListener"); tUma = Win("Windows.UI.Notifications.UserNotification"); tVarias = typeof(IReadOnlyList<>).MakeGenericType(tUma); lista = tLista.GetProperty("Current").GetValue(null, null); object s = tLista.GetMethod("GetAccessStatus").Invoke(lista, null);
            if (Convert.ToInt32(s) != 1) s = Esperar(tLista.GetMethod("RequestAccessAsync").Invoke(lista, null), Win("Windows.UI.Notifications.Management.UserNotificationListenerAccessStatus")); if (Convert.ToInt32(s) == 1) return true;
            Problema = "O Windows não deixou a barra ler as notificações. Libere em Configurações do Windows, Privacidade, Notificações."; return false;
        }
        static readonly HashSet<uint> vistas = new HashSet<uint>();
        static List<Aviso> Novas(bool primeira)
        {
            object kind = Enum.ToObject(Win("Windows.UI.Notifications.NotificationKinds"), 1); IEnumerable l = (IEnumerable)Esperar(tLista.GetMethod("GetNotificationsAsync").Invoke(lista, new[] { kind }), tVarias); List<Aviso> r = new List<Aviso>(); HashSet<uint> agora = new HashSet<uint>();
            foreach (object u in l) { uint id = (uint)P(u, tUma, "Id"); agora.Add(id); if (vistas.Contains(id) || primeira) continue; DateTimeOffset q = (DateTimeOffset)P(u, tUma, "CreationTime"); if ((DateTimeOffset.Now - q).TotalSeconds > 20) continue; try { r.Add(Montar(u, id, q)); } catch (Exception e) { Registro.Erro("ler notificacao", e); } } vistas.Clear(); vistas.UnionWith(agora); return r;
        }
        static Aviso Montar(object u, uint id, DateTimeOffset q)
        {
            Aviso a = new Aviso(); a.Id = id; a.Hora = q.LocalDateTime; Type tApp = Win("Windows.ApplicationModel.AppInfo"), tNot = Win("Windows.UI.Notifications.Notification"), tVis = Win("Windows.UI.Notifications.NotificationVisual"), tLig = Win("Windows.UI.Notifications.NotificationBinding"), tTex = Win("Windows.UI.Notifications.AdaptiveNotificationText");
            try { object app = P(u, tUma, "AppInfo"); a.App = P(app, tApp, "AppUserModelId") as string; a.Nome = P(P(app, tApp, "DisplayInfo"), Win("Windows.ApplicationModel.AppDisplayInfo"), "DisplayName") as string; } catch (Exception) { }
            List<string> t = new List<string>(); foreach (object b in (IEnumerable)P(P(P(u, tUma, "Notification"), tNot, "Visual"), tVis, "Bindings")) { foreach (object x in (IEnumerable)tLig.GetMethod("GetTextElements").Invoke(b, null)) { string s = P(x, tTex, "Text") as string; if (!string.IsNullOrWhiteSpace(s)) t.Add(s.Trim()); } if (t.Count > 0) break; }
            a.Titulo = t.Count > 0 ? t[0] : a.Nome; if (t.Count > 1) a.Texto = string.Join("\n", t.GetRange(1, t.Count - 1).ToArray()); Detalhar(a, Gaveta.Carga(id)); return a;
        }
        // Imagem, som, botoes e o que abrir, tirados do pedido original do aplicativo
        public static void Detalhar(Aviso a, string xml)
        {
            if (string.IsNullOrEmpty(xml)) return; XmlDocument d = new XmlDocument(); d.XmlResolver = null; try { XmlReaderSettings o = new XmlReaderSettings(); o.DtdProcessing = DtdProcessing.Prohibit; o.XmlResolver = null; using (XmlReader r = XmlReader.Create(new StringReader(xml), o)) d.Load(r); } catch (Exception) { return; } XmlElement z = d.DocumentElement; if (z == null) return;
            a.Abrir = z.GetAttribute("launch"); a.Endereco = z.GetAttribute("activationType") == "protocol"; string cena = z.GetAttribute("scenario"); if (cena == "alarm" || cena == "reminder" || cena == "incomingCall") a.PedeResposta = true;
            foreach (XmlElement e in z.GetElementsByTagName("audio")) if (e.GetAttribute("silent") == "true") a.Mudo = true; if (z.GetElementsByTagName("input").Count > 0) a.PedeResposta = true; a.Quem = Atender.Quem(a.App); bool outro = false;
            foreach (XmlElement e in z.GetElementsByTagName("action")) { string tipo = e.GetAttribute("activationType"), nome = e.GetAttribute("content"); if (e.GetAttribute("placement") == "contextMenu") continue; if (tipo == "system" || nome == "") { outro |= tipo != "system"; continue; } if (tipo != "protocol" && a.Quem == Guid.Empty) { outro = true; continue; } if (a.Botoes.Count < 4) a.Botoes.Add(new[] { nome, e.GetAttribute("arguments"), tipo == "protocol" ? "1" : "" }); }
            if (outro) a.PedeResposta = true; string melhor = null; foreach (XmlElement e in z.GetElementsByTagName("image")) { string s = Arquivo(e.GetAttribute("src"), a.App); if (s != null && (melhor == null || e.GetAttribute("placement") == "appLogoOverride")) melhor = s; } a.Imagem = melhor;
        }
        static string Arquivo(string s, string app)
        {
            try
            {
                if (string.IsNullOrEmpty(s) || s.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return null; int f = app == null ? -1 : app.IndexOf('!'); string p = null;
                if (s.StartsWith("ms-appdata:///", StringComparison.OrdinalIgnoreCase) && f > 0) { string r = s.Substring(14); string raiz = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", app.Substring(0, f)); p = Path.GetFullPath(Path.Combine(raiz, r.StartsWith("local/", StringComparison.OrdinalIgnoreCase) ? "LocalState\\" + r.Substring(6) : r.StartsWith("temp/", StringComparison.OrdinalIgnoreCase) ? "TempState\\" + r.Substring(5) : r)); if (!p.StartsWith(raiz + "\\", StringComparison.OrdinalIgnoreCase)) return null; }
                else if (s.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) p = new Uri(s).LocalPath; else if (s.Length > 3 && s[1] == ':') p = s; return p == null || p.StartsWith("\\\\") || !File.Exists(p) ? null : p; // nada de endereco de rede: abrir a imagem mandaria o nome do usuario para fora
            }
            catch (Exception) { return null; }
        }

        static void Ler()
        {
            int minha = vez; Medidor.Fio("notificacoes"); try { if (!Preparar()) { Registro.Nota("notificacoes.txt", "sem permissao"); Falhou(); return; } Novas(true); } catch (Exception e) { Registro.Erro("lista de notificacoes", e); Problema = "Este Windows não entrega as notificações para outros programas."; Falhou(); return; }
            while (vivo && minha == vez)
            {
                chegou.WaitOne(aVista ? 400 : -1); if (minha != vez) { chegou.Set(); return; } if (!vivo) return;
                try
                {
                    IntPtr h = suspeito; suspeito = IntPtr.Zero; if (TelaLogin.Fechada) continue; List<Aviso> l = Novas(false); for (int i = 0; l.Count == 0 && h != IntPtr.Zero && h != quadrinho && i < 3; i++) { Thread.Sleep(60); l = Novas(false); }
                    if (l.Count > 0 || h != IntPtr.Zero) Registro.Nota("notificacoes.txt", l.Count + " nova(s), janela " + (h == IntPtr.Zero ? "nenhuma" : h == quadrinho ? "conhecida" : "primeira vez")); if (l.Count == 0) continue; if (h != IntPtr.Zero && h != quadrinho) { quadrinho = h; aVista = true; devolve = false; StringBuilder tj = new StringBuilder(100); GetWindowText(h, tj, 100); if (tj.Length > 0 && C.Janela != tj.ToString()) { C.Janela = tj.ToString(); Barra bj = barra; if (bj != null) bj.Dispatcher.BeginInvoke(new Action(delegate { Tema.C.Salvar(); })); } RECT r; if (GetWindowRect(h, out r) && r.Left < LONGE / 2) { lugar = r; Nat.SetWindowPos(h, IntPtr.Zero, LONGE, r.Top, 0, 0, 0x4015); } }
                    bool dele = false; foreach (Aviso a in l) { int modo = C.Modo(a.App); Anotar(a); if (modo == 2 || a.PedeResposta && !C.Responder) { dele = true; continue; } if (modo == 1) a.Mudo = true; Aviso x = a; Barra b = barra; if (b != null) b.Dispatcher.BeginInvoke(new Action(delegate { Mostrar(x, false); })); if (!a.Mudo && !C.Mudo) SonsDeAviso.Tocar(C.Som, C.SomMeu, C.Volume); }
                    if (dele) { Voltar(); if (!C.Mudo) SonsDeAviso.Tocar(C.Som, C.SomMeu, C.Volume); }
                }
                catch (Exception e) { Registro.Erro("notificacoes", e); Voltar(); Thread.Sleep(500); }
            }
        }
        static void Falhou() { Silenciar(false); vivo = false; if (fioGancho != 0) PostThreadMessage(fioGancho, 0x12, IntPtr.Zero, IntPtr.Zero); Barra b = barra; if (b != null) b.Dispatcher.BeginInvoke(new Action(Central.Redesenhar)); }
        // Esta fica com o Windows: o quadrinho dele volta para o lugar
        static void Voltar() { if (quadrinho == IntPtr.Zero || lugar.Right <= lugar.Left) return; devolve = true; Nat.SetWindowPos(quadrinho, IntPtr.Zero, lugar.Left, lugar.Top, 0, 0, 0x4015); }
        static void Anotar(Aviso a) { if (string.IsNullOrEmpty(a.App) || C.Apps.Exists(delegate(AppAviso x) { return x.Id == a.App; })) return; List<AppAviso> l = new List<AppAviso>(C.Apps); l.Add(new AppAviso { Id = a.App, Nome = a.Nome ?? a.App }); if (l.Count > 60) l.RemoveAt(0); C.Apps = l; Barra b = barra; if (b != null) b.Dispatcher.BeginInvoke(new Action(delegate { Tema.C.Salvar(); })); }
        public static void Tirar(uint id) { if (id == 0 || lista == null) return; ThreadPool.QueueUserWorkItem(delegate { try { tLista.GetMethod("RemoveNotification").Invoke(lista, new object[] { id }); } catch (Exception) { } }); }

        // ---------- Na tela ----------
        static Pilha pilha;
        public static void Mostrar(Aviso a, bool teste) { if (TelaLogin.Fechada && !teste) return; try { if (pilha == null) pilha = new Pilha(); pilha.Por(a); } catch (Exception e) { Registro.Erro("mostrar notificacao", e); } }
        public static void Teste()
        {
            if (pilha != null) pilha.Limpar(); Aviso a = new Aviso(); a.Nome = "Celestia Bar"; a.Titulo = "Assim fica uma notificação"; a.Texto = "O texto da mensagem aparece aqui, com o ícone do aplicativo ao lado."; a.Botoes.Add(new[] { "Um botão", "", "" }); Mostrar(a, true); if (!C.Mudo) SonsDeAviso.Tocar(C.Som, C.SomMeu, C.Volume);
        }
        public static void Atender1(Aviso a, string arg, bool endereco)
        {
            Tirar(a.Id); if (a.Id == 0) return; AllowSetForegroundWindow(-1); Apps.Fora(delegate
            {
                if (endereco) { if (!string.IsNullOrEmpty(arg)) Atender.Endereco(arg); return; } if (a.Quem != Guid.Empty && Atender.Chamar(a.Quem, a.App, arg ?? "")) return; if (!string.IsNullOrEmpty(a.App)) Apps.Abrir(a.App, false);
            });
        }
    }

    // Entrega o clique ao aplicativo que mandou a notificacao, do jeito que o Windows entregaria
    static class Atender
    {
        [ComImport, Guid("53E31837-6600-4A81-9395-75CFFE746F94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IAtivacao { [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPWStr)] string app, [MarshalAs(UnmanagedType.LPWStr)] string args, IntPtr dados, uint n); }
        [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid c, IntPtr fora, uint ctx, ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); [DllImport("ole32.dll")] static extern int CoAllowSetForegroundWindow([MarshalAs(UnmanagedType.IUnknown)] object o, IntPtr r);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetPropertyStoreFromParsingName(string p, IntPtr bc, int f, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore s);
        public static Guid Quem(string app)
        {
            if (string.IsNullOrEmpty(app)) return Guid.Empty;
            foreach (RegistryKey r in new[] { Registry.CurrentUser, Registry.LocalMachine }) try { using (RegistryKey k = r.OpenSubKey(@"Software\Classes\AppUserModelId\" + app)) { string v = k == null ? null : k.GetValue("CustomActivator") as string; Guid g; if (v != null && Guid.TryParse(v, out g)) return g; } } catch (Exception) { }
            IPropertyStore s = null; try { Guid iid = typeof(IPropertyStore).GUID; if (SHGetPropertyStoreFromParsingName("shell:AppsFolder\\" + app, IntPtr.Zero, 0, ref iid, out s) != 0 || s == null) return Guid.Empty; PROPERTYKEY k; k.fmtid = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"); k.pid = 26; PROPVARIANT v; s.GetValue(ref k, out v); Guid g = v.vt == 72 && v.p != IntPtr.Zero ? (Guid)Marshal.PtrToStructure(v.p, typeof(Guid)) : Guid.Empty; NatJ.PropVariantClear(ref v); return g; } catch (Exception) { return Guid.Empty; } finally { if (s != null) Marshal.ReleaseComObject(s); }
        }
        public static bool Chamar(Guid c, string app, string args)
        {
            object o = null; try { Guid i = typeof(IAtivacao).GUID; if (CoCreateInstance(ref c, IntPtr.Zero, 4, ref i, out o) != 0 || o == null) return false; CoAllowSetForegroundWindow(o, IntPtr.Zero); return ((IAtivacao)o).Activate(app, args, IntPtr.Zero, 0) >= 0; } catch (Exception e) { Registro.Erro("abrir pela notificacao", e); return false; } finally { if (o != null) Marshal.ReleaseComObject(o); }
        }
        // Um endereco (https, ms-settings, o do proprio aplicativo). Caminho de arquivo ou de rede nao e aberto
        static readonly string[] PERIGO = { "shell", "search", "search-ms", "ms-msdt", "ms-officecmd", "ms-appinstaller", "javascript", "vbscript", "data", "file", "ms-word", "ms-excel", "ms-powerpoint", "ms-its", "its", "mk", "res", "ldap", "telnet" }; // enderecos usados em golpes para rodar coisas sem o usuario querer
        public static void Endereco(string s) { Uri u; if (!Uri.TryCreate(s, UriKind.Absolute, out u) || u.IsFile || u.IsUnc || u.Scheme.Length < 2 || Array.IndexOf(PERIGO, u.Scheme.ToLowerInvariant()) >= 0) return; try { ProcessStartInfo i = new ProcessStartInfo(u.AbsoluteUri); i.UseShellExecute = true; using (Process.Start(i)) { } } catch (Exception) { } }
    }
}
