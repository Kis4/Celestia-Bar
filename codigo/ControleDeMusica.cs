// Pausar, voltar e avancar sem o servico de midia do Windows: a barra aperta o botao do proprio player.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace BarraLateral
{
    // Automacao do Windows (a mesma usada por leitores de tela). So o necessario, na ordem exata da interface.
    [ComImport, Guid("352FFBA8-0973-437C-A61F-F64CAFD81DF9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaCond { }
    [ComImport, Guid("B32A92B5-BC25-4078-9C08-D7EE95C48E03"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaCache { [PreserveSig] int AddProperty(int id); }
    [ComImport, Guid("14314595-B4BC-4055-95F2-58F2E42C9855"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaLista { [PreserveSig] int Quantos(out int n); [PreserveSig] int Pegar(int i, out IUiaItem e); }
    [ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUiaItem
    {
        [PreserveSig] int SetFocus(); [PreserveSig] int GetRuntimeId(out IntPtr a); [PreserveSig] int FindFirst(int onde, IUiaCond c, out IUiaItem e); [PreserveSig] int FindAll(int onde, IUiaCond c, out IUiaLista l);
        [PreserveSig] int FindFirstBuildCache(int onde, IUiaCond c, IUiaCache k, out IUiaItem e); [PreserveSig] int FindAllBuildCache(int onde, IUiaCond c, IUiaCache k, out IUiaLista l); [PreserveSig] int BuildUpdatedCache(IUiaCache k, out IUiaItem e);
        [PreserveSig] int GetCurrentPropertyValue(int id, [MarshalAs(UnmanagedType.Struct)] out object v); [PreserveSig] int GetCurrentPropertyValueEx(int id, bool b, [MarshalAs(UnmanagedType.Struct)] out object v); [PreserveSig] int GetCachedPropertyValue(int id, [MarshalAs(UnmanagedType.Struct)] out object v); [PreserveSig] int GetCachedPropertyValueEx(int id, bool b, [MarshalAs(UnmanagedType.Struct)] out object v);
        [PreserveSig] int GetCurrentPatternAs(int id, ref Guid g, out IntPtr p); [PreserveSig] int GetCachedPatternAs(int id, ref Guid g, out IntPtr p); [PreserveSig] int GetCurrentPattern(int id, [MarshalAs(UnmanagedType.IUnknown)] out object p);
    }
    [ComImport, Guid("30CBE57D-D9D0-452A-AB13-7AC5AC4825EE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IUia
    {
        [PreserveSig] int A1(IntPtr a, IntPtr b, out int c); [PreserveSig] int A2(IntPtr a, IntPtr b, out int c); [PreserveSig] int GetRootElement(out IUiaItem e); [PreserveSig] int ElementFromHandle(IntPtr h, out IUiaItem e);
        [PreserveSig] int A5(POINT p, out IUiaItem e); [PreserveSig] int A6(out IUiaItem e); [PreserveSig] int A7(IUiaCache c, out IUiaItem e); [PreserveSig] int A8(IntPtr h, IUiaCache c, out IUiaItem e); [PreserveSig] int A9(POINT p, IUiaCache c, out IUiaItem e); [PreserveSig] int A10(IUiaCache c, out IUiaItem e);
        [PreserveSig] int A11(IUiaCond c, out IntPtr w); [PreserveSig] int A12(out IntPtr w); [PreserveSig] int A13(out IntPtr w); [PreserveSig] int A14(out IntPtr w); [PreserveSig] int A15(out IUiaCond c); [PreserveSig] int ControlViewCondition(out IUiaCond c); [PreserveSig] int A17(out IUiaCond c);
        [PreserveSig] int CreateCacheRequest(out IUiaCache c); [PreserveSig] int A19(out IUiaCond c); [PreserveSig] int A20(out IUiaCond c); [PreserveSig] int CreatePropertyCondition(int id, [MarshalAs(UnmanagedType.Struct)] object v, out IUiaCond c);
    }
    [ComImport, Guid("FB377FBE-8EA6-46D5-9C73-6499642D3059"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaInvoke { [PreserveSig] int Invoke(); }
    [ComImport, Guid("94CF8058-9B8D-4AB9-8BFD-4CD0A33C8C70"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaToggle { [PreserveSig] int Toggle(); }
    [ComImport, Guid("828055AD-355B-4435-86D5-3B51C14A9B1B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaAntigo { [PreserveSig] int Select(int f); [PreserveSig] int DoDefaultAction(); }
    [ComImport, Guid("A8EFA66A-0FDA-421A-9194-38021F3578EA"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IUiaAba { [PreserveSig] int Select(); [PreserveSig] int B(); [PreserveSig] int C(); [PreserveSig] int Escolhida([MarshalAs(UnmanagedType.Bool)] out bool s); }

    public static class Controle
    {
        const int NOME = 30005, TIPO = 30003, CLASSE = 30012, ATALHO = 30006, LIGADO = 30010, BOTAO = 50000, ELO = 50005, DUPLO = 50031, ABA = 50019, PAGINA = 50030; static IUia uia; public static string Ultimo = "";
        static readonly Dictionary<string, string[]> palavras = new Dictionary<string, string[]> {
            { "play", new[] { "pausar", "pausa", "pause", "reproduzir", "reprodução", "play", "tocar", "retomar", "continuar", "pausar vídeo", "reproduzir vídeo", "assistir de novo", "replay" } },
            { "next", new[] { "próximo", "próxima", "next", "avançar", "próxima faixa", "próxima música", "seguinte", "skip forward" } }, { "prev", new[] { "anterior", "previous", "voltar", "faixa anterior", "música anterior", "skip back" } } };
        static readonly string[] maus = { "tudo", "todos", "todas", " all", "playlist", "mix", "trailer", "página", "page", "legenda", "anúncio" };

        // Quanto um nome parece o botao do player; 0 = nao e
        public static int Nota(string nome, string cmd, bool tocando)
        {
            if (string.IsNullOrEmpty(nome) || nome.Length > 220) return 0; string n = nome.Trim().ToLowerInvariant(); int melhor = 0;
            foreach (string p in palavras[cmd]) if (n == p) melhor = Math.Max(melhor, 100); else if (n.StartsWith(p + " ") || n.StartsWith(p + "(") || n.StartsWith(p + ":") || n.StartsWith(p + ",")) melhor = Math.Max(melhor, 60);
            if (melhor == 0) return 0; if (n.Contains("atalho") || n.Contains("keyboard shortcut") || n.Contains("(k)") || n.Contains("(shift")) melhor += 150; foreach (string m in maus) if (n.Contains(m)) melhor -= 90;
            if (cmd == "play" && tocando && n.StartsWith("paus")) melhor += 30; if (cmd == "play" && !tocando && !n.StartsWith("paus")) melhor += 10; return Math.Max(0, melhor - n.Length / 4);
        }
        static List<KeyValuePair<string, IUiaItem>> Todos(IUiaItem raiz, int tipo)
        {
            List<KeyValuePair<string, IUiaItem>> r = new List<KeyValuePair<string, IUiaItem>>(); IUiaCond c; if (uia.CreatePropertyCondition(TIPO, tipo, out c) != 0) return r; IUiaCache k; uia.CreateCacheRequest(out k); k.AddProperty(NOME); IUiaLista l; int n; if (raiz.FindAllBuildCache(4, c, k, out l) != 0 || l == null || l.Quantos(out n) != 0) return r;
            for (int i = 0; i < n; i++) { IUiaItem e; object v; if (l.Pegar(i, out e) != 0 || e == null) continue; r.Add(new KeyValuePair<string, IUiaItem>(e.GetCachedPropertyValue(NOME, out v) == 0 ? v as string ?? "" : "", e)); } return r;
        }
        static bool Apertar(IUiaItem e)
        {
            object p; if (e.GetCurrentPattern(10000, out p) == 0 && p is IUiaInvoke) return ((IUiaInvoke)p).Invoke() == 0; if (e.GetCurrentPattern(10015, out p) == 0 && p is IUiaToggle) return ((IUiaToggle)p).Toggle() == 0; return e.GetCurrentPattern(10018, out p) == 0 && p is IUiaAntigo && ((IUiaAntigo)p).DoDefaultAction() == 0;
        }
        // Nomes das abas de um navegador. Desce so pela moldura da janela e nunca entra na pagina, que poderia ter milhares de itens
        public static List<string> Abas(IntPtr h)
        {
            List<string> r = new List<string>(); try
            {
                if (uia == null) Criar(); IUiaItem jan; IUiaCond c; IUiaCache k; if (uia.ElementFromHandle(h, out jan) != 0 || jan == null || uia.ControlViewCondition(out c) != 0 || uia.CreateCacheRequest(out k) != 0) return r; k.AddProperty(NOME); k.AddProperty(TIPO);
                System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew(); Queue<KeyValuePair<IUiaItem, int>> f = new Queue<KeyValuePair<IUiaItem, int>>(); f.Enqueue(new KeyValuePair<IUiaItem, int>(jan, 0)); int vistos = 0;
                while (f.Count > 0 && s.ElapsedMilliseconds < 350 && vistos < 900)
                {
                    KeyValuePair<IUiaItem, int> x = f.Dequeue(); IUiaLista l; int n; if (x.Key.FindAllBuildCache(2, c, k, out l) != 0 || l == null || l.Quantos(out n) != 0) continue;
                    for (int i = 0; i < n; i++) { IUiaItem e; object v; if (l.Pegar(i, out e) != 0 || e == null) continue; vistos++; int tipo = e.GetCachedPropertyValue(TIPO, out v) == 0 && v is int ? (int)v : 0; if (tipo == ABA) { string nome = e.GetCachedPropertyValue(NOME, out v) == 0 ? v as string ?? "" : ""; if (Reconhece.AbaComSom(nome) == null && s.ElapsedMilliseconds < 350 && ComBotaoDeSom(e, c)) nome += " - playing audio"; r.Add(nome); continue; } if (tipo != PAGINA && x.Value < 14) f.Enqueue(new KeyValuePair<IUiaItem, int>(e, x.Value + 1)); }
                    if (r.Count > 0 && n > 1) f.Clear(); // achou a fileira de abas
                }
            }
            catch (Exception) { uia = null; } return r;
        }
        // O Firefox nao escreve no nome da aba que ela toca: ele poe dentro dela um botao de silenciar, sem classe. O de fechar tem classe
        static readonly System.Text.RegularExpressions.Regex MUDA = new System.Text.RegularExpressions.Regex(@"unmute|play tab|reativar|restaurar|desfazer|reproduzir|ativar (o )?(som|[\u00e1a]udio)|activar", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        static bool ComBotaoDeSom(IUiaItem aba, IUiaCond c)
        {
            IUiaCache k; IUiaLista l; int n; if (uia.CreateCacheRequest(out k) != 0) return false; foreach (int q in new[] { NOME, TIPO, CLASSE }) k.AddProperty(q); if (aba.FindAllBuildCache(2, c, k, out l) != 0 || l == null || l.Quantos(out n) != 0) return false; bool raposa = false, som = false;
            for (int i = 0; i < n; i++) { IUiaItem e; object v; if (l.Pegar(i, out e) != 0 || e == null || e.GetCachedPropertyValue(TIPO, out v) != 0 || !(v is int) || (int)v != BOTAO) continue; if (Texto(e, CLASSE).Contains("tab-close-button")) { raposa = true; continue; } string nome = Texto(e, NOME); if (Texto(e, CLASSE) == "" && nome != "" && !MUDA.IsMatch(nome)) som = true; }
            return som && raposa;
        }
        static void Criar() { uia = (IUia)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("FF48DBA4-60EF-4201-AA87-54103EEF594E"))); }
        // O titulo da aba e o nome da musica podem ser um pouco diferentes
        static bool Mesma(string titulo, Musica m) { titulo = titulo ?? ""; return m.Aba != "" && titulo.IndexOf(m.Aba, StringComparison.OrdinalIgnoreCase) >= 0 || m.Titulo != "" && titulo.IndexOf(m.Titulo, StringComparison.OrdinalIgnoreCase) >= 0; }
        static bool Escolhida(IUiaItem e) { object p; bool s; return e.GetCurrentPattern(10010, out p) == 0 && p is IUiaAba && ((IUiaAba)p).Escolhida(out s) == 0 && s; }
        static bool Escolher(IUiaItem e) { object p; return e.GetCurrentPattern(10010, out p) == 0 && p is IUiaAba && ((IUiaAba)p).Select() == 0; }

        class Peca { public string Nome = "", Classe = "", Tecla = ""; public bool Ligada = true; public IUiaItem E; public int Tipo; }
        static string Texto(IUiaItem e, int id) { object v; return e.GetCachedPropertyValue(id, out v) == 0 ? v as string ?? "" : ""; }
        static List<Peca> Pecas(IUiaItem raiz, int tipo)
        {
            List<Peca> r = new List<Peca>(); IUiaCond c; IUiaCache k; if (uia.CreatePropertyCondition(TIPO, tipo, out c) != 0 || uia.CreateCacheRequest(out k) != 0) return r; foreach (int p in new[] { NOME, CLASSE, ATALHO, LIGADO }) k.AddProperty(p);
            IUiaLista l; int n; if (raiz.FindAllBuildCache(4, c, k, out l) != 0 || l == null || l.Quantos(out n) != 0) return r;
            for (int i = 0; i < n; i++) { IUiaItem e; object v; if (l.Pegar(i, out e) != 0 || e == null) continue; Peca x = new Peca(); x.E = e; x.Tipo = tipo; x.Nome = Texto(e, NOME); x.Classe = Texto(e, CLASSE); x.Tecla = Texto(e, ATALHO); if (e.GetCachedPropertyValue(LIGADO, out v) == 0 && v is bool) x.Ligada = (bool)v; r.Add(x); } return r;
        }
        // Quanto uma peca da pagina parece o botao procurado. A classe e o atalho nao dependem do idioma da pagina
        public static int Nota(string nome, string classe, string tecla, bool elo, string cmd, bool tocando)
        {
            string c = (classe ?? "").ToLowerInvariant(), t = (tecla ?? "").ToLowerInvariant().Replace(" ", ""); string[] cs = cmd == "play" ? new[] { "ytp-play-button", "play-pause-button", "playcontrol" } : cmd == "next" ? new[] { "ytp-next-button", "next-button", "skipcontrol__next" } : new[] { "ytp-prev-button", "previous-button", "skipcontrol__previous" };
            foreach (string x in cs) if (c.Contains(x)) return 600; if (t == (cmd == "play" ? "k" : cmd == "next" ? "shift+n" : "shift+p")) return 500; int n = Nota(nome, cmd, tocando); return elo && n < 150 ? 0 : n; // um link so conta com o atalho no nome
        }
        static readonly System.Text.StringBuilder visto = new System.Text.StringBuilder();
        // As paginas da janela que sao da musica; o Firefox mostra tambem as das abas de tras
        static List<IUiaItem> Paginas(IUiaItem jan, Musica m, bool aqui) { List<IUiaItem> certas = new List<IUiaItem>(), todas = new List<IUiaItem>(); foreach (KeyValuePair<string, IUiaItem> d in Todos(jan, PAGINA)) { todas.Add(d.Value); if (Mesma(d.Key, m)) certas.Add(d.Value); } return certas.Count > 0 || !aqui ? certas : todas; }
        static Peca Achar(IUiaItem jan, Musica m, string cmd, bool tocando, bool aqui)
        {
            Peca melhor = null; int nota = 0; visto.Length = 0; foreach (IUiaItem d in Paginas(jan, m, aqui)) foreach (int tipo in new[] { BOTAO, ELO, DUPLO })
                {
                    foreach (Peca p in Pecas(d, tipo)) { int n = p.Ligada ? Nota(p.Nome, p.Classe, p.Tecla, tipo == ELO, cmd, tocando) : 0; if (tipo != ELO && visto.Length < 6000) visto.Append("  ").Append(p.Nome).Append(" | ").Append(p.Classe).Append(" | ").Append(p.Tecla).Append(p.Ligada ? "" : " | desligado").Append("\r\n"); if (n > nota) { nota = n; melhor = p; } } if (nota >= 500) return melhor;
                }
            return melhor;
        }
        // Pausar ou tocar funcionou? O som muda, ou o proprio botao muda de nome
        static bool Mudou(string exe, bool tocava, Peca p)
        {
            for (int i = 0; i < 9; i++) { Thread.Sleep(90); object v; if (p != null && p.E.GetCurrentPropertyValue(NOME, out v) == 0 && v is string && (string)v != p.Nome) return true; if (i > 1 && Sessoes.Soando().Contains(exe) != tocava) return true; } return false;
        }
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
        // Entrega a tecla direto para a janela, sem traze-la para a frente
        static void Tecla(IntPtr h, uint vk) { long s = MapVirtualKey(vk, 0) << 16 | 1; NatJ.PostMessage(h, 0x100, new IntPtr(vk), new IntPtr(s)); Thread.Sleep(30); NatJ.PostMessage(h, 0x101, new IntPtr(vk), new IntPtr(s | 0xC0000000L)); }
        static DateTime voltou = DateTime.MinValue;

        // Tudo acontece com o navegador onde ele estiver: atras, minimizado ou em outra aba. Nenhuma janela vem para a frente.
        static bool NoNavegador(string exe, IntPtr h, Musica m, string cmd, bool tocando, bool aqui)
        {
            if (uia == null) Criar(); IUiaItem jan, volta = null; if (uia.ElementFromHandle(h, out jan) != 0 || jan == null) { Ultimo = "sem acesso a janela"; return false; } bool tube = m.Fonte == "YouTube", raposa = exe == "firefox.exe" || exe == "zen.exe" || exe == "librewolf.exe" || exe == "waterfox.exe" || exe == "floorp.exe", tentou = false, trocou = false; System.Diagnostics.Stopwatch s = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                while (s.ElapsedMilliseconds < 3500)
                {
                    Peca p = Achar(jan, m, cmd, tocando, aqui || trocou);
                    if (p != null) { bool ok = Apertar(p.E); if (ok && (cmd != "play" || Mudou(exe, tocando, p))) { Ultimo = "apertou o botao da pagina"; return true; } Ultimo = "o botao nao respondeu"; if (cmd != "play") return false; }
                    if (!aqui && !trocou)
                    {
                        // a pagina de uma aba de tras nao apareceu: escolhe a aba por um instante, sem mexer na ordem das janelas
                        IUiaItem alvo = null; foreach (KeyValuePair<string, IUiaItem> a in Todos(jan, ABA)) { if (alvo == null && Mesma(a.Key, m)) alvo = a.Value; if (volta == null && Escolhida(a.Value)) volta = a.Value; } if (alvo == null || !Escolher(alvo)) { volta = null; Ultimo = "aba nao encontrada"; return false; } trocou = true; Thread.Sleep(350); continue;
                    }
                    // teclas do proprio site, entregues so a esta janela
                    if (!tentou && cmd == "play" && raposa) { tentou = true; Tecla(h, tube ? 0x4Bu : 0x20u); if (Mudou(exe, tocando, null)) { Ultimo = "tecla do site"; return true; } continue; }
                    if (cmd == "prev" && tube && s.ElapsedMilliseconds > 900)
                    {
                        // video solto nao tem anterior: a primeira vez volta ao comeco, a segunda volta para o video de antes
                        bool duas = (DateTime.Now - voltou).TotalSeconds < 4; voltou = duas ? DateTime.MinValue : DateTime.Now; if (duas || !raposa) NatJ.PostMessage(h, 0x319, h, new IntPtr(1 << 16)); else Tecla(h, 0x30); Ultimo = duas || !raposa ? "voltou a pagina" : "voltou ao comeco"; return true;
                    }
                    Thread.Sleep(250);
                }
                if (Ultimo != "o botao nao respondeu") Ultimo = "pagina sem esse botao"; return false;
            }
            finally { if (volta != null) { Thread.Sleep(cmd == "play" ? 60 : 400); Escolher(volta); } }
        }

        // cmd: play, next ou prev
        public static void Mandar(string exe, Musica m, string cmd, bool tocando)
        {
            ushort tecla = (ushort)(cmd == "next" ? 0xB0 : cmd == "prev" ? 0xB1 : 0xB3); int app = cmd == "next" ? 11 : cmd == "prev" ? 12 : 14; Janela alvo = null; bool aqui = false;
            foreach (Janela j in Midia.Abertas) if (Midia.Exe(j) == exe) { bool tem = Mesma(j.Titulo, m); if (alvo == null || tem && !aqui) { alvo = j; aqui = tem; } }
            if (alvo == null) { Nat.Teclas(tecla); Ultimo = "tecla geral"; return; }
            if (Midia.Tocador(exe)) { NatJ.PostMessage(alvo.H, 0x319, alvo.H, new IntPtr(app << 16)); Ultimo = "comando para " + exe; return; }
            Ultimo = ""; try { if (NoNavegador(exe, alvo.H, m, cmd, tocando, aqui)) return; } catch (Exception e) { Ultimo = "automacao falhou: " + e.Message; Registro.Erro("controle de musica", e); uia = null; }
            // Ultimo recurso: a tecla de midia do teclado, que nao muda a janela em uso. O navegador nunca e trazido para a frente
            Nat.Teclas(tecla); Ultimo += "; usou a tecla"; try { System.IO.File.WriteAllText(System.IO.Path.Combine(Registro.Diario, "musica.txt"), "Comando " + cmd + " em " + exe + ", " + Ultimo + "\r\nBotoes que a pagina mostrou (nome | classe | atalho):\r\n" + visto); } catch (Exception) { }
        }
    }
}
