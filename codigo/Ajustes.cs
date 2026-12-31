// Medidas, cores, botoes proprios e visuais salvos: tudo o que da para mudar sem mexer no codigo.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Media;

namespace BarraLateral
{
    [DataContract] public class Num { [DataMember] public string K; [DataMember] public double V; }
    [DataContract] public class CorMinha { [DataMember] public string K; [DataMember] public string V; }
    [DataContract] public class BotaoMeu { [DataMember] public string Id; [DataMember] public string Nome; [DataMember] public string Comando; [DataMember] public string Icone; [DataMember] public bool Menu; }

    public class Medida1 { public string K, Nome, Grupo, Un; public double Min, Max, Passo, Padrao; public Medida1(string g, string k, string n, double p, double a, double b, double s, string u) { Grupo = g; K = k; Nome = n; Padrao = p; Min = a; Max = b; Passo = s; Un = u; } }

    public static class Aj
    {
        // grupo, chave, nome, padrao, minimo, maximo, passo, unidade
        public static readonly Medida1[] Todas = {
            new Medida1("Barra", "bar.largura", "Largura da barra", 56, 44, 96, 1, " px"),
            new Medida1("Barra", "bar.raio", "Curva das pílulas", 20, 0, 30, 1, " px"),
            new Medida1("Barra", "bar.raiobotao", "Curva dos botões", 12, 0, 22, 1, " px"),
            new Medida1("Barra", "bar.app", "Ícones dos aplicativos", 24, 14, 44, 1, " px"),
            new Medida1("Barra", "bar.appalt", "Altura de cada aplicativo", 34, 24, 60, 1, " px"),
            new Medida1("Barra", "bar.tray", "Ícones da bandeja", 19, 12, 30, 1, " px"),
            new Medida1("Barra", "bar.trayalt", "Altura de cada item da bandeja", 30, 22, 46, 1, " px"),
            new Medida1("Barra", "bar.menu", "Ícone do menu", 42, 22, 64, 1, " px"),
            new Medida1("Barra", "bar.ponto", "Pontos das áreas de trabalho", 28, 18, 40, 1, " px"),
            new Medida1("Barra", "bar.texto", "Texto do relógio da barra", 15, 10, 22, .5, " px"),
            new Medida1("Marca", "bar.marca", "Espessura", 3, 1, 10, .5, " px"),
            new Medida1("Marca", "bar.marcalongo", "Comprimento no programa em uso", 18, 4, 40, 1, " px"),
            new Medida1("Marca", "bar.marcavao", "Distância até a beira da barra", 0, 0, 14, .5, " px"),
            new Medida1("Separador", "sep.tam", "Tamanho do separador", 18, 4, 60, 1, " px"),
            new Medida1("Separador", "sep.esp", "Espessura do separador", 1, 1, 8, .5, " px"),
            new Medida1("Separador", "sep.vao", "Espaço em volta do separador", 5, 0, 30, 1, " px"),
            new Medida1("Lugar", "bar.longe", "Distância da borda da tela", 0, 0, 320, 2, " px"),
            new Medida1("Lugar", "bar.pontas", "Recuo nas pontas", 0, 0, 38, .5, "%"),
            new Medida1("Barra", "bar.margem", "Margem no começo e no fim", 6, 0, 40, 1, " px"),
            new Medida1("Barra", "bar.espaco", "Espaço entre os blocos", 4, 0, 24, 1, " px"),
            new Medida1("Barra solta", "bar.vao", "Espaço em volta da barra", 8, 2, 30, 1, " px"),
            new Medida1("Barra solta", "bar.curva", "Curva da barra", 18, 0, 40, 1, " px"),
            new Medida1("Barra", "cantos.raio", "Curva dos cantos da tela", 18, 4, 60, 1, " px"),
            new Medida1("Painéis", "painel.largura", "Largura dos painéis", 316, 270, 520, 2, " px"),
            new Medida1("Painéis", "painel.raio", "Curva dos painéis", 20, 0, 44, 1, " px"),
            new Medida1("Painéis", "painel.linha", "Altura das linhas", 42, 30, 60, 1, " px"),
            new Medida1("Painéis", "topo.escala", "Tamanho do painel rápido", 100, 70, 140, 1, "%"),
            new Medida1("Arrasto", "topo.arrasto", "Quanto deslizar até o centro", 30, 10, 90, 1, "%"),
            new Medida1("Painéis", "previa.largura", "Largura das prévias", 280, 200, 460, 2, " px"),
            new Medida1("Painéis", "previa.espera", "Espera das prévias", 380, 40, 1200, 10, " ms"),
            new Medida1("Movimento", "mov.painel", "Duração ao abrir um painel", 60, 10, 200, 5, "%"),
            new Medida1("Movimento", "mov.fechar", "Duração ao fechar um painel", 35, 5, 150, 5, "%"),
            new Medida1("Movimento", "mov.lupa", "Aumento da lupa nos ícones", 125, 100, 180, 1, "%"),
            new Medida1("Movimento", "mov.cascata", "Intervalo da cascata", 24, 0, 90, 1, " ms"),
            new Medida1("Bordas", "borda.esp", "Espessura da borda", 6, 2, 30, 1, " px"),
            new Medida1("Bordas", "borda.alt", "Altura da subida", 22, 0, 80, 1, " px"),
            new Medida1("Bordas", "borda.larg", "Largura da onda", 170, 40, 700, 5, " px"),
            new Medida1("Bordas", "borda.mola", "Elasticidade", 55, 0, 100, 1, "%"),
            new Medida1("Programas", "apps.raio", "Curva dos cantos", 12, 2, 28, 1, " px"),
            new Medida1("Alternar", "tab.altura", "Altura das miniaturas do Alt+Tab", 170, 90, 320, 2, " px"),
            new Medida1("Login", "login.largura", "Largura do painel", 40, 24, 70, 1, "%"),
            new Medida1("Login", "login.cartao", "Curva do cartão", 28, 0, 60, 1, " px"),
            new Medida1("Login", "login.borrao", "Desfoque", 28, 0, 80, 1, " px"),
            new Medida1("Login", "login.escuro", "Escurecer o painel", 26, 0, 85, 1, "%"),
            new Medida1("Login", "login.brilho", "Escurecer a imagem toda", 0, 0, 80, 1, "%"),
            new Medida1("Login", "login.vao", "Espaço entre as partes", 130, 20, 220, 2, ""),
            new Medida1("Login", "login.saudacao", "Tamanho da saudação", 50, 18, 110, 1, " px"),
            new Medida1("Login", "login.relogio", "Tamanho do relógio", 56, 28, 170, 1, " px"),
            new Medida1("Login", "login.forma", "Largura dos campos", 384, 260, 560, 2, " px"),
            new Medida1("Login", "login.campo", "Altura dos campos", 42, 32, 64, 1, " px"),
            new Medida1("Login", "login.raio", "Curva dos campos e do botão", 32, 0, 32, 1, " px"),
            new Medida1("Fundo da barra", "bar.contorno", "Contorno da barra", 0, 0, 6, .5, " px"),
            new Medida1("Fundo da barra", "bar.pilopac", "Opacidade das pílulas", 100, 0, 100, 1, "%"),
            new Medida1("Fundo da barra", "bar.pilborda", "Contorno das pílulas", 0, 0, 4, .5, " px"),
            new Medida1("Menu", "menu.largura", "Largura do menu", 288, 210, 480, 2, " px"),
            new Medida1("Menu", "menu.linha", "Altura das linhas do menu", 36, 24, 58, 1, " px"),
            new Medida1("Menu", "menu.letra", "Tamanho da letra", 14.5, 11, 21, .5, " px"),
            new Medida1("Menu", "menu.raio", "Curva do menu", 16, 0, 32, 1, " px"),
            new Medida1("Menu", "menu.borda", "Contorno do menu", 1, 0, 5, .5, " px"),
            new Medida1("Menu", "menu.margem", "Espaço por dentro", 7, 0, 20, 1, " px"),
            new Medida1("JanelasMov", "jan.abre", "Duração ao abrir", 300, 100, 1000, 10, " ms"),
            new Medida1("JanelasMov", "jan.fecha", "Duração ao fechar", 260, 80, 1000, 10, " ms"),
            new Medida1("JanelasMov", "jan.move", "Duração depois de mover", 420, 100, 1200, 10, " ms"),
            new Medida1("JanelasMov", "jan.longe", "Força do movimento", 90, 20, 400, 5, " px"),
            new Medida1("Explorador", "arq.bloco", "Tamanho das pastas e arquivos", 112, 84, 280, 2, " px"),
            new Medida1("Explorador", "arq.linha", "Altura das linhas", 34, 24, 60, 1, " px"),
            new Medida1("Explorador", "arq.lateral", "Largura da lateral", 216, 150, 360, 2, " px"),
            new Medida1("Explorador", "arq.raio", "Curva dos blocos", 14, 0, 30, 1, " px"),
        };
        static readonly Dictionary<string, double> padrao = Padroes(); static volatile Dictionary<string, double> atual = new Dictionary<string, double>();
        static Dictionary<string, double> Padroes() { Dictionary<string, double> d = new Dictionary<string, double>(); foreach (Medida1 m in Todas) d[m.K] = m.Padrao; return d; }
        public static double N(string k) { double v; return atual.TryGetValue(k, out v) ? v : padrao[k]; }
        public static void Ler() { Dictionary<string, double> d = new Dictionary<string, double>(); foreach (Num n in Tema.C.Numeros) foreach (Medida1 m in Todas) if (m.K == n.K) d[n.K] = Math.Max(m.Min, Math.Min(m.Max, n.V)); atual = d; }
        public static void Mudar(string k, double v) { Tema.C.Numeros.RemoveAll(delegate(Num n) { return n.K == k; }); if (Math.Abs(v - padrao[k]) > 1e-6) Tema.C.Numeros.Add(new Num { K = k, V = v }); Ler(); }

