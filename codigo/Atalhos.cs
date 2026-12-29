// Atalhos de teclado: a lista do usuario, o que cada um faz e os nomes das teclas. Quem escuta as teclas e o Teclado (TeclasEArrasto.cs).
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;

namespace BarraLateral
{
    // Mod: 1 Ctrl, 2 Alt, 4 Shift, 8 Windows. Valor: o programa, o texto ou as outras teclas, conforme a acao
    [DataContract] public class Atalho
    {
        [DataMember] public string Id; [DataMember] public string Nome; [DataMember] public int Mod; [DataMember] public int Tecla; [DataMember] public string Acao; [DataMember] public string Valor; [DataMember] public bool Ligado; [DataMember] public bool SoJanela;
        public Atalho Copia() { return (Atalho)MemberwiseClone(); }
        public bool Igual(Atalho o) { return Mod == o.Mod && Tecla == o.Tecla; }
    }

    // Uma combinacao pronta para o gancho do teclado. Tipo: 0 comum, 1 segura a tecla e solta (Alt+Tab), 2 busca, que tem regras proprias para jogos
    public class Regra { public int Mod, Tecla, Tipo; public bool Repete, SoJanela; public Action<int> Fazer; }

    public static class Atalhos
    {
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint c, uint t);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);

        // Os que ja vem com a barra. Nunca saem da lista: podem ser mudados, desligados e devolvidos ao padrao
        public static readonly string[] FIXOS = { "alttab", "wintab", "busca", "explorador" };
        public static bool Fixo(string id) { return Array.IndexOf(FIXOS, id) >= 0; }
        public static Atalho Padrao(string id)
        {
            Atalho a = new Atalho(); a.Id = id; a.Ligado = true;
            if (id == "alttab") { a.Mod = 2; a.Tecla = 9; a.Acao = "alternar"; } else if (id == "wintab") { a.Mod = 8; a.Tecla = 9; a.Acao = "geral"; } else if (id == "busca") { a.Mod = 1; a.Tecla = 0x20; a.Acao = "busca"; } else { a.Mod = 8; a.Tecla = 0x45; a.Acao = "explorador"; }
            return a;
        }
        // Quem vem de uma versao anterior continua com as mesmas teclas que ja tinha escolhido
        public static List<Atalho> Conferir(List<Atalho> l, Config c)
        {
            bool nova = l == null; if (nova) l = new List<Atalho>(); l.RemoveAll(delegate(Atalho a) { return a == null || string.IsNullOrEmpty(a.Id) || a.Acao == null; });
            for (int i = 0; i < FIXOS.Length; i++)
            {
                string id = FIXOS[i]; if (l.Exists(delegate(Atalho a) { return a.Id == id; })) continue; Atalho p = Padrao(id); if (id == "alttab") p.Ligado = c.AltTab; else if (id == "wintab") p.Ligado = c.WinTab; else if (id == "busca") { p.Ligado = c.BuscaTecla != 2; if (c.BuscaTecla == 1) p.Mod = 2; } l.Insert(Math.Min(i, l.Count), p);
            }
            foreach (Atalho a in l) { a.Mod &= 15; if (a.Tecla < 1 || a.Tecla > 254) a.Ligado = false; } return l;
        }
        public static Atalho De(string id) { return Tema.C.Atalhos.Find(delegate(Atalho a) { return a.Id == id; }); }
        // Guarda e avisa o teclado. Os campos antigos acompanham, para quem voltar a uma versao anterior nao perder a escolha
        public static void Salvar(Barra b)
        {
            Config c = Tema.C; Atalho t = De("alttab"), w = De("wintab"), s = De("busca"); c.AltTab = t.Ligado && t.Acao == "alternar"; c.WinTab = w.Ligado && w.Acao == "geral"; c.BuscaTecla = !s.Ligado || s.Acao != "busca" ? 2 : s.Mod == 2 && s.Tecla == 0x20 ? 1 : 0; c.Salvar(); b.Teclas();
        }

        // ---------- O que um atalho pode fazer ----------
        public class Coisa { public string Id, Nome, Icone; public int Grupo; public bool Repete; public Coisa(int g, string id, string nome, string icone, bool r = false) { Grupo = g; Id = id; Nome = nome; Icone = icone; Repete = r; } }
        public static readonly string[] GRUPOS = { "Abrir algo meu", "Celestia Bar", "Janelas", "Som e música", "Windows" };
        public static readonly List<Coisa> Coisas = Juntar();
        static List<Coisa> Juntar()
        {
            List<Coisa> l = new List<Coisa> {
                new Coisa(0, "programa", "Abrir programa, site ou pasta", "globe"), new Coisa(0, "texto", "Escrever um texto", "jornal"), new Coisa(0, "teclas", "Apertar outras teclas", "term"), new Coisa(0, "nada", "Não fazer nada (bloqueia a tecla)", "x"),
                new Coisa(1, "busca", "Busca no meio da tela", "lupa"), new Coisa(1, "menu", "Menu da barra", "mos"), new Coisa(1, "rapido", "Painel rápido", "dash"), new Coisa(1, "explorador", "Explorador de arquivos", "folder"), new Coisa(1, "segundo", "Aplicativos em segundo plano", "up"), new Coisa(1, "mosaico", "Ligar ou desligar o mosaico", "mos"), new Coisa(1, "barra", "Configurações da barra", "gear"),
                new Coisa(2, "alternar", "Trocar de janela, segurando a tecla", "janela"), new Coisa(2, "geral", "Ver todas as janelas e áreas", "desk"), new Coisa(2, "mesa", "Mostrar a área de trabalho", "desk"), new Coisa(2, "fechar", "Fechar a janela", "x"), new Coisa(2, "minimizar", "Minimizar a janela", "menos"), new Coisa(2, "maximizar", "Maximizar ou restaurar", "quadro"), new Coisa(2, "esquerda", "Encaixar na esquerda", "volta"), new Coisa(2, "direita", "Encaixar na direita", "vai"), new Coisa(2, "centro", "Colocar no centro", "ponto"), new Coisa(2, "topo", "Deixar sempre por cima", "up"), new Coisa(2, "areaant", "Área de trabalho anterior", "antes", true), new Coisa(2, "areaprox", "Próxima área de trabalho", "depois", true), new Coisa(2, "areanova", "Criar área de trabalho", "plus"),
                new Coisa(3, "volmais", "Aumentar o volume", "vol", true), new Coisa(3, "volmenos", "Diminuir o volume", "vol", true), new Coisa(3, "mudo", "Ligar ou desligar o som", "mute"), new Coisa(3, "mic", "Ligar ou desligar o microfone", "mic"), new Coisa(3, "tocar", "Tocar ou pausar", "tocar"), new Coisa(3, "proxima", "Próxima música", "depois"), new Coisa(3, "anterior", "Música anterior", "antes") };
            foreach (KeyValuePair<string, string[]> x in Bandeja.Extras) if (!l.Exists(delegate(Coisa k) { return k.Id == x.Key; }) && x.Key != "arquivos") l.Add(new Coisa(4, x.Key, x.Value[0], x.Value[1])); return l;
        }
        public static Coisa Que(string id) { return Coisas.Find(delegate(Coisa k) { return k.Id == id; }); }
        public static string Descrever(Atalho a)
        {
            Coisa k = Que(a.Acao); if (k == null) return "Sem ação"; string v = a.Valor ?? "";
            if (a.Acao == "programa") { if (v.StartsWith("app:")) { AppInfo i = Apps.Lista.Find(delegate(AppInfo z) { return z.Id == v.Substring(4); }); return "Abrir " + (i != null ? i.Nome : "aplicativo"); } return "Abrir " + Curto(v.Trim('"').Length > 3 && v.Contains("\\") ? System.IO.Path.GetFileNameWithoutExtension(v.Trim('"', ' ')) : v); }
            if (a.Acao == "texto") return "Escrever: " + Curto(v.Replace("\r", "").Replace('\n', ' ')); if (a.Acao == "teclas") { int m, t; return "Apertar " + (Ler(v, out m, out t) ? Combo(m, t) : "outras teclas"); } return k.Nome;
        }
        static string Curto(string s) { return s.Length > 42 ? s.Substring(0, 40) + "..." : s; }
        public static bool Ler(string v, out int m, out int t) { m = t = 0; string[] p = (v ?? "").Split(','); return p.Length == 2 && int.TryParse(p[0], out m) && int.TryParse(p[1], out t) && t > 0; }

        // ---------- Nomes das teclas ----------
        static readonly Dictionary<int, string> NOMES = new Dictionary<int, string> { { 8, "Backspace" }, { 9, "Tab" }, { 0x0D, "Enter" }, { 0x13, "Pause" }, { 0x14, "Caps Lock" }, { 0x1B, "Esc" }, { 0x20, "Espaço" }, { 0x21, "Page Up" }, { 0x22, "Page Down" }, { 0x23, "End" }, { 0x24, "Home" }, { 0x25, "Esquerda" }, { 0x26, "Cima" }, { 0x27, "Direita" }, { 0x28, "Baixo" }, { 0x2C, "Print Screen" }, { 0x2D, "Insert" }, { 0x2E, "Delete" }, { 0x5D, "Menu" }, { 0x6A, "Num *" }, { 0x6B, "Num +" }, { 0x6D, "Num -" }, { 0x6E, "Num ," }, { 0x6F, "Num /" }, { 0x90, "Num Lock" }, { 0x91, "Scroll Lock" }, { 0xA6, "Voltar" }, { 0xA7, "Avançar" }, { 0xA8, "Atualizar" }, { 0xAA, "Pesquisar" }, { 0xAB, "Favoritos" }, { 0xAC, "Página inicial" }, { 0xAD, "Mudo" }, { 0xAE, "Volume -" }, { 0xAF, "Volume +" }, { 0xB0, "Próxima faixa" }, { 0xB1, "Faixa anterior" }, { 0xB2, "Parar" }, { 0xB3, "Tocar" }, { 0xB4, "E-mail" }, { 0xB5, "Mídia" }, { 0xB6, "Aplicativo 1" }, { 0xB7, "Aplicativo 2" } };
        public static string Tecla(int vk)
        {
            string s; if (NOMES.TryGetValue(vk, out s)) return s; if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F); if (vk >= 0x60 && vk <= 0x69) return "Num " + (vk - 0x60); if (vk >= 0x30 && vk <= 0x39 || vk >= 0x41 && vk <= 0x5A) return ((char)vk).ToString();
            uint ch = MapVirtualKey((uint)vk, 2) & 0x7FFF; return ch > 32 ? char.ToUpper((char)ch).ToString() : "Tecla " + vk;
        }
        public static List<string> Partes(int m, int t) { List<string> l = new List<string>(); if ((m & 1) != 0) l.Add("Ctrl"); if ((m & 8) != 0) l.Add("Win"); if ((m & 2) != 0) l.Add("Alt"); if ((m & 4) != 0) l.Add("Shift"); if (t > 0) l.Add(Tecla(t)); return l; }
        public static string Combo(int m, int t) { return string.Join(" + ", Partes(m, t).ToArray()); }
        // Teclas que podem ser atalho sozinhas, porque ninguem escreve com elas
        static bool Solta(int t) { return t >= 0x70 && t <= 0x87 || t == 0x13 || t == 0x2C || t == 0x2D || t == 0x91 || t == 0x5D || t >= 0xA6 && t <= 0xB7; }
        // null: pode usar
        public static string Impede(Atalho a)
        {
            if (a.Tecla == 0) return "Escolha as teclas do atalho."; if (a.Tecla == 0x14 || a.Tecla == 0x90) return Tecla(a.Tecla) + " não pode ser usada em atalhos."; if ((a.Mod & 11) == 0 && !Solta(a.Tecla)) return "Use Ctrl, Alt ou Win junto. Sozinha, essa tecla deixaria de funcionar para escrever.";
            if (a.Mod == 8 && a.Tecla == 0x4C) return "O Windows não deixa mudar o Win + L."; if (a.Mod == 5 && a.Tecla == 0x1B) return "Ctrl + Shift + Esc abre o Gerenciador de Tarefas. É melhor deixar essa livre."; if (a.Mod == 3 && a.Tecla == 0x2E) return "O Windows não deixa mudar o Ctrl + Alt + Delete.";
            Atalho o = Tema.C.Atalhos.Find(delegate(Atalho z) { return z.Id != a.Id && z.Ligado && z.Igual(a); }); if (o != null) return Combo(a.Mod, a.Tecla) + " já está em uso: " + Titulo(o) + ".";
            if (a.Acao == "programa" && string.IsNullOrWhiteSpace(a.Valor)) return "Escolha o que o atalho deve abrir."; if (a.Acao == "texto" && string.IsNullOrEmpty(a.Valor)) return "Digite o texto que o atalho deve escrever."; int m, t; if (a.Acao == "teclas" && !Ler(a.Valor, out m, out t)) return "Escolha as teclas que o atalho deve apertar."; if (Que(a.Acao) == null) return "Escolha o que o atalho faz."; return null;
        }
        // Atalhos muito usados dentro dos programas: pode, mas com aviso
        public static string Avisa(Atalho a) { if (a.Mod == 1 && "ACVXZYSFPNWT".IndexOf((char)a.Tecla) >= 0 && a.Tecla < 0x5B) return Combo(a.Mod, a.Tecla) + " é muito usado nos programas. Com este atalho ligado, ele deixa de funcionar neles."; if (a.Mod == 2 && a.Tecla == 0x73) return "Alt + F4 fecha as janelas. Com este atalho ligado, ele deixa de fazer isso."; return null; }
        public static string Titulo(Atalho a) { return string.IsNullOrWhiteSpace(a.Nome) ? Descrever(a) : a.Nome; }

        // ---------- Para o teclado ----------
        public static Regra[] Regras(Barra b)
        {
            List<Regra> l = new List<Regra>(); foreach (Atalho z in Tema.C.Atalhos)
            {
                Atalho a = z; Coisa k = Que(a.Acao); if (!a.Ligado || a.Tecla == 0 || k == null) continue; if (a.Acao == "explorador" && a.Mod == 8 && a.Tecla == 0x45 && !Tema.C.NoLugar) continue; // sem o explorador da barra, o Win+E continua sendo o do Windows
                Regra r = new Regra(); r.Mod = a.Mod; r.Tecla = a.Tecla; r.Repete = k.Repete; r.SoJanela = a.SoJanela; r.Tipo = a.Acao == "busca" ? 2 : a.Acao == "alternar" && (a.Mod & 11) != 0 ? 1 : 0; r.Fazer = r.Tipo == 1 ? (Action<int>)b.TrocarJanela : delegate { b.Pedir(delegate { Fazer(a.Acao, a.Valor, b); }); }; l.Add(r);
            }
            return l.ToArray();
        }

        // ---------- Fazer ----------
        static readonly string[] SIMULA = { "acoes", "captura", "copiados", "emoji", "projetar", "mesa", "esquerda", "direita", "areaant", "areaprox", "areanova", "texto", "teclas" };
        static readonly ushort[] MODS = { 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5, 0x5B, 0x5C };
        // Quem simula teclas espera a pessoa soltar as dela: com o Ctrl ainda apertado, o Windows entenderia outra combinacao
        static void Largar(Action a)
        {
            ThreadPool.QueueUserWorkItem(delegate { try { for (int i = 0; i < 60; i++) { bool algum = false; foreach (ushort m in MODS) if (Teclado.Baixa(m)) algum = true; if (!algum) break; Thread.Sleep(12); } foreach (ushort m in MODS) if (Teclado.Baixa(m)) Nat.Soltar(0xE8, m); a(); } catch (Exception e) { Registro.Erro("atalho", e); } });
        }
        static IntPtr Alvo() { IntPtr h = Nat.GetForegroundWindow(); if (h == IntPtr.Zero) return h; StringBuilder s = new StringBuilder(64); Nat.GetClassName(h, s, 64); string c = s.ToString(); return c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" || (Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & Nat.NOACTIVATE) != 0 ? IntPtr.Zero : h; }
        static void Musica(string c, ushort vk) { if (Midia.Pronta) Midia.Comando(c); else Nat.Teclas(vk); }

        // Sempre no fio da tela
        public static void Fazer(string id, string valor, Barra b)
        {
            if (TelaLogin.Fechada) return; if (Array.IndexOf(SIMULA, id) >= 0) { Largar(delegate { Simular(id, valor, b); }); return; } IntPtr h;
            switch (id)
            {
                case "nada": break; case "programa": Nat.Teclas(0xE8); if ((valor ?? "").StartsWith("app:")) Apps.Abrir(valor.Substring(4), false); else Bandeja.Rodar(valor); break; // a ultima tecla ser nossa da direito de abrir na frente
                case "busca": b.AbrirBusca(); break; case "menu": b.AbrirMenu(); break; case "rapido": b.AlternarTopo(); break; case "explorador": if (Tema.C.NoLugar) Arquivos.Abrir(null); else Apps.Uri("explorer.exe"); break; case "segundo": b.AbrirSegundo(); break; case "mosaico": b.AlternarMosaico(); break; case "barra": Central.Abrir(b); break;
                case "alternar": case "geral": b.VerTudo(); break; case "fechar": if ((h = Alvo()) != IntPtr.Zero) Janelas.Fechar(h); break; case "minimizar": if ((h = Alvo()) != IntPtr.Zero) Janelas.Minimizar(h); break; case "maximizar": if ((h = Alvo()) != IntPtr.Zero) NatJ.ShowWindowAsync(h, NatJ.IsZoomed(h) ? 9 : 3); break;
                case "centro": if ((h = Alvo()) != IntPtr.Zero) Centrar(h); break; case "topo": if ((h = Alvo()) != IntPtr.Zero) SetWindowPos(h, new IntPtr((Nat.GetWindowLongPtr(h, Nat.EXSTYLE).ToInt64() & 8) != 0 ? -2 : -1), 0, 0, 0, 0, 0x4013); break;
                case "volmais": b.MudarVolume(b.Est.Vol + .04); break; case "volmenos": b.MudarVolume(b.Est.Vol - .04); break; case "mudo": b.AlternarMudo(); break; case "mic": b.AlternarMic(); break;
                case "tocar": Musica("TryTogglePlayPauseAsync", 0xB3); break; case "proxima": Musica("TrySkipNextAsync", 0xB0); break; case "anterior": Musica("TrySkipPreviousAsync", 0xB1); break;
                default: if (Bandeja.Extras.ContainsKey(id)) Bandeja.Fazer(id, b); break;
            }
        }
        static void Simular(string id, string valor, Barra b)
        {
            int m, t; switch (id)
            {
                case "mesa": Nat.Teclas(0x5B, 0x44); break; case "esquerda": Nat.Teclas(0x5B, 0x25); break; case "direita": Nat.Teclas(0x5B, 0x27); break; case "areaant": Areas.Ir(-1); break; case "areaprox": Areas.Ir(1); break; case "areanova": Areas.Criar(); break; case "texto": Nat.Escrever(valor); break;
                case "teclas": if (Ler(valor, out m, out t)) { List<ushort> l = new List<ushort>(); if ((m & 1) != 0) l.Add(0x11); if ((m & 8) != 0) l.Add(0x5B); if ((m & 2) != 0) l.Add(0x12); if ((m & 4) != 0) l.Add(0x10); l.Add((ushort)t); Nat.Teclas(l.ToArray()); } break;
                default: b.Dispatcher.BeginInvoke(new Action(delegate { Bandeja.Fazer(id, b); })); break;
            }
        }
        static void Centrar(IntPtr h)
        {
            if (NatJ.IsZoomed(h)) return; RECT r; MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO)); if (!NatJ.GetWindowRect(h, out r) || !Nat.GetMonitorInfo(Nat.MonitorFromWindow(h, 2), ref mi)) return; int w = r.Right - r.Left, a = r.Bottom - r.Top;
            SetWindowPos(h, IntPtr.Zero, mi.rcWork.Left + (mi.rcWork.Right - mi.rcWork.Left - w) / 2, Math.Max(mi.rcWork.Top, mi.rcWork.Top + (mi.rcWork.Bottom - mi.rcWork.Top - a) / 2), 0, 0, 0x4015);
        }
    }
}