        // ---------- Cores proprias ----------
        public static readonly string[][] Cores = { new[] { "Fundo", "Fundo" }, new[] { "Pilula", "Cartões e pílulas" }, new[] { "Alto", "Realce ao passar o mouse" }, new[] { "Tinta", "Texto e ícones" }, new[] { "Fraca", "Texto secundário" }, new[] { "Apagada", "Ícones desligados" }, new[] { "Ac", "Destaque" }, new[] { "On", "Texto sobre o destaque" }, new[] { "Perigo", "Botão de energia" }, new[] { "Relogio", "Relógio do papel de parede" }, new[] { "Borda", "Bordas da tela" }, new[] { "Marca", "Marca do aplicativo aberto" }, new[] { "Separador", "Separadores da barra" }, new[] { "FundoBarra", "Fundo da barra" }, new[] { "Contorno", "Contorno da barra" }, new[] { "PilulaLinha", "Contorno das pílulas" }, new[] { "MenuFundo", "Fundo do menu" }, new[] { "MenuLinha", "Contorno do menu" } };
        public static Color? CorDe(string k) { foreach (CorMinha c in Tema.C.CoresMinhas) if (c.K == k) { Color x; if (Cor(c.V, out x)) return x; } return null; }
        public static bool Cor(string s, out Color c) { c = Colors.Black; if (string.IsNullOrEmpty(s)) return false; if (s[0] != '#') s = "#" + s; if (s.Length != 7) return false; try { c = (Color)ColorConverter.ConvertFromString(s); return true; } catch (FormatException) { return false; } }
        public static void MudarCor(string k, string v) { Tema.C.CoresMinhas.RemoveAll(delegate(CorMinha c) { return c.K == k; }); if (v != null) Tema.C.CoresMinhas.Add(new CorMinha { K = k, V = v }); }

        // ---------- Visuais salvos: um arquivo por visual, na pasta "visuais" ----------
        static string Pasta { get { return Path.Combine(Registro.Pasta, "visuais"); } }
        public static List<string> Visuais() { List<string> l = new List<string>(); try { if (Directory.Exists(Pasta)) foreach (string f in Directory.GetFiles(Pasta, "*.json")) l.Add(Path.GetFileNameWithoutExtension(f)); } catch (Exception) { } return l; }
        public static bool SalvarVisual(string nome)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) nome = nome.Replace(c.ToString(), ""); nome = nome.Trim(); if (nome == "") return false;
            try { Directory.CreateDirectory(Pasta); using (MemoryStream m = new MemoryStream()) { new DataContractJsonSerializer(typeof(Config)).WriteObject(m, Tema.C); File.WriteAllBytes(Path.Combine(Pasta, nome + ".json"), m.ToArray()); } return true; } catch (Exception e) { Registro.Erro("salvar visual", e); return false; }
        }
        // Um visual recebido de outra pessoa nao pode apontar para um servidor de rede: so abrir a imagem ja entregaria a ele o usuario e a senha cifrada do Windows
        static string Local(string p) { return p != null && (p.StartsWith("\\\\") || p.StartsWith("//") || p.Contains("://")) ? null : p; }
        public static bool UsarVisual(string nome)
        {
            try
            {
                Config n; using (FileStream f = File.OpenRead(Path.Combine(Pasta, nome + ".json"))) n = (Config)new DataContractJsonSerializer(typeof(Config)).ReadObject(f); n.Conferir(); n.FundoImagem = Local(n.FundoImagem); n.FundoFrente = Local(n.FundoFrente); n.IconeMenu = Local(n.IconeMenu); Config c = Tema.C;
                // so o visual; aplicativos fixados, cidade e a barra do Windows ficam como estao
                c.Cor = n.Cor; c.Logo = n.Logo; c.LogoCor = n.LogoCor; c.LogoFundo = n.LogoFundo; c.LogoGesto = n.LogoGesto; c.IconeMenu = n.IconeMenu; c.Curva = n.Curva; c.Duracao = n.Duracao; c.Animar = n.Animar; c.Cantos = n.Cantos; c.Tema = n.Tema; c.Destaque = n.Destaque; c.Modo = n.Modo; c.Fundo = n.Fundo; c.FundoTipo = n.FundoTipo; c.FundoImagem = n.FundoImagem; c.FundoFrente = n.FundoFrente; c.Relogio = n.Relogio; c.RelogioTamanho = n.RelogioTamanho; c.RelogioAltura = n.RelogioAltura; c.RelogioLado = n.RelogioLado; c.RelogioData = n.RelogioData; c.Relogio12 = n.Relogio12; c.RelogioPeso = n.RelogioPeso; c.RelogioOpac = n.RelogioOpac;
                c.BarraDegrade = n.BarraDegrade; c.BarraPilula = n.BarraPilula; c.Barra12 = n.Barra12; c.BarraSegundos = n.BarraSegundos; c.MenuSemIcones = n.MenuSemIcones; c.MenuSemRapidas = n.MenuSemRapidas; c.MenuSemTeclas = n.MenuSemTeclas; c.MenuAnim = n.MenuAnim; c.FundoEscuro = n.FundoEscuro; c.FundoTinta = n.FundoTinta; c.FundoBorrao = n.FundoBorrao; c.FundoPasta = Local(n.FundoPasta); c.FundoTempo = n.FundoTempo; c.FundoSortear = n.FundoSortear; c.JanAnim = n.JanAnim; c.JanAbre = n.JanAbre; c.JanFecha = n.JanFecha; c.JanMove = n.JanMove; if (n.FundoTipo == 3 && c.FundoPasta == null) c.FundoTipo = 0; c.Blocos = n.Blocos; c.OpacBarra = n.OpacBarra; c.OpacPaineis = n.OpacPaineis; if (n.OpacMenu > 0) c.OpacMenu = n.OpacMenu; c.TopoTema = n.TopoTema; c.TopoFundo = n.TopoFundo; c.Vidro = n.Vidro; c.Numeros = n.Numeros; c.CoresMinhas = n.CoresMinhas; c.Fonte = n.Fonte; c.MinhaCurva = n.MinhaCurva; c.Moldura = n.Moldura; c.MolduraModo = n.MolduraModo; c.MolduraLinha = n.MolduraLinha; c.MolduraLinhaTipo = n.MolduraLinhaTipo;  c.MolduraBarra = n.MolduraBarra; c.AnimLupa = n.AnimLupa; c.AnimCascata = n.AnimCascata; c.AnimPulo = n.AnimPulo; c.Lado = n.Lado; c.Direita = n.Direita; c.BarraSolta = n.BarraSolta; c.BarraFundo = n.BarraFundo; c.BarraMarca = n.BarraMarca; c.BarraMarcaLugar = n.BarraMarcaLugar; c.BarraLivre = n.BarraLivre; c.BarraSep = n.BarraSep; c.SepAuto = n.SepAuto; c.BarraRelogio = n.BarraRelogio; c.BarraRotulo = n.BarraRotulo; c.AnimIcone = n.AnimIcone; c.AnimEntrada = n.AnimEntrada; c.AnimAbrir = n.AnimAbrir; c.MinhaCor = n.MinhaCor; c.MinhaCor2 = n.MinhaCor2; if (n.TopoBorda <= 3) c.TopoBorda = n.TopoBorda; Ler(); return true;
            }
            catch (Exception e) { Registro.Erro("abrir visual", e); return false; }
        }
        public static void ApagarVisual(string nome) { try { File.Delete(Path.Combine(Pasta, nome + ".json")); } catch (Exception e) { Registro.Erro("apagar visual", e); } }
    }
}
